using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>Visible when the value's name is one of those in the parameter, split by |.</summary>
public sealed class ShownOn : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var names = ((string?)parameter ?? "").Split('|');
        return names.Contains(value?.ToString()) ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Visible when there is something to show.</summary>
public sealed class ShownIfAny : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null or "" or false or 0 ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Visible when there is nothing to show.</summary>
public sealed class ShownIfNone : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null or "" or false or 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Which side a message sits on.</summary>
public sealed class SideOf : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? HorizontalAlignment.Right : HorizontalAlignment.Left;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>A QR code as a picture: dark squares on light, with the border scanners need.</summary>
public sealed class QrPicture : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not Qr qr)
        {
            return DependencyProperty.UnsetValue;
        }
        var squares = new StreamGeometry();
        using (var g = squares.Open())
        {
            for (var y = 0; y < qr.Width; y++)
            {
                for (var x = 0; x < qr.Width; x++)
                {
                    if (qr.IsDark(x, y))
                    {
                        var (left, top) = (x + Qr.Quiet, y + Qr.Quiet);
                        g.BeginFigure(new Point(left, top), true, true);
                        g.PolyLineTo([new Point(left + 1, top), new Point(left + 1, top + 1), new Point(left, top + 1)], false, false);
                    }
                }
            }
        }
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 0, qr.Side, qr.Side))));
        drawing.Children.Add(new GeometryDrawing(Brushes.Black, null, squares));
        var picture = new DrawingImage(drawing);
        picture.Freeze();
        return picture;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
