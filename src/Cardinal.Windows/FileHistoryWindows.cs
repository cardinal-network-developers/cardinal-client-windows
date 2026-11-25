using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>
/// A list of a file's versions, or of what was deleted from a folder, as the
/// GTK window has them: a heading, one line on what it does, rows each with
/// its title, a line under it and its buttons on the right, the note of the
/// last thing done (read out), and Close.
/// </summary>
public abstract class HistoryWindow : Window
{
    protected readonly AppModel Model;
    private readonly StackPanel rows = new();
    private readonly TextBlock said = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
    private readonly List<Button> buttons = [];

    protected HistoryWindow(AppModel model, string title, string line)
    {
        Model = model;
        Title = title;
        Width = 480;
        Height = 480;
        MinWidth = 340;
        MinHeight = 300;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var heading = new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level1);
        var under = new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.FindResource("Caption"), Margin = new Thickness(0, 4, 0, 12) };
        AutomationProperties.SetLiveSetting(said, AutomationLiveSetting.Polite);
        var close = new Button { Content = "Close", IsCancel = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        close.Click += (_, _) => Close();
        var top = new StackPanel();
        top.Children.Add(heading);
        top.Children.Add(under);
        var bottom = new StackPanel();
        bottom.Children.Add(said);
        bottom.Children.Add(close);
        var frame = new DockPanel { Margin = new Thickness(24, 20, 24, 20) };
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        frame.Children.Add(top);
        frame.Children.Add(bottom);
        frame.Children.Add(new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        Content = frame;
        Loaded += async (_, _) =>
        {
            await FillAsync();
            if (buttons.FirstOrDefault() is { } first)
            {
                Keyboard.Focus(first);
            }
            else
            {
                Keyboard.Focus(close);
            }
        };
    }

    /// <summary>Lists them again, from the service.</summary>
    protected abstract Task FillAsync();

    protected void Clear()
    {
        rows.Children.Clear();
        buttons.Clear();
    }

    /// <summary>A line in the list where there are no rows: nothing there, or why not.</summary>
    protected void Only(string words) =>
        rows.Children.Add(new TextBlock { Text = words, TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.FindResource("Dim"), Margin = new Thickness(0, 8, 0, 8) });

    /// <summary>A row: its title, the line under it, and its buttons, each (words, its name, what it does).</summary>
    protected void Row(string title, string line, params (string Words, string Name, Func<Task> Act)[] actions)
    {
        var row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var card = new Border { Child = row, CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 8, 8, 8), Margin = new Thickness(0, 0, 0, 4), BorderThickness = new Thickness(1) };
        card.SetResourceReference(Border.BackgroundProperty, "CardBackgroundFillColorDefaultBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "CardStrokeColorDefaultBrush");
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(right, Dock.Right);
        foreach (var (words, name, act) in actions)
        {
            var b = new Button
            {
                Content = words, MinHeight = 34, MinWidth = 72, Margin = new Thickness(4, 0, 0, 0),
                Background = System.Windows.Media.Brushes.Transparent, BorderBrush = System.Windows.Media.Brushes.Transparent,
            };
            AutomationProperties.SetName(b, name);
            b.Click += async (_, _) =>
            {
                await MainWindow.Busy(b, buttons.Where(o => o != b).ToList(), act);
            };
            buttons.Add(b);
            right.Children.Add(b);
        }
        row.Children.Add(right);
        var words2 = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        words2.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        words2.Children.Add(new TextBlock { Text = line, Style = (Style)Application.Current.FindResource("Caption"), TextWrapping = TextWrapping.Wrap });
        row.Children.Add(words2);
        rows.Children.Add(card);
    }

    /// <summary>What the last thing done said: the window's own note, here too, as the note behind this one cannot be seen.</summary>
    protected void Say()
    {
        said.Text = Model.Note;
        said.Visibility = said.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        MainWindow.Announce(said);
    }
}

/// <summary>
/// Versions… of a file: newest first, each with when and who wrote it, or
/// on which device. The one there now opens; an earlier one opens as a copy,
/// changing nothing, or is restored, which keeps the one there now among them.
/// </summary>
public sealed class VersionsWindow : HistoryWindow
{
    private readonly FileEntry file;
    private readonly string path;
    private readonly string name;

    /// <param name="path">The file's path in the one folder: the folder shown, and its name.</param>
    public VersionsWindow(AppModel model, FileEntry file, string path)
        : base(model, $"Versions of {file.Name}", "Restoring an earlier version keeps the one there now among these.")
    {
        this.file = file;
        this.path = path;
        name = file.Name;
    }

    protected override async Task FillAsync()
    {
        var (versions, error) = await Model.VersionsAsync(path);
        Clear();
        if (error != null)
        {
            Only(error);
            return;
        }
        var now = DateTime.Now;
        foreach (var v in versions)
        {
            var when = FileHistory.VersionTitle(v, now);
            var line = FileHistory.VersionLine(v);
            if (v.Current)
            {
                Row(when, line, ("Open", $"Open {name}", () => Model.OpenAsync(file)));
                continue;
            }
            var number = v.Version;
            Row(when, line,
                ("Open", $"Open the version of {when}", () => Model.OpenVersionAsync(path, name, number)),
                ("Restore", $"Restore the version of {when}", async () =>
                {
                    await Model.RestoreVersionAsync(path, number);
                    Say();
                    await FillAsync();
                }));
        }
    }
}

/// <summary>
/// Recently deleted, from a folder's More menu: what was deleted from it,
/// the most recent first, each with when, by whom and how large, and
/// Restore. Where two of one name were deleted, Restore says which by its
/// id; what comes back beside another of its name is shown under another,
/// and the note says where.
/// </summary>
public sealed class DeletedWindow : HistoryWindow
{
    public const string Called = "Recently deleted";
    private readonly string folder;

    public DeletedWindow(AppModel model, string folder) : base(model, Called, FileHistory.DeletedFrom(folder))
    {
        this.folder = folder;
    }

    protected override async Task FillAsync()
    {
        var (listed, error) = await Model.DeletedAsync(folder);
        Clear();
        if (error != null)
        {
            Only(error);
            return;
        }
        if (listed.Count == 0)
        {
            Only("Nothing was deleted here");
        }
        var now = DateTime.Now;
        foreach (var d in listed)
        {
            Row(d.Name, FileHistory.DeletedLine(d, now), ("Restore", $"Restore {d.Name}", async () =>
            {
                await Model.UndeleteAsync(folder, d, listed);
                Say();
                await FillAsync();
            }));
        }
    }
}
