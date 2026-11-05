using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Cardinal.Windows;

/// <summary>Asks for a name.</summary>
public sealed class NameWindow : Window
{
    private readonly TextBox name = new() { MinWidth = 280 };

    private NameWindow(string title, string initial, string button)
    {
        Title = title;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        name.Text = initial;
        name.SelectAll();
        System.Windows.Automation.AutomationProperties.SetName(name, title);
        var ok = new Button { Content = button, IsDefault = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0) };
        ok.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(name);
        col.Children.Add(buttons);
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(name);
    }

    /// <summary>The name given, or nothing if the person thought better of it.</summary>
    public static string? Ask(Window owner, string title, string initial, string button)
    {
        var w = new NameWindow(title, initial, button) { Owner = owner };
        return w.ShowDialog() == true && w.name.Text.Trim().Length > 0 ? w.name.Text.Trim() : null;
    }
}

/// <summary>
/// Picks someone to share a file with, and a message if one is wanted: a file
/// shared without one is in the folder shared with them, and not in the
/// conversation.
/// </summary>
public sealed class ShareWindow : Window
{
    private readonly TextBox search = new();
    private readonly ListBox people = new() { Height = 220 };
    private readonly TextBox message = new();
    private readonly List<(string Name, string Id, string Category)> all;

    public (string Name, string Id)? Chosen { get; private set; }
    public string Message => message.Text;

    public ShareWindow(string what, List<(string Name, string Id, string Category)> all)
    {
        this.all = all;
        Title = $"Share {what}";
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        System.Windows.Automation.AutomationProperties.SetName(search, "Search people");
        System.Windows.Automation.AutomationProperties.SetName(message, "A message, if you like");
        var share = new Button { Content = "Share", IsDefault = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
        share.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        search.TextChanged += (_, _) => Fill();
        people.SelectionChanged += (_, _) =>
        {
            Chosen = people.SelectedItem is ListBoxItem { Tag: ValueTuple<string, string> p } ? p : null;
            share.IsEnabled = Chosen != null;
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(share);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(new TextBlock { Text = "Search people", Margin = new Thickness(0, 0, 0, 4) });
        col.Children.Add(search);
        col.Children.Add(people);
        col.Children.Add(new TextBlock { Text = "A message, if you like", Margin = new Thickness(0, 10, 0, 4) });
        col.Children.Add(message);
        col.Children.Add(buttons);
        Content = col;
        Fill();
        Loaded += (_, _) => Keyboard.Focus(search);
    }

    private void Fill()
    {
        people.Items.Clear();
        // With more than one category, each person says where they are.
        var several = all.Select(p => p.Category).Distinct().Count() > 1;
        foreach (var p in all.Where(p => p.Name.Contains(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)))
        {
            var shown = several ? $"{p.Name}  ·  {p.Category}" : p.Name;
            people.Items.Add(new ListBoxItem { Content = shown, Tag = (p.Name, p.Id) });
        }
    }
}
