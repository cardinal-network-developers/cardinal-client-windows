using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Cardinal.Core;
using Microsoft.Toolkit.Uwp.Notifications;
using CorePage = Cardinal.Core.Page;

namespace Cardinal.Windows;

/// <summary>
/// Layout A: people and groups on the left, a conversation beside them. This
/// file only passes what the person did to the model, which is tested without
/// a window.
/// </summary>
public partial class MainWindow : Window
{
    private readonly ServiceLink service = ServiceLink.At(App.PipePath);
    private readonly AppModel model;
    /// <summary>Tells the service a window is open while this one is on the desktop.</summary>
    private readonly WindowOpen windowOpen;
    private readonly CancellationTokenSource closing = new();
    private Sound? sound;
    private readonly Notices notices;
    private readonly Toasts toasts = new();
    private readonly DispatcherTimer noteGoes = new() { Interval = TimeSpan.FromSeconds(4) };
    /// <summary>A look at what to tell of is under way, and whether another is wanted after it.</summary>
    private bool telling, tellAgain;
    /// <summary>The end of the conversation is in view, and is followed.</summary>
    private bool pinned = true;
    private readonly DispatcherTimer listening = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer devicesAgain = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly DispatcherTimer recoveryAgain = new() { Interval = TimeSpan.FromMilliseconds(1500) };
    /// <summary>The call's pictures are drawn about as often as they come, while it has video.</summary>
    private readonly DispatcherTimer drawing = new() { Interval = TimeSpan.FromMilliseconds(1000.0 / CallVideo.Fps) };
    private WriteableBitmap? theirs, mine;
    private DateTime theirsLast;
    /// <summary>Why the camera could not be used, for the rest of the call.</summary>
    private string? cameraTrouble;
    /// <summary>Whether the person chose to see the whole of their picture, rather than have it fill its room.</summary>
    private bool wholePicture;
    /// <summary>The shape of their newest picture, as it came.</summary>
    private (int W, int H)? theirShape;
    /// <summary>The size of this person's newest corner picture, while their camera is on.</summary>
    private (int W, int H)? mineSize;

    public MainWindow()
    {
        InitializeComponent();
        // Within the screen, whatever its size: on a small one the box written
        // in would be under the taskbar.
        var work = SystemParameters.WorkArea;
        Width = Math.Min(Width, work.Width);
        Height = Math.Min(Height, work.Height);
        model = new AppModel(service, App.Program)
        {
            SeenDevicesIn = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cardinal window"),
            HostCardsIn = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cardinal window"),
        };
        // Video calls where VP8 is here (cardinal_vpx.dll beside the window).
        model.VideoHere = Vpx.Available;
        // Small pictures in Files, drawn off this thread.
        model.MakeThumb = Thumbnails.MakeAsync;
        DataContext = model;
        SetUpShell();
        model.ChatUsages.CollectionChanged += (_, _) => ShowKeepFor();
        // What programs ask comes over the window as it comes (D105).
        model.AppQuestions.CollectionChanged += (_, _) => AskPrograms();
        ShowKeepFor();
        // Their picture's room grows with the window, so the shape it says changes with it.
        ((FrameworkElement)CallPage.Parent).SizeChanged += (_, e) => SizeVideoRoom(e.NewSize);
        windowOpen = new WindowOpen(service);
        // What an invitation did, said once, when the window is shown to say it.
        windowOpen.Told += news => Dispatcher.InvokeAsync(() => model.Tell(news));
        // Hidden in the notification area it is not open: Bluetooth set to
        // "while Cardinal is open" goes off then.
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                windowOpen.Opened();
            }
            else
            {
                windowOpen.Closed();
            }
        };
        notices = new Notices(service, toasts, System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cardinal window", "notices.json"))
        {
            Mode = id => notifyModes.GetValueOrDefault(id, "on"),
        };
        model.Refreshed += () => _ = TellAsync();
        model.HostOffered += (conversation, title) => toasts.HostOffer(conversation, title);
        // The note at the bottom says something once, then gets out of the way.
        model.PropertyChanged += (_, e) =>
        {
            // Open comes just after the words it goes with: the note's time is set again then.
            if (e.PropertyName is nameof(AppModel.Note) or nameof(AppModel.NoteCanOpen))
            {
                noteGoes.Stop();
                NoteShown.Visibility = string.IsNullOrEmpty(model.Note) ? Visibility.Collapsed : Visibility.Visible;
                // A longer sentence, such as whom an invitation was meant for, stays long enough to read,
                // and one with Open long enough to get to it and press it.
                noteGoes.Interval = TimeSpan.FromSeconds(model.NoteCanOpen ? 15 : model.Note.Length > 40 ? 9 : 4);
                noteGoes.Start();
            }
        };
        noteGoes.Tick += (_, _) =>
        {
            // Not while the pointer or the keyboard is on it: it waits for them to leave.
            if (NoteShown.IsMouseOver || NoteShown.IsKeyboardFocusWithin)
            {
                return;
            }
            noteGoes.Stop();
            NoteShown.Visibility = Visibility.Collapsed;
        };
        ToastNotificationManagerCompat.OnActivated += e =>
            Dispatcher.InvokeAsync(() => OnToast(ToastArguments.Parse(e.Argument)));
        model.CallLive += OnCallLive;
        // The service sends no news when a check of a copy comes back, so
        // Your devices is asked again while it is shown.
        devicesAgain.Tick += async (_, _) =>
        {
            // So too while this device waits to join: the power it is given shows before it signs.
            if (model.Page == Cardinal.Core.Page.Devices
                || (model.Page == Cardinal.Core.Page.Setup && model.Step == Cardinal.Core.SetupStep.Pairing))
            {
                await model.RefreshAsync();
            }
        };
        devicesAgain.Start();
        // While the five words are on show, how far the recovery has come is
        // asked again and again.
        recoveryAgain.Tick += async (_, _) => await model.PollRecoveryAsync();
        recoveryAgain.Start();
        model.AskingWhom += OnAskingWhom;
        model.Opening += OnOpening;
        listening.Tick += (_, _) => CallTrouble.Text = sound?.Trouble ?? cameraTrouble ?? "";
        drawing.Tick += (_, _) => DrawVideo();
        SetUpCallBar();
        Activated += (_, _) =>
        {
            model.Looking = true;
            _ = model.RefreshAsync();
        };
        Deactivated += (_, _) => model.Looking = false;
        model.PluggedIn = () => SystemParameters.PowerLineStatus switch
        {
            PowerLineStatus.Online => true,
            PowerLineStatus.Offline => false,
            _ => null,
        };
        Microsoft.Win32.SystemEvents.PowerModeChanged += OnPower;
        Closed += (_, _) =>
        {
            Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPower;
            closing.Cancel();
        };
        Loaded += (_, _) => Begin();
        // Copy to your devices, as on Linux.
        PreviewKeyDown += async (_, e) =>
        {
            if (e.Key == Key.C && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                e.Handled = true;
                await CopyToDevicesAsync();
            }
        };
        // Closed, it goes on in the notification area and tells of what
        // comes, as a messaging app does; Quit there ends it.
        Closing += (_, e) =>
        {
            if (!quitting)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    private bool begun, quitting;

    /// <summary>
    /// Starts looking at the service, once: when the window is first shown,
    /// or at once when Cardinal starts at login with no window.
    /// </summary>
    public async void Begin()
    {
        if (begun)
        {
            return;
        }
        begun = true;
        try
        {
            // Started here unless it already runs, and never on data
            // another version wrote: then the window says so instead.
            if (!await model.AnswersAsync())
            {
                await model.AwayAsync();
            }
            await model.RunAsync(closing.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            Log.Write($"looking at the service stopped: {e}");
            model.Say("Cardinal stopped looking at its service; start it again.");
        }
    }

    /// <summary>Says something to the person, for a few seconds.</summary>
    public void Say(string words) => model.Say(words);

    /// <summary>Puts the copy from another of the person's devices on this computer's clipboard.</summary>
    public async Task CopyHereAsync()
    {
        if (await model.ClipAsync() is { } text)
        {
            Clipboard.SetText(text.Replace("\n", Environment.NewLine));
            model.Say("Copied here.");
        }
        else
        {
            model.Say("That copy is more than ten minutes old, and gone.");
        }
    }

    /// <summary>
    /// Files from this computer, handed over by Send to: asks who to share
    /// them with, as Share with does for a file of the Cardinal folder.
    /// </summary>
    public async void ShareFromDisk(IReadOnlyList<string> files)
    {
        try
        {
            // The service may still be starting when Cardinal is started with them.
            List<(string Name, Id Id, string Category)> people = [];
            for (var i = 0; i < 30 && people.Count == 0; i++)
            {
                try
                {
                    people = await model.SharableAsync();
                }
                catch (Exception e) when (e is IOException or TimeoutException or ServiceError)
                {
                    await Task.Delay(1000);
                }
            }
            var title = files.Count == 1 ? $"Share {Path.GetFileName(files[0])}" : $"Share {files.Count} files";
            var share = new ShareWindow(title, "Share", people) { Owner = this };
            if (share.ShowDialog() == true && share.Chosen is { } who)
            {
                await model.ShareFromDiskAsync(files, who.Id, who.Name, share.Message);
            }
        }
        catch (Exception e)
        {
            Log.Write($"sharing from Send to: {e}");
            model.Say("Those files could not be shared.");
        }
    }

    /// <summary>
    /// Sends what is on this computer's clipboard to the person's other
    /// devices, unless a password manager marked it to be kept from others.
    /// </summary>
    public async Task CopyToDevicesAsync()
    {
        // What password managers mark their copies with: excluded from
        // clipboard watchers, or not for the cloud clipboard (a DWORD of 0).
        var notForOthers = Clipboard.ContainsData("ExcludeClipboardContentFromMonitorProcessing")
            || Clipboard.GetData("CanUploadToCloudClipboard") is System.IO.MemoryStream { Length: > 0 } m
                && m.ReadByte() == 0;
        if (notForOthers)
        {
            model.Say("That was copied from a password manager: it stays on this computer.");
            return;
        }
        if (!Clipboard.ContainsText())
        {
            model.Say("There is no text on the clipboard.");
            return;
        }
        await model.CopyToDevicesAsync(Clipboard.GetText());
    }

    /// <summary>Closes for good: Quit in the notification area.</summary>
    public void Quit()
    {
        quitting = true;
        Close();
    }

    /// <summary>Plugged in or unplugged: the service is told.</summary>
    private void OnPower(object? sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (e.Mode == Microsoft.Win32.PowerModes.StatusChange)
        {
            Dispatcher.BeginInvoke(async () => await model.TellConditionsAsync());
        }
    }

    private async void OnCallLive(bool live)
    {
        if (live)
        {
            try
            {
                // Nothing of theirs is shown until the person says yes, and their own camera is off.
                ResetVideoShown();
                var begun = await Sound.StartAsync(service, model.CallInGroup, model.CallHasVideo);
                if (model.CallState != "live" || sound != null)
                {
                    // The service answered late, and the call is over, or another's sound is on.
                    await begun.DisposeAsync();
                    return;
                }
                sound = begun;
                listening.Start();
                CameraIfAsked();
                if (sound.Video != null)
                {
                    sound.Video.Showing = videoShown;
                    sound.Video.TheyTake = model.CallTheyTakeVideo;
                    // In a group, the faces take the clicks, each its own.
                    FacesRoom.Visibility = sound.Video.Group ? Visibility.Visible : Visibility.Collapsed;
                    // In a group the faces are the pictures: no one avatar behind them.
                    if (sound.Video.Group)
                    {
                        TheirAvatar.Visibility = Visibility.Collapsed;
                    }
                    TheirCameraOff.Text = sound.Video.Group ? "Nobody's camera is on" : "Their camera is off";
                    TheirVideoRoom.ToolTip = sound.Video.Group ? null : "Click to see the whole picture, or to fill this again";
                    theirsLast = DateTime.MinValue;
                    drawing.Start();
                    await SayViewportAsync();
                }
            }
            catch (IOException)
            {
                // The service went; the window says so on its own.
            }
            catch (ServiceError)
            {
                // The call ended before its media began: no call is under way.
            }
            return;
        }
        listening.Stop();
        drawing.Stop();
        TheirAvatar.SetBinding(VisibilityProperty, new System.Windows.Data.Binding(nameof(Visibility)) { Source = TheirCameraOff });
        CallTrouble.Text = "";
        Mute.IsChecked = false;
        CameraButton.IsChecked = false;
        cameraTrouble = null;
        TheirVideo.Source = null;
        TheirVideo.Visibility = Visibility.Collapsed;
        TheirCameraOff.Visibility = Visibility.Visible;
        MyVideo.Source = null;
        MyVideoShown.Visibility = Visibility.Collapsed;
        Reticle.Visibility = Visibility.Collapsed;
        ClearFaces();
        ResetVideoShown();
        mineSize = null;
        wholePicture = false;
        TheirVideo.Stretch = Stretch.UniformToFill;
        theirShape = null;
        if (sound != null)
        {
            await sound.DisposeAsync();
            sound = null;
        }
    }

    private void OnSearch(object sender, TextChangedEventArgs e)
    {
        var words = Search.Text.Trim();
        PeopleList.Items.Filter = o =>
            o is Talk t && t.Name.Contains(words, StringComparison.CurrentCultureIgnoreCase);
    }

    /// <summary>A person or a group picked from the list.</summary>
    /// <summary>
    /// Tells of what is new, after each look at the service: never two
    /// looks at once, and one more if news came during one.
    /// </summary>
    private async Task TellAsync()
    {
        if (telling)
        {
            tellAgain = true;
            return;
        }
        telling = true;
        try
        {
            do
            {
                tellAgain = false;
                var open = IsActive && model.Page == CorePage.Chat && model.Current != null
                    ? Telling.IdOf(model.Current)
                    : null;
                // Groups made for a call are told of as any group, though listed under Calls.
                await notices.LookAsync(model.Identity, [.. model.Talks, .. model.Groups.Where(g => g.ForCall)], open);
                notices.Call(model.LastCall, model.LastCallName, open);
                notices.Clip(model.LastClip);
            } while (tellAgain);
        }
        catch (Exception e) when (e is IOException or ServiceError or TimeoutException)
        {
            notices.Forget();
        }
        catch (Exception e)
        {
            // Telling must not stop the window; what went wrong is kept.
            Log.Write($"telling: {e}");
            notices.Forget();
        }
        finally
        {
            telling = false;
        }
    }

    /// <summary>A notification's button, or the notification itself, pressed.</summary>
    private async void OnToast(ToastArguments args)
    {
        string? Arg(string key) => args.TryGetValue(key, out var v) ? v : null;
        if (Arg("read") is { } read)
        {
            if (model.TalkOf(read) is { } talk)
            {
                await model.MarkReadAsync(talk);
            }
            notices.Withdraw(read);
            return;
        }
        if (Arg("clip-here") != null)
        {
            await CopyHereAsync();
            return;
        }
        if (Arg("decline") is { } declined)
        {
            notices.Declined = declined;
            await model.EndCallAsync();
            return;
        }
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }
        Activate();
        if (Arg("answer") != null)
        {
            // Where answering joins a group, the window says so first, and
            // asks there about the always-on device where it must: the
            // notification only opens it, and answers nothing.
            if (!model.CallJoins)
            {
                await model.AnswerAsync();
            }
            return;
        }
        var to = Arg("callback") ?? Arg("open");
        if (to != null && model.TalkOf(to) is { } t)
        {
            if (t is Group { ForCall: true } g)
            {
                OpenCallGroup(g);
            }
            else
            {
                PeopleList.SelectedItem = t;
            }
            if (Arg("callback") != null)
            {
                await model.CallAsync();
            }
        }
    }

    /// <summary>Open beside a note of what an invitation did: the conversation with the person it names.</summary>
    private async void OnNoteOpen(object sender, RoutedEventArgs e)
    {
        var who = model.NoteOpens;
        noteGoes.Stop();
        NoteShown.Visibility = Visibility.Collapsed;
        // Someone new may not be listed yet: the list is asked again first.
        var p = model.PersonOf(who);
        if (p == null)
        {
            await model.RefreshAsync();
            p = model.PersonOf(who);
        }
        if (p == null)
        {
            return;
        }
        if (PeopleList.SelectedItem is Talk t && t.Key == p.Key && t.Id == p.Id && model.Current?.Id == p.Id)
        {
            // Already chosen in the list, as on another page: shown again.
            model.Show(CorePage.Chat, p);
            ShowContent(true);
            return;
        }
        PeopleList.SelectedItem = p;
    }

    private void OnPerson(object sender, SelectionChangedEventArgs e)
    {
        if (PeopleList.SelectedItem is Talk t && (model.Current?.Key != t.Key || model.Current?.Id != t.Id))
        {
            About.IsChecked = false;
            model.Show(CorePage.Chat, t);
            pinned = true;
            ShowContent(true);
            // Opening a conversation puts the keyboard in its field.
            Dispatcher.BeginInvoke(() => Draft.Focus(), DispatcherPriority.Loaded);
        }
    }

    private async void OnNewGroup(object sender, RoutedEventArgs e)
    {
        var at = model.Where;
        var people = await model.SharableAsync();
        if (model.Where != at)
        {
            return;
        }
        var choose = new ChooseWindow("New group", "Make group", true, people) { Owner = this };
        if (choose.ShowDialog() == true)
        {
            PeopleList.UnselectAll();
            About.IsChecked = false;
            await model.NewGroupAsync(choose.GroupName, choose.Chosen);
        }
    }

    /// <summary>One of the answers to something that waits above the list.</summary>
    private async void OnAnswerWaiting(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: Answer answer, Tag: Asking asked })
        {
            return;
        }
        if (answer.Cmd == "group-join")
        {
            PeopleList.UnselectAll();
            About.IsChecked = false;
        }
        await model.AnswerAsync(asked, answer);
    }

    /// <summary>More info on a group invitation: only Close; Join and No thanks are on the request.</summary>
    private void OnWaitingMore(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Asking asked })
        {
            new InfoWindow(asked.MoreTitle, asked.MoreInfo) { Owner = this }.ShowDialog();
        }
    }

    /// <summary>An always-on device that is new is shared with the groups ticked.</summary>
    private async void OnShareNewDevice(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NewDevice device })
        {
            await model.ShareNewDeviceAsync(device, true);
        }
    }

    /// <summary>And with none.</summary>
    private async void OnNotNowNewDevice(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NewDevice device })
        {
            await model.ShareNewDeviceAsync(device, false);
        }
    }

    /// <summary>Whether the group shown has where this person's always-on device is.</summary>
    private async void OnShareHere(object sender, RoutedEventArgs e)
    {
        if (sender is Choice box)
        {
            await model.ShareHereAsync(box.IsChecked == true);
        }
    }

    private void OnAskStartAgain(object sender, RoutedEventArgs e) => model.AskToStartAgain();

    private void OnCancelStartAgain(object sender, RoutedEventArgs e) => model.CancelStartAgain();

    private async void OnStartAgain(object sender, RoutedEventArgs e) => await model.StartAgainAsync();

    private async void OnIntroduce(object sender, RoutedEventArgs e)
    {
        if (model.Current is not Person)
        {
            return;
        }
        var at = model.Where;
        var people = await model.IntroducibleAsync();
        if (model.Where != at)
        {
            return;
        }
        var pick = new ShareWindow("Introduce to…", "Introduce", people) { Owner = this };
        if (pick.ShowDialog() == true && pick.Chosen is { } to)
        {
            await model.IntroduceAsync(to.Id, pick.Message);
        }
    }

    private static Member? MemberOf(object sender) => (sender as FrameworkElement)?.DataContext as Member;

    private async void OnAskToMeet(object sender, RoutedEventArgs e)
    {
        if (MemberOf(sender) is { } m)
        {
            await model.AskToMeetAsync(m);
        }
    }

    /// <summary>Take out of the group…: asked first, saying what it does.</summary>
    private async void OnRemoveMember(object sender, RoutedEventArgs e)
    {
        if (MemberOf(sender) is { } m && model.Current is { } g
            && new GroupChangeWindow(Succession.TakeOutTitle(m.Name, g.Name), Succession.TakeOutSays(m.Name, g.Name),
                Succession.TakeOut) { Owner = this }.ShowDialog() == true)
        {
            await model.RemoveAsync(m);
        }
    }

    /// <summary>Change role…: the roles this person may give, and what a lower one does.</summary>
    private async void OnChangeRole(object sender, RoutedEventArgs e)
    {
        if (MemberOf(sender) is { } m && model.Current is { } g)
        {
            var w = new GroupChangeWindow(Succession.RoleTitle(m.Name, g.Name), Succession.RoleAsks(m.Name, g.Name),
                Succession.Change, m.RolesOffered, m.Role) { Owner = this };
            if (w.ShowDialog() == true && w.Role is { } role)
            {
                await model.ChangeRoleAsync(m, role);
            }
        }
    }

    private async void OnGroupNote(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is GroupNote n)
        {
            await model.GroupNoteAsync(n);
        }
    }

    // ---- Calls with several people (D92 to D94) ----

    /// <summary>New group call: two or more contacts, called in the group made for a call that holds just them and this person, or in a new one.</summary>
    private async void OnNewGroupCall()
    {
        var choose = new ChooseWindow(CallGroups.NewGroupCall, "Call", false, model.Callable(), atLeast: 2) { Owner = this };
        if (choose.ShowDialog() == true && choose.Chosen.Count >= 2)
        {
            await model.StartGroupCallAsync(choose.Chosen);
        }
    }

    private async void OnAnswerSharing(object sender, RoutedEventArgs e) => await model.AnswerAsync(reach: true);

    private async void OnAnswerNotSharing(object sender, RoutedEventArgs e) => await model.AnswerAsync(reach: false);

    /// <summary>
    /// Add people, on a call: between two, pick who else, then one sheet says
    /// what happens, and on yes everyone is rung in the group made for the
    /// call; in a group, pick contacts who are not in it, say that they can
    /// read what it holds, then add them and ring them alone into its call.
    /// </summary>
    private async void OnAddToCall(object sender, RoutedEventArgs e)
    {
        var people = model.AddableToCall();
        if (model.CallGroupId == null)
        {
            if (model.CallOther is not { } other)
            {
                return;
            }
            var pick = new ChooseWindow("Add people to this call", CallGroups.AddPeople, false, people, atLeast: 1) { Owner = this };
            if (pick.ShowDialog() != true || pick.Chosen.Count == 0)
            {
                return;
            }
            var names = people.Where(p => pick.Chosen.Contains(p.Id)).Select(p => p.Name).ToList();
            if (new GroupChangeWindow(CallGroups.WidenTitle, CallGroups.WidenSays(other.Name, names), CallGroups.Widen)
                { Owner = this }.ShowDialog() == true)
            {
                await model.WidenCallAsync(pick.Chosen);
            }
            return;
        }
        var group = model.CallShown;
        var choose = new ChooseWindow($"Add people to {group}", CallGroups.AddPeople, false, people, atLeast: 1) { Owner = this };
        if (choose.ShowDialog() != true || choose.Chosen.Count == 0)
        {
            return;
        }
        var added = people.Where(p => choose.Chosen.Contains(p.Id)).Select(p => p.Name).ToList();
        if (new GroupChangeWindow(CallGroups.AddToCallTitle(group), CallGroups.AddToCallSays(added, group), CallGroups.AddAndRing)
            { Owner = this }.ShowDialog() == true)
        {
            await model.AddToGroupCallAsync(choose.Chosen);
        }
    }

    /// <summary>
    /// The call's people button: between two, Add people; on a group call,
    /// Who is in it, with Ring and Add people there.
    /// </summary>
    private void OnCallPeople(object sender, RoutedEventArgs e)
    {
        if (model.CallGroupId == null)
        {
            OnAddToCall(sender, e);
            return;
        }
        var w = new PeopleOnCallWindow(model, model.CallShown, model.RingAsync) { Owner = this };
        if (w.ShowDialog() == true && w.Adding)
        {
            OnAddToCall(sender, e);
        }
    }

    /// <summary>Make admin…: says what an admin can do, and that it is not taken back but by replacing the group.</summary>
    private async void OnMakeAdmin(object sender, RoutedEventArgs e)
    {
        if (MemberOf(sender) is { } m && model.Current is { } g
            && new GroupChangeWindow(CallGroups.MakeAdminTitle(m.Name), CallGroups.MakeAdminSays(m.Name, g.Name), CallGroups.MakeAdmin)
                { Owner = this }.ShowDialog() == true)
        {
            await model.MakeAdminAsync(m);
        }
    }

    /// <summary>Keep this group: asks for its name, the one it was made with to start with, and says it cannot be undone.</summary>
    private async void OnKeepGroup(object sender, RoutedEventArgs e)
    {
        if (model.Current is not Group g)
        {
            return;
        }
        var w = new GroupChangeWindow(CallGroups.KeepTitle, CallGroups.KeepSays, CallGroups.Keep, name: g.Stored ?? g.Name)
            { Owner = this };
        if (w.ShowDialog() == true)
        {
            await model.KeepAsync(w.Named ?? "");
        }
    }

    private static CallRow? RowOf(object sender) => (sender as FrameworkElement)?.DataContext as CallRow;

    /// <summary>A group made for a call opens as any group does: its conversation, and its files from there.</summary>
    private void OpenCallGroup(Group g)
    {
        PeopleList.UnselectAll();
        About.IsChecked = false;
        model.Show(CorePage.Chat, g);
        pinned = true;
        ShowContent(true);
        Dispatcher.BeginInvoke(() => Draft.Focus(), DispatcherPriority.Loaded);
    }

    private void OnCallRowOpen(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender)?.Group is { } g)
        {
            OpenCallGroup(g);
        }
    }

    private async void OnCallRowCall(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } r)
        {
            await model.CallAgainAsync(r);
        }
    }

    /// <summary>More, on a row under Calls: Remove from calls…, which is leaving, asked as any leaving is, in its Details.</summary>
    private void OnCallRowMore(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender)?.Group is not { } g || sender is not UIElement at)
        {
            return;
        }
        ActionMenu.Show(at, System.Windows.Controls.Primitives.PlacementMode.Bottom,
        [
            new ActionMenu.Item($"{CallGroups.RemoveFromCalls}…", async () =>
            {
                OpenCallGroup(g);
                await model.RefreshAsync();
                About.IsChecked = true;
                OnAskLeave(at, new RoutedEventArgs());
            }, Critical: true, Glyph: "\uE738"),
        ], $"More about {g.Name}");
    }

    /// <summary>Who the call is with, for its picture: a person, or the group as shown.</summary>
    private void DrawCallTalk()
    {
        CallTalk = model.Talks.FirstOrDefault(t => t.Name == model.CallName)
            ?? model.Groups.FirstOrDefault(t => t.Name == model.CallName)
            ?? (Talk?)model.People.FirstOrDefault(t => t.Name == model.CallName)
            ?? new Person(model.CallName, Id.None, true, true, 0, "") { HueFrom = model.CallName };
    }

    private async void OnAddPeople(object sender, RoutedEventArgs e)
    {
        var at = model.Where;
        var people = await model.AddableAsync();
        if (model.Where != at)
        {
            return;
        }
        var choose = new ChooseWindow("Add people", "Add people", false, people) { Owner = this };
        if (choose.ShowDialog() == true)
        {
            await model.AddPeopleAsync(choose.Chosen);
        }
    }

    private async void OnLeaveGroup(object sender, RoutedEventArgs e)
    {
        About.IsChecked = false;
        await model.LeaveGroupAsync();
    }

    private async void Send()
    {
        var text = Draft.Text;
        if (text.Trim().Length == 0 && model.AttachedLine.Length == 0)
        {
            return;
        }
        Draft.Clear();
        var of = draftOf;
        if (of != null)
        {
            drafts.Remove(of);
        }
        pinned = true;
        if (await model.SendAsync(text))
        {
            return;
        }
        // Not taken: back in its own conversation, before whatever was written there since.
        if (draftOf == of)
        {
            Draft.Text = Draft.Text.Length == 0 ? text : $"{text}{Environment.NewLine}{Draft.Text}";
            Draft.CaretIndex = Draft.Text.Length;
        }
        else if (of != null)
        {
            var since = drafts.GetValueOrDefault(of, "");
            drafts[of] = since.Length == 0 ? text : $"{text}{Environment.NewLine}{since}";
        }
    }

    private void OnSend(object sender, RoutedEventArgs e) => Send();

    private static Message? MessageOf(object sender) => (sender as FrameworkElement)?.DataContext as Message;

    private async void OnReactMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m && sender is MenuItem { Header: string text })
        {
            await model.ReactAsync(m.Id, text);
        }
    }

    private void OnReplyMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m)
        {
            model.StartReply(m);
            Draft.Focus();
        }
    }

    private void OnCopyMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m)
        {
            Clipboard.SetText(m.Text);
        }
    }

    private void OnEditMenu(object sender, RoutedEventArgs e)
    {
        if (MessageOf(sender) is { } m)
        {
            model.StartEdit(m);
            Draft.Text = m.Text;
            Draft.CaretIndex = Draft.Text.Length;
            Draft.Focus();
        }
    }

    private async void OnTakeBackMenu(object sender, RoutedEventArgs e)
    {
        // Asked first, saying what the others will see.
        if (MessageOf(sender) is { } m && model.Current is { } t
            && new GroupChangeWindow("Delete for everyone?",
                $"The message goes from your devices and from {(t is Group ? "everyone's in " + t.Name : t.Name + "'s")}. "
                + "They will see that you deleted a message.", "Delete for everyone") { Owner = this }.ShowDialog() == true)
        {
            await model.TakeBackAsync(m.Id);
        }
    }

    /// <summary>Taking one's own reaction back, or giving the same.</summary>
    private async void OnReactionChip(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is Reactions r)
        {
            await model.ReactAsync(r.MessageId, r.Mine ? "" : r.Text);
        }
    }

    private void OnAttach(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Attach a file" };
        if (dialog.ShowDialog(this) == true)
        {
            model.AddFile(dialog.FileName);
            Draft.Focus();
        }
    }

    private void OnSendNoFiles(object sender, RoutedEventArgs e) => model.SendNoFiles();

    private void OnStopDoing(object sender, RoutedEventArgs e)
    {
        if (model.Editing != null)
        {
            Draft.Clear();
        }
        model.StopDoing();
    }

    /// <summary>Enter sends; Shift+Enter starts a new line.</summary>
    private void OnDraftKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
        {
            e.Handled = true;
            Send();
        }
    }

    /// <summary>
    /// What is at the bottom of the conversation stays there when the view
    /// gets shorter or taller (the box written in growing a line, the window
    /// resized). New messages are followed only from the end, and scrolling
    /// chooses what is at the bottom.
    /// </summary>
    private void OnScrolled(object sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportHeightChange != 0)
        {
            if (pinned)
            {
                Scroller.ScrollToBottom();
            }
            else
            {
                Scroller.ScrollToVerticalOffset(Scroller.VerticalOffset - e.ViewportHeightChange);
            }
            return;
        }
        if (e.ExtentHeightChange != 0)
        {
            if (pinned)
            {
                Scroller.ScrollToBottom();
            }
            return;
        }
        pinned = Scroller.VerticalOffset >= Scroller.ScrollableHeight - 24;
    }

    private async void OnCall(object sender, RoutedEventArgs e) => await model.CallAsync();

    private async void OnAnswer(object sender, RoutedEventArgs e) => await model.AnswerAsync();

    private async void OnEndCall(object sender, RoutedEventArgs e)
    {
        // Declined here, a ring was not missed.
        if (model.LastCall?.Call is { State: "ringing" } ringing)
        {
            notices.Declined = new Id(ringing.Id).Hex;
        }
        await model.EndCallAsync();
    }

    private void OnMute(object sender, RoutedEventArgs e)
    {
        if (sound != null)
        {
            sound.Muted = Mute.IsChecked == true;
        }
        Mute.Content = Mute.IsChecked == true ? "Unmute" : "Mute";
        Mute.Tag = Mute.IsChecked == true ? "\uE74F" : "\uE720";
    }

    private void OnCamera(object sender, RoutedEventArgs e)
    {
        if (sound?.Video is { } video)
        {
            video.Camera = CameraButton.IsChecked == true;
            if (video.Camera)
            {
                cameraTrouble = null;
                // A camera turned on takes the others' video again, though it was hidden before.
                hiddenByHand = false;
            }
        }
    }

    /// <summary>
    /// Their newest picture in place, or in a group each face; this person's
    /// on the corner of the picture as drawn; and what went wrong.
    /// </summary>
    private void DrawVideo()
    {
        if (sound?.Video is not { } video)
        {
            return;
        }
        // Between two, this person's camera goes only to a side that takes video.
        video.TheyTake = model.CallTheyTakeVideo;
        var room = new Box(0, 0, TheirVideoRoom.ActualWidth, TheirVideoRoom.ActualHeight);
        Box on;
        if (video.Group)
        {
            on = DrawFaces(video) ?? room;
        }
        else
        {
            DrawTheirs(video);
            // Shown whole, their picture takes the part of the room its shape
            // fills, with the window's own background either side.
            on = wholePicture && TheirVideo.Visibility == Visibility.Visible && theirShape is { } s
                ? Faces.Contained(s.W, s.H, room.W, room.H)
                : room;
        }
        if (video.TakeMine() is { } m)
        {
            Draw(ref mine, m);
            MyVideo.Source = mine;
            mineSize = (m.Width, m.Height);
            MyVideoShown.Visibility = model.Page == CorePage.Call ? Visibility.Visible : Visibility.Collapsed;
        }
        else if (!video.Camera)
        {
            MyVideoShown.Visibility = Visibility.Collapsed;
        }
        if (mineSize is { } size)
        {
            ShowMine(size.W, size.H, video.Reticle, on);
        }
        ShowSharing(video);
        LiftNameTags(PlaceRow(room));
        if (video.TakeTrouble() is { } trouble)
        {
            CameraButton.IsChecked = false;
            cameraTrouble = trouble;
            CallTrouble.Text = sound.Trouble ?? trouble;
        }
    }

    /// <summary>Between two, their newest picture, filling the room or whole.</summary>
    private void DrawTheirs(CallVideo video)
    {
        // Their camera off, as the service says: their picture goes at once,
        // and nothing still on its way is drawn.
        if (Cameras.Off(model.CallTheirCamera))
        {
            video.TakeTheirs();
            if (TheirVideo.Source != null)
            {
                TheirVideo.Source = null;
                TheirVideo.Visibility = Visibility.Collapsed;
                TheirCameraOff.Visibility = Visibility.Visible;
            }
        }
        else if (video.TakeTheirs() is { } t)
        {
            var shape = (t.Width, t.Height);
            if (theirShape != shape)
            {
                theirShape = shape;
                if (wholePicture)
                {
                    _ = SayViewportAsync();
                }
            }
            if (!wholePicture)
            {
                // Filling the room: the middle kept, at the room's shape.
                t = Pictures.Cut(t, Crop.For(t.Width, t.Height, (int)Math.Round(TheirVideoRoom.ActualWidth),
                    (int)Math.Round(TheirVideoRoom.ActualHeight)).In(t.Width, t.Height));
            }
            Draw(ref theirs, t);
            TheirVideo.Source = theirs;
            TheirVideo.Visibility = Visibility.Visible;
            TheirCameraOff.Visibility = Visibility.Collapsed;
            theirsLast = DateTime.UtcNow;
        }
        else if (DateTime.UtcNow - theirsLast > TimeSpan.FromSeconds(2) && TheirVideo.Source != null)
        {
            // Nothing for a while: their camera went off.
            TheirVideo.Source = null;
            TheirVideo.Visibility = Visibility.Collapsed;
            TheirCameraOff.Visibility = Visibility.Visible;
        }
        // Not shown, their picture coming is said, not drawn.
        var off = !video.Showing ? Words.VideoNotShown : "Their camera is off";
        if (TheirCameraOff.Text != off)
        {
            TheirCameraOff.Text = off;
        }
    }

    /// <summary>
    /// The self-view: the corner's picture at its shape, at most a third of the
    /// picture it sits on each way, rounded, on that picture's lower right
    /// corner, and the reticle in it where there is one.
    /// </summary>
    private void ShowMine(int width, int height, Crop? reticle, Box on)
    {
        var scale = Math.Min(1, Math.Min(on.W / 3 / width, on.H / 3 / height));
        double w = Math.Max(16, Math.Round(width * scale)), h = Math.Max(9, Math.Round(height * scale));
        if (MyVideo.Width != w || MyVideo.Height != h)
        {
            MyVideo.Width = w;
            MyVideo.Height = h;
            MyVideoClip.Clip = new RectangleGeometry(new Rect(0, 0, w, h), 10, 10);
        }
        var (x, y) = Faces.SelfViewAt(on, w, h);
        var at = new Thickness(Math.Round(x), Math.Round(y), 0, 0);
        if (MyVideoShown.Margin != at)
        {
            MyVideoShown.Margin = at;
        }
        if (reticle is { } r)
        {
            Reticle.Width = Math.Max(4, w * r.Width - 2);
            Reticle.Height = Math.Max(4, h * r.Height - 2);
            Reticle.Visibility = Visibility.Visible;
        }
        else
        {
            Reticle.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>The room for their picture, as large as the page allows around the call's name and buttons.</summary>
    private void SizeVideoRoom(Size page)
    {
        // With the buttons on the picture, it takes their room too.
        TheirVideoRoom.Width = Math.Clamp(page.Width - 96, 240, 1280);
        TheirVideoRoom.Height = Math.Clamp(page.Height - (barCompact ? 190 : 300), 180, 800);
    }

    private async void OnVideoRoomSized(object sender, SizeChangedEventArgs e)
    {
        TheirVideoClip.Clip = new RectangleGeometry(new Rect(e.NewSize), 8, 8);
        await SayViewportAsync();
    }

    /// <summary>A click on their picture: the whole of it, or filling its room again.</summary>
    private async void OnWholePicture(object sender, MouseButtonEventArgs e)
    {
        // In a group, a click is a face's.
        if (sound?.Video is { Group: true })
        {
            return;
        }
        wholePicture = !wholePicture;
        TheirVideo.Stretch = wholePicture ? Stretch.Uniform : Stretch.UniformToFill;
        await SayViewportAsync();
    }

    /// <summary>
    /// Says the shape their picture is shown in: the room's, or, showing the
    /// whole picture, the picture's own, since then all of it is seen.
    /// </summary>
    private async Task SayViewportAsync()
    {
        // In a group, the shape said is the largest face's, as the faces are drawn.
        // Nor before the person says yes to seeing theirs: nothing is shown.
        if (sound?.Video is not { } video || !model.CallHasVideo || video.Group || !video.Showing)
        {
            return;
        }
        if (wholePicture && theirShape is { } s)
        {
            await video.SayViewportAsync(s.W, s.H);
        }
        else
        {
            await video.SayViewportAsync(TheirVideoRoom.ActualWidth, TheirVideoRoom.ActualHeight);
        }
    }

    private static void Draw(ref WriteableBitmap? bitmap, Picture p)
    {
        if (bitmap == null || bitmap.PixelWidth != p.Width || bitmap.PixelHeight != p.Height)
        {
            bitmap = new WriteableBitmap(p.Width, p.Height, 96, 96, PixelFormats.Bgra32, null);
        }
        bitmap.WritePixels(new Int32Rect(0, 0, p.Width, p.Height), p.Bgra, p.Width * 4, 0);
    }

    private async void OnRename(object sender, RoutedEventArgs e) => await model.RenameAsync();

    private async void OnClearName(object sender, RoutedEventArgs e) => await model.ClearNameAsync();

    /// <summary>
    /// A picture on this computer, as the picture this person sees for the one
    /// shown. `CARDINAL_UI_PICK` names one instead, for tests.
    /// </summary>
    private async void OnSetPicture(object sender, RoutedEventArgs e)
    {
        if (model.Current is not Person p)
        {
            return;
        }
        var path = Environment.GetEnvironmentVariable("CARDINAL_UI_PICK");
        if (string.IsNullOrEmpty(path))
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = $"A picture for {p.Name}",
                Filter = "Pictures|*.jpg;*.jpeg;*.png;*.gif;*.webp;*.bmp|All files|*.*",
            };
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }
            path = dialog.FileName;
        }
        await model.SetPictureAsync(p.Id, path);
    }

    private async void OnClearPicture(object sender, RoutedEventArgs e)
    {
        if (model.Current is Person p)
        {
            await model.SetPictureAsync(p.Id, "");
        }
    }

    private async void OnSaveMyName(object sender, RoutedEventArgs e) =>
        await Busy((Button)sender, [], () => model.SaveMyNameAsync());

    private async void OnMyNameKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await model.SaveMyNameAsync();
        }
    }

    private async void OnRenameDevice(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not Device d)
        {
            return;
        }
        var name = NameWindow.Ask(this, $"Rename {d.Name}", d.Name, "Rename");
        if (!string.IsNullOrWhiteSpace(name) && name.Trim() != d.Name)
        {
            await model.RenameDeviceAsync(d, name);
        }
    }

    private async void OnNamingKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await model.RenameAsync();
        }
    }

    private async void OnDirect(object sender, RoutedEventArgs e) => await model.RegardAsync("trust");

    private async void OnNetworkNo(object sender, RoutedEventArgs e) => await model.AnswerNetworkAsync(false);

    private async void OnNetworkYes(object sender, RoutedEventArgs e) => await model.AnswerNetworkAsync(true);

    private static bool Ticked(object sender) => sender is CheckBox { IsChecked: true };

    private async void OnMyNetwork(object sender, RoutedEventArgs e) => await model.AnswerNetworkAsync(Ticked(sender));

    private async void OnAskRouters(object sender, RoutedEventArgs e) =>
        await model.SetRoutersAsync(Ticked(sender), thisDevice: false);

    private async void OnThisDeviceAsks(object sender, RoutedEventArgs e) =>
        await model.SetRoutersAsync(Ticked(sender), thisDevice: true);

    private async void OnReadMarkers(object sender, RoutedEventArgs e) => await model.SetReadMarkersAsync(Ticked(sender));

    private async void OnUndoKept(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: KeptChange k })
        {
            await model.UndoKeptAsync(k);
        }
    }

    private async void OnDismissKept(object sender, RoutedEventArgs e) => await model.DismissKeptAsync();

    private async void OnKeepHistory(object sender, RoutedEventArgs e) => await model.KeepHistoryAsync(KeepDays.Text, KeptFor());

    private async void OnKeepAllHistory(object sender, RoutedEventArgs e) => await model.KeepHistoryAsync("forever", KeptFor());

    /// <summary>The space the period is for, by id; null for this device's, for every space.</summary>
    private Id? keepFor;

    /// <summary>The space chosen, as the service last counted it; null for every space, or one gone.</summary>
    private SpaceUsage? KeptFor() => model.ChatUsages.FirstOrDefault(u => u.Space == keepFor);

    /// <summary>"For: Everything, Sam, Family", one chosen, as the chats come and go.</summary>
    private void ShowKeepFor()
    {
        var shown = KeepFor.Children.OfType<RadioButton>().Select(r => r.Tag is Id i ? i : Id.None).ToList();
        var now = model.ChatUsages.Select(u => u.Space).Prepend(Id.None).ToList();
        if (KeptFor() == null)
        {
            keepFor = null;
        }
        if (!shown.SequenceEqual(now))
        {
            KeepFor.Children.Clear();
            KeepFor.Children.Add(new TextBlock { Text = "For", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 6) });
            foreach (var (space, name) in model.ChatUsages.Select(u => (u.Space, u.Name)).Prepend((Id.None, HistoryCost.EverySpace)))
            {
                var r = new RadioButton { Content = name, Tag = space, GroupName = "KeepFor", Margin = new Thickness(0, 0, 14, 6) };
                AutomationProperties.SetName(r, space.Length == 0 ? "Keep history for everything" : $"Keep history for {name}");
                r.Checked += (_, _) => keepFor = space.IsNone ? null : space;
                KeepFor.Children.Add(r);
            }
        }
        foreach (var r in KeepFor.Children.OfType<RadioButton>())
        {
            r.IsChecked = (r.Tag is Id i ? i : Id.None) == (keepFor ?? Id.None);
        }
    }

    /// <summary>Empty now cannot be undone: asked first, in place.</summary>
    private void OnEmptySpace(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: SpaceUsage u })
        {
            model.AskEmpty(u);
        }
    }

    private void OnEmptyAll(object sender, RoutedEventArgs e) => model.AskEmpty(null);

    private async void OnEmptyYes(object sender, RoutedEventArgs e) => await model.ConfirmEmptyAsync();

    private void OnEmptyCancel(object sender, RoutedEventArgs e) => model.CancelEmpty();

    private async void OnTellWhere(object sender, RoutedEventArgs e) => await model.TellWhereAsync(Ticked(sender));

    private async void OnTakeOut(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string device })
        {
            await model.TakeOutAsync(device);
        }
    }

    private async void OnHostsOnly(object sender, RoutedEventArgs e) => await model.RegardAsync("hosts-only");

    /// <summary>Host them…: which devices, the quota, and that their contacts will learn where (D87).</summary>
    private async void OnHost(object sender, RoutedEventArgs e)
    {
        if (model.Current is Person p && model.HostingNow is { } list)
        {
            await OfferHost(p.Id, p.Name, list, null);
        }
    }

    private async void OnHostChange(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Hosting h && model.HostingNow is { } list)
        {
            await OfferHost(h.Who, h.Name, list, h);
        }
    }

    private async Task OfferHost(Id who, string name, HostingList list, Hosting? standing)
    {
        var w = new HostWindow(name, list.Devices, standing) { Owner = this };
        while (w.ShowDialog() == true)
        {
            if (await model.OfferHostAsync(who, name, w.Chosen, w.Envelopes, w.RelayMb, standing != null))
            {
                return;
            }
            // What was typed will not do: asked again, as it was, with why.
            w = new HostWindow(name, list.Devices, standing, w, model.Note) { Owner = this };
        }
    }

    private async void OnHostAccept(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Hosting h)
        {
            await model.AcceptHostAsync(h);
        }
    }

    private async void OnHostDecline(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Hosting h)
        {
            await model.EndHostAsync(h);
        }
    }

    private async void OnCardAccept(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is HostCard c)
        {
            await AnswerCard(b, () => model.AcceptHostCardAsync(c), Hosting.AcceptedLine(c.Name));
        }
    }

    private async void OnCardDecline(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is HostCard c)
        {
            await AnswerCard(b, () => model.DeclineHostCardAsync(c), Hosting.Declined(c.Name));
        }
    }

    /// <summary>
    /// An answer on a card: a spinner in the button pressed, the others
    /// disabled; on failure the card stays, and a line on it says why.
    /// </summary>
    private async Task AnswerCard(Button pressed, Func<Task> work, string done)
    {
        var (buttons, trouble) = CardParts(pressed);
        if (trouble != null)
        {
            trouble.Visibility = Visibility.Collapsed;
        }
        await Busy(pressed, buttons.Where(o => o != pressed), work);
        if (model.Note != done && trouble != null && model.Note.Length > 0)
        {
            trouble.Text = Words.AsSentence(model.Note);
            trouble.Visibility = Visibility.Visible;
        }
    }

    /// <summary>More info on a hosting card: the devices, what each gives, and what they see.</summary>
    private void OnCardMore(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is HostCard c && model.HostingOfCard(c) is { } h)
        {
            new HostInfoWindow(h) { Owner = this }.ShowDialog();
        }
    }

    /// <summary>End, asked first: nothing undoes it.</summary>
    private async void OnHostEnd(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Hosting h
            && new GroupChangeWindow(h.EndTitle, h.EndSays, Hosting.End) { Owner = this }.ShowDialog() == true)
        {
            await model.EndHostAsync(h);
        }
    }

    private void OnAskRefuse(object sender, RoutedEventArgs e) => model.AskToRefuse();

    private void OnCancelRefuse(object sender, RoutedEventArgs e) => model.CancelRefuse();

    private async void OnRefuse(object sender, RoutedEventArgs e) => await model.RefuseAsync();

    private async void OnFile(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBox { SelectedItem: FileEntry f })
        {
            await model.OpenAsync(f);
        }
    }

    private async void OnFileKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is ListBox { SelectedItem: FileEntry f })
        {
            await model.OpenAsync(f);
        }
    }

    /// <summary>Opens a file in the application Windows opens such files with.</summary>
    private void OnOpening(string file)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this, $"Nothing on this computer opens {System.IO.Path.GetFileName(file)}.", "Cardinal");
        }
    }

    private void OnPicture(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Attached { Picture: { } file } })
        {
            model.OpenHere(file);
        }
    }

    /// <summary>What can be done with a file or folder.</summary>
    private void OnFileMenu(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: FileEntry f } button)
        {
            return;
        }
        var items = new List<ActionMenu.Item?>();
        void Add(string words, Action act) => items.Add(new ActionMenu.Item(words, act, $"{words.TrimEnd('…')} {f.Name}"));
        if (!f.Folder)
        {
            Add("Open", async () => await model.OpenAsync(f));
            Add("Save as…", async () =>
            {
                var dialog = new Microsoft.Win32.SaveFileDialog { FileName = f.Name };
                if (dialog.ShowDialog(this) == true)
                {
                    await model.SaveAsAsync(f, dialog.FileName);
                }
            });
        }
        if (model.Place.Shared)
        {
            Add("Save to my files", async () => await model.SaveToMineAsync(f));
        }
        Add("Share with…", async () =>
        {
            var at = model.Where;
            var people = await model.SharableAsync();
            if (model.Where != at)
            {
                return;
            }
            var share = new ShareWindow($"Share {f.Name}", "Share", people) { Owner = this };
            if (share.ShowDialog() == true && share.Chosen is { } who)
            {
                await model.ShareAsync(f, who.Id, who.Name, share.Message);
            }
        });
        if (FileHistory.OffersVersions(f, model.Place))
        {
            var path = Words.Joined(model.Path, f.Name);
            Add("Versions…", () => new VersionsWindow(model, f, path) { Owner = this }.ShowDialog());
        }
        Add("Rename", async () =>
        {
            var name = NameWindow.Ask(this, "Rename", f.Name, "Rename");
            if (name != null)
            {
                await model.RenameAsync(f, name);
            }
        });
        Add("Delete", async () =>
        {
            var detail = model.Place.With is { } with ? $"It goes for {with} too." : "It goes from all your devices.";
            var sure = MessageBox.Show(this, detail, $"Delete {f.Name}?", MessageBoxButton.OKCancel, MessageBoxImage.None, MessageBoxResult.Cancel);
            if (sure == MessageBoxResult.OK)
            {
                await model.DeleteAsync(f);
            }
        });
        ActionMenu.Show(button, System.Windows.Controls.Primitives.PlacementMode.Bottom, items, $"What to do with {f.Name}");
    }

    /// <summary>Files from outside take a copy, where the folder shown can hold them; anything else, nothing.</summary>
    private void OnFilesDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) && !model.Place.Category
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>Files dropped from Explorer or the desktop: added to the folder shown, as Add files adds them.</summary>
    private async void OnFilesDrop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths)
        {
            e.Effects = DragDropEffects.Copy;
            await model.DropAsync(paths);
        }
    }

    private async void OnAddFiles(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Multiselect = true };
        if (dialog.ShowDialog(this) == true)
        {
            await model.AddFilesAsync(dialog.FileNames);
        }
    }

    private async void OnNewFolder(object sender, RoutedEventArgs e)
    {
        var name = NameWindow.Ask(this, "New folder", "", "Make");
        if (name != null)
        {
            await model.NewFolderAsync(name);
        }
    }

    private void OnUp(object sender, RoutedEventArgs e) => model.UpFolder();

    private async void OnAddDevice(object sender, RoutedEventArgs e)
    {
        await Busy(AddDeviceButton, [DeviceCode], () => model.AddDeviceAsync(DeviceCode.Text, DeviceAt.Text, DeviceAdmin.IsChecked == true));
        DeviceCode.Clear();
        DeviceAt.Clear();
        DeviceAdmin.IsChecked = false;
    }

    private async void OnAskGuardians(object sender, RoutedEventArgs e)
    {
        var at = model.Where;
        var trusted = await model.TrustedAsync();
        var mine = await model.MyGuardiansAsync();
        if (model.Where != at)
        {
            return;
        }
        new AskGuardiansWindow(trusted, mine, model.AskGuardianAsync) { Owner = this }.ShowDialog();
        await model.RefreshAsync();
    }

    private async void OnChooseGuardians(object sender, RoutedEventArgs e)
    {
        var at = model.Where;
        var trusted = await model.TrustedAsync();
        var mine = await model.MyGuardiansAsync();
        if (model.Where != at)
        {
            return;
        }
        new ChooseGuardiansWindow(trusted, mine, model.ChooseGuardiansAsync) { Owner = this }.ShowDialog();
    }

    /// <summary>It is not me: of a recovery of this person's, or a change of their guardians.</summary>
    private async void OnNotMe(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is string fingerprint)
        {
            await model.ObjectAsync(fingerprint);
        }
    }

    private async void OnAcceptGuarding(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is GuardRequest r)
        {
            await model.AcceptGuardingAsync(r);
        }
    }

    private async void OnRecoveryInvitation(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Guarded g && await model.RecoveryInvitationAsync(g) is { } code)
        {
            new InvitationWindow("Recovery invitation", $"For {g.Name}'s new device", Guardians.InvitationSays(g.Name), code)
            { Owner = this }.ShowDialog();
        }
    }

    /// <summary>Agree… or Confirm…: the service's warning, "I understand", and the five words.</summary>
    private void OnHeed(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is GuardedRecovery { Action: { } act } r)
        {
            new HeedWindow(act, r.Who, r.Caution, model.CautionAsync,
                (understood, typed) => model.HeedAsync(act, r.Who, understood, typed, null)) { Owner = this }.ShowDialog();
        }
    }

    private void OnConfirmChange(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is GuardedChange c)
        {
            new HeedWindow(Heed.Change, c.Who, c.Caution, model.CautionAsync,
                (understood, typed) => model.HeedAsync(Heed.Change, c.Who, understood, typed, c.Fingerprint))
            { Owner = this }.ShowDialog();
        }
    }

    private void OnNever(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is GuardedRecovery r)
        {
            new NeverWindow(r.Who, r.Fingerprint, () => model.NeverAsync(r.Who, r.Fingerprint)) { Owner = this }.ShowDialog();
        }
    }

    /// <summary>A new device's recovery invitation, taken up here: whom it is for, of those this person guards.</summary>
    private async void OnAskingWhom(string code)
    {
        var guarded = await model.GuardedNamesAsync();
        new WhomWindow(guarded, who => model.AcceptForAsync(code, who)) { Owner = this }.ShowDialog();
    }

    private async void OnLost(object sender, RoutedEventArgs e) => await model.LostAsync();

    private void OnRecoverBack(object sender, RoutedEventArgs e) => model.RecoverBack();

    private async void OnRecoverStart(object sender, RoutedEventArgs e)
    {
        if (await model.StartRecoveryAsync(RecoverInvitation.Text))
        {
            RecoverInvitation.Clear();
        }
    }

    private void OnRecoverInvitationKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OnRecoverStart(sender, e);
        }
    }

    private async void OnAnotherGuardian(object sender, RoutedEventArgs e)
    {
        if (await model.AddGuardianAsync(AnotherInvitation.Text))
        {
            AnotherInvitation.Clear();
        }
    }

    private void OnGuardianHereFirst(object sender, RoutedEventArgs e) => InviteGuardianHere(first: true);

    private void OnGuardianHere(object sender, RoutedEventArgs e) => InviteGuardianHere(first: false);

    /// <summary>An invitation made on this device for a guardian beside the person.</summary>
    private async void InviteGuardianHere(bool first)
    {
        if (await model.InviteGuardianHereAsync(first) is { } code)
        {
            new InvitationWindow("For a guardian here", "For a guardian here with you", Recovery.HereSays, code)
            { Owner = this }.ShowDialog();
        }
    }

    private async void OnRecoverFinish(object sender, RoutedEventArgs e)
    {
        // What the service said last: no guardian gave the account back yet.
        var without = false;
        if (!model.RecoveryHeld)
        {
            if (new WithoutAccountWindow { Owner = this }.ShowDialog() != true)
            {
                return;
            }
            without = true;
        }
        await model.FinishRecoveryAsync(Math.Max(0, LostWhen.SelectedIndex), without);
    }

    private async void OnNewWordsWritten(object sender, RoutedEventArgs e) => await model.NewWordsWrittenAsync();

    private async void OnPairedAgain(object sender, RoutedEventArgs e) => await model.PairedAgainAsync();

    private async void OnInvite(object sender, RoutedEventArgs e) =>
        await Busy(InviteButton, [MeantFor], () => model.MakeInvitationAsync(HostsOnly.IsChecked == true, Address.Text, MeantFor.Text));

    private void OnCopy(object sender, RoutedEventArgs e) => Clipboard.SetText(model.Invitation);

    private void OnShowQr(object sender, RoutedEventArgs e)
    {
        model.ToggleQr();
        if (model.ShowingQr)
        {
            // It has no place on the page until the next layout.
            Dispatcher.BeginInvoke(() => InvitationQr.BringIntoView(), DispatcherPriority.Loaded);
        }
    }

    /// <summary>Connect: what was pasted stays until it works, and why it did not is said under it.</summary>
    private async void OnAccept(object sender, RoutedEventArgs e)
    {
        AcceptError.Visibility = Visibility.Collapsed;
        await Busy(ConnectButton, [AcceptCode], () => model.UseInvitationAsync(AcceptCode.Text));
        if (model.Page == CorePage.Add)
        {
            // One sentence, beside the field; nothing else says it.
            AcceptError.Text = Words.InvitationTrouble(model.InvitationTrouble);
            AcceptError.Visibility = Visibility.Visible;
            AcceptCode.Focus();
            return;
        }
        AcceptCode.Clear();
    }

    private async void OnFirstDevice(object sender, RoutedEventArgs e) => await model.BeginSetupAsync();

    private void OnWritten(object sender, RoutedEventArgs e) => model.WordsWritten();

    /// <summary>Finish: where the words do not match, it says so under them, and keeps them.</summary>
    private async void OnFinish(object sender, RoutedEventArgs e)
    {
        CheckError.Visibility = Visibility.Collapsed;
        var before = model.Note;
        await model.FinishSetupAsync(PersonName.Text, FirstWord.Text, SecondWord.Text);
        if (model.Page == CorePage.Setup && model.Step == SetupStep.Check && model.Note != before && model.Note.Length > 0)
        {
            CheckError.Text = Words.AsSentence(model.Note);
            CheckError.Visibility = Visibility.Visible;
        }
    }

    private async void OnJoin(object sender, RoutedEventArgs e) => await model.NameThisDeviceAsync();

    private async void OnShowCode(object sender, RoutedEventArgs e) => await model.JoinDevicesAsync();
}
