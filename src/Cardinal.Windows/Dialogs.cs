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
/// Picks someone, and a message if one is wanted: to share a file with, where
/// a file shared without one is in the folder shared with them and not in the
/// conversation; or to introduce someone to.
/// </summary>
public sealed class ShareWindow : Window
{
    private readonly TextBox search = new();
    private readonly ListBox people = new() { Height = 220 };
    private readonly TextBox message = new();
    private readonly List<(string Name, string Id, string Category)> all;

    public (string Name, string Id)? Chosen { get; private set; }
    public string Message => message.Text;

    public ShareWindow(string title, string button, List<(string Name, string Id, string Category)> all)
    {
        this.all = all;
        Title = title;
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        System.Windows.Automation.AutomationProperties.SetName(search, "Search people");
        System.Windows.Automation.AutomationProperties.SetName(message, "A message, if you like");
        var share = new Button { Content = button, IsDefault = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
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

/// <summary>
/// Chooses several people: who is in a new group, with its name, or who to
/// add to one.
/// </summary>
public sealed class ChooseWindow : Window
{
    private readonly TextBox name = new();
    private readonly TextBox search = new();
    private readonly StackPanel people = new();
    private readonly List<(CheckBox Box, string Name, string Id)> boxes = [];

    public string GroupName => name.Text.Trim();
    public List<string> Chosen => boxes.Where(b => b.Box.IsChecked == true).Select(b => b.Id).ToList();

    /// <param name="named">Whether it asks for a name: a new group's.</param>
    public ChooseWindow(string title, string button, bool named, List<(string Name, string Id, string Category)> all)
    {
        Title = title;
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        System.Windows.Automation.AutomationProperties.SetName(name, "Name");
        System.Windows.Automation.AutomationProperties.SetName(search, "Search people");
        var ok = new Button { Content = button, IsDefault = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsEnabled = !named };
        ok.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        // A group needs a name; people can be added to it later.
        name.TextChanged += (_, _) => ok.IsEnabled = GroupName.Length > 0;
        foreach (var p in all)
        {
            var box = new CheckBox { Content = p.Name, Margin = new Thickness(0, 3, 0, 3) };
            boxes.Add((box, p.Name, p.Id));
            people.Children.Add(box);
        }
        search.TextChanged += (_, _) =>
        {
            foreach (var b in boxes)
            {
                var shown = b.Name.Contains(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase);
                b.Box.Visibility = shown || b.Box.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            }
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        var col = new StackPanel { Margin = new Thickness(16) };
        if (named)
        {
            col.Children.Add(new TextBlock { Text = "Name", Margin = new Thickness(0, 0, 0, 4) });
            col.Children.Add(name);
            col.Children.Add(new TextBlock { Text = "Who is in it", Margin = new Thickness(0, 12, 0, 4) });
        }
        else
        {
            col.Children.Add(new TextBlock { Text = "Search people", Margin = new Thickness(0, 0, 0, 4) });
        }
        col.Children.Add(search);
        col.Children.Add(new ScrollViewer
        {
            Content = people,
            Height = 220,
            Margin = new Thickness(0, 6, 0, 0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        });
        col.Children.Add(buttons);
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(named ? name : search);
    }
}
