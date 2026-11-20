using System.Diagnostics;

namespace Cardinal.Core;

/// <summary>A camera, as a call takes it: the newest picture, whenever asked.</summary>
public interface ICamera : IDisposable
{
    /// <summary>The newest picture, or null if none has come yet.</summary>
    Picture? Latest();
}

/// <summary>
/// A moving picture in place of a camera (CARDINAL_UI_CAMERA=test), for
/// computers without one and for tests, which never open a real camera:
/// coloured bars sliding sideways and a white square going round.
/// </summary>
public sealed class TestCamera : ICamera
{
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly int width, height;

    public TestCamera(int width = 640, int height = 360)
    {
        this.width = width;
        this.height = height;
    }

    public Picture? Latest() => At(clock.Elapsed.TotalSeconds);

    public Picture At(double seconds)
    {
        var bgra = new byte[width * height * 4];
        var shift = (int)(seconds * 80);
        ReadOnlySpan<(byte B, byte G, byte R)> bars =
        [
            (255, 255, 255), (0, 255, 255), (255, 255, 0), (0, 255, 0),
            (255, 0, 255), (0, 0, 255), (255, 0, 0), (40, 40, 40),
        ];
        var bar = Math.Max(1, width / bars.Length);
        var size = height / 4;
        var angle = seconds * 1.5;
        var cx = (int)(width / 2 + Math.Cos(angle) * width / 3) - size / 2;
        var cy = (int)(height / 2 + Math.Sin(angle) * height / 3) - size / 2;
        for (var y = 0; y < height; y++)
        {
            var row = y * width * 4;
            for (var x = 0; x < width; x++)
            {
                var c = bars[((x + shift) / bar) % bars.Length];
                var inside = x >= cx && x < cx + size && y >= cy && y < cy + size;
                var o = row + x * 4;
                bgra[o] = inside ? (byte)255 : c.B;
                bgra[o + 1] = inside ? (byte)255 : c.G;
                bgra[o + 2] = inside ? (byte)255 : c.R;
                bgra[o + 3] = 255;
            }
        }
        return new Picture(width, height, bgra);
    }

    public void Dispose()
    {
    }
}

/// <summary>Pictures made the size a call sends, and the colours VP8 takes.</summary>
public static class Pictures
{
    /// <summary>
    /// The middle of a picture at <paramref name="width"/>x<paramref name="height"/>'s
    /// shape, scaled to it: a 4:3 camera loses a little at the top and bottom
    /// rather than being squeezed.
    /// </summary>
    public static Picture Fit(Picture p, int width, int height)
    {
        if (p.Width == width && p.Height == height)
        {
            return p;
        }
        int cw = p.Width, ch = p.Height;
        if ((long)cw * height > (long)ch * width)
        {
            cw = (int)((long)ch * width / height);
        }
        else
        {
            ch = (int)((long)cw * height / width);
        }
        var x0 = (p.Width - cw) / 2;
        var y0 = (p.Height - ch) / 2;
        var bgra = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            var sy = y0 + (int)((long)y * ch / height);
            for (var x = 0; x < width; x++)
            {
                var sx = x0 + (int)((long)x * cw / width);
                Buffer.BlockCopy(p.Bgra, (sy * p.Width + sx) * 4, bgra, (y * width + x) * 4, 4);
            }
        }
        return new Picture(width, height, bgra);
    }

    /// <summary>BGRA to I420 (BT.601, limited range), each colour sample from the top left of its four.</summary>
    public static byte[] ToI420(Picture p)
    {
        int w = p.Width, h = p.Height;
        var cw = (w + 1) / 2;
        var chh = (h + 1) / 2;
        var i420 = new byte[w * h + 2 * cw * chh];
        var src = p.Bgra;
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var o = (y * w + x) * 4;
                int b = src[o], g = src[o + 1], r = src[o + 2];
                i420[y * w + x] = (byte)(((66 * r + 129 * g + 25 * b + 128) >> 8) + 16);
            }
        }
        var u = w * h;
        var v = u + cw * chh;
        for (var y = 0; y < chh; y++)
        {
            for (var x = 0; x < cw; x++)
            {
                var o = (2 * y * w + 2 * x) * 4;
                int b = src[o], g = src[o + 1], r = src[o + 2];
                i420[u + y * cw + x] = (byte)(((-38 * r - 74 * g + 112 * b + 128) >> 8) + 128);
                i420[v + y * cw + x] = (byte)(((112 * r - 94 * g - 18 * b + 128) >> 8) + 128);
            }
        }
        return i420;
    }
}

/// <summary>
/// A call's video between two people (core proposals/video.md): this
/// person's camera, while it is on, as VP8 in RTP at 640x360, 15 a second,
/// 500 kbit/s, a key picture every two seconds; and their pictures, decoded,
/// for the window to show. The window takes the newest of each as it draws.
/// </summary>
public sealed class CallVideo : IAsyncDisposable
{
    public const int Width = 640, Height = 360, Fps = 15, Kbps = 500, KeyEvery = 2 * Fps;
    /// <summary>The corner's picture of what this person sends: a quarter of each side.</summary>
    public const int MineWidth = Width / 4, MineHeight = Height / 4;

    private readonly Func<byte[], CancellationToken, Task> send;
    private readonly Func<ICamera> openCamera;
    private readonly CancellationTokenSource stop = new();
    private readonly Task sending;
    private readonly Vp8Reassembler reassembler = new();
    private readonly object hearing = new();
    private Vp8Decoder? decoder;
    private Picture? theirs, mine;
    private string? trouble;
    private volatile bool camera;
    private long sent, shown, pictures;

    /// <param name="send">Sends one RTP packet as a `frame` line of the video format.</param>
    /// <param name="openCamera">Opens the camera, as this computer has it; throws if it cannot.</param>
    public CallVideo(Func<byte[], CancellationToken, Task> send, Func<ICamera> openCamera)
    {
        this.send = send;
        this.openCamera = openCamera;
        sending = Task.Run(SendAsync);
    }

    /// <summary>Whether this person's camera is on, and sent.</summary>
    public bool Camera { get => camera; set => camera = value; }

    /// <summary>Packets of this person's sent, pictures of theirs shown, and pictures of this person's encoded.</summary>
    public long Sent => Interlocked.Read(ref sent);
    public long Shown => Interlocked.Read(ref shown);
    public long Encoded => Interlocked.Read(ref pictures);

    /// <summary>Their newest picture, once: null if none came since last asked.</summary>
    public Picture? TakeTheirs() => Interlocked.Exchange(ref theirs, null);

    /// <summary>This person's newest picture, small, once; null if none since last asked.</summary>
    public Picture? TakeMine() => Interlocked.Exchange(ref mine, null);

    /// <summary>What went wrong with the camera, once.</summary>
    public string? TakeTrouble() => Interlocked.Exchange(ref trouble, null);

    /// <summary>Takes one RTP packet of theirs, as it came.</summary>
    public void Heard(byte[] packet)
    {
        lock (hearing)
        {
            if (stop.IsCancellationRequested)
            {
                return;
            }
            foreach (var frame in reassembler.Push(packet))
            {
                try
                {
                    decoder ??= new Vp8Decoder();
                }
                catch (Exception e) when (e is InvalidOperationException or DllNotFoundException)
                {
                    return;
                }
                if (decoder.Decode(frame.Data) is { } p)
                {
                    Volatile.Write(ref theirs, p);
                    Interlocked.Increment(ref shown);
                }
            }
        }
    }

    private async Task SendAsync()
    {
        ICamera? cam = null;
        Vp8Encoder? encoder = null;
        var packetizer = new Vp8Packetizer((uint)Random.Shared.Next());
        var clock = Stopwatch.StartNew();
        using var tick = new PeriodicTimer(TimeSpan.FromSeconds(1.0 / Fps));
        try
        {
            while (await tick.WaitForNextTickAsync(stop.Token))
            {
                if (!camera)
                {
                    cam?.Dispose();
                    cam = null;
                    encoder?.Dispose();
                    encoder = null;
                    Volatile.Write(ref mine, null);
                    continue;
                }
                if (cam == null)
                {
                    try
                    {
                        cam = openCamera();
                        // A new encoder begins with a key picture.
                        encoder = new Vp8Encoder(Width, Height, Fps, Kbps, KeyEvery);
                    }
                    catch (Exception e) when (e is not OperationCanceledException)
                    {
                        cam?.Dispose();
                        cam = null;
                        camera = false;
                        Volatile.Write(ref trouble, Words.NoCamera);
                        continue;
                    }
                }
                if (cam.Latest() is not { } picture)
                {
                    continue;
                }
                var fitted = Pictures.Fit(picture, Width, Height);
                Volatile.Write(ref mine, Pictures.Fit(fitted, MineWidth, MineHeight));
                if (encoder!.Encode(Pictures.ToI420(fitted)) is not { } made)
                {
                    continue;
                }
                Interlocked.Increment(ref pictures);
                var stamp = (uint)(clock.Elapsed.TotalSeconds * Vp8Packetizer.ClockRate);
                foreach (var p in packetizer.Packets(made.Frame, stamp))
                {
                    await send(p, stop.Token);
                    Interlocked.Increment(ref sent);
                }
            }
        }
        catch (Exception e) when (e is OperationCanceledException or IOException or ObjectDisposedException)
        {
        }
        finally
        {
            cam?.Dispose();
            encoder?.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        await sending;
        lock (hearing)
        {
            decoder?.Dispose();
            decoder = null;
        }
    }
}
