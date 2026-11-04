using QRCoder;

namespace Cardinal.Core;

/// <summary>
/// An invitation as a QR code, for a phone to scan. The code holds the
/// invitation's text exactly (contact.md#invitations).
/// </summary>
public sealed class Qr
{
    /// <summary>The light border around the code, in squares, that scanners need.</summary>
    public const int Quiet = 4;

    private readonly bool[] dark;

    private Qr(int width, bool[] dark)
    {
        Width = width;
        this.dark = dark;
    }

    /// <summary>The squares across, without the border.</summary>
    public int Width { get; }

    /// <summary>The squares across the whole picture, border included.</summary>
    public int Side => Width + 2 * Quiet;

    public bool IsDark(int x, int y) => dark[y * Width + x];

    public static Qr Of(string text)
    {
        var data = QRCodeGenerator.GenerateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var rows = data.ModuleMatrix;
        var width = 17 + 4 * data.Version;
        // QRCoder adds a border of its own; this one is drawn here instead.
        var border = (rows.Count - width) / 2;
        var dark = new bool[width * width];
        for (var y = 0; y < width; y++)
        {
            for (var x = 0; x < width; x++)
            {
                dark[y * width + x] = rows[y + border][x + border];
            }
        }
        return new Qr(width, dark);
    }
}
