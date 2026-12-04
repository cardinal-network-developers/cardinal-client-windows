using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Cardinal.Core;
using CorePage = Cardinal.Core.Page;

namespace Cardinal.Windows;

/// <summary>
/// The window's frame: the rail, the list pane, the content and Details, as
/// wide as the window allows (one pane below 860 px, Details over the
/// conversation below 1100 px); Settings' categories; the conversation's
/// text size; drafts kept per conversation; the keyboard; and what is read
/// out as it changes.
/// </summary>
public partial class MainWindow
{
    public const double OnePaneBelow = 860;
    public const double DetailsBesideFrom = 1100;
    public const double RailLabelsFrom = 1000;

    private static DependencyProperty Prop<T>(string name, T initial) =>
        DependencyProperty.Register(name, typeof(T), typeof(MainWindow), new PropertyMetadata(initial));

    public static readonly DependencyProperty BubbleMaxProperty = Prop("BubbleMax", 460.0);
    public static readonly DependencyProperty RailLabelsProperty = Prop("RailLabels", Visibility.Visible);
    public static readonly DependencyProperty BackShownProperty = Prop("BackShown", Visibility.Collapsed);
    public static readonly DependencyProperty VideoShownProperty = Prop("VideoShown", Visibility.Collapsed);
    public static readonly DependencyProperty PresenceShownProperty = Prop("PresenceShown", Visibility.Visible);
    public static readonly DependencyProperty NobodyLineProperty = Prop("NobodyLine", "Choose a chat");
    public static readonly DependencyProperty AsksNetworkHereProperty = Prop("AsksNetworkHere", Visibility.Collapsed);
    public static readonly DependencyProperty SettingsTitleProperty = Prop("SettingsTitle", "Profile");
    public static readonly DependencyProperty ChatSizeLineProperty = Prop("ChatSizeLine", "100%");
    public static readonly DependencyProperty VersionLineProperty = Prop("VersionLine", "");
    public static readonly DependencyProperty AddTitleProperty = Prop("AddTitle", "Invite someone");
    public static readonly DependencyProperty EndCallWordsProperty = Prop("EndCallWords", "End call");
    public static readonly DependencyProperty CallTalkProperty = Prop<Talk?>("CallTalk", null);

    public double BubbleMax { get => (double)GetValue(BubbleMaxProperty); set => SetValue(BubbleMaxProperty, value); }
    public Visibility RailLabels { get => (Visibility)GetValue(RailLabelsProperty); set => SetValue(RailLabelsProperty, value); }
    public Visibility BackShown { get => (Visibility)GetValue(BackShownProperty); set => SetValue(BackShownProperty, value); }
    public Visibility VideoShown { get => (Visibility)GetValue(VideoShownProperty); set => SetValue(VideoShownProperty, value); }
    public Visibility PresenceShown { get => (Visibility)GetValue(PresenceShownProperty); set => SetValue(PresenceShownProperty, value); }
    public string NobodyLine { get => (string)GetValue(NobodyLineProperty); set => SetValue(NobodyLineProperty, value); }
    public Visibility AsksNetworkHere { get => (Visibility)GetValue(AsksNetworkHereProperty); set => SetValue(AsksNetworkHereProperty, value); }
    public string SettingsTitle { get => (string)GetValue(SettingsTitleProperty); set => SetValue(SettingsTitleProperty, value); }
    public string ChatSizeLine { get => (string)GetValue(ChatSizeLineProperty); set => SetValue(ChatSizeLineProperty, value); }
    public string VersionLine { get => (string)GetValue(VersionLineProperty); set => SetValue(VersionLineProperty, value); }
    public string AddTitle { get => (string)GetValue(AddTitleProperty); set => SetValue(AddTitleProperty, value); }
    public string EndCallWords { get => (string)GetValue(EndCallWordsProperty); set => SetValue(EndCallWordsProperty, value); }
    public Talk? CallTalk { get => (Talk?)GetValue(CallTalkProperty); set => SetValue(CallTalkProperty, value); }

    /// <summary>In one pane: whether the content (rather than the list) is what is shown.</summary>
    private bool contentShown;
    private bool onePane;
    private readonly Dictionary<string, string> drafts = [];
    private string? draftOf;
    private bool cameraWhenLive;
    private readonly DispatcherTimer pillGoes = new() { Interval = TimeSpan.FromSeconds(3) };
    /// <summary>The networks "Is this your network?" was shown for: never again (kept on disk).</summary>
    private readonly HashSet<string> networksNotNow = [];
    /// <summary>The one it is shown for now, until answered, closed, or a chat is opened.</summary>
    private string? networkAskedNow;
    /// <summary>Each conversation's notifications on this device, where not On.</summary>
    private readonly Dictionary<string, string> notifyModes = [];
    private bool drawingNotify;
    private TextBlock? announcer;
    private Id? lastHeard;

    private static string Kept(string name) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cardinal window", name);

    /// <summary>Called once, from the constructor, once the model is the window's.</summary>
    private void SetUpShell()
    {
        TextScale.Start(Path.GetDirectoryName(Kept("x"))!);
        Tones.Apply(Tones.Dark());
        TextScale.Changed += OnTextScaled;
        OnTextScaled();
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnPreferences;
        Closed += (_, _) => Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnPreferences;
        VersionLine = $"Version {typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "?"}";
        SettingsList.ItemsSource = RailEntry.SettingsParts;
        SettingsList.SelectedIndex = 0;
        ShowSettingsPart(RailEntry.SettingsParts[0]);
        try
        {
            if (File.Exists(Kept("networks-not-now.txt")))
            {
                networksNotNow.UnionWith(File.ReadAllLines(Kept("networks-not-now.txt")).Where(l => l.Length > 0));
            }
        }
        catch (IOException)
        {
        }
        try
        {
            if (File.Exists(Kept("chat-notifications.txt")))
            {
                foreach (var l in File.ReadAllLines(Kept("chat-notifications.txt")).Select(l => l.Split('\t')).Where(p => p.Length == 2))
                {
                    notifyModes[l[0]] = l[1];
                }
            }
        }
        catch (IOException)
        {
        }
        ThemeChoice.SelectedIndex = Application.Current.ThemeMode.Value switch { "Light" => 1, "Dark" => 2, _ => 0 };
        // A hidden line that is read out: news in the open conversation.
        announcer = new TextBlock { Width = 1, Height = 1, Opacity = 0, IsHitTestVisible = false, Focusable = false };
        AutomationProperties.SetLiveSetting(announcer, AutomationLiveSetting.Polite);
        Root.Children.Add(announcer);
        SizeChanged += (_, _) => Lay();
        model.PropertyChanged += OnModelChanged;
        model.Messages.CollectionChanged += (_, _) => HearNewest();
        model.Talks.CollectionChanged += (_, _) => Dispatcher.BeginInvoke(SyncRail);
        pillGoes.Tick += (_, _) =>
        {
            pillGoes.Stop();
            SizePill.Visibility = Visibility.Collapsed;
        };
        PreviewKeyDown += OnShortcut;
        // Away for a while, as a start would have come by now: say so, and offer Start Cardinal.
        var awayCheck = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        awayCheck.Tick += (_, _) =>
        {
            var failed = model.Page == CorePage.Away && model.CanStart && DateTime.UtcNow - model.AwaySince > TimeSpan.FromSeconds(25);
            StartFailed.Visibility = failed ? Visibility.Visible : Visibility.Collapsed;
            AwayText.Visibility = failed ? Visibility.Collapsed : Visibility.Visible;
        };
        awayCheck.Start();
        Lay();
    }

    private void OnPreferences(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e) =>
        Dispatcher.BeginInvoke(() => Tones.Apply(Tones.Dark()), DispatcherPriority.Background);

    private void OnTextScaled()
    {
        ChatSizeLine = $"{Math.Round(TextScale.Chat * 100)}%";
        if ((int)ChatSizeSlider.Value != TextScale.Stop)
        {
            ChatSizeSlider.Value = TextScale.Stop;
        }
        // Very large text drops the presence line from the header.
        PresenceShown = TextScale.System * TextScale.Chat >= 2.2 ? Visibility.Collapsed : Visibility.Visible;
        SizeBubbles();
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AppModel.Page):
                if (model.Page != CorePage.Chat && About.IsChecked == true)
                {
                    About.IsChecked = false;
                }
                if (model.Page == CorePage.Call)
                {
                    DrawCallTalk();
                }
                KeepDraft();
                SyncRail();
                Lay();
                ShowCallStrip();
                break;
            case nameof(AppModel.Current):
                KeepDraft();
                drawingNotify = true;
                ChatNotify.SelectedIndex = model.Current is { } c
                    ? Array.IndexOf(["on", "quiet", "off"], notifyModes.GetValueOrDefault(Telling.IdOf(c), "on")) : 0;
                drawingNotify = false;
                VideoShown = model.VideoHere && model.Current is Person && model.CurrentOpen ? Visibility.Visible : Visibility.Collapsed;
                lastHeard = model.Messages.LastOrDefault()?.Id;
                break;
            case nameof(AppModel.AskingNetwork) or nameof(AppModel.Network):
                AskNetworkOnce();
                break;
            case nameof(AppModel.CallState) or nameof(AppModel.CallInGroup):
                EndCallWords = model.CallState == "ringing" ? "Decline" : Words.EndButton(model.CallInGroup);
                AutomationProperties.SetName(EndCallButton, EndCallWords);
                Announce(CallStandingLine);
                break;
            case nameof(AppModel.CallName) when model.Page == CorePage.Call:
                DrawCallTalk();
                break;
            case nameof(AppModel.CallStanding):
                Announce(CallStandingLine);
                ShowCallStrip();
                break;
            case nameof(AppModel.Presence):
                Announce(PresenceLine);
                break;
            case nameof(AppModel.Note):
                Announce(NoteText);
                break;
        }
        NobodyLine = model.Talks.Count == 0 ? "Your conversations will appear here." : "Choose a chat";
    }

    /// <summary>A live region read out again: its words changed.</summary>
    internal static void Announce(FrameworkElement e)
    {
        var peer = UIElementAutomationPeer.FromElement(e) ?? UIElementAutomationPeer.CreatePeerForElement(e);
        if (peer != null)
        {
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }

    /// <summary>A message new in the open conversation, from someone else, is read out.</summary>
    private void HearNewest()
    {
        var last = model.Messages.LastOrDefault();
        if (last == null || last.Id == lastHeard)
        {
            return;
        }
        var was = lastHeard;
        lastHeard = last.Id;
        if (was != null && !last.Mine && !last.IsCard && announcer != null && IsActive)
        {
            announcer.Text = last.ToString();
            Announce(announcer);
        }
    }

    private string NetworkKey() => model.Network.Router ?? model.Network.Name ?? "";

    // ---- Layout ----

    /// <summary>Lays the panes out for the window's width and what is shown.</summary>
    private void Lay()
    {
        var w = ActualWidth > 0 ? ActualWidth : Width;
        onePane = w < OnePaneBelow;
        RailLabels = w >= RailLabelsFrom ? Visibility.Visible : Visibility.Collapsed;
        // At least 76 with its labels, and wider where Windows' text size
        // makes "Settings" wider: never clipped.
        Rail.MinWidth = w >= RailLabelsFrom ? 76 : 52;
        var page = model.Page;
        var settings = page == CorePage.Settings;
        ChatsPane.Visibility = settings ? Visibility.Collapsed : Visibility.Visible;
        SettingsPane.Visibility = settings ? Visibility.Visible : Visibility.Collapsed;
        // Files and a call have no list beside them; the rest have Chats or Settings' categories.
        var noList = page is CorePage.Files or CorePage.Call;
        var wantsContent = page is CorePage.Chat or CorePage.Files or CorePage.Add or CorePage.Call
            || (settings && contentShown);
        if (!onePane)
        {
            ListPane.Visibility = noList ? Visibility.Collapsed : Visibility.Visible;
            ContentPane.Visibility = Visibility.Visible;
            ListColumn.Width = noList ? new GridLength(0) : new GridLength(Math.Clamp(w * 0.28, 260, 360));
            BackShown = Visibility.Collapsed;
        }
        else
        {
            var content = wantsContent || noList;
            ListPane.Visibility = content ? Visibility.Collapsed : Visibility.Visible;
            ContentPane.Visibility = content ? Visibility.Visible : Visibility.Collapsed;
            ListColumn.Width = content ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            BackShown = content && !noList ? Visibility.Visible : Visibility.Collapsed;
        }
        // Details: beside the conversation when wide, over it when not.
        var details = About.IsChecked == true && page == CorePage.Chat && ContentPane.Visibility == Visibility.Visible;
        DetailsPane.Visibility = details ? Visibility.Visible : Visibility.Collapsed;
        if (w >= DetailsBesideFrom)
        {
            Grid.SetColumn(DetailsPane, 3);
            DetailsPane.HorizontalAlignment = HorizontalAlignment.Stretch;
            DetailsPane.Width = 340;
            DetailsPane.ClearValue(BackgroundProperty);
            DetailsPane.Effect = null;
            DetailsColumn.Width = GridLength.Auto;
        }
        else
        {
            Grid.SetColumn(DetailsPane, 2);
            DetailsPane.HorizontalAlignment = HorizontalAlignment.Right;
            DetailsPane.Width = Math.Min(360, Math.Max(280, w - Math.Max(Rail.MinWidth, Rail.ActualWidth) - 40));
            DetailsPane.SetResourceReference(BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
            DetailsPane.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 24, ShadowDepth = 0, Opacity = 0.3 };
            DetailsColumn.Width = new GridLength(0);
        }
        SizeBubbles();
    }

    private void SizeBubbles()
    {
        var column = Math.Min(Scroller.ActualWidth > 0 ? Scroller.ActualWidth - 32 : 600, 720);
        var big = TextScale.System * TextScale.Chat > 1.5;
        BubbleMax = Math.Max(160, column * (big ? 0.88 : 0.8));
    }

    private void OnConversationSized(object sender, SizeChangedEventArgs e) => SizeBubbles();

    private void ShowContent(bool shown)
    {
        contentShown = shown;
        Lay();
    }

    /// <summary>Back, in one pane: to the list.</summary>
    private void OnBack(object sender, RoutedEventArgs e) => GoBack();

    private void GoBack()
    {
        if (model.Page == CorePage.Settings)
        {
            ShowContent(false);
            SettingsList.Focus();
            return;
        }
        KeepDraft();
        PeopleList.UnselectAll();
        model.Show(CorePage.Nobody);
        ShowContent(false);
        PeopleList.Focus();
    }

    // ---- The rail ----

    private bool railing;

    private void OnRail(object sender, SelectionChangedEventArgs e)
    {
        if (railing || sender is not ListBox { SelectedItem: ListBoxItem { Tag: string tag } } list)
        {
            return;
        }
        railing = true;
        (list == RailTop ? RailFoot : RailTop).UnselectAll();
        railing = false;
        switch (tag)
        {
            case "Chats":
                if (model.Page is not (CorePage.Chat or CorePage.Nobody or CorePage.Add))
                {
                    PeopleList.UnselectAll();
                    model.Show(CorePage.Nobody);
                }
                ShowContent(model.Page != CorePage.Nobody);
                break;
            case "Files":
                PeopleList.UnselectAll();
                model.Show(CorePage.Files);
                break;
            case "Settings":
                OpenSettings(null);
                break;
        }
    }

    /// <summary>The rail says where the window is.</summary>
    private void SyncRail()
    {
        railing = true;
        var want = model.Page switch
        {
            CorePage.Files => RailTop.Items[1],
            CorePage.Settings or CorePage.Devices => RailFoot.Items[0],
            _ => RailTop.Items[0],
        };
        if (RailTop.Items.Contains(want))
        {
            RailFoot.UnselectAll();
            RailTop.SelectedItem = want;
        }
        else
        {
            RailTop.UnselectAll();
            RailFoot.SelectedItem = want;
        }
        railing = false;
    }

    private void OpenSettings(string? part)
    {
        PeopleList.UnselectAll();
        if (part != null && RailEntry.SettingsParts.FirstOrDefault(p => p.Key == part) is { } entry)
        {
            SettingsList.SelectedItem = entry;
        }
        model.Show(CorePage.Settings);
        RefreshToggles();
        ShowContent(!onePane || part != null);
    }

    private void OnSettingsPart(object sender, SelectionChangedEventArgs e)
    {
        if (SettingsList.SelectedItem is RailEntry part)
        {
            ShowSettingsPart(part);
            if (model.Page == CorePage.Settings && IsLoaded)
            {
                ShowContent(true);
            }
        }
    }

    private void ShowSettingsPart(RailEntry part)
    {
        SettingsTitle = part.Label;
        var parts = new (string Key, FrameworkElement Panel)[]
        {
            ("Profile", PartProfile), ("Devices", PartDevices), ("Conversations", PartConversations), ("Recovery", PartRecovery),
            ("Storage", PartStorage), ("Helping", PartHelping), ("Network", PartNetwork), ("Programs", PartPrograms),
            ("General", PartGeneral), ("AboutCardinal", PartAbout),
        };
        foreach (var (key, panel) in parts)
        {
            panel.Visibility = key == part.Key ? Visibility.Visible : Visibility.Collapsed;
        }
        settingsPart = part.Key;
        if (part.Key == "General")
        {
            RefreshToggles();
        }
    }

    private string settingsPart = "Profile";

    /// <summary>Open at login and Send to, as they are now: either can be changed outside Cardinal.</summary>
    private void RefreshToggles()
    {
        AtLogin.IsChecked = Tray.OpensAtLogin;
        InSendTo.IsChecked = Tray.InSendTo;
    }

    private void OnAtLogin(object sender, RoutedEventArgs e) => Tray.SetOpensAtLogin(AtLogin.IsChecked == true);

    private void OnInSendTo(object sender, RoutedEventArgs e)
    {
        try
        {
            Tray.SetInSendTo(InSendTo.IsChecked == true);
        }
        catch (Exception x)
        {
            Log.Write($"Send to: {x}");
            InSendTo.IsChecked = Tray.InSendTo;
        }
    }

    private void OnTheme(object sender, SelectionChangedEventArgs e)
    {
        if (ThemeChoice.SelectedItem is ComboBoxItem { Tag: string mode } && Application.Current.ThemeMode.Value != mode)
        {
            Application.Current.ThemeMode = new ThemeMode(mode);
            Dispatcher.BeginInvoke(() => Tones.Apply(Tones.Dark()), DispatcherPriority.Background);
        }
    }

    // ---- New chat ----

    private void OnNewChat(object sender, RoutedEventArgs e)
    {
        ActionMenu.Show(NewChat, PlacementMode.Bottom,
        [
            new ActionMenu.Item("Invite someone", () => OpenAdd(invite: true), Glyph: "\uE8FA"),
            new ActionMenu.Item("Use an invitation", () => OpenAdd(invite: false), Glyph: "\uE71B"),
            new ActionMenu.Item("New group", () => OnNewGroup(NewChat, new RoutedEventArgs()), Glyph: "\uE902"),
            // Offered once the service says it can (`api` 3).
            .. (model.CallGroupsHere ? new[] { new ActionMenu.Item(CallGroups.NewGroupCall, OnNewGroupCall, Glyph: "\uE717") } : []),
        ], "New chat");
    }

    private void OnInviteMenu(object sender, RoutedEventArgs e) => OpenAdd(invite: true);

    private void OnUseMenu(object sender, RoutedEventArgs e) => OpenAdd(invite: false);

    private void OpenAdd(bool invite)
    {
        KeepDraft();
        PeopleList.UnselectAll();
        model.Show(CorePage.Add);
        AddTitle = invite ? "Invite someone" : "Use an invitation";
        // Each Invite someone is a new invitation, for whom it is for (D110):
        // the one made before is not shown again here.
        if (invite)
        {
            model.ForgetInvitation();
            MeantFor.Clear();
        }
        InvitePart.Visibility = invite ? Visibility.Visible : Visibility.Collapsed;
        UsePart.Visibility = invite ? Visibility.Collapsed : Visibility.Visible;
        AcceptError.Visibility = Visibility.Collapsed;
        ShowContent(true);
        Dispatcher.BeginInvoke(() => (invite ? model.SimplifiedHere ? MeantFor : (UIElement)InviteButton : AcceptCode).Focus(),
            DispatcherPriority.Loaded);
    }

    private void OnAcceptKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            OnAccept(sender, e);
        }
    }

    // ---- Is this your network? ----

    /// <summary>
    /// "Is this your network?" once for each network: remembered as asked
    /// the moment it shows, so that it never comes back for that network,
    /// and gone once answered, closed with ✕, or a chat is opened. Settings
    /// › Network always has it.
    /// </summary>
    private void AskNetworkOnce()
    {
        var key = NetworkKey();
        if (model.Page == CorePage.Chat && networkAskedNow == key)
        {
            networkAskedNow = null;
        }
        var ask = model.AskingNetwork && (networkAskedNow == key || (!networksNotNow.Contains(key) && model.Page != CorePage.Chat));
        if (ask && networkAskedNow != key)
        {
            networkAskedNow = key;
            NetworkAsked(key);
        }
        if (!ask && networkAskedNow == key)
        {
            networkAskedNow = null;
        }
        AsksNetworkHere = ask ? Visibility.Visible : Visibility.Collapsed;
    }

    private void NetworkAsked(string key)
    {
        if (!networksNotNow.Add(key))
        {
            return;
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Kept("x"))!);
            File.WriteAllLines(Kept("networks-not-now.txt"), networksNotNow);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void OnNetworkNotNow(object sender, RoutedEventArgs e)
    {
        NetworkAsked(NetworkKey());
        networkAskedNow = null;
        AsksNetworkHere = Visibility.Collapsed;
    }

    // ---- The conversation ----

    /// <summary>The draft of the conversation left is kept, and that of the one opened put back.</summary>
    private void KeepDraft()
    {
        if (draftOf != null)
        {
            drafts[draftOf] = Draft.Text;
        }
        var now = model.Page == CorePage.Chat && model.Current is { } t ? $"{t.Key}:{t.Id}" : null;
        if (now == draftOf)
        {
            return;
        }
        draftOf = now;
        var text = now != null && drafts.TryGetValue(now, out var d) ? d : "";
        if (Draft.Text != text)
        {
            Draft.Text = text;
            Draft.CaretIndex = text.Length;
        }
    }

    private void OnDraftChanged(object sender, TextChangedEventArgs e) => SendButton.IsEnabled = Draft.Text.Trim().Length > 0 || model.AttachedLine.Length > 0;

    private void OnChatsWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
        ChatsScroller.ScrollToVerticalOffset(ChatsScroller.VerticalOffset - e.Delta / 3.0);
    }

    /// <summary>Ctrl + the wheel over the conversation: its text size, a stop at a time.</summary>
    private void OnConversationWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            e.Handled = true;
            ChatSize(e.Delta > 0 ? 1 : -1);
        }
    }

    private void ChatSize(int? by)
    {
        TextScale.Step(by);
        SizePillText.Text = $"Text size {Math.Round(TextScale.Chat * 100)}%";
        SizePill.Visibility = Visibility.Visible;
        Announce(SizePillText);
        pillGoes.Stop();
        pillGoes.Start();
    }

    private void OnSizeReset(object sender, RoutedEventArgs e) => ChatSize(null);

    private void OnFilesMore(object sender, RoutedEventArgs e)
    {
        var items = new List<ActionMenu.Item?>
        {
            new("Add files…", () => OnAddFiles(FilesMore, new RoutedEventArgs()), Glyph: "\uE8E5"),
            new("New folder…", () => OnNewFolder(FilesMore, new RoutedEventArgs()), Glyph: "\uE8F4"),
        };
        // What was deleted from this folder, to bring back (not in People or Groups themselves).
        if (FileHistory.OffersDeleted(model.Place))
        {
            items.Add(new(DeletedWindow.Called, () => new DeletedWindow(model, model.Path) { Owner = this }.ShowDialog(), Glyph: "\uE81C"));
        }
        ActionMenu.Show(FilesMore, PlacementMode.Bottom, items, "This folder");
    }

    private void OnBackToCall(object sender, RoutedEventArgs e) => model.BackToCall();

    private async void OnStartCardinal(object sender, RoutedEventArgs e) => await Busy((Button)sender, [], () => model.StartNowAsync());

    /// <summary>"On a call · 0:42 · Back to call", while a live call is stepped aside from.</summary>
    private void ShowCallStrip()
    {
        var aside = model.CallState == "live" && model.Page != CorePage.Call;
        OnCallStrip.Visibility = aside ? Visibility.Visible : Visibility.Collapsed;
        if (aside)
        {
            OnCallText.Text = $"On a call with {model.CallName} · {model.CallStanding}";
        }
    }

    private void OnChatSizeSlider(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (IsLoaded)
        {
            TextScale.Set((int)Math.Round(e.NewValue));
        }
    }

    private void OnDetailsToggled(object sender, RoutedEventArgs e)
    {
        Lay();
        if (About.IsChecked == true)
        {
            Dispatcher.BeginInvoke(() => DetailsPane.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Loaded);
        }
    }

    private void OnCloseDetails(object sender, RoutedEventArgs e)
    {
        About.IsChecked = false;
        About.Focus();
    }

    private void OnDetailsKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            OnCloseDetails(sender, e);
        }
    }

    private async void OnVideoCall(object sender, RoutedEventArgs e)
    {
        cameraWhenLive = true;
        await model.CallAsync();
    }

    /// <summary>Video: once the call is live, the camera comes on.</summary>
    private void CameraIfAsked()
    {
        if (cameraWhenLive)
        {
            cameraWhenLive = false;
            CameraButton.IsChecked = true;
        }
    }

    /// <summary>Files shared with them: their folder in Files.</summary>
    private void OnTheirFiles(object sender, RoutedEventArgs e)
    {
        PeopleList.UnselectAll();
        model.Show(CorePage.Files);
    }

    /// <summary>A line about keeping messages, in Details: More info.</summary>
    private void OnHostingLine(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Hosting h)
        {
            new HostInfoWindow(h) { Owner = this }.ShowDialog();
        }
    }

    private void OnChatNotify(object sender, SelectionChangedEventArgs e)
    {
        if (drawingNotify || model.Current is not { } c || ChatNotify.SelectedItem is not ComboBoxItem { Tag: string mode })
        {
            return;
        }
        var id = Telling.IdOf(c);
        if (mode == "on")
        {
            notifyModes.Remove(id);
        }
        else
        {
            notifyModes[id] = mode;
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Kept("x"))!);
            File.WriteAllLines(Kept("chat-notifications.txt"), notifyModes.Select(p => $"{p.Key}\t{p.Value}"));
        }
        catch (IOException)
        {
        }
    }

    /// <summary>
    /// Leave group…: the service is asked first what leaving would leave
    /// behind (D89), and the first thing to ask is shown in place.
    /// </summary>
    private async void OnAskLeave(object sender, RoutedEventArgs e)
    {
        if (model.Current is not Group g)
        {
            return;
        }
        await model.AskLeaveAsync();
        if (model.LeavingAsk is not { } ask)
        {
            return;
        }
        WhoLooksAfterText.Text = Leaving.WhoLooksAfter(ask.Name);
        WhoLooksAfterWhy.Text = Leaving.WhoLooksAfterWhy(ask.Name);
        LeaveWarning.Text = Leaving.Warning(ask.RelayedFor, ask.Name);
        LeaveAskText.Text = Leaving.Plain(g.Name);
        LeaveChoices.Children.Clear();
        foreach (var m in Leaving.MayLookAfter(model.Members))
        {
            var box = new CheckBox { Content = m.Name, Tag = m, Margin = new Thickness(0, 0, 0, 4) };
            box.Checked += (_, _) => ChoseAdmins.IsEnabled = Chosen().Count > 0;
            box.Unchecked += (_, _) => ChoseAdmins.IsEnabled = Chosen().Count > 0;
            LeaveChoices.Children.Add(box);
        }
        ChoseAdmins.IsEnabled = false;
    }

    /// <summary>The members ticked to look after the group.</summary>
    private List<Member> Chosen() =>
        LeaveChoices.Children.OfType<CheckBox>().Where(b => b.IsChecked == true).Select(b => (Member)b.Tag).ToList();

    /// <summary>Continue, in Who looks after…: only with someone chosen.</summary>
    private async void OnChoseAdmins(object sender, RoutedEventArgs e)
    {
        var chosen = Chosen();
        if (chosen.Count == 0)
        {
            return;
        }
        if (model.LeavingAsk is { Warns: false })
        {
            About.IsChecked = false;
        }
        await model.ChoseAdminsAsync(chosen);
    }

    /// <summary>Leave anyway, after the warning.</summary>
    private async void OnLeaveAnyway(object sender, RoutedEventArgs e)
    {
        About.IsChecked = false;
        await model.LeaveGroupAsync(anyway: true);
    }

    private void OnCancelLeave(object sender, RoutedEventArgs e) => model.StopLeaving();

    /// <summary>Rejoin, under Groups you left.</summary>
    private async void OnRejoin(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Rejoin r)
        {
            await model.RejoinAsync(r);
        }
    }

    // ---- A message's actions ----

    /// <summary>
    /// What can be done with a message, as a menu made for it: from a
    /// right-click, Shift+F10, the menu key, Enter, or the ⋯ beside it.
    /// Only what this message can do is in it.
    /// </summary>
    private void OpenMessageMenu(Row row, Message m, bool atPointer)
    {
        if (m.IsCard)
        {
            return;
        }
        // Each action as the menu items called on their own: the message is theirs to take.
        void Do(RoutedEventHandler h) => h(new FrameworkElement { DataContext = m, Tag = m }, new RoutedEventArgs());
        var items = new List<ActionMenu.Item?>();
        foreach (var (emoji, name) in new[] { ("👍", "thumbs up"), ("❤️", "a heart"), ("😂", "laughter"), ("😮", "surprise"), ("😢", "sadness"), ("🙏", "thanks") })
        {
            items.Add(new ActionMenu.Item(emoji, async () => await model.ReactAsync(m.Id, emoji), $"React with {name}"));
        }
        items.Add(null);
        items.Add(new ActionMenu.Item("Reply", () => Do(OnReplyMenu), Glyph: "\uE97A"));
        items.Add(new ActionMenu.Item("Copy", () => Do(OnCopyMenu), Glyph: "\uE8C8"));
        items.Add(new ActionMenu.Item("Select text…", () => Do(OnSelectTextMenu), Glyph: "\uE8B3"));
        if (m.Files.Any(f => f.Savable))
        {
            items.Add(new ActionMenu.Item("Save…", () => Do(OnSaveMenu), Glyph: "\uE74E"));
        }
        if (m.Files.Any(f => f.CanBeTheirPicture && f.Picture != null))
        {
            items.Add(new ActionMenu.Item("Use as their picture", () => Do(OnUseAsPictureMenu), Glyph: "\uE77B"));
        }
        if (m.Mine)
        {
            items.Add(new ActionMenu.Item("Edit", () => Do(OnEditMenu), Glyph: "\uE70F"));
            items.Add(new ActionMenu.Item("Delete for everyone…", () => Do(OnTakeBackMenu), Critical: true, Glyph: "\uE74D"));
        }
        ActionMenu.Show(row, atPointer ? PlacementMode.MousePoint : PlacementMode.Bottom, items, "Message actions");
    }

    private void OnMessageRightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is Row { DataContext: Message m } row)
        {
            e.Handled = true;
            OpenMessageMenu(row, m, atPointer: true);
        }
    }

    private void OnMessageMore(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement b && FindRow(b) is { DataContext: Message m } row)
        {
            OpenMessageMenu(row, m, atPointer: false);
        }
    }

    private static Row? FindRow(DependencyObject d)
    {
        while (d != null && d is not Row)
        {
            d = VisualTreeHelper.GetParent(d);
        }
        return d as Row;
    }

    /// <summary>On a focused message: Ctrl+C copies it; Enter, Shift+F10 or the menu key opens its menu.</summary>
    private void OnMessageKey(object sender, KeyEventArgs e)
    {
        if (sender is not Row { DataContext: Message m } row || e.OriginalSource != row)
        {
            return;
        }
        if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control && m.Text.Length > 0)
        {
            e.Handled = true;
            Clipboard.SetText(m.Text);
            model.Say("Copied.");
        }
        else if ((e.Key == Key.Enter || e.Key == Key.Apps
                  || (e.Key == Key.System && e.SystemKey == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift))
                 && !m.IsCard)
        {
            // Shift+F10 and the menu key open it as soon as they are pressed.
            e.Handled = true;
            OpenMessageMenu(row, m, atPointer: false);
        }
    }

    private static Message? MenuMessage(object sender) =>
        (sender as FrameworkElement)?.DataContext as Message;

    private void OnSelectTextMenu(object sender, RoutedEventArgs e)
    {
        if (MenuMessage(sender) is { } m)
        {
            new SelectTextWindow(m.Text) { Owner = this }.ShowDialog();
        }
    }

    private async void OnSaveMenu(object sender, RoutedEventArgs e)
    {
        if (MenuMessage(sender) is not { } m)
        {
            return;
        }
        foreach (var file in m.Files.Where(f => f.Savable))
        {
            var dialog = new Microsoft.Win32.SaveFileDialog { FileName = file.Name };
            if (dialog.ShowDialog(this) == true)
            {
                await model.SaveFileAsync(file, dialog.FileName);
            }
        }
    }

    private async void OnUseAsPictureMenu(object sender, RoutedEventArgs e)
    {
        if (MenuMessage(sender)?.Files.FirstOrDefault(f => f.CanBeTheirPicture && f.Picture != null) is { } file)
        {
            await model.PictureFromMessageAsync(file);
        }
    }

    // ---- Waiting on the service ----

    /// <summary>
    /// A button whose work waits on the service: a spinner in it, and the
    /// others given disabled meanwhile; as it was afterwards.
    /// </summary>
    internal static async Task Busy(Button pressed, IEnumerable<UIElement> others, Func<Task> work)
    {
        var content = pressed.Content;
        var spinner = new TextBlock
        {
            Text = "",
            FontFamily = (FontFamily)Application.Current.FindResource("Icons"),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new RotateTransform(),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
        };
        spinner.RenderTransform.BeginAnimation(RotateTransform.AngleProperty,
            new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever });
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(spinner);
        panel.Children.Add(new TextBlock { Text = content as string ?? "", VerticalAlignment = VerticalAlignment.Center });
        pressed.Content = panel;
        pressed.IsHitTestVisible = false;
        var was = others.Select(o => (o, o.IsEnabled)).ToList();
        foreach (var (o, _) in was)
        {
            o.IsEnabled = false;
        }
        try
        {
            await work();
        }
        finally
        {
            pressed.Content = content;
            pressed.IsHitTestVisible = true;
            foreach (var (o, enabled) in was)
            {
                o.IsEnabled = enabled;
            }
        }
    }

    /// <summary>The card's own buttons, and its line for why something failed.</summary>
    private static (List<Button> Buttons, TextBlock? Trouble) CardParts(DependencyObject b)
    {
        var panel = VisualTreeHelper.GetParent(b) as Panel;
        var buttons = panel?.Children.OfType<Button>().ToList() ?? [];
        var trouble = (VisualTreeHelper.GetParent(panel!) as Panel)?.Children.OfType<TextBlock>().FirstOrDefault(t => t.Name == "CardTrouble");
        return (buttons, trouble);
    }

    // ---- The keyboard ----

    private void OnShortcut(object sender, KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers == ModifierKeys.Control;
        var ctrlShift = Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift);
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (model.Page is CorePage.Setup or CorePage.Away or CorePage.Refused)
        {
            return;
        }
        switch (key)
        {
            case Key.F or Key.K when ctrl:
                if (model.Page == CorePage.Settings || model.Page == CorePage.Files)
                {
                    model.Show(CorePage.Nobody);
                }
                ShowContent(false);
                Search.Focus();
                Search.SelectAll();
                break;
            case Key.N when ctrl:
                if (onePane)
                {
                    ShowContent(false);
                }
                Dispatcher.BeginInvoke(() => OnNewChat(NewChat, e), DispatcherPriority.Loaded);
                break;
            case Key.OemComma when ctrl:
                OpenSettings(null);
                break;
            case Key.Up or Key.Down when Keyboard.Modifiers == ModifierKeys.Alt:
                NextChat(key == Key.Down ? 1 : -1);
                break;
            case Key.OemPlus or Key.Add when ctrl && model.Page == CorePage.Chat:
                ChatSize(1);
                break;
            case Key.OemMinus or Key.Subtract when ctrl && model.Page == CorePage.Chat:
                ChatSize(-1);
                break;
            case Key.D0 or Key.NumPad0 when ctrl && model.Page == CorePage.Chat:
                ChatSize(null);
                break;
            case Key.M when ctrlShift && model.CallState == "live":
                Mute.IsChecked = Mute.IsChecked != true;
                break;
            case Key.O when ctrlShift && model.CallHasVideo:
                CameraButton.IsChecked = CameraButton.IsChecked != true;
                break;
            case Key.H when ctrlShift && model.CallState.Length > 0:
                OnEndCall(EndCallButton, e);
                break;
            case Key.Escape when About.IsChecked == true:
                About.IsChecked = false;
                About.Focus();
                break;
            case Key.Escape when onePane && contentShown || onePane && model.Page is CorePage.Chat or CorePage.Add:
                GoBack();
                break;
            case Key.F6:
                CyclePanes(Keyboard.Modifiers == ModifierKeys.Shift ? -1 : 1);
                break;
            case Key.F1:
                new ShortcutsWindow { Owner = this }.ShowDialog();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void NextChat(int by)
    {
        if (model.Talks.Count == 0)
        {
            return;
        }
        var at = PeopleList.SelectedIndex;
        PeopleList.SelectedIndex = Math.Clamp(at < 0 ? 0 : at + by, 0, model.Talks.Count - 1);
    }

    /// <summary>F6: the rail, the list, the conversation, Details, in turn.</summary>
    private void CyclePanes(int by)
    {
        var panes = new List<FrameworkElement> { Rail };
        if (ListPane.Visibility == Visibility.Visible)
        {
            panes.Add(ListPane);
        }
        if (ContentPane.Visibility == Visibility.Visible)
        {
            panes.Add(ContentPane);
        }
        if (DetailsPane.Visibility == Visibility.Visible)
        {
            panes.Add(DetailsPane);
        }
        var focused = Keyboard.FocusedElement as DependencyObject;
        var at = panes.FindIndex(p => focused != null && p.IsAncestorOf(focused));
        var next = panes[((at < 0 ? -1 : at) + by + panes.Count) % panes.Count];
        if (next == ContentPane && model.Page == CorePage.Chat && Draft.IsVisible)
        {
            Draft.Focus();
        }
        else if (next == ListPane && PeopleList.IsVisible)
        {
            (PeopleList.ItemContainerGenerator.ContainerFromIndex(Math.Max(0, PeopleList.SelectedIndex)) as UIElement ?? PeopleList).Focus();
        }
        else
        {
            next.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }
    }
}

/// <summary>Select text…: a message's words, to select and copy part of.</summary>
public sealed class SelectTextWindow : Window
{
    public SelectTextWindow(string text)
    {
        Title = "Select text";
        Width = 440;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var box = new TextBox
        {
            Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MaxHeight = 360,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, AcceptsReturn = true,
        };
        AutomationProperties.SetName(box, "The message's words");
        var close = new Button { Content = "Close", IsCancel = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        close.Click += (_, _) => Close();
        var col = new StackPanel { Margin = new Thickness(20) };
        col.Children.Add(box);
        col.Children.Add(close);
        Content = col;
        Loaded += (_, _) =>
        {
            box.Focus();
            box.SelectAll();
        };
    }
}

/// <summary>F1: the keyboard shortcuts.</summary>
public sealed class ShortcutsWindow : Window
{
    public static readonly (string Keys, string What)[] All =
    [
        ("Ctrl+F, Ctrl+K", "Find a chat"),
        ("Ctrl+N", "New chat"),
        ("Ctrl+,", "Settings"),
        ("Alt+Up, Alt+Down", "Previous or next chat"),
        ("Esc", "Close Details, or go back"),
        ("F6", "Move between the panes"),
        ("Ctrl+plus, Ctrl+minus, Ctrl+0", "Text size in conversations"),
        ("Shift+F10, the menu key", "A message's actions"),
        ("Ctrl+Shift+M", "Mute or unmute a call"),
        ("Ctrl+Shift+O", "Camera on or off"),
        ("Ctrl+Shift+H", "End a call"),
        ("Ctrl+Shift+C", "Copy to your devices"),
    ];

    public ShortcutsWindow()
    {
        Title = "Keyboard shortcuts";
        Width = 420;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var grid = new Grid { Margin = new Thickness(20) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        for (var i = 0; i < All.Length; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition());
            var k = new TextBlock { Text = All[i].Keys, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 16, 3) };
            var w = new TextBlock { Text = All[i].What, Margin = new Thickness(0, 3, 0, 3) };
            Grid.SetRow(k, i);
            Grid.SetRow(w, i);
            Grid.SetColumn(w, 1);
            grid.Children.Add(k);
            grid.Children.Add(w);
        }
        var close = new Button { Content = "Close", IsCancel = true, IsDefault = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        close.Click += (_, _) => Close();
        grid.RowDefinitions.Add(new RowDefinition());
        Grid.SetRow(close, All.Length);
        Grid.SetColumnSpan(close, 2);
        grid.Children.Add(close);
        Content = grid;
    }
}
