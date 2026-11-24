using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Cardinal.Windows;

/// <summary>
/// A menu of actions in an opaque popup. The theme's own context menu is a
/// transparent (layered) window, which some displays never draw, as on a
/// virtual machine without a graphics card: then it opens unseen and
/// unheard. This one is drawn wherever the window is. Arrow keys move in it,
/// Enter picks, Esc and a click elsewhere close it; each item is a button
/// with its name.
/// </summary>
public static class ActionMenu
{
    public sealed record Item(string Words, Action Act, string? Name = null, bool Critical = false, string? Glyph = null);

    public static Popup Show(UIElement target, PlacementMode placement, IEnumerable<Item?> items, string name = "Actions")
    {
        var list = new StackPanel { Margin = new Thickness(4) };
        KeyboardNavigation.SetDirectionalNavigation(list, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetTabNavigation(list, KeyboardNavigationMode.Cycle);
        var popup = new Popup
        {
            PlacementTarget = target,
            Placement = placement,
            StaysOpen = false,
            AllowsTransparency = false,
            Focusable = false,
        };
        foreach (var item in items)
        {
            if (item == null)
            {
                list.Children.Add(new Separator { Margin = new Thickness(4, 2, 4, 2) });
                continue;
            }
            var words = new StackPanel { Orientation = Orientation.Horizontal };
            if (item.Glyph != null)
            {
                words.Children.Add(new TextBlock
                {
                    Text = item.Glyph,
                    // An empty glyph keeps its room, so that a tick lines the words up.
                    MinWidth = 16,
                    FontFamily = (FontFamily)Application.Current.FindResource("Icons"),
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                });
            }
            words.Children.Add(new TextBlock { Text = item.Words, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button
            {
                Content = words,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                Padding = new Thickness(10, 6, 16, 6),
                MinHeight = 34,
            };
            if (item.Critical)
            {
                b.SetResourceReference(Control.ForegroundProperty, "SystemFillColorCriticalBrush");
            }
            AutomationProperties.SetName(b, item.Name ?? item.Words);
            b.Click += (_, _) =>
            {
                popup.IsOpen = false;
                item.Act();
            };
            list.Children.Add(b);
        }
        var frame = new Border
        {
            Child = list,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(0),
            MinWidth = 180,
        };
        frame.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillColorTertiaryBrush");
        frame.SetResourceReference(Border.BorderBrushProperty, "SurfaceStrokeColorFlyoutBrush");
        if (frame.BorderBrush == null)
        {
            frame.SetResourceReference(Border.BorderBrushProperty, "CardStrokeColorDefaultBrush");
        }
        AutomationProperties.SetName(frame, name);
        frame.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                popup.IsOpen = false;
                (target as UIElement)?.Focus();
            }
        };
        popup.Child = frame;
        popup.Opened += (_, _) =>
            frame.Dispatcher.BeginInvoke(() => list.Children.OfType<Button>().FirstOrDefault()?.Focus(),
                System.Windows.Threading.DispatcherPriority.Input);
        popup.IsOpen = true;
        return popup;
    }
}
