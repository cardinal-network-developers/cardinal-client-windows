namespace Cardinal.Core;

/// <summary>
/// The part of a picture kept, centred: fractions of its width and of its
/// height (basics/video.md, "Viewports").
/// </summary>
public readonly record struct Crop(double Width, double Height)
{
    public static readonly Crop Whole = new(1, 1);

    /// <summary>
    /// What a receiver keeps of a picture whose width over height is
    /// <paramref name="s"/>, in a viewport whose width over height is
    /// <paramref name="r"/>: min(1, R/S) of the width and min(1, S/R) of the height.
    /// </summary>
    public static Crop For(double s, double r) =>
        s > 0 && r > 0 && double.IsFinite(s) && double.IsFinite(r) ? new(Math.Min(1, r / s), Math.Min(1, s / r)) : Whole;

    /// <summary>The same, for a picture and a viewport given as width and height.</summary>
    public static Crop For(int pictureWidth, int pictureHeight, int viewWidth, int viewHeight) =>
        pictureHeight > 0 && viewHeight > 0
            ? For((double)pictureWidth / pictureHeight, (double)viewWidth / viewHeight)
            : Whole;

    /// <summary>All that anyone sees: the widest width and the tallest height. The whole picture where there are none.</summary>
    public static Crop Union(IEnumerable<Crop> crops)
    {
        var list = crops.ToList();
        return list.Count == 0 ? Whole : new(list.Max(c => c.Width), list.Max(c => c.Height));
    }

    /// <summary>What everyone sees: the narrowest width and the shortest height.</summary>
    public static Crop Intersection(IEnumerable<Crop> crops)
    {
        var list = crops.ToList();
        return list.Count == 0 ? Whole : new(list.Min(c => c.Width), list.Min(c => c.Height));
    }

    /// <summary>This crop as a part of <paramref name="outer"/>, centred in it: the reticle in a self-view showing the union.</summary>
    public Crop Within(Crop outer) => new(Math.Min(1, Width / outer.Width), Math.Min(1, Height / outer.Height));

    /// <summary>The pixels kept of a picture <paramref name="width"/> by <paramref name="height"/>: centred, at least one each way.</summary>
    public (int X, int Y, int W, int H) In(int width, int height)
    {
        var w = Math.Clamp((int)Math.Round(width * Width), 1, width);
        var h = Math.Clamp((int)Math.Round(height * Height), 1, height);
        return ((width - w) / 2, (height - h) / 2, w, h);
    }
}

/// <summary>
/// The viewports of those who see this person's video, as the service gives
/// them on `call-media` (`{0: 3, 1: width, 2: height, 3: from}`), each
/// forgotten when not given again for twelve seconds. Heard on the call's
/// connection and read as pictures are made, so it is locked.
/// </summary>
public sealed class Viewports
{
    public static readonly TimeSpan Forgotten = TimeSpan.FromSeconds(12);

    private readonly Func<TimeSpan> now;
    private readonly Dictionary<string, (int W, int H, TimeSpan At)> seen = [];

    public Viewports(Func<TimeSpan>? now = null)
    {
        if (now == null)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            now = () => clock.Elapsed;
        }
        this.now = now;
    }

    /// <summary>A receiver's viewport: <paramref name="from"/> is "" between two people.</summary>
    public void Heard(string from, long width, long height)
    {
        if (width <= 0 || height <= 0 || width > ushort.MaxValue || height > ushort.MaxValue)
        {
            return;
        }
        lock (seen)
        {
            seen[from] = ((int)width, (int)height, now());
        }
    }

    /// <summary>The viewports given within the last twelve seconds.</summary>
    public List<(int W, int H)> Current()
    {
        lock (seen)
        {
            var t = now();
            foreach (var gone in seen.Where(kv => t - kv.Value.At > Forgotten).Select(kv => kv.Key).ToList())
            {
                seen.Remove(gone);
            }
            return seen.Values.Select(v => (v.W, v.H)).ToList();
        }
    }

    private List<Crop> Crops(int width, int height) =>
        Current().Select(v => Crop.For(width, height, v.W, v.H)).ToList();

    /// <summary>What anyone sees of a picture this shape: the whole of it where no viewport is known.</summary>
    public Crop Union(int width, int height) => Crop.Union(Crops(width, height));

    /// <summary>What everyone sees of a picture this shape.</summary>
    public Crop Intersection(int width, int height) => Crop.Intersection(Crops(width, height));

    /// <summary>
    /// Where the reticle goes in a self-view showing the union: only with two
    /// receivers or more, since with one the union is the intersection.
    /// </summary>
    public Crop? Reticle(int width, int height)
    {
        var crops = Crops(width, height);
        return crops.Count < 2 ? null : Crop.Intersection(crops).Within(Crop.Union(crops));
    }

    /// <summary>
    /// The shape a window says of an area <paramref name="width"/> by
    /// <paramref name="height"/>: whole numbers in lowest terms, each from 1 to
    /// 65535. Null for an area with no size yet.
    /// </summary>
    public static (int W, int H)? Shape(double width, double height)
    {
        if (!(width >= 1 && height >= 1 && double.IsFinite(width) && double.IsFinite(height)))
        {
            return null;
        }
        var scale = Math.Max(1, Math.Max(width, height) / ushort.MaxValue);
        var (w, h) = (Math.Max(1, (int)Math.Round(width / scale)), Math.Max(1, (int)Math.Round(height / scale)));
        var g = Gcd(w, h);
        return (w / g, h / g);
    }

    private static int Gcd(int a, int b)
    {
        while (b != 0)
        {
            (a, b) = (b, a % b);
        }
        return a;
    }
}
