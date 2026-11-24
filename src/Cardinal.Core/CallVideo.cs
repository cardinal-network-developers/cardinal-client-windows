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
/// coloured bars sliding sideways and an orange circle going round, which
/// stays round however the picture is cut, and is stretched if it is drawn
/// at any other shape than its own.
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

    /// <summary>Whether a colour, as it comes back, is the circle's: orange, which no bar is.</summary>
    public static bool IsCircle(int r, int g, int b) => r > 200 && g > 90 && g < 190 && b < 80;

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
        var size = Math.Min(width, height) / 4;
        var r = size / 2.0;
        var angle = seconds * 1.5;
        var cx = (int)(width / 2 + Math.Cos(angle) * width / 3) - size / 2;
        var cy = (int)(height / 2 + Math.Sin(angle) * height / 3) - size / 2;
        for (var y = 0; y < height; y++)
        {
            var row = y * width * 4;
            for (var x = 0; x < width; x++)
            {
                var c = bars[((x + shift) / bar) % bars.Length];
                double dx = x - cx - r + 0.5, dy = y - cy - r + 0.5;
                var inside = dx * dx + dy * dy <= r * r;
                var o = row + x * 4;
                bgra[o] = inside ? (byte)0 : c.B;
                bgra[o + 1] = inside ? (byte)140 : c.G;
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
        return Scaled(p, ((p.Width - cw) / 2, (p.Height - ch) / 2, cw, ch), width, height);
    }

    /// <summary>The part <paramref name="kept"/> of a picture, as it is: what a receiver fills its viewport with.</summary>
    public static Picture Cut(Picture p, (int X, int Y, int W, int H) kept)
    {
        if (kept is { X: 0, Y: 0 } && kept.W == p.Width && kept.H == p.Height)
        {
            return p;
        }
        var bgra = new byte[kept.W * kept.H * 4];
        for (var y = 0; y < kept.H; y++)
        {
            Buffer.BlockCopy(p.Bgra, ((kept.Y + y) * p.Width + kept.X) * 4, bgra, y * kept.W * 4, kept.W * 4);
        }
        return new Picture(kept.W, kept.H, bgra);
    }

    /// <summary>The part <paramref name="kept"/> of a picture, scaled to <paramref name="width"/>x<paramref name="height"/>.</summary>
    public static Picture Scaled(Picture p, (int X, int Y, int W, int H) kept, int width, int height)
    {
        var (x0, y0, cw, ch) = kept;
        var bgra = new byte[width * height * 4];
        // A pixel at a time, as whole words: a group's camera is cut and scaled twice a picture.
        var from = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(p.Bgra.AsSpan());
        var to = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(bgra.AsSpan());
        var columns = new int[width];
        for (var x = 0; x < width; x++)
        {
            columns[x] = x0 + (int)((long)x * cw / width);
        }
        for (var y = 0; y < height; y++)
        {
            var row = (y0 + (int)((long)y * ch / height)) * p.Width;
            var o = y * width;
            for (var x = 0; x < width; x++)
            {
                to[o + x] = from[row + columns[x]];
            }
        }
        return new Picture(width, height, bgra);
    }

    /// <summary>
    /// The size, at most <paramref name="longest"/> each way, of a picture
    /// shaped as <paramref name="width"/>x<paramref name="height"/>.
    /// </summary>
    public static (int W, int H) Within(int width, int height, int longest) =>
        width >= height
            ? (longest, Math.Max(1, (int)Math.Round((double)longest * height / width)))
            : (Math.Max(1, (int)Math.Round((double)longest * width / height)), longest);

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

/// <summary>How a window sends on a group call's connection: pictures by size, the level it asks of each sender, and key pictures.</summary>
/// <param name="Picture">One RTP packet of a picture of a size, 1 small or 2 large.</param>
/// <param name="Level">The level asked of a sender, by its voice as hex.</param>
/// <param name="Key">A key picture of a size asked of a sender.</param>
public sealed record GroupSend(
    Func<byte[], int, CancellationToken, Task> Picture,
    Func<string, int, CancellationToken, Task> Level,
    Func<string, int, CancellationToken, Task> Key);

/// <summary>
/// A call's video between two people (core proposals/video.md): this
/// person's camera, while it is on, as VP8 in RTP at 640x360, 15 a second,
/// 500 kbit/s, a key picture every two seconds; and their pictures, decoded,
/// for the window to show. The window takes the newest of each as it draws.
///
/// Viewports (basics/video.md): the window says the shape it shows their
/// picture in, and is told each receiver's. What this person sees of their
/// own camera is the union of what the receivers keep, the whole picture
/// until one says; the whole picture is still what is encoded, since
/// cutting it first would mean a new encoder, and a key picture, each time a
/// receiver turned or resized.
///
/// In a group (basics/video.md, "Groups"), each size asked of this window is
/// encoded apart: the camera taken at 960x540, its whole picture whatever the
/// receivers' viewports, and scaled to 320x180 for small and 960x540 for
/// large, each its own RTP stream, with a key picture when one is asked for.
/// Coming in, each sender's size has its own decoder; a key picture is asked
/// when a size starts or a packet of it is lost, at most once a second; a
/// smaller size shows in place of a larger only once the larger stopped.
/// Those on the call are learned from their sound, viewports and pictures
/// (<see cref="Faces"/>), and the level asked of each is said as the window's
/// layout changes it.
///
/// Receiving video is the person's choice, each call (<see cref="Showing"/>):
/// until they say yes nothing of theirs is decoded or shown. Between two the
/// window answers again to take it or not (basics/video.md, "Turning it
/// off"), so nothing of theirs is sent here meanwhile; in a group every
/// sender is asked for none, and what comes all the same says only who is
/// sharing (<see cref="SharingUnseen"/>). Sending is the other side's choice
/// in turn: between two this person's camera is encoded and sent only while
/// the other takes video (<see cref="TheyTake"/>).
/// </summary>
public sealed class CallVideo : IAsyncDisposable
{
    public const int Width = 640, Height = 360, Fps = 15, Kbps = 500, KeyEvery = 2 * Fps;
    /// <summary>The corner's picture of what this person sends: at most a quarter of the picture's width, either way.</summary>
    public const int MineLongest = Width / 4;
    /// <summary>In a group, the camera is taken at this size, and each size cut from it.</summary>
    public const int GroupWidth = 960, GroupHeight = 540;
    /// <summary>In a group, the rate of small and of large, in kbit/s.</summary>
    public const int SmallKbps = 150, LargeKbps = 900;
    /// <summary>A key picture is asked of a sender at most this often, for each size.</summary>
    public static readonly TimeSpan KeyAskEvery = TimeSpan.FromSeconds(1);
    /// <summary>A size of someone's that has not come for this long is let go.</summary>
    public static readonly TimeSpan StreamGone = TimeSpan.FromSeconds(5);
    /// <summary>A smaller size shows in place of a larger only once the larger has stopped this long.</summary>
    public static readonly TimeSpan LargerFirst = TimeSpan.FromMilliseconds(500);

    private readonly Func<byte[], CancellationToken, Task> send;
    private readonly Func<int, int, CancellationToken, Task>? say;
    private readonly Func<bool, CancellationToken, Task>? sayCamera;
    /// <summary>What was last said of this person's camera: nothing yet, on or off.</summary>
    private bool? cameraSaid;
    private long cameraWords;
    private readonly GroupSend? group;
    private readonly Viewports viewports;
    private (int W, int H)? said;
    /// <summary>A boxed <see cref="Crop"/>, or null: written as pictures are made, read as they are drawn.</summary>
    private volatile object? reticle;
    private readonly Func<ICamera> openCamera;
    private readonly CancellationTokenSource stop = new();
    private readonly Task sending;
    private Vp8Reassembler reassembler = new();
    private readonly object hearing = new();
    private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    private Vp8Decoder? decoder;
    private Picture? theirs, mine;
    private string? trouble;
    private volatile bool camera, theyTake;
    /// <summary>Whether the person said yes to seeing video; set to yes, what comes starts again from a key picture.</summary>
    private volatile bool showing, restart;
    /// <summary>When something of each sender's last came while not shown: "" between two.</summary>
    private readonly Dictionary<string, TimeSpan> unseen = [];
    /// <summary>A sender whose pictures have not come for this long, while not shown, is no longer sharing.</summary>
    public static readonly TimeSpan SharingGone = TimeSpan.FromSeconds(2);
    private long sent, shown, pictures, cameHidden;

    // A group's: those on it, the levels asked of them and said, the sizes
    // asked of this window, key pictures wanted and to ask, and what came.
    private readonly Faces faces = new();
    private volatile IReadOnlyList<(string Voice, int Level)> levels = [];
    private readonly Dictionary<string, int> levelsSaid = [];
    private volatile bool askedSmall, askedLarge;
    private readonly int[] keyWanted = new int[2];
    private readonly System.Collections.Concurrent.ConcurrentQueue<(string Voice, int Size)> keysToAsk = new();
    private readonly Dictionary<(string Voice, int Size), Incoming> incoming = [];
    private readonly Dictionary<string, (int Size, TimeSpan At)> shownSize = [];
    private readonly Dictionary<string, Picture> newest = [];
    private readonly Dictionary<string, long[]> shownOf = [];
    private bool decoderFailed;
    private readonly long[] sentOf = new long[2];
    private long keysAsked, keysMade;

    private sealed class Incoming(Vp8Decoder decoder, TimeSpan now)
    {
        public readonly Vp8Decoder Decoder = decoder;
        public readonly Vp8Reassembler Reassembler = new();
        public ushort? Seq;
        public TimeSpan? KeyAsked;
        public TimeSpan Came = now;
    }

    /// <param name="send">Sends one RTP packet as a `frame` line of the video format.</param>
    /// <param name="openCamera">Opens the camera, as this computer has it; throws if it cannot.</param>
    /// <param name="say">Says the shape of the window's viewport on the call's connection.</param>
    /// <param name="group">On a group call, how its pictures, levels and key pictures are sent.</param>
    /// <param name="sayCamera">Says whether this person's camera is on (basics/video.md, "Cameras"): at the start, and as it changes.</param>
    public CallVideo(Func<byte[], CancellationToken, Task> send, Func<ICamera> openCamera,
        Func<int, int, CancellationToken, Task>? say = null, Viewports? viewports = null, GroupSend? group = null,
        Func<bool, CancellationToken, Task>? sayCamera = null)
    {
        this.send = send;
        this.sayCamera = sayCamera;
        this.openCamera = openCamera;
        this.say = say;
        this.group = group;
        this.viewports = viewports ?? new Viewports();
        sending = Task.Run(SendAsync);
    }

    /// <summary>Whether it is a group call's.</summary>
    public bool Group => group != null;

    /// <summary>Whether this person's camera is on: shown in the corner, and sent where it is taken.</summary>
    public bool Camera { get => camera; set => camera = value; }

    /// <summary>
    /// Between two, whether the other side takes video (the call's
    /// they_take): until it does, this person's camera is shown here but
    /// neither encoded nor sent; once it does, sending starts again from a
    /// key picture.
    /// </summary>
    public bool TheyTake { get => theyTake; set => theyTake = value; }

    /// <summary>
    /// Between two, packets of theirs that came while not shown: none, since
    /// the window takes no video until yes and the service sends it none. For
    /// tests.
    /// </summary>
    public long CameHidden => Interlocked.Read(ref cameHidden);

    /// <summary>
    /// Whether the person said yes to seeing the others' video on this call:
    /// until then theirs is neither decoded nor shown, and in a group each
    /// sender is asked for none. Off again, it goes back to that.
    /// </summary>
    public bool Showing
    {
        get => showing;
        set
        {
            if (value && !showing)
            {
                restart = true;
            }
            showing = value;
        }
    }

    /// <summary>
    /// In a group, who is sending video that is not shown, as it comes, by
    /// voice; not one whose pictures stopped two seconds ago. Between two,
    /// nobody: nothing of theirs is sent until yes.
    /// </summary>
    public List<string> SharingUnseen()
    {
        lock (hearing)
        {
            var now = clock.Elapsed;
            return showing ? [] : unseen.Where(kv => now - kv.Value < SharingGone).Select(kv => kv.Key).Order().ToList();
        }
    }

    /// <summary>
    /// Before a picture is taken in: what came while not shown is noted, and
    /// on yes, what is decoded starts again from the next key picture. Under
    /// the lock of hearing; false while not shown.
    /// </summary>
    private bool TakeIn(string from)
    {
        if (!showing)
        {
            unseen[from] = clock.Elapsed;
            return false;
        }
        if (restart)
        {
            restart = false;
            unseen.Clear();
            reassembler = new Vp8Reassembler();
            decoder?.Dispose();
            decoder = null;
            foreach (var s in incoming.Values)
            {
                s.Decoder.Dispose();
            }
            incoming.Clear();
            shownSize.Clear();
        }
        return true;
    }

    /// <summary>Packets of this person's sent, pictures of theirs shown, and pictures of this person's encoded.</summary>
    public long Sent => Interlocked.Read(ref sent);
    /// <summary>How many times this person's camera was said to be on or off. For tests.</summary>
    public long CameraWords => Interlocked.Read(ref cameraWords);
    public long Shown => Interlocked.Read(ref shown);
    public long Encoded => Interlocked.Read(ref pictures);

    /// <summary>In a group: packets sent of small and of large, key pictures asked of others and made of this person's.</summary>
    public long SentSmall => Interlocked.Read(ref sentOf[0]);
    public long SentLarge => Interlocked.Read(ref sentOf[1]);
    public long KeysAsked => Interlocked.Read(ref keysAsked);
    public long KeysMade => Interlocked.Read(ref keysMade);

    /// <summary>In a group: whether small and large of this person's are asked for.</summary>
    public (bool Small, bool Large) Asked => (askedSmall, askedLarge);

    /// <summary>In a group: the pictures shown of a voice, small and large.</summary>
    public (long Small, long Large) ShownOf(string voice)
    {
        lock (hearing)
        {
            return shownOf.TryGetValue(voice, out var n) ? (n[0], n[1]) : (0, 0);
        }
    }

    /// <summary>Their newest picture, once: null if none came since last asked.</summary>
    public Picture? TakeTheirs() => Interlocked.Exchange(ref theirs, null);

    /// <summary>This person's newest picture, small, once; null if none since last asked.</summary>
    public Picture? TakeMine() => Interlocked.Exchange(ref mine, null);

    /// <summary>In a group: the newest picture of each sender since last asked.</summary>
    public Dictionary<string, Picture> TakePictures()
    {
        lock (newest)
        {
            var now = new Dictionary<string, Picture>(newest);
            newest.Clear();
            return now;
        }
    }

    /// <summary>
    /// Where the reticle goes on this person's picture, as a part of it: in a
    /// group with two receivers or more, around what they all see. Null for none.
    /// </summary>
    public Crop? Reticle => reticle is Crop r ? r : null;

    /// <summary>A receiver's viewport, as the service gives it: <paramref name="from"/> is "" between two people.</summary>
    public void HeardViewport(string from, long width, long height)
    {
        viewports.Heard(from, width, height);
        if (group != null && from.Length > 0)
        {
            faces.Heard(from, clock.Elapsed);
        }
    }

    /// <summary>In a group, 20 ms of <paramref name="voice"/>'s sound: sound comes only while someone speaks.</summary>
    public void Spoke(string voice)
    {
        if (group != null && voice.Length > 0)
        {
            faces.Spoke(voice, 0.02, clock.Elapsed);
        }
    }

    /// <summary>In a group, which sizes of this person's pictures are asked for, as the service says.</summary>
    public void HeardAsked(bool small, bool large)
    {
        askedSmall = small;
        askedLarge = large;
    }

    /// <summary>In a group, a key picture of this size is wanted of this person's.</summary>
    public void HeardKey(int size)
    {
        if (size is Faces.Small or Faces.Large)
        {
            Volatile.Write(ref keyWanted[size - 1], 1);
        }
    }

    /// <summary>Pins a face, or lets it go: a pinned face is large.</summary>
    public void Pin(string voice) => faces.Pin(voice);

    /// <summary>
    /// In a group, the faces in a room <paramref name="width"/> by
    /// <paramref name="height"/>: at most <paramref name="most"/>, small at most
    /// on a <paramref name="metered"/> link. The levels it asks are said from it:
    /// none of anyone while the person has not said yes to seeing video.
    /// </summary>
    public FacesLayout Lay(double width, double height, int most, bool metered)
    {
        var layout = faces.Layout(width, height, most, metered ? Faces.Small : Faces.Large, clock.Elapsed);
        levels = showing ? layout.Levels() : layout.Levels().Select(l => (l.Voice, Faces.None)).ToList();
        return layout;
    }

    /// <summary>
    /// Says the shape the window shows their picture in, when it starts to
    /// and whenever it changes; the service says it again while the call lasts.
    /// </summary>
    public async Task SayViewportAsync(double width, double height)
    {
        if (say == null || Viewports.Shape(width, height) is not { } shape || shape == said)
        {
            return;
        }
        said = shape;
        try
        {
            await say(shape.W, shape.H, stop.Token);
        }
        catch (Exception e) when (e is OperationCanceledException or IOException or ObjectDisposedException)
        {
            said = null;
        }
    }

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
            if (!showing)
            {
                // Not taken, so not expected: neither decoded nor shown.
                Interlocked.Increment(ref cameHidden);
                return;
            }
            TakeIn("");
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

    /// <summary>
    /// Takes one RTP packet as the call's connection gives it: between two
    /// people (no voice, no size) theirs; in a group, a picture of
    /// <paramref name="from"/>'s at <paramref name="size"/>.
    /// </summary>
    public void Heard(string from, int size, byte[] packet)
    {
        if (group == null)
        {
            Heard(packet);
        }
        else if (from.Length > 0 && size is Faces.Small or Faces.Large)
        {
            HeardPicture(from, size, packet);
        }
    }

    private void HeardPicture(string from, int size, byte[] packet)
    {
        lock (hearing)
        {
            if (stop.IsCancellationRequested)
            {
                return;
            }
            var now = clock.Elapsed;
            faces.Heard(from, now);
            if (!TakeIn(from))
            {
                return;
            }
            foreach (var gone in incoming.Where(kv => now - kv.Value.Came >= StreamGone).Select(kv => kv.Key).ToList())
            {
                incoming[gone].Decoder.Dispose();
                incoming.Remove(gone);
            }
            if (!incoming.TryGetValue((from, size), out var stream))
            {
                if (decoderFailed)
                {
                    return;
                }
                try
                {
                    stream = new Incoming(new Vp8Decoder(), now);
                }
                catch (Exception e) when (e is InvalidOperationException or DllNotFoundException)
                {
                    decoderFailed = true;
                    return;
                }
                incoming[(from, size)] = stream;
            }
            stream.Came = now;
            ushort? seq = packet.Length >= 12 ? (ushort)((packet[2] << 8) | packet[3]) : null;
            var lost = stream.Seq is not { } last || (seq is { } q && Faces.LostBetween(last, q));
            if (seq != null)
            {
                stream.Seq = seq;
            }
            if (lost && (stream.KeyAsked is not { } asked || now - asked >= KeyAskEvery))
            {
                stream.KeyAsked = now;
                keysToAsk.Enqueue((from, size));
            }
            foreach (var frame in stream.Reassembler.Push(packet))
            {
                if (stream.Decoder.Decode(frame.Data) is not { } p)
                {
                    continue;
                }
                // A smaller size takes over from a larger one only once that stopped.
                if (shownSize.TryGetValue(from, out var had) && size < had.Size && now - had.At < LargerFirst)
                {
                    continue;
                }
                shownSize[from] = (size, now);
                lock (newest)
                {
                    newest[from] = p;
                }
                if (!shownOf.TryGetValue(from, out var n))
                {
                    shownOf[from] = n = new long[2];
                }
                n[size - 1] += 1;
                Interlocked.Increment(ref shown);
            }
        }
    }

    /// <summary>In a group, the levels as they changed and key pictures to ask, said on the call's connection.</summary>
    private async Task SayGroupWordsAsync()
    {
        foreach (var (voice, level) in Faces.ToSay(levelsSaid, levels))
        {
            await group!.Level(voice, level, stop.Token);
        }
        while (keysToAsk.TryDequeue(out var k))
        {
            await group!.Key(k.Voice, k.Size, stop.Token);
            Interlocked.Increment(ref keysAsked);
        }
    }

    private async Task SendAsync()
    {
        ICamera? cam = null;
        Vp8Encoder? encoder = null;
        var packetizer = new Vp8Packetizer((uint)Random.Shared.Next());
        // In a group, each size its own stream, with its own numbers.
        var encoders = new Vp8Encoder?[2];
        var packetizers = new[] { new Vp8Packetizer((uint)Random.Shared.Next()), new Vp8Packetizer((uint)Random.Shared.Next()) };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        using var tick = new PeriodicTimer(TimeSpan.FromSeconds(1.0 / Fps));
        try
        {
            while (await tick.WaitForNextTickAsync(stop.Token))
            {
                // Whether the camera is on, said as the connection opens and
                // whenever it changes, a camera that could not open too.
                var on = camera;
                if (sayCamera != null && on != cameraSaid)
                {
                    await sayCamera(on, stop.Token);
                    cameraSaid = on;
                    Interlocked.Increment(ref cameraWords);
                }
                if (group != null)
                {
                    await SayGroupWordsAsync();
                }
                if (!camera)
                {
                    cam?.Dispose();
                    cam = null;
                    encoder?.Dispose();
                    encoder = null;
                    for (var i = 0; i < 2; i++)
                    {
                        encoders[i]?.Dispose();
                        encoders[i] = null;
                    }
                    Volatile.Write(ref mine, null);
                    continue;
                }
                if (cam == null)
                {
                    try
                    {
                        cam = openCamera();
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
                var stamp = (uint)(clock.Elapsed.TotalSeconds * Vp8Packetizer.ClockRate);
                if (group != null)
                {
                    await SendPicturesAsync(picture, encoders, packetizers, stamp);
                    continue;
                }
                var fitted = Pictures.Fit(picture, Width, Height);
                Volatile.Write(ref mine, Mine(fitted, viewports));
                reticle = viewports.Reticle(Width, Height);
                if (!theyTake)
                {
                    // Shown here, not sent: they take no video.
                    encoder?.Dispose();
                    encoder = null;
                    continue;
                }
                // A new encoder begins with a key picture.
                encoder ??= new Vp8Encoder(Width, Height, Fps, Kbps, KeyEvery);
                if (encoder.Encode(Pictures.ToI420(fitted)) is not { } made)
                {
                    continue;
                }
                Interlocked.Increment(ref pictures);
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
            foreach (var e in encoders)
            {
                e?.Dispose();
            }
        }
    }

    /// <summary>
    /// In a group, one picture of the camera: each size asked for, the whole
    /// picture, at its own size and in its own stream. Each receiver cuts it
    /// to fill its face, or shows all of it, which a picture cut before it went
    /// could not be (basics/video.md, viewports, lets a sender cut; this one
    /// never does); their viewports are heard for the self-view alone.
    /// A stream started, or at a new shape, begins with a key picture of its own.
    /// </summary>
    private async Task SendPicturesAsync(Picture picture, Vp8Encoder?[] encoders, Vp8Packetizer[] packetizers, uint stamp)
    {
        var fitted = Pictures.Fit(picture, GroupWidth, GroupHeight);
        Volatile.Write(ref mine, Mine(fitted, viewports));
        reticle = viewports.Reticle(GroupWidth, GroupHeight);
        var whole = (X: 0, Y: 0, W: GroupWidth, H: GroupHeight);
        for (var i = 0; i < 2; i++)
        {
            var size = i + 1;
            if (!(size == Faces.Small ? askedSmall : askedLarge))
            {
                encoders[i]?.Dispose();
                encoders[i] = null;
                continue;
            }
            var (w, h) = Faces.EncodedSize(size, whole.W, whole.H);
            if (encoders[i] is not { } e || e.Width != w || e.Height != h)
            {
                encoders[i]?.Dispose();
                encoders[i] = null;
                try
                {
                    encoders[i] = new Vp8Encoder(w, h, Fps, size == Faces.Large ? LargeKbps : SmallKbps, KeyEvery);
                }
                catch (InvalidOperationException)
                {
                    Volatile.Write(ref trouble, Words.NoCamera);
                    continue;
                }
                Volatile.Write(ref keyWanted[i], 0);
            }
            var key = Interlocked.Exchange(ref keyWanted[i], 0) == 1;
            if (encoders[i]!.Encode(Pictures.ToI420(Pictures.Scaled(fitted, whole, w, h)), key) is not { } made)
            {
                continue;
            }
            if (key)
            {
                Interlocked.Increment(ref keysMade);
            }
            Interlocked.Increment(ref pictures);
            foreach (var p in packetizers[i].Packets(made.Frame, stamp))
            {
                await group!.Picture(p, size, stop.Token);
                Interlocked.Increment(ref sent);
                Interlocked.Increment(ref sentOf[i]);
            }
        }
    }

    /// <summary>This person's picture as the corner shows it: the union of what is kept of it, small.</summary>
    public static Picture Mine(Picture sent, Viewports viewports)
    {
        var kept = viewports.Union(sent.Width, sent.Height).In(sent.Width, sent.Height);
        var (w, h) = Pictures.Within(kept.W, kept.H, MineLongest);
        return Pictures.Scaled(sent, kept, w, h);
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        await sending;
        lock (hearing)
        {
            decoder?.Dispose();
            decoder = null;
            foreach (var s in incoming.Values)
            {
                s.Decoder.Dispose();
            }
            incoming.Clear();
        }
    }
}
