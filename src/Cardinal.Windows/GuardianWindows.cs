using System.Globalization;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>What the guardians' dialogs share: a column of words and a row of buttons.</summary>
internal static class Parts
{
    public static readonly Brush Warning = new SolidColorBrush(Color.FromRgb(0xB3, 0x26, 0x1E));

    public static TextBlock Words(string text, double opacity = 1, bool warning = false, bool heading = false) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Opacity = opacity,
        Foreground = warning ? Warning : SystemColors.ControlTextBrush,
        FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal,
        Margin = new Thickness(0, 0, 0, 10),
    };

    public static StackPanel Buttons(params Button[] buttons)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var (b, i) in buttons.Select((b, i) => (b, i)))
        {
            b.MinWidth = 90;
            b.Margin = new Thickness(i == 0 ? 0 : 8, 0, 0, 0);
            row.Children.Add(b);
        }
        return row;
    }

    public static void Dialog(Window w, string title, double width)
    {
        w.Title = title;
        w.Width = width;
        w.SizeToContent = SizeToContent.Height;
        w.ResizeMode = ResizeMode.NoResize;
        w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
    }
}

/// <summary>
/// Asking people to be guardians: each is told, and accepts on their own
/// device, which makes what guards this person alone (as the GTK window asks).
/// </summary>
public sealed class AskGuardiansWindow : Window
{
    public AskGuardiansWindow(IReadOnlyList<string> trusted, JsonNode? mine, Func<string, Task<string?>> ask)
    {
        Parts.Dialog(this, "Ask someone to be a guardian", 420);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(Parts.Words("Ask someone to be a guardian", heading: true));
        col.Children.Add(Parts.Words(Guardians.AskWhy, 0.7));
        var list = new StackPanel();
        if (trusted.Count == 0)
        {
            list.Children.Add(Parts.Words(Guardians.AddSomeoneFirst, 0.7));
        }
        foreach (var name in trusted)
        {
            var line = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var state = Guardians.AskState(name, mine);
            var b = new Button { Content = state, MinWidth = 90, IsEnabled = state == "Ask" };
            AutomationProperties.SetName(b, $"Ask {name}");
            b.Click += async (_, _) =>
            {
                b.IsEnabled = false;
                if (await ask(name) == null)
                {
                    b.Content = "Asked";
                }
                else
                {
                    b.IsEnabled = true;
                }
            };
            DockPanel.SetDock(b, Dock.Right);
            line.Children.Add(b);
            line.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
            list.Children.Add(line);
        }
        col.Children.Add(new ScrollViewer { Content = list, MaxHeight = 260, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var done = new Button { Content = "Done", IsDefault = true, IsCancel = true };
        done.Click += (_, _) => Close();
        col.Children.Add(Parts.Buttons(done));
        Content = col;
    }
}

/// <summary>
/// Choosing guardians, or changing them: those who accepted, how many must
/// agree, and how long they wait. The first guardians take the recovery
/// words; a change waits for the guardians in office to confirm it.
/// </summary>
public sealed class ChooseGuardiansWindow : Window
{
    private readonly List<CheckBox> people = [];
    private readonly ComboBox threshold = new() { MinWidth = 60, Margin = new Thickness(6, 0, 6, 0) };
    private readonly ComboBox delay = new() { MinWidth = 90, Margin = new Thickness(6, 0, 0, 0) };
    private readonly PasswordBox words = new() { Margin = new Thickness(0, 4, 0, 0) };
    private readonly TextBox error = new() { IsReadOnly = true, BorderThickness = new Thickness(0), Background = Brushes.Transparent, TextWrapping = TextWrapping.Wrap, Foreground = Parts.Warning, Margin = new Thickness(0, 8, 0, 0) };
    private readonly Button choose = new() { IsDefault = true, IsEnabled = false };
    private readonly Guardians.Choosing how;
    private readonly Func<IReadOnlyList<string>, int, int, string?, Task<string?>> set;

    public ChooseGuardiansWindow(IReadOnlyList<string> trusted, JsonNode? mine,
        Func<IReadOnlyList<string>, int, int, string?, Task<string?>> set)
    {
        this.set = set;
        how = Guardians.ChoosingAs(mine);
        Parts.Dialog(this, "Choose guardians", 460);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(Parts.Words(how.Heading, heading: true));
        col.Children.Add(Parts.Words(how.Why, 0.7));
        var now = (mine?["names"] as JsonArray)?.Select(n => n?.ToString() ?? "").ToList() ?? [];
        var list = new StackPanel();
        foreach (var name in trusted)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
            var c = new CheckBox { Content = name, IsChecked = now.Contains(name), VerticalAlignment = VerticalAlignment.Center };
            c.Checked += (_, _) => Fit();
            c.Unchecked += (_, _) => Fit();
            people.Add(c);
            line.Children.Add(c);
            // Only someone who accepted can be named: the service says who.
            line.Children.Add(new TextBlock
            {
                Text = Guardians.ChooseNote(name, mine),
                Opacity = 0.7,
                FontSize = 12,
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            });
            list.Children.Add(line);
        }
        if (trusted.Count == 0)
        {
            list.Children.Add(Parts.Words(Guardians.AddSomeoneFirst, 0.7));
        }
        col.Children.Add(new ScrollViewer { Content = list, MaxHeight = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var rules = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        rules.Children.Add(new TextBlock { Text = "Any", VerticalAlignment = VerticalAlignment.Center });
        AutomationProperties.SetName(threshold, "How many must agree");
        rules.Children.Add(threshold);
        rules.Children.Add(new TextBlock { Text = "of them, after", VerticalAlignment = VerticalAlignment.Center });
        foreach (var d in Guardians.Days)
        {
            delay.Items.Add(Guardians.Wait(d * 86_400L));
        }
        delay.SelectedIndex = 2;
        AutomationProperties.SetName(delay, "How long they wait");
        rules.Children.Add(delay);
        col.Children.Add(rules);
        // A change asks no words: the guardians in office confirm it.
        if (how.AsksWords)
        {
            AutomationProperties.SetName(words, "Your 24 recovery words");
            col.Children.Add(new TextBlock { Text = "Your 24 recovery words", Margin = new Thickness(0, 12, 0, 0) });
            col.Children.Add(words);
        }
        col.Children.Add(error);
        choose.Content = how.Button;
        choose.Click += async (_, _) => await ChooseAsync();
        col.Children.Add(Parts.Buttons(new Button { Content = "Cancel", IsCancel = true }, choose));
        Content = col;
        Fit();
    }

    /// <summary>More than half of those chosen, at least, which is what the service takes.</summary>
    private void Fit()
    {
        var n = people.Count(c => c.IsChecked == true);
        var was = threshold.SelectedItem as int?;
        threshold.Items.Clear();
        for (var t = Guardians.Least(n); t <= Math.Max(n, 1); t++)
        {
            threshold.Items.Add(t);
        }
        threshold.SelectedItem = was is { } w && threshold.Items.Contains(w) ? w : threshold.Items[0];
        choose.IsEnabled = n >= 1;
    }

    private async Task ChooseAsync()
    {
        choose.IsEnabled = false;
        var who = people.Where(c => c.IsChecked == true).Select(c => (string)c.Content).ToList();
        var said = await set(who, (int)threshold.SelectedItem, Guardians.Days[Math.Max(0, delay.SelectedIndex)],
            how.AsksWords ? words.Password : null);
        if (said == null)
        {
            DialogResult = true;
            return;
        }
        error.Text = said;
        choose.IsEnabled = true;
    }
}

/// <summary>
/// The service's warning, word for word, before agreeing to or confirming a
/// recovery, or confirming a change of guardians; it goes on only with "I
/// understand" ticked, and for a recovery the five words the person reads out.
/// </summary>
public sealed class HeedWindow : Window
{
    public HeedWindow(Heed act, string name, string? caution, Func<string, Task<string>> fetch,
        Func<bool, string, Task<string?>> go)
    {
        Parts.Dialog(this, act.Title(name), 480);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(Parts.Words(act.Title(name), heading: true));
        // Heard as its words, which a screen reader reads out.
        var warning = Parts.Words(caution ?? "", warning: true);
        col.Children.Add(warning);
        if (caution == null)
        {
            // The warning comes from the service, whichever way it is asked.
            Loaded += async (_, _) => warning.Text = await fetch(name);
        }
        var understood = new CheckBox { Content = "I understand", Margin = new Thickness(0, 0, 0, 10) };
        col.Children.Add(understood);
        var print = new TextBox();
        if (act.AsksWords())
        {
            col.Children.Add(new TextBlock { Text = $"The five words {name} reads you from their new device", Margin = new Thickness(0, 0, 0, 4) });
            AutomationProperties.SetName(print, "The five words they read you");
            col.Children.Add(print);
        }
        var error = new TextBox { IsReadOnly = true, BorderThickness = new Thickness(0), Background = Brushes.Transparent, TextWrapping = TextWrapping.Wrap, Foreground = Parts.Warning, Margin = new Thickness(0, 8, 0, 0) };
        AutomationProperties.SetName(error, "What the service said");
        col.Children.Add(error);
        var ok = new Button { Content = act.Go(), IsDefault = true, IsEnabled = false };
        void Ready() => ok.IsEnabled = Guardians.CanGo(act, understood.IsChecked == true, print.Text);
        understood.Checked += (_, _) => Ready();
        understood.Unchecked += (_, _) => Ready();
        print.TextChanged += (_, _) => Ready();
        ok.Click += async (_, _) =>
        {
            ok.IsEnabled = false;
            var said = await go(understood.IsChecked == true, print.Text);
            if (said == null)
            {
                DialogResult = true;
                return;
            }
            error.Text = said;
            Ready();
        };
        col.Children.Add(Parts.Buttons(new Button { Content = "Cancel", IsCancel = true }, ok));
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(understood);
    }
}

/// <summary>
/// Never to confirm a recovery of someone this person guards, on all their
/// devices: for one the person says is not theirs, or a new device they
/// lost before it was done.
/// </summary>
public sealed class NeverWindow : Window
{
    public NeverWindow(string name, string print, Func<Task<string?>> never)
    {
        Parts.Dialog(this, "Never confirm this recovery", 440);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(Parts.Words(Guardians.NeverAsks(name), heading: true));
        col.Children.Add(Parts.Words(Guardians.NeverSays(name, print)));
        var error = Parts.Words("", warning: true);
        col.Children.Add(error);
        var no = new Button { Content = "Never confirm it" };
        no.Click += async (_, _) =>
        {
            no.IsEnabled = false;
            var said = await never();
            if (said == null)
            {
                DialogResult = true;
                return;
            }
            error.Text = said;
            no.IsEnabled = true;
        };
        var cancel = new Button { Content = "Cancel", IsCancel = true, IsDefault = true };
        col.Children.Add(Parts.Buttons(cancel, no));
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(cancel);
    }
}

/// <summary>
/// An invitation to pass on, as text and as a QR code: a guardian's for the
/// person's new device, or a new device's for a guardian there.
/// </summary>
public sealed class InvitationWindow : Window
{
    public InvitationWindow(string title, string heading, string says, string code)
    {
        Parts.Dialog(this, title, 460);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(Parts.Words(heading, heading: true));
        col.Children.Add(Parts.Words(says, 0.7));
        // Dark on light whatever the theme, as scanners expect.
        var qr = new Image
        {
            Source = new QrPicture().Convert(Qr.Of(code), typeof(ImageSource), null, CultureInfo.InvariantCulture) as ImageSource,
            Width = 260,
            Height = 260,
            HorizontalAlignment = HorizontalAlignment.Center,
            SnapsToDevicePixels = true,
            Margin = new Thickness(0, 0, 0, 10),
        };
        RenderOptions.SetEdgeMode(qr, EdgeMode.Aliased);
        AutomationProperties.SetName(qr, "The invitation as a QR code");
        col.Children.Add(qr);
        var shown = new TextBox
        {
            Text = code,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas"),
        };
        AutomationProperties.SetName(shown, "The invitation");
        col.Children.Add(shown);
        var copy = new Button { Content = "Copy" };
        copy.Click += (_, _) => Clipboard.SetText(code);
        var done = new Button { Content = "Done", IsDefault = true, IsCancel = true };
        done.Click += (_, _) => Close();
        col.Children.Add(Parts.Buttons(copy, done));
        Content = col;
        // Not the invitation, which would show all of it marked.
        Loaded += (_, _) => Keyboard.Focus(done);
    }
}

/// <summary>Going on with no account is for good: asked plainly, first.</summary>
public sealed class WithoutAccountWindow : Window
{
    public WithoutAccountWindow()
    {
        Parts.Dialog(this, "Your account is not back yet", 440);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(Parts.Words("None of your guardians has given your account back yet", heading: true));
        col.Children.Add(Parts.Words(Recovery.NoAccountYet));
        col.Children.Add(Parts.Words("Go on without your account?", heading: true));
        var without = new Button { Content = "Go on without my account" };
        without.Click += (_, _) => DialogResult = true;
        var wait = new Button { Content = "Wait for it", IsDefault = true, IsCancel = true };
        col.Children.Add(Parts.Buttons(without, wait));
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(wait);
    }
}

/// <summary>
/// Whom a new device's recovery invitation is for, of those this person
/// guards, as their contacts call them; then it is taken up for them.
/// </summary>
public sealed class WhomWindow : Window
{
    public WhomWindow(IReadOnlyList<string> guarded, Func<string, Task<string?>> take)
    {
        Parts.Dialog(this, "Whom is this for?", 420);
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(Parts.Words("Whom is this for?", heading: true));
        col.Children.Add(Parts.Words(Guardians.WhomSays, 0.7));
        var error = Parts.Words("", warning: true);
        foreach (var name in guarded)
        {
            var pick = new Button { Content = name, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 6) };
            pick.Click += async (_, _) =>
            {
                var said = await take(name);
                if (said == null)
                {
                    DialogResult = true;
                    return;
                }
                error.Text = said;
            };
            col.Children.Add(pick);
        }
        col.Children.Add(error);
        col.Children.Add(Parts.Buttons(new Button { Content = "Cancel", IsCancel = true }));
        Content = col;
    }
}
