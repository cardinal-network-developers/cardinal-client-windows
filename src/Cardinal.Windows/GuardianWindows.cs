using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>
/// Choosing guardians: trusted contacts, how many must agree, how long they
/// wait, and the recovery words, which the first guardians take (as the GTK
/// window asks).
/// </summary>
public sealed class ChooseGuardiansWindow : Window
{
    private readonly List<CheckBox> people = [];
    private readonly ComboBox threshold = new() { MinWidth = 60, Margin = new Thickness(6, 0, 6, 0) };
    private readonly ComboBox delay = new() { MinWidth = 90, Margin = new Thickness(6, 0, 0, 0) };
    private readonly PasswordBox words = new() { Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBlock error = new() { TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.DarkRed, Margin = new Thickness(0, 8, 0, 0) };
    private readonly Button choose = new() { Content = "Choose them", IsDefault = true, MinWidth = 110, Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
    private readonly Func<IReadOnlyList<string>, int, int, string, Task<string?>> set;

    public ChooseGuardiansWindow(IReadOnlyList<string> trusted, Func<IReadOnlyList<string>, int, int, string, Task<string?>> set)
    {
        this.set = set;
        Title = "Choose guardians";
        Width = 440;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(new TextBlock
        {
            Text = "People you trust, who would know it is really you. Nobody is told who the others are. " +
                   "More than half of them must agree before anyone can take your place, and only after a wait you choose.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.7,
            Margin = new Thickness(0, 0, 0, 10),
        });
        var list = new StackPanel();
        foreach (var name in trusted)
        {
            var c = new CheckBox { Content = name, Margin = new Thickness(0, 3, 0, 3) };
            c.Checked += (_, _) => Fit();
            c.Unchecked += (_, _) => Fit();
            people.Add(c);
            list.Children.Add(c);
        }
        if (trusted.Count == 0)
        {
            list.Children.Add(new TextBlock { Text = "Guardians are people you trust. Add someone first.", Opacity = 0.7 });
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
        AutomationProperties.SetName(words, "Your 24 recovery words");
        col.Children.Add(new TextBlock { Text = "Your 24 recovery words", Margin = new Thickness(0, 12, 0, 0) });
        words.Margin = new Thickness(0, 4, 0, 0);
        col.Children.Add(words);
        col.Children.Add(error);
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90 };
        choose.Click += async (_, _) => await ChooseAsync();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(choose);
        col.Children.Add(buttons);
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
        var said = await set(who, (int)threshold.SelectedItem, Guardians.Days[Math.Max(0, delay.SelectedIndex)], words.Password);
        if (said == null)
        {
            DialogResult = true;
            return;
        }
        error.Text = said;
        choose.IsEnabled = true;
    }
}

/// <summary>The code a guardian gives the person recovering, to type on their new device.</summary>
public sealed class RecoveryCodeWindow : Window
{
    public RecoveryCodeWindow(string name, string code)
    {
        Title = "Help them recover";
        Width = 440;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var col = new StackPanel { Margin = new Thickness(16) };
        col.Children.Add(new TextBlock { Text = $"A code for {name}", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
        col.Children.Add(new TextBlock
        {
            Text = $"Send {name} this code, or show it to them: they type it on their new device to start recovering. " +
                   "Then they read you a short code from that device, by voice or face to face, and you agree only if it is them. " +
                   "This code works for a day.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.7,
            Margin = new Thickness(0, 0, 0, 10),
        });
        var shown = new TextBox
        {
            Text = code,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
        };
        AutomationProperties.SetName(shown, "The recovery code");
        col.Children.Add(shown);
        var copy = new Button { Content = "Copy", MinWidth = 90 };
        copy.Click += (_, _) => Clipboard.SetText(code);
        var done = new Button { Content = "Done", IsDefault = true, IsCancel = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0) };
        done.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(copy);
        buttons.Children.Add(done);
        col.Children.Add(buttons);
        Content = col;
        Loaded += (_, _) => Keyboard.Focus(done);
    }
}
