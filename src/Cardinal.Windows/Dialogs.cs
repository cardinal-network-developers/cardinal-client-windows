using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Cardinal.Core;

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
    private readonly List<(string Name, Id Id, string Category)> all;

    public (string Name, Id Id)? Chosen { get; private set; }
    public string Message => message.Text;

    public ShareWindow(string title, string button, List<(string Name, Id Id, string Category)> all)
    {
        this.all = all;
        Title = title;
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        System.Windows.Automation.AutomationProperties.SetName(search, "Find someone");
        System.Windows.Automation.AutomationProperties.SetName(message, "A message, if you like");
        var share = new Button { Content = button, IsDefault = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
        share.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        search.TextChanged += (_, _) => Fill();
        people.SelectionChanged += (_, _) =>
        {
            Chosen = people.SelectedItem is ListBoxItem { Tag: ValueTuple<string, Id> p } ? p : null;
            share.IsEnabled = Chosen != null;
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(share);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(new TextBlock { Text = "Find someone", Margin = new Thickness(0, 0, 0, 4) });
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
    private readonly List<(CheckBox Box, string Name, Id Id)> boxes = [];

    public string GroupName => name.Text.Trim();
    public List<Id> Chosen => boxes.Where(b => b.Box.IsChecked == true).Select(b => b.Id).ToList();

    /// <param name="named">Whether it asks for a name: a new group's.</param>
    /// <param name="atLeast">How many must be ticked first: two for a group call.</param>
    public ChooseWindow(string title, string button, bool named, List<(string Name, Id Id, string Category)> all,
        int atLeast = 0)
    {
        Title = title;
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        System.Windows.Automation.AutomationProperties.SetName(name, "Name");
        System.Windows.Automation.AutomationProperties.SetName(search, "Find someone");
        var ok = new Button { Content = button, IsDefault = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsEnabled = !named && atLeast == 0 };
        ok.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        // A group needs a name; people can be added to it later.
        name.TextChanged += (_, _) => ok.IsEnabled = GroupName.Length > 0;
        foreach (var p in all)
        {
            var box = new CheckBox { Content = p.Name, Margin = new Thickness(0, 3, 0, 3) };
            boxes.Add((box, p.Name, p.Id));
            people.Children.Add(box);
            // Only once as many are ticked as it takes.
            if (atLeast > 0)
            {
                box.Checked += (_, _) => ok.IsEnabled = Chosen.Count >= atLeast;
                box.Unchecked += (_, _) => ok.IsEnabled = Chosen.Count >= atLeast;
            }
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
            col.Children.Add(new TextBlock { Text = "Find someone", Margin = new Thickness(0, 0, 0, 4) });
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

/// <summary>
/// Asks before a change to who is in a group, saying what it does: taking
/// someone out, or, with roles to choose from, changing theirs (as the GTK
/// window asks).
/// </summary>
public sealed class GroupChangeWindow : Window
{
    /// <summary>The role chosen, where roles were offered.</summary>
    public string? Role { get; private set; }

    /// <summary>The name typed, where one was asked for.</summary>
    public string? Named => named?.Text.Trim();

    private readonly TextBox? named;

    /// <param name="group">Where a lower role is offered, the group it replaces, said with it.</param>
    /// <param name="name">Where a name is asked for (Keep this group), the one to start with.</param>
    public GroupChangeWindow(string title, string says, string answer, IReadOnlyList<string>? roles = null, string now = "",
        string group = "", string? name = null)
    {
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        if (name != null)
        {
            named = new TextBox { Text = name, Margin = new Thickness(0, 0, 0, 10) };
            named.SelectAll();
            System.Windows.Automation.AutomationProperties.SetName(named, "Name");
            col.Children.Add(new TextBlock { Text = "Name", Margin = new Thickness(0, 0, 0, 4) });
            col.Children.Add(named);
        }
        col.Children.Add(new TextBlock { Text = says, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
        var choices = new List<(RadioButton, string)>();
        foreach (var (role, called, what) in Cardinal.Core.Succession.Roles.Where(r => roles?.Contains(r.Role) == true))
        {
            var b = new RadioButton { Content = $"{called}: {what}", GroupName = "role", IsChecked = role == now, Margin = new Thickness(0, 0, 0, 6) };
            choices.Add((b, role));
            col.Children.Add(b);
        }
        if (roles?.Contains("reader") == true)
        {
            col.Children.Add(new TextBlock { Text = group.Length > 0
                ? $"{Cardinal.Core.Succession.LowerRoleSays} {Cardinal.Core.CallGroups.ReplacesLine(group)}"
                : Cardinal.Core.Succession.LowerRoleSays, TextWrapping = TextWrapping.Wrap, Opacity = 0.7, FontSize = 12, Margin = new Thickness(0, 4, 0, 6) });
        }
        var yes = new Button { Content = answer, IsDefault = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0) };
        yes.Click += (_, _) =>
        {
            Role = choices.FirstOrDefault(c => c.Item1.IsChecked == true).Item2;
            DialogResult = true;
        };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(yes);
        col.Children.Add(buttons);
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(named ?? (IInputElement)cancel);
    }
}

/// <summary>
/// More info on a request in Chats, as a group invitation: its lines, and
/// only Close; the answers are on the request.
/// </summary>
public sealed class InfoWindow : Window
{
    public InfoWindow(string title, IEnumerable<string> lines)
    {
        Title = title;
        Width = 440;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var col = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
        var heading = new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        System.Windows.Automation.AutomationProperties.SetHeadingLevel(heading, System.Windows.Automation.AutomationHeadingLevel.Level1);
        col.Children.Add(heading);
        foreach (var line in lines)
        {
            col.Children.Add(new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        }
        var close = new Button { Content = "Close", IsCancel = true, IsDefault = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        close.Click += (_, _) => Close();
        col.Children.Add(close);
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(close);
    }
}

/// <summary>
/// More info on a card about keeping messages: one plain sentence, what
/// they can see behind an expander, the devices by name, and what each
/// device gives under Technical details. Its only button is Close: the
/// answers are on the card.
/// </summary>
public sealed class HostInfoWindow : Window
{
    public HostInfoWindow(Cardinal.Core.Hosting h)
    {
        Title = Cardinal.Core.Hosting.InfoTitle(h);
        Width = 440;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var col = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
        var heading = new TextBlock { Text = Title, FontSize = 20, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        System.Windows.Automation.AutomationProperties.SetHeadingLevel(heading, System.Windows.Automation.AutomationHeadingLevel.Level1);
        col.Children.Add(heading);
        TextBlock Line(string text, bool small) => new()
        {
            Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8),
            Style = small ? (Style)Application.Current.FindResource("Caption") : null,
        };
        col.Children.Add(Line(h.Line, false));
        if (h.QuotaLine.Length > 0)
        {
            col.Children.Add(Line(h.QuotaLine, true));
        }
        if (h.Devices.Count > 0)
        {
            col.Children.Add(Line(Cardinal.Core.Hosting.OnDevices(h.Devices), true));
        }
        if (h.Sees.Length > 0)
        {
            col.Children.Add(new Expander
            {
                Header = Cardinal.Core.Hosting.CanSee(h),
                Content = Line(h.Sees, false),
                Margin = new Thickness(0, 4, 0, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
            });
        }
        var technical = h.Serves.Select(d => d.Line).Concat(new[] { h.WaitingLine }).Where(l => l.Length > 0).ToList();
        if (technical.Count > 0)
        {
            var lines = new StackPanel();
            foreach (var said in technical)
            {
                lines.Children.Add(Line(said, true));
            }
            col.Children.Add(new Expander { Header = "Technical details", Content = lines, Margin = new Thickness(0, 4, 0, 4) });
        }
        var close = new Button { Content = "Close", IsCancel = true, IsDefault = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        close.Click += (_, _) => Close();
        col.Children.Add(close);
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(close);
    }
}

/// <summary>
/// Offers to host a trusted contact, or changes what stands (D87): which of
/// this person's devices that can host do so (all of them, at first; those
/// already hosting stay), each with whether it can be reached from outside,
/// what it gives and what it sees, the envelopes that may wait for them and what is
/// relayed for them a day; and, before it is offered, that their trusted
/// contacts will learn where these devices are.
/// </summary>
public sealed class HostWindow : Window
{
    private readonly List<(CheckBox Box, string Device)> boxes = [];
    private readonly TextBox envelopes = new() { Width = 90 };
    private readonly TextBox relay = new() { Width = 90 };

    public List<string> Chosen => boxes.Where(b => b.Box.IsChecked == true).Select(b => b.Device).ToList();
    public string Envelopes => envelopes.Text;
    public string RelayMb => relay.Text;

    public HostWindow(string name, IReadOnlyList<Cardinal.Core.Hostable> can, Cardinal.Core.Hosting? standing,
        HostWindow? again = null, string wrong = "")
    {
        var title = Cardinal.Core.Hosting.HostButton(name).TrimEnd('…');
        Title = title;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
        col.Children.Add(new TextBlock { Text = Cardinal.Core.Hosting.On(name), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        foreach (var dv in can)
        {
            var device = dv.Name;
            var serving = standing?.Devices.Contains(device) == true;
            var was = again?.boxes.FirstOrDefault(b => b.Device == device).Box?.IsChecked;
            var box = new CheckBox
            {
                Content = device,
                IsChecked = was ?? (standing == null || serving),
                IsEnabled = !serving,
                Margin = new Thickness(0, 3, 0, 3),
            };
            boxes.Add((box, device));
            col.Children.Add(box);
            // Whether it can be reached from outside, what it gives and sees.
            foreach (var line in new[] { dv.About, dv.Sees }.Where(l => l.Length > 0))
            {
                col.Children.Add(new TextBlock
                {
                    Text = line,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 11,
                    Foreground = System.Windows.SystemColors.GrayTextBrush,
                    Margin = new Thickness(22, 0, 0, 4),
                });
            }
        }
        var (n, mb) = standing?.Quota ?? (Cardinal.Core.Hosting.DefaultEnvelopes, Cardinal.Core.Hosting.DefaultRelayMb);
        envelopes.Text = again?.Envelopes ?? n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        relay.Text = again?.RelayMb ?? mb.ToString(System.Globalization.CultureInfo.InvariantCulture);
        System.Windows.Automation.AutomationProperties.SetName(envelopes, Cardinal.Core.Hosting.EnvelopesField);
        System.Windows.Automation.AutomationProperties.SetName(relay, Cardinal.Core.Hosting.RelayField);
        var quota = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        quota.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        quota.ColumnDefinitions.Add(new ColumnDefinition());
        quota.RowDefinitions.Add(new RowDefinition());
        quota.RowDefinitions.Add(new RowDefinition());
        void Row(int r, string words, TextBox box)
        {
            var l = new TextBlock { Text = words, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 6) };
            Grid.SetRow(l, r);
            Grid.SetRow(box, r);
            Grid.SetColumn(box, 1);
            box.HorizontalAlignment = HorizontalAlignment.Left;
            box.Margin = new Thickness(0, 0, 0, 6);
            quota.Children.Add(l);
            quota.Children.Add(box);
        }
        Row(0, Cardinal.Core.Hosting.EnvelopesField, envelopes);
        Row(1, Cardinal.Core.Hosting.RelayField, relay);
        col.Children.Add(quota);
        col.Children.Add(new TextBlock { Text = Cardinal.Core.Hosting.Tells(name), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        if (wrong.Length > 0)
        {
            col.Children.Add(new TextBlock { Text = wrong, TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.IndianRed, Margin = new Thickness(0, 8, 0, 0) });
        }
        var ok = new Button
        {
            Content = standing == null ? Cardinal.Core.Hosting.Offer : Cardinal.Core.Hosting.Save,
            IsDefault = true,
            MinWidth = 90,
            Margin = new Thickness(8, 0, 0, 0),
        };
        ok.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        col.Children.Add(buttons);
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(envelopes);
    }
}

/// <summary>
/// Who is in it, on a group call: who is in the group, each with their role
/// mark and "On the call", or Ring beside a contact who is not; and Add
/// people, greyed with who may where this person may not (as the Android
/// window has it, for all three). Over the call, so it is there while video
/// is on and nothing is stacked below the picture. It follows the call as it
/// changes.
/// </summary>
public sealed class PeopleOnCallWindow : Window
{
    /// <summary>Add people was chosen: the picker comes next.</summary>
    public bool Adding { get; private set; }

    public PeopleOnCallWindow(Cardinal.Core.AppModel model, string group, Func<Cardinal.Core.CallPerson, Task> ring)
    {
        Title = group;
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(new TextBlock { Text = group, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
        var list = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(list, Cardinal.Core.CallGroups.WhoIsInIt);
        void Fill()
        {
            list.Children.Clear();
            foreach (var p in model.CallPeople)
            {
                var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3), MinHeight = 32 };
                if (p.CanRing)
                {
                    var b = new Button { Content = Cardinal.Core.CallGroups.Ring, MinWidth = 72, Margin = new Thickness(12, 0, 0, 0) };
                    System.Windows.Automation.AutomationProperties.SetName(b, p.RingName);
                    b.Click += async (_, _) => await ring(p);
                    DockPanel.SetDock(b, Dock.Right);
                    row.Children.Add(b);
                }
                else if (p.Standing.Length > 0)
                {
                    var on = new TextBlock { Text = p.Standing, Opacity = 0.7, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
                    DockPanel.SetDock(on, Dock.Right);
                    row.Children.Add(on);
                }
                row.Children.Add(new TextBlock { Text = p.Label, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
                list.Children.Add(row);
            }
        }
        Fill();
        System.Collections.Specialized.NotifyCollectionChangedEventHandler again = (_, _) => Fill();
        model.CallPeople.CollectionChanged += again;
        col.Children.Add(list);
        var add = new Button { Content = Cardinal.Core.CallGroups.AddPeople, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 12, 0, 0), IsEnabled = model.AddPeopleEnabled };
        add.Click += (_, _) =>
        {
            Adding = true;
            DialogResult = true;
        };
        col.Children.Add(add);
        var why = new TextBlock { Text = model.AddWhy, TextWrapping = TextWrapping.Wrap, Opacity = 0.7, FontSize = 12, Margin = new Thickness(0, 6, 0, 0) };
        why.Visibility = model.AddWhy.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        col.Children.Add(why);
        System.ComponentModel.PropertyChangedEventHandler changed = (_, e) =>
        {
            if (e.PropertyName is nameof(Cardinal.Core.AppModel.AddPeopleEnabled) or nameof(Cardinal.Core.AppModel.AddWhy))
            {
                add.IsEnabled = model.AddPeopleEnabled;
                why.Text = model.AddWhy;
                why.Visibility = model.AddWhy.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            // The call over: nothing left to list.
            if (e.PropertyName == nameof(Cardinal.Core.AppModel.CallState) && model.CallState != "live" && IsVisible)
            {
                Close();
            }
        };
        model.PropertyChanged += changed;
        Closed += (_, _) =>
        {
            model.CallPeople.CollectionChanged -= again;
            model.PropertyChanged -= changed;
        };
        var close = new Button { Content = "Close", IsCancel = true, MinWidth = 90 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(close);
        col.Children.Add(buttons);
        Content = new ScrollViewer { Content = col, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 560 };
        Loaded += (_, _) => Keyboard.Focus(close);
    }
}

/// <summary>
/// What a program asks of the person (`app-questions`, D105), over the
/// window until they answer: the service's words as they are; for a space,
/// the ones it lists, to pick one; for a share, whom with and as what; and
/// which program asks. Allow (or Share) only once what it needs is picked;
/// Don't allow, or Esc, says no. Closed by the window when the program
/// stops asking.
/// </summary>
public sealed class AppQuestionWindow : Window
{
    private readonly AppQuestion q;
    private readonly List<(RadioButton Box, Id Space)> spaces = [];
    private readonly List<(CheckBox Box, Id Who)> people = [];
    private readonly List<(RadioButton Box, string Role)> roles = [];
    private readonly Button yes;
    private bool closingByWindow;

    /// <summary>The answer given: yes or no; null while none is.</summary>
    public bool? Said { get; private set; }

    public AppQuestion Question => q;
    public Id? Space => spaces.FirstOrDefault(s => s.Box.IsChecked == true) is { Box: not null } s ? s.Space : q.Picked(null);
    public List<Id> People => people.Where(p => p.Box.IsChecked == true).Select(p => p.Who).ToList();
    public string? Role => roles.FirstOrDefault(r => r.Box.IsChecked == true).Role;

    public AppQuestionWindow(AppQuestion q, List<(string Name, Id Id, string Category)> contacts)
    {
        this.q = q;
        Title = q.Title;
        Width = 460;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        var col = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
        var heading = new TextBlock { Text = q.Title, FontSize = 20, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        System.Windows.Automation.AutomationProperties.SetHeadingLevel(heading, System.Windows.Automation.AutomationHeadingLevel.Level1);
        col.Children.Add(heading);
        col.Children.Add(new TextBlock { Text = q.What, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        yes = new Button { Content = q.Yes, IsDefault = true, MinWidth = 100, Margin = new Thickness(8, 0, 0, 0) };
        if (q.AsksSpace)
        {
            col.Children.Add(new TextBlock { Text = Simplified.Which, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            var only = q.Picked(null);
            foreach (var s in q.Spaces)
            {
                var box = new RadioButton { Content = s.Name, GroupName = "space", IsChecked = only == s.Space, Margin = new Thickness(0, 3, 0, 3) };
                box.Checked += (_, _) => Ready();
                spaces.Add((box, s.Space));
                col.Children.Add(box);
            }
        }
        else if (q.AsksShare)
        {
            col.Children.Add(new TextBlock { Text = Simplified.ShareWith, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            var list = new StackPanel();
            foreach (var c in contacts)
            {
                var box = new CheckBox { Content = c.Name, Margin = new Thickness(0, 3, 0, 3) };
                System.Windows.Automation.AutomationProperties.SetName(box, $"Share with {c.Name}");
                box.Checked += (_, _) => Ready();
                box.Unchecked += (_, _) => Ready();
                people.Add((box, c.Id));
                list.Children.Add(box);
            }
            col.Children.Add(new ScrollViewer { Content = list, MaxHeight = 200, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            col.Children.Add(new TextBlock { Text = "They can:", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 4) });
            for (var i = 0; i < Simplified.Roles.Length; i++)
            {
                var (role, words) = Simplified.Roles[i];
                var box = new RadioButton { Content = words, GroupName = "role", IsChecked = i == q.RoleAt, Margin = new Thickness(0, 3, 0, 3) };
                roles.Add((box, role));
                col.Children.Add(box);
            }
        }
        col.Children.Add(new TextBlock
        {
            Text = q.AskedBy,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 12, 0, 0),
            FontSize = 12,
            Opacity = 0.75,
        });
        var no = new Button { Content = Simplified.DontAllow, IsCancel = true, MinWidth = 100 };
        no.Click += (_, _) => Answer(false);
        yes.Click += (_, _) => Answer(true);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        buttons.Children.Add(no);
        buttons.Children.Add(yes);
        col.Children.Add(buttons);
        Content = col;
        Ready();
        // Closed without an answer, it is a no, as Don't allow is; the
        // window closing it because the program stopped asking says nothing.
        Closing += (_, _) =>
        {
            if (Said == null && !closingByWindow)
            {
                Said = false;
            }
        };
        Loaded += (_, _) => Keyboard.Focus(spaces.Count > 1 ? spaces[0].Box : people.Count > 0 ? people[0].Box : yes);
    }

    private void Ready() => yes.IsEnabled = q.CanSayYes(Space, People.Count);

    private void Answer(bool said)
    {
        Said = said;
        Close();
    }

    /// <summary>The program stopped asking: gone without an answer.</summary>
    public void Withdraw()
    {
        closingByWindow = true;
        Close();
    }
}
