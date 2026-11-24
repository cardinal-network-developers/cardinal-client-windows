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

/// <summary>
/// A picture file, read whole now, so the file can change or go and what is
/// drawn stays as it was; nothing where there is none or it cannot be read.
/// </summary>
public sealed class PictureBrush : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string { Length: > 0 } path)
        {
            return DependencyProperty.UnsetValue;
        }
        // A service before 0.1.18 names files in Windows' extended form,
        // \\?\C:\..., which a Uri cannot hold.
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal) && path.Length > 6 && path[5] == ':')
        {
            path = path[4..];
        }
        if (!System.IO.File.Exists(path))
        {
            return DependencyProperty.UnsetValue;
        }
        try
        {
            var picture = new System.Windows.Media.Imaging.BitmapImage();
            picture.BeginInit();
            picture.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            picture.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreImageCache;
            picture.DecodePixelWidth = 160;
            picture.UriSource = new Uri(path);
            picture.EndInit();
            picture.Freeze();
            return new ImageBrush(picture) { Stretch = Stretch.UniformToFill };
        }
        catch (Exception e) when (e is System.IO.IOException or NotSupportedException or UriFormatException)
        {
            return DependencyProperty.UnsetValue;
        }
    }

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

/// <summary>
/// A check box that says each time the person turns it, however they do:
/// with the mouse, the keyboard, or a screen reader. WPF raises Click for the
/// first two only; UI Automation's Toggle changes the box and says nothing,
/// so a choice made that way would never reach the service. A value drawn
/// from the model does not count as turning it.
/// </summary>
public sealed class Choice : System.Windows.Controls.CheckBox
{
    public event RoutedEventHandler? Turned;

    protected override void OnToggle()
    {
        base.OnToggle();
        Turned?.Invoke(this, new RoutedEventArgs());
    }
}

/// <summary>True for false, and false for true.</summary>
public sealed class Not : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

/// <summary>
/// A list whose rows a screen reader reaches as what is drawn in them: its
/// automation peer is the plain one, whose children are the rows' own
/// elements, found anew each time, not one peer per item. An
/// ItemsControl's item peers are kept by item; one that compares equal to
/// an item drawn before (a record, once the list is drawn anew) kept the
/// old row with nothing in it, so its buttons could not be reached. A row
/// heard as one thing, such as a message, is a <see cref="Row"/>.
/// </summary>
public sealed class PlainItems : System.Windows.Controls.ItemsControl
{
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() =>
        new System.Windows.Automation.Peers.FrameworkElementAutomationPeer(this);
}

/// <summary>
/// A row of a <see cref="PlainItems"/> list heard as one item, by its
/// AutomationProperties.Name, with what is drawn in it, its buttons among
/// them, as its children.
/// </summary>
public sealed class Row : System.Windows.Controls.Border
{
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new RowPeer(this);

    /// <summary>A click on a message gives it the keyboard, so that its menu and Ctrl+C are a key away.</summary>
    protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (Focusable && !IsKeyboardFocusWithin)
        {
            Focus();
        }
    }

    private sealed class RowPeer(Row owner) : System.Windows.Automation.Peers.FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => "Row";

        protected override System.Windows.Automation.Peers.AutomationControlType GetAutomationControlTypeCore() =>
            System.Windows.Automation.Peers.AutomationControlType.DataItem;
    }
}
