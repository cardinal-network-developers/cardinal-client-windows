using Cardinal.Core;
using Xunit;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace Cardinal.Core.Tests;

/// <summary>A QR code the window draws reads back whole, as a phone would read it.</summary>
public class QrTest
{
    /// <summary>Draws the code at <paramref name="scale"/> pixels a square, border included, and reads it.</summary>
    public static string Read(Qr qr, int scale = 3)
    {
        var side = qr.Side * scale;
        var pixels = new byte[side * side];
        for (var y = 0; y < side; y++)
        {
            for (var x = 0; x < side; x++)
            {
                var (mx, my) = (x / scale - Qr.Quiet, y / scale - Qr.Quiet);
                var inside = mx >= 0 && my >= 0 && mx < qr.Width && my < qr.Width;
                pixels[y * side + x] = inside && qr.IsDark(mx, my) ? (byte)0 : (byte)255;
            }
        }
        var source = new RGBLuminanceSource(pixels, side, side, RGBLuminanceSource.BitmapFormat.Gray8);
        return new QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(source))).Text;
    }

    [Fact]
    public void AnInvitationReadsBackWhole()
    {
        var code = "cardinal:" + string.Concat(Enumerable.Repeat("abcdefghijklmnopqrstuvwxyz234567", 7));
        var qr = Qr.Of(code);
        Assert.Equal(code, Read(qr));
    }
}
