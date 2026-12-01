using System.Reflection;
using System.Runtime.InteropServices;

namespace Cardinal.Core;

/// <summary>A picture as the window shows it: BGRA, four bytes a pixel, rows packed.</summary>
public sealed record Picture(int Width, int Height, byte[] Bgra);

/// <summary>
/// libvpx's VP8, through cardinal_vpx (native/vpx): beside the window on
/// Windows; on Linux, for the tests, libcardinal_vpx.so in the folder
/// CARDINAL_VPX names.
/// </summary>
public static partial class Vpx
{
    private const string Lib = "cardinal_vpx";

    static Vpx()
    {
        NativeLibrary.SetDllImportResolver(typeof(Vpx).Assembly, (name, assembly, path) =>
        {
            if (name != Lib || Environment.GetEnvironmentVariable("CARDINAL_VPX") is not { Length: > 0 } dir)
            {
                return IntPtr.Zero;
            }
            var file = Path.Combine(dir, OperatingSystem.IsWindows() ? "cardinal_vpx.dll" : "libcardinal_vpx.so");
            return NativeLibrary.TryLoad(file, out var h) ? h : IntPtr.Zero;
        });
    }

    private static readonly Lazy<bool> available = new(() =>
    {
        try
        {
            return cv_version() == 1;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return false;
        }
    });

    /// <summary>Whether VP8 can be encoded and decoded here: whether this computer can do video calls.</summary>
    public static bool Available => available.Value;

    [LibraryImport(Lib)]
    private static partial int cv_version();

    [LibraryImport(Lib)]
    internal static partial IntPtr cv_enc_new(int width, int height, int fps, int kbps, int keyEvery);

    [LibraryImport(Lib)]
    internal static unsafe partial int cv_enc_encode(IntPtr e, byte* i420, long pts, int forceKey, byte* output, int cap, out int key);

    [LibraryImport(Lib)]
    internal static partial void cv_enc_free(IntPtr e);

    [LibraryImport(Lib)]
    internal static partial IntPtr cv_dec_new();

    [LibraryImport(Lib)]
    internal static unsafe partial int cv_dec_decode(IntPtr d, byte* frame, int length, out int width, out int height);

    [LibraryImport(Lib)]
    internal static unsafe partial int cv_dec_picture(IntPtr d, byte* bgra, int cap);

    [LibraryImport(Lib)]
    internal static partial void cv_dec_free(IntPtr d);
}

/// <summary>A VP8 encoder for a call: real time, a constant rate, a key picture at least every <c>keyEvery</c>.</summary>
public sealed class Vp8Encoder : IDisposable
{
    private IntPtr handle;
    private byte[] output = new byte[256 * 1024];
    private long pts;

    public int Width { get; }
    public int Height { get; }

    public Vp8Encoder(int width, int height, int fps, int kbps, int keyEvery)
    {
        handle = Vpx.cv_enc_new(width, height, fps, kbps, keyEvery);
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("VP8 encoder would not start");
        }
        Width = width;
        Height = height;
    }

    /// <summary>One I420 picture in, its frame out (null if the encoder made none).</summary>
    public unsafe (byte[] Frame, bool Key)? Encode(byte[] i420, bool forceKey = false)
    {
        ObjectDisposedException.ThrowIf(handle == IntPtr.Zero, this);
        if (i420.Length < Width * Height * 3 / 2)
        {
            throw new ArgumentException("not a whole I420 picture", nameof(i420));
        }
        while (true)
        {
            int n, key;
            fixed (byte* i = i420, o = output)
            {
                n = Vpx.cv_enc_encode(handle, i, pts, forceKey ? 1 : 0, o, output.Length, out key);
            }
            if (n < -1)
            {
                // Too big for the room: never for a call's sizes, but not lost if it is.
                output = new byte[-n - 2];
                continue;
            }
            pts += 1;
            if (n < 0)
            {
                throw new InvalidOperationException("VP8 encoder failed");
            }
            return n == 0 ? null : (output[..n], key != 0);
        }
    }

    public void Dispose()
    {
        if (handle != IntPtr.Zero)
        {
            Vpx.cv_enc_free(handle);
            handle = IntPtr.Zero;
        }
    }
}

/// <summary>A VP8 decoder: frames in, BGRA pictures out.</summary>
public sealed class Vp8Decoder : IDisposable
{
    private IntPtr handle;

    public Vp8Decoder()
    {
        handle = Vpx.cv_dec_new();
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("VP8 decoder would not start");
        }
    }

    /// <summary>The longer and the shorter side of the largest picture a call has (basics/video.md, Codec).</summary>
    public const int MostLong = 1280, MostShort = 720;

    /// <summary>A key picture too large came: what follows builds on it, until one that fits.</summary>
    private bool refusing;

    /// <summary>
    /// Whether a frame, as it came, may be decoded: one that is no key
    /// picture; or a key picture no larger than a call's are, either way up,
    /// or a part of one. What it says it is (RFC 6386, 9.1: 16,383 a side at
    /// most) is what room is made for.
    /// </summary>
    public static bool Fits(ReadOnlySpan<byte> frame)
    {
        if (frame.Length > 0 && (frame[0] & 1) != 0)
        {
            return true;
        }
        if (frame.Length < 10)
        {
            return false;
        }
        var w = (frame[6] | (frame[7] << 8)) & 0x3fff;
        var h = (frame[8] | (frame[9] << 8)) & 0x3fff;
        return Math.Max(w, h) <= MostLong && w * h <= MostLong * MostShort;
    }

    /// <summary>The picture a frame makes; null if it makes none, will not decode, or is larger than a call's.</summary>
    public unsafe Picture? Decode(byte[] frame)
    {
        ObjectDisposedException.ThrowIf(handle == IntPtr.Zero, this);
        if (!Fits(frame))
        {
            refusing = true;
        }
        else if ((frame[0] & 1) == 0)
        {
            refusing = false;
        }
        if (refusing)
        {
            return null;
        }
        int got, w, h;
        fixed (byte* f = frame)
        {
            got = Vpx.cv_dec_decode(handle, f, frame.Length, out w, out h);
        }
        if (got != 1)
        {
            return null;
        }
        var bgra = new byte[w * h * 4];
        fixed (byte* p = bgra)
        {
            if (Vpx.cv_dec_picture(handle, p, bgra.Length) != 0)
            {
                return null;
            }
        }
        return new Picture(w, h, bgra);
    }

    public void Dispose()
    {
        if (handle != IntPtr.Zero)
        {
            Vpx.cv_dec_free(handle);
            handle = IntPtr.Zero;
        }
    }
}
