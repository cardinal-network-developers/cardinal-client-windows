using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Cardinal.Windows;

/// <summary>
/// Small pictures of files in Files (Cardinal.Core's Thumbs): a picture
/// decoded small by WIC, or a PDF's first page drawn by Windows' own PDF
/// renderer, on white, saved as PNG. Each is made on a thread of its own,
/// never the window's.
/// </summary>
public static class Thumbnails
{
    public static Task<bool> MakeAsync(string from, bool pdf, string to, int size) =>
        Task.Run(async () =>
        {
            try
            {
                var part = to + ".part";
                if (pdf)
                {
                    await PdfPageAsync(from, part, size);
                }
                else
                {
                    Picture(from, part, size);
                }
                File.Move(part, to, overwrite: true);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException
                                          or FileFormatException or ArgumentException or InvalidOperationException
                                          or System.Runtime.InteropServices.COMException)
            {
                return false;
            }
        });

    /// <summary>A picture, decoded at the size it is drawn, not whole.</summary>
    private static void Picture(string from, string to, int size)
    {
        int width, height;
        using (var s = File.OpenRead(from))
        {
            var frame = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
            (width, height) = (frame.PixelWidth, frame.PixelHeight);
        }
        var small = new BitmapImage();
        small.BeginInit();
        small.CacheOption = BitmapCacheOption.OnLoad;
        small.CreateOptions = BitmapCreateOptions.IgnoreImageCache | BitmapCreateOptions.IgnoreColorProfile;
        if (width >= height)
        {
            small.DecodePixelWidth = Math.Min(size, width);
        }
        else
        {
            small.DecodePixelHeight = Math.Min(size, height);
        }
        small.UriSource = new Uri(from);
        small.EndInit();
        small.Freeze();
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(small));
        using var o = File.Create(to);
        png.Save(o);
    }

    /// <summary>A PDF's first page, its longer side `size` pixels, on white.</summary>
    private static async Task PdfPageAsync(string from, string to, int size)
    {
        var file = await global::Windows.Storage.StorageFile.GetFileFromPathAsync(from);
        var doc = await global::Windows.Data.Pdf.PdfDocument.LoadFromFileAsync(file);
        if (doc.PageCount == 0)
        {
            throw new InvalidOperationException("a PDF with no pages");
        }
        using var page = doc.GetPage(0);
        var options = new global::Windows.Data.Pdf.PdfPageRenderOptions
        {
            BackgroundColor = global::Windows.UI.Color.FromArgb(255, 255, 255, 255),
        };
        if (page.Size.Width >= page.Size.Height)
        {
            options.DestinationWidth = (uint)size;
        }
        else
        {
            options.DestinationHeight = (uint)size;
        }
        using var drawn = new global::Windows.Storage.Streams.InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(drawn, options);
        drawn.Seek(0);
        using var o = File.Create(to);
        await System.IO.WindowsRuntimeStreamExtensions.AsStreamForRead(drawn).CopyToAsync(o);
    }
}

/// <summary>
/// A small picture's file, read whole now, so the cache can change and the
/// file is not held; nothing where it cannot be read.
/// </summary>
public sealed class ThumbPicture : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string { Length: > 0 } path || !File.Exists(path))
        {
            return DependencyProperty.UnsetValue;
        }
        try
        {
            var picture = new BitmapImage();
            picture.BeginInit();
            picture.CacheOption = BitmapCacheOption.OnLoad;
            picture.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            picture.UriSource = new Uri(path);
            picture.EndInit();
            picture.Freeze();
            return picture;
        }
        catch (Exception e) when (e is IOException or NotSupportedException or UriFormatException or FileFormatException)
        {
            return DependencyProperty.UnsetValue;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
