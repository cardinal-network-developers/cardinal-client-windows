using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

public enum Page { Nobody, Chat, Files, Devices, Add, Away, Setup, Call, Refused, Settings }

/// <summary>
/// The welcome page's steps: setting up, or adding this device; and, lost
/// every device, back with guardians: Recover (a guardian's invitation),
/// Reading (the five words, how far it has come, Finish), Back (the new
/// words) and PairAgain.
/// </summary>
public enum SetupStep { Start, Words, Check, Device, Pairing, Recover, Reading, Back, PairAgain }

/// <summary>
/// What is on show. It holds what the service last said and asks again when
/// the service says something changed, so it cannot drift from the service. It
/// holds no opinion of its own: the window draws this and nothing more.
/// </summary>
public sealed partial class AppModel(ServiceLink service, ServiceProgram? program = null) : INotifyPropertyChanged
{
    private Page shownPage = Page.Nobody;
    private Page page = Page.Away;
    private Talk? current;
    private string sync = "";
    private string away = "Starting Cardinal…";
    private string note = "";
    private string copies = "";
    private string path = "";
    private string invitation = "";
    private Qr? invitationQr;
    private bool showingQr;
    private string confirmRefuse = "";
    private string naming = "";
    private readonly List<string> attaching = [];
    private string attachedLine = "";
    private Message? replying;
    private Message? editing;
    private string doing = "";
    private (Id Id, string Name) named = (Id.None, "");
    private string myName = "";
    /// <summary>The person's name as last read, so a change being typed is not undone.</summary>
    private string myNameWas = "";
    private SetupStep step = SetupStep.Start;
    private string pairingCode = "";
    private int[] asked = [];
    private string callName = "";
    private string callLine = "";
    private string callState = "";
    private string callCount = "";
    private bool callInGroup;
    private string met = "";
    /// <summary>Members of a group this person asked to meet, by group and the name it shows.</summary>
    private readonly HashSet<(Id Group, string Shown)> askedToMeet = [];
    private bool looking = true;
    private Store? refused;
    private string leftTheGroup = "";
    private string refusedSays = "";
    private string startAgainAsks = "";
    private DateTime askedProgram = DateTime.MinValue;
    private bool haveAlwaysOn;
    private Network network = new();
    private Routers routers = new();
    private bool? readMarkers;

    /// <summary>How long before a service that did not stay up is asked about and started again.</summary>
    private static readonly TimeSpan AskAgainAfter = TimeSpan.FromSeconds(10);

    public event PropertyChangedEventHandler? PropertyChanged;
    /// <summary>A file is here to open in the application that opens such files.</summary>
    public event Action<string>? Opening;
    /// <summary>A call has gone live, or stopped being.</summary>
    public event Action<bool>? CallLive;

    /// <summary>The people this person talks to, most recent first.</summary>
    public ObservableCollection<Person> People { get; } = [];
    /// <summary>The groups this person is in, most recent first.</summary>
    public ObservableCollection<Group> Groups { get; } = [];
    /// <summary>People and groups together, as the list on the left shows them.</summary>
    public ObservableCollection<Talk> Talks { get; } = [];
    /// <summary>Groups offered and introductions, shown above everything until answered.</summary>
    public ObservableCollection<Asking> Waiting { get; } = [];

    /// <summary>Always-on devices that are new: the person is asked once which groups to share each with.</summary>
    public ObservableCollection<NewDevice> NewDevices { get; } = [];

    /// <summary>
    /// Where this window notes the always-on devices it has seen, a file for
    /// each person's data in this folder, so that it asks about a new one
    /// once. Without it they are noted only while the window is open.
    /// </summary>
    public string? SeenDevicesIn { get; init; }

    /// <summary>
    /// Where this window keeps the hosting cards it has seen, a file for each
    /// person's data in this folder; without it they are kept only while the
    /// window is open.
    /// </summary>
    public string? HostCardsIn { get; init; }

    /// <summary>Each hosting as a card in the conversation, as this device saw it, and whose they are.</summary>
    private List<HostCard> hostCards = [];
    private string? hostCardsWhose;

    /// <summary>An offer to host this person, new here: the conversation (as notifications name it) and what to say.</summary>
    public event Action<string, string>? HostOffered;
    private readonly Dictionary<string, HashSet<string>> seenDevices = [];
    private string whose = "";

    /// <summary>What is asked about someone just refused who still sees the always-on device's address.</summary>
    private Asking? stillSees;
    private string notSaved = "";

    /// <summary>Changes in the folder that could not be saved, where there are any.</summary>
    public string NotSaved { get => notSaved; private set => Set(ref notSaved, value); }
    /// <summary>Who is in the group shown.</summary>
    public ObservableCollection<Member> Members { get; } = [];
    public ObservableCollection<Message> Messages { get; } = [];
    public ObservableCollection<FileEntry> Files { get; } = [];
    public ObservableCollection<Device> Devices { get; } = [];
    /// <summary>Recoveries of this person's, changes of their guardians under way, and the people they guard.</summary>
    public ObservableCollection<MyRecovery> MyRecoveries { get; } = [];
    public ObservableCollection<OwnChange> OwnChanges { get; } = [];
    public ObservableCollection<GuardRequest> GuardRequests { get; } = [];
    public ObservableCollection<string> AcceptedGuarding { get; } = [];
    /// <summary>"Ana no longer needs you as a guardian", for each who chose other guardians.</summary>
    public ObservableCollection<string> NoLongerGuarding { get; } = [];
    public ObservableCollection<Guarded> Guarding { get; } = [];
    /// <summary>A recovery on this device: how far it has come, the new words, and the devices to pair again.</summary>
    public ObservableCollection<RecoveryStep> RecoverySteps { get; } = [];

    /// <summary>
    /// The group changes kept after a recovery here (D84), until dismissed:
    /// above every page, each with what Undo does.
    /// </summary>
    public ObservableCollection<KeptChange> KeptChanges { get; } = [];

    /// <summary>What each space costs on this device, on the Settings page (D85).</summary>
    public ObservableCollection<SpaceUsage> SpaceUsages { get; } = [];
    /// <summary>Storage: what each chat costs, by its name, and the rest, for Technical details.</summary>
    public ObservableCollection<SpaceUsage> ChatUsages { get; } = [];
    public ObservableCollection<SpaceUsage> OtherUsages { get; } = [];

    /// <summary>How long this device keeps history, in the service's words (`old` `keep`).</summary>
    public string KeepsHistory { get => keepsHistory; private set => Set(ref keepsHistory, value); }
    private string keepsHistory = "";

    /// <summary>What Empty now, or a new period, did.</summary>
    public string HistorySaid { get => historySaid; private set => Set(ref historySaid, value); }
    private string historySaid = "";

    /// <summary>Whether the service counts what history costs (an older one does not).</summary>
    public bool CountsHistory { get => countsHistory; private set => Set(ref countsHistory, value); }
    private bool countsHistory;
    public ObservableCollection<string> NewWords { get; } = [];
    public ObservableCollection<PairAgain> PairList { get; } = [];
    public ObservableCollection<string> SetAside { get; } = [];
    public ObservableCollection<string> RecoveryWords { get; } = [];

    public Page Page
    {
        get => page;
        private set
        {
            Set(ref page, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AskingNetwork)));
        }
    }

    /// <summary>The person or group whose conversation is shown.</summary>
    public Talk? Current
    {
        get => current;
        private set
        {
            // A person's presence comes from `contact-status` once their
            // conversation loads; until then, and for a group, the header.
            var other = value?.Key != current?.Key || value?.Id != current?.Id;
            Set(ref current, value);
            if (other || value is not Person || value is Person { Connected: true })
            {
                Presence = value?.Header ?? "";
            }
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallButton)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SideButton)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowsHosts)));
            DrawGroupState();
            DrawHosting();
        }
    }

    /// <summary>The quiet lines under a group's name: moved on, ended, held back, not posted, did not stand.</summary>
    public ObservableCollection<GroupNote> GroupNotes { get; } = [];

    /// <summary>This person's role in the group shown, as its members were last listed, by its id.</summary>
    private (Id Id, string Role) myRole = (Id.None, "");

    /// <summary>The field to write in is shown: not for a reader, nor in a group that ended here.</summary>
    public bool CanWrite { get => canWrite; private set => Set(ref canWrite, value); }
    private bool canWrite = true;

    /// <summary>In place of the field, for a reader.</summary>
    public string ReaderLine { get => readerLine; private set => Set(ref readerLine, value); }
    private string readerLine = "";

    /// <summary>Calls and leaving are for a group that goes on here, and anyone else.</summary>
    public bool CurrentOpen => Current is not Group { Open: false };

    /// <summary>Add people: for an admin of a group that goes on here.</summary>
    public bool CanAddPeople => Current is Group { Admin: true, Open: true };

    /// <summary>Beneath the members: who was taken out.</summary>
    public string TakenOutLine { get => takenOutLine; private set => Set(ref takenOutLine, value); }
    private string takenOutLine = "";

    private void DrawGroupState()
    {
        // The service says this person's role with the group (`role`); an
        // older one only among its members, as last listed.
        var role = Current is Group { Role.Length: > 0 } said ? (said.Open ? said.Role : "")
            : Current is Group g && myRole.Id == g.Id ? myRole.Role : "";
        if (Current is Group group)
        {
            Replace(GroupNotes, Succession.Notes(group, role));
        }
        else
        {
            GroupNotes.Clear();
        }
        var reader = Current is Group { Open: true } && role == "reader";
        CanWrite = CurrentOpen && !reader;
        ReaderLine = reader ? Succession.ReaderLine(Current!.Name) : "";
        Redraw(nameof(CurrentOpen));
        Redraw(nameof(CanAddPeople));
        Redraw(nameof(CanKeep));
    }

    /// <summary>Whether this person has any always-on device, as last listed.</summary>
    public bool HaveAlwaysOn
    {
        get => haveAlwaysOn;
        private set
        {
            Set(ref haveAlwaysOn, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowsHosts)));
        }
    }

    /// <summary>
    /// Whether About the person shown ends with what they are told of this
    /// person's always-on devices (D75): only where the service says it.
    /// </summary>
    public bool ShowsHosts => Current is Person p && p.ShowsHosts(HaveAlwaysOn);

    /// <summary>The network this computer is on, as the service says it (`network`, D76).</summary>
    public Network Network
    {
        get => network;
        private set
        {
            Set(ref network, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AskingNetwork)));
        }
    }

    /// <summary>
    /// "Is this your network?", quietly above the page, where the service
    /// says to ask; not on Settings, which asks it too. Unanswered is a no.
    /// </summary>
    public bool AskingNetwork => Network.Ask && Page != Page.Settings;

    /// <summary>Whether this person's devices ask routers (`router`).</summary>
    public Routers Routers { get => routers; private set => Set(ref routers, value); }

    /// <summary>Whether others see what this person has read; null where the service cannot say.</summary>
    public bool? ReadMarkersOn
    {
        get => readMarkers;
        private set
        {
            Set(ref readMarkers, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ReadMarkersSaid)));
        }
    }

    /// <summary>The service can say whether others see what this person has read, so it is shown.</summary>
    public bool ReadMarkersSaid => readMarkers != null;

    /// <summary>How the person shown met this person, in About them.</summary>
    public string Met { get => met; private set => Set(ref met, value); }
    public string CallButton => Words.CallButton(Current is Group);
    /// <summary>What opens the side of a conversation: About a person, the Members of a group.</summary>
    public string SideButton => "Details";
    public string Sync { get => sync; private set => Set(ref sync, value); }
    public string Away { get => away; private set => Set(ref away, value); }

    /// <summary>What is said of data another version wrote, while the service will not start on it.</summary>
    public string RefusedSays { get => refusedSays; private set => Set(ref refusedSays, value); }

    /// <summary>What starting again would remove, while the person is asked whether to.</summary>
    public string StartAgainAsks { get => startAgainAsks; private set => Set(ref startAgainAsks, value); }

    /// <summary>
    /// Whether starting again is offered: where this window starts the
    /// service itself, and only of data an earlier version wrote.
    /// </summary>
    public bool CanStartAgain => program != null && refused is { Earlier: true };

    /// <summary>Who has left the group shown, said beneath its members, or nothing.</summary>
    public string LeftTheGroup { get => leftTheGroup; private set => Set(ref leftTheGroup, value); }

    private string noRouteLine = "";
    private LeaveAsk? leaving;
    private LeaveStep leaveStep;

    /// <summary>
    /// Above the entry of the group shown, quietly: each member nothing
    /// connects this person with, one to a line (D89), or nothing.
    /// </summary>
    public string NoRouteLine { get => noRouteLine; private set => Set(ref noRouteLine, value); }

    /// <summary>What leaving the group shown would leave behind, while the person is asked (`group-leaving`).</summary>
    public LeaveAsk? LeavingAsk { get => leaving; private set => Set(ref leaving, value); }

    /// <summary>The step leaving is at: choosing who looks after it, the warning, or the plain question.</summary>
    public LeaveStep LeaveStep { get => leaveStep; private set => Set(ref leaveStep, value); }

    /// <summary>Groups this person left and may come back to (`groups`' `rejoin`), under Groups you left.</summary>
    public ObservableCollection<Rejoin> Rejoins { get; } = [];
    public string Note
    {
        get => note;
        private set
        {
            // Whatever is said next opens nothing, unless it is news of someone.
            NoteOpens = Id.None;
            Set(ref note, value);
        }
    }

    private Id noteOpens;

    /// <summary>
    /// Whom the note names, where it tells what an invitation did (D109,
    /// D110): the start of their identity, as the list of people gives it,
    /// so that Open beside the note opens the conversation with them.
    /// </summary>
    public Id NoteOpens
    {
        get => noteOpens;
        private set
        {
            if (noteOpens == value)
            {
                return;
            }
            Set(ref noteOpens, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NoteCanOpen)));
        }
    }

    /// <summary>Whether Open is beside the note.</summary>
    public bool NoteCanOpen => !NoteOpens.IsNone;

    /// <summary>The person listed by this id (the start of their identity), if any.</summary>
    public Person? PersonOf(Id who) => who.IsNone ? null : Talks.OfType<Person>().FirstOrDefault(p => p.Id == who);

    /// <summary>
    /// What an invitation did, as a window watching with `window` hears it,
    /// live or kept for it while no window was open (interface.md,
    /// Watching): said once, with Open, which opens the conversation with
    /// the person it names.
    /// </summary>
    public void Tell(News news)
    {
        if (news.Said is not { } said)
        {
            return;
        }
        SayAgain(said);
        NoteOpens = news switch
        {
            News.Reached r => r.Who,
            News.NewContact c => c.Who,
            _ => Id.None,
        };
    }

    /// <summary>Says something at the bottom of the window, as the model's own notes do.</summary>
    public void Say(string words) => Note = words;

    /// <summary>
    /// Says it even where the note said the same last, and has gone since:
    /// news told twice, such as reaching the same person again, is shown twice.
    /// </summary>
    private void SayAgain(string words)
    {
        Note = "";
        Note = words;
    }
    public string Copies { get => copies; private set => Set(ref copies, value); }
    public string Path { get => path; private set => Set(ref path, value); }

    private Place place = new();

    /// <summary>What the folder shown is, as the service says.</summary>
    public Place Place
    {
        get => place;
        private set
        {
            Set(ref place, value);
            var (title, note) = value.Heading(Path);
            FilesTitle = title;
            FilesNote = note;
        }
    }

    private string filesTitle = "Files";
    private string filesNote = "";
    public string FilesTitle { get => filesTitle; private set => Set(ref filesTitle, value); }
    public string FilesNote { get => filesNote; private set => Set(ref filesNote, value); }

    /// <summary>Where this window keeps what it fetched to open or to show.</summary>
    private static string Kept(string what) =>
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Cardinal", what);

    private readonly HashSet<string> fetching = [];
    /// <summary>Pictures that could not be fetched: asked for again when a conversation is next opened, not over and over.</summary>
    private readonly HashSet<string> notFetched = [];
    public string Invitation { get => invitation; private set => Set(ref invitation, value); }
    public Qr? InvitationQr { get => invitationQr; private set => Set(ref invitationQr, value); }
    /// <summary>Whether the invitation is shown as a QR code too. It waits to be asked for.</summary>
    public bool ShowingQr
    {
        get => showingQr;
        private set
        {
            Set(ref showingQr, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(QrButton)));
        }
    }
    public string QrButton => Words.QrButton(showingQr);
    public string RefuseAsks { get => confirmRefuse; private set => Set(ref confirmRefuse, value); }
    /// <summary>The files that go with the next message, said above the field.</summary>
    public string AttachedLine { get => attachedLine; private set => Set(ref attachedLine, value); }

    /// <summary>What is being answered or changed, said above the field.</summary>
    public string Doing { get => doing; private set => Set(ref doing, value); }
    public Message? Editing => editing;

    /// <summary>What the person is typing to call the one they are looking at.</summary>
    public string Naming { get => naming; set => Set(ref naming, value); }

    /// <summary>
    /// The name this person suggests for themselves, the same on all their
    /// devices (D71), as it is being typed on Your devices.
    /// </summary>
    public string MyName { get => myName; set => Set(ref myName, value); }
    public SetupStep Step { get => step; private set => Set(ref step, value); }

    /// <summary>What to call this device as it is added to the person's others (D71).</summary>
    public string DeviceName { get => deviceName; set => Set(ref deviceName, value); }
    private string deviceName = "";

    /// <summary>Where the device being added can be found, should the other not find it by itself.</summary>
    public string PairingAt { get => pairingAt; private set => Set(ref pairingAt, value); }
    private string pairingAt = "";
    public string PairingCode { get => pairingCode; private set => Set(ref pairingCode, value); }
    /// <summary>On the new device, while it joins: the power it will join at (`pairing` `power`), or nothing yet.</summary>
    public string PairingPower { get => pairingPower; private set => Set(ref pairingPower, value); }
    private string pairingPower = "";
    /// <summary>This device's Bluetooth is too old to find people nearby (`bluetooth` `too_old`).</summary>
    public bool BluetoothTooOld { get => bluetoothTooOld; private set => Set(ref bluetoothTooOld, value); }
    private bool bluetoothTooOld;
    public string FirstAsked => asked.Length == 2 ? $"Word number {asked[0] + 1}" : "";
    public string SecondAsked => asked.Length == 2 ? $"Word number {asked[1] + 1}" : "";
    public string CallName { get => callName; private set => Set(ref callName, value); }
    public string CallStanding { get => callLine; private set => Set(ref callLine, value); }
    public string CallState { get => callState; private set { Set(ref callState, value); Redraw(nameof(ShowsAnswer)); } }
    /// <summary>How many are on a group call, while it is live.</summary>
    public string CallCount { get => callCount; private set => Set(ref callCount, value); }

    /// <summary>Whether the call is a group's, whose voices come apart and are mixed.</summary>
    public bool CallInGroup
    {
        get => callInGroup;
        private set
        {
            Set(ref callInGroup, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndButton)));
        }
    }

    public string EndButton => Words.EndButton(CallInGroup);

    /// <summary>
    /// Whether this computer can do video calls (VP8 here): its calls then
    /// offer and take video as well as voice; on a group's call, every window
    /// that can show video does (basics/video.md, "Groups").
    /// </summary>
    public bool VideoHere { get; set; }

    /// <summary>
    /// Whether the call, live, can carry video: between two, the ring offered
    /// it and this computer can do it, whatever either side takes now, since
    /// either may answer again to take it (basics/video.md); in a group,
    /// wherever this computer can.
    /// </summary>
    public bool CallHasVideo { get => callHasVideo; private set => Set(ref callHasVideo, value); }
    private bool callHasVideo;

    /// <summary>
    /// Between two, whether the other side takes video now (the call's
    /// they_take; from a service without it, what the answer took): this
    /// person's camera is sent only while it does.
    /// </summary>
    public bool CallTheyTakeVideo { get => callTheyTakeVideo; private set => Set(ref callTheyTakeVideo, value); }
    private bool callTheyTakeVideo;

    /// <summary>
    /// Between two, whether the other side's camera is on, as the service
    /// says (`call`'s camera, basics/video.md "Cameras"); null from a service
    /// that does not say, or on a group's call, whose voices each say theirs.
    /// </summary>
    public bool? CallTheirCamera { get; private set; }

    /// <summary>
    /// On a group call, whose each voice heard on it is, by the voice as hex
    /// (`call`'s `voices`): only a voice whose device the service found in a
    /// member's log is named.
    /// </summary>
    public IReadOnlyDictionary<Id, CallVoice> CallVoices { get; private set; } = new Dictionary<Id, CallVoice>();

    /// <summary>Whether the service says this device's link is metered: a group's faces are then asked for small at most.</summary>
    public bool Metered { get; private set; }
    public bool Looking { get => looking; set => looking = value; }

    /// <summary>Whose service this is, as of the last look.</summary>
    public string Identity { get; private set; } = "";

    /// <summary>The service's last `call` reply: the call under way, and how the last one ended.</summary>
    public Records.CallReply? LastCall { get; private set; }

    /// <summary>The call under way's name as the window shows it: a group's as it is listed under Calls.</summary>
    public string? LastCallName { get; private set; }

    /// <summary>The last call that ended, as first seen: null until the first look.</summary>
    private Id? endedSeen;

    /// <summary>The service's last `clip` reply: the last copy on any of the person's devices.</summary>
    public Records.ClipReply? LastClip { get; private set; }

    /// <summary>The last copy on any of the person's devices, if it can still be pasted.</summary>
    public async Task<string?> ClipAsync()
    {
        try
        {
            return (await service.AskAsync(new Asks.Clip())).Text;
        }
        catch (ServiceError e)
        {
            Note = e.Message;
            return null;
        }
        catch (IOException)
        {
            Note = "Cardinal is not running";
            return null;
        }
    }

    /// <summary>Copies text to the person's other devices; what to say of it.</summary>
    public async Task CopyToDevicesAsync(string text)
    {
        try
        {
            var reply = await service.AskAsync(Asked.ClipCopy(text));
            Note = reply.Devices switch
            {
                0 => "None of your other devices is online.",
                1 => "Copied to your other device.",
                var n => $"Copied to your {n} other devices.",
            };
        }
        catch (ServiceError e)
        {
            Note = e.Message;
        }
        catch (IOException)
        {
            Note = "Cardinal is not running";
        }
    }

    /// <summary>After each look at the service that found it set up.</summary>
    public event Action? Refreshed;

    /// <summary>The conversation of this id (<see cref="Telling.IdOf"/>), if listed.</summary>
    public Talk? TalkOf(string telling) =>
        Talks.FirstOrDefault(t => Telling.IdOf(t) == telling) ?? Groups.FirstOrDefault(t => Telling.IdOf(t) == telling);

    /// <summary>Marks a conversation read, as Mark as read on a notification does.</summary>
    public async Task MarkReadAsync(Talk talk)
    {
        await Do(() => service.AskAsync(MarkRead(talk)));
        await RefreshAsync();
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    /// <summary>
    /// Makes the list hold these items, changing only what changed: a row
    /// that stays is moved, not drawn again, so the keyboard stays on it.
    /// </summary>
    private static void Replace<T>(ObservableCollection<T> list, IReadOnlyList<T> items)
    {
        // Two looks at the service may end together off the window's thread (in tests).
        lock (list)
        {
            ReplaceInPlace(list, items);
        }
    }

    private static void ReplaceInPlace<T>(ObservableCollection<T> list, IReadOnlyList<T> items)
    {
        if (list.SequenceEqual(items))
        {
            return;
        }
        var eq = EqualityComparer<T>.Default;
        for (var i = 0; i < items.Count; i++)
        {
            if (i < list.Count && eq.Equals(list[i], items[i]))
            {
                continue;
            }
            var j = -1;
            for (var k = i + 1; k < list.Count; k++)
            {
                if (eq.Equals(list[k], items[i]))
                {
                    j = k;
                    break;
                }
            }
            if (j >= 0)
            {
                list.Move(j, i);
            }
            else
            {
                list.Insert(i, items[i]);
            }
        }
        while (list.Count > items.Count)
        {
            list.RemoveAt(list.Count - 1);
        }
    }

    /// <summary>
    /// Whether this machine runs on mains power, as the window can tell, or
    /// null if it cannot.
    /// </summary>
    public Func<bool?>? PluggedIn { get; set; }

    /// <summary>
    /// Tells the service whether this machine is plugged in, which it cannot
    /// read for itself here: plugged in, it helps others, carrying calls and
    /// relaying. Said when the service starts and whenever the power changes.
    /// </summary>
    public async Task TellConditionsAsync()
    {
        if (PluggedIn?.Invoke() is not bool plugged)
        {
            return;
        }
        try
        {
            await service.AskAsync(Asked.Conditions(plugged));
        }
        catch (ServiceError)
        {
        }
        catch (IOException)
        {
        }
    }

    /// <summary>Follows the service until cancelled.</summary>
    public async Task RunAsync(CancellationToken ct)
    {
        var wasAlive = false;
        await foreach (var news in service.NewsAsync(ct))
        {
            var alive = news is not News.Gone;
            if (alive && !wasAlive)
            {
                await TellConditionsAsync();
            }
            wasAlive = alive;
            if (alive)
            {
                await RefreshAsync();
            }
            else
            {
                await AwayAsync();
            }
        }
    }

    /// <summary>Whether a service answers already, started by an earlier window.</summary>
    public async Task<bool> AnswersAsync()
    {
        HearLate();
        try
        {
            await service.AskAsync(new Asks.Hello());
            return true;
        }
        catch (ChannelTaken)
        {
            // Not this person's to start beside: the watch says why, and
            // tries again.
            return true;
        }
        catch (Exception e) when (e is IOException or System.Net.Sockets.SocketException or TimeoutException or ServiceError)
        {
            return false;
        }
    }

    /// <summary>
    /// Nothing answers. Where this window starts the service itself, the
    /// service's program is asked first what data it would start on: if
    /// another version wrote it, the person is told so in words and nothing
    /// is started or changed; otherwise the service is started. While the
    /// service this window started still runs it is only waited for, and
    /// one that did not stay up is not started again at once.
    /// </summary>
    public async Task AwayAsync()
    {
        Sync = "";
        if (Page == Page.Refused)
        {
            return;
        }
        // A channel another holds is no place to start a service beside:
        // it would only find the data held, again and again.
        if (service.Taken == null && program is { Exists: true, Running: false } && DateTime.UtcNow - askedProgram > AskAgainAfter)
        {
            askedProgram = DateTime.UtcNow;
            var store = await program.StoreAsync();
            if (store.Refused)
            {
                refused = store;
                RefusedSays = Words.Refused(store);
                StartAgainAsks = "";
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanStartAgain)));
                Page = Page.Refused;
                return;
            }
            program.Start();
        }
        Gone();
    }

    /// <summary>When the service was last seen to be away, while it is.</summary>
    public DateTime AwaySince { get; private set; } = DateTime.MaxValue;

    /// <summary>Whether the window can start the service itself (Start Cardinal).</summary>
    public bool CanStart => program is { Exists: true } && service.Taken == null && service.Late == 0;

    /// <summary>Start Cardinal, now, rather than at the next look.</summary>
    public async Task StartNowAsync()
    {
        askedProgram = DateTime.MinValue;
        AwaySince = DateTime.UtcNow;
        await AwayAsync();
    }

    /// <summary>The service is not there yet, or went.</summary>
    private void Gone()
    {
        if (Page != Page.Away)
        {
            AwaySince = DateTime.UtcNow;
        }
        if (Page != Page.Refused)
        {
            Away = service.Taken ?? "Starting Cardinal…";
            Page = Page.Away;
        }
    }

    /// <summary>Asks before starting again, saying what will be removed.</summary>
    public void AskToStartAgain()
    {
        if (CanStartAgain)
        {
            StartAgainAsks = Words.StartAgainAsks(refused!);
        }
    }

    public void CancelStartAgain() => StartAgainAsks = "";

    /// <summary>
    /// Removes Cardinal's data from this device, on the person's word, and
    /// starts the service on nothing: it opens on setup.
    /// </summary>
    public async Task StartAgainAsync()
    {
        // Only data an earlier version wrote is ever cleared from here, and
        // only once the person has been told what goes and has said yes.
        if (program == null || !CanStartAgain || StartAgainAsks.Length == 0)
        {
            return;
        }
        StartAgainAsks = "";
        if (await program.ClearAsync() is { } why)
        {
            Note = Words.SaysAlreadyRunning(why) ? Words.AlreadyRunning : why;
            return;
        }
        refused = null;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanStartAgain)));
        RefusedSays = "";
        Note = "";
        Step = SetupStep.Start;
        Away = "Starting Cardinal…";
        Page = Page.Away;
        program.Start();
    }

    /// <summary>
    /// The person stepped aside from a live call to another page: the call
    /// goes on, and "Back to call" returns to it.
    /// </summary>
    public bool CallAside { get => callAside; private set => Set(ref callAside, value); }
    private bool callAside;

    /// <summary>Back to the call stepped aside from.</summary>
    public void BackToCall()
    {
        if (CallState.Length > 0)
        {
            CallAside = false;
            Page = Page.Call;
        }
    }

    public void Show(Page next, Talk? talk = null)
    {
        if (CallState == "live" && next != Page.Call)
        {
            CallAside = true;
        }
        LeaveLook();
        shownPage = next;
        notFetched.Clear();
        Current = talk;
        FillNaming();
        Messages.Clear();
        Members.Clear();
        LeftTheGroup = "";
        NoRouteLine = "";
        StopLeaving();
        Met = "";
        RecoveredLine = "";
        UnreadableLine = "";
        RefuseAsks = "";
        StopDoing();
        SendNoFiles();
        if (next == Page.Files)
        {
            Path = "";
        }
        Page = next;
        _ = RefreshAsync();
    }

    private async Task<bool> Do(Func<Task> work)
    {
        HearLate();
        try
        {
            await work();
            return true;
        }
        catch (ServiceError e)
        {
            Note = e.Message;
        }
        catch (IOException)
        {
            Note = "Cardinal is not running";
        }
        await RefreshAsync();
        return false;
    }

    private readonly object looks = new();
    /// <summary>A look at the service is under way.</summary>
    private bool isLooking;
    /// <summary>Another is asked for meanwhile: those who wait for it.</summary>
    private TaskCompletionSource? lookAgain;
    /// <summary>The look under way, which its requests end with, and since when.</summary>
    private CancellationTokenSource look = new();
    private System.Diagnostics.Stopwatch lookFor = new();

    private bool LookIsLate => isLooking && lookFor.Elapsed >= service.Waits;

    /// <summary>
    /// Looks at the service, and draws what it says. One look at a time, so
    /// that what an older one read is never drawn over a newer one's: asked
    /// for during a look, one more follows it, however often it was asked
    /// for. Done when a look begun after this was asked is; or, where the
    /// service is late with one, then, so that whoever waits goes on: the
    /// look itself goes on waiting. Nothing a look itself waits for may
    /// wait for this.
    /// </summary>
    public Task RefreshAsync()
    {
        HearLate();
        lock (looks)
        {
            if (isLooking)
            {
                lookAgain ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                return LookIsLate ? Task.CompletedTask : UnlessLateAsync(lookAgain.Task);
            }
            isLooking = true;
            look = new CancellationTokenSource();
            lookFor = System.Diagnostics.Stopwatch.StartNew();
        }
        return UnlessLateAsync(LookInTurnAsync());
    }

    /// <summary>Done when a look is, or when it is late.</summary>
    private async Task UnlessLateAsync(Task looked)
    {
        using var done = new CancellationTokenSource();
        if (await Task.WhenAny(looked, Task.Delay(service.Waits, done.Token)) == looked)
        {
            await done.CancelAsync();
            await looked;
            return;
        }
        // What it stops on, if it does, is for the next look to say.
        _ = looked.ContinueWith(t => t.Exception, TaskScheduler.Default);
    }

    /// <summary>
    /// The person left what a look asks about: one that is late with it is
    /// let go of, with its connection, so that the next asks about what is
    /// shown now.
    /// </summary>
    private void LeaveLook()
    {
        lock (looks)
        {
            if (LookIsLate)
            {
                look.Cancel();
            }
        }
    }

    /// <summary>A request of the look under way: let go of with it.</summary>
    private Task<R> LookAskAsync<R>(Args<R> args) where R : WireRecord => service.AskAsync(args, look.Token);

    /// <summary>One look, and then the one asked for during it, if any, which nobody here waits for.</summary>
    private async Task LookInTurnAsync()
    {
        try
        {
            await LookAsync();
        }
        catch (OperationCanceledException) when (look.IsCancellationRequested)
        {
            // Left: the next look, asked for as the person left, follows.
        }
        finally
        {
            TaskCompletionSource? next;
            lock (looks)
            {
                next = lookAgain;
                lookAgain = null;
                isLooking = next != null;
                look = new CancellationTokenSource();
                lookFor = System.Diagnostics.Stopwatch.StartNew();
            }
            if (next != null)
            {
                _ = LookForAsync(next);
            }
        }
    }

    /// <summary>The look <paramref name="waiting"/> waits for.</summary>
    private async Task LookForAsync(TaskCompletionSource waiting)
    {
        try
        {
            await LookInTurnAsync();
            waiting.SetResult();
        }
        catch (Exception e)
        {
            waiting.SetException(e);
        }
    }

    /// <summary>
    /// Said while the service is late with an answer, however many; gone
    /// when it came, or its connection ended, or it was left.
    /// </summary>
    public string StillWaiting { get => stillWaiting; private set => Set(ref stillWaiting, value); }
    private string stillWaiting = "";

    private bool hearsLate;

    private void HearLate()
    {
        if (!hearsLate)
        {
            hearsLate = true;
            service.LateChanged += DrawLate;
        }
    }

    private void DrawLate()
    {
        StillWaiting = service.Late > 0 ? Words.NoAnswerYet : "";
        if (Page == Page.Away && service.Taken == null && StillWaiting.Length > 0)
        {
            // It is there: silent, not to be started.
            Away = StillWaiting;
            AwaySince = DateTime.MaxValue;
        }
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanStart)));
    }

    /// <summary>What the person is at: an answer that comes late to what they left opens nothing.</summary>
    public string Where => $"{shownPage}|{Current?.Key}:{Current?.Id}|{Path}";

    private async Task LookAsync()
    {
        try
        {
            var hello = await LookAskAsync(new Asks.Hello());
            // The interface this window was written for, the one with
            // groups made for a call (D92 to D94), offered only from 3 on,
            // or the simplified one (D102 to D113), from 4 on.
            var api = hello.Api is >= 0 and <= int.MaxValue ? (int)hello.Api : 0;
            if (api < ServiceLink.Api || api > Simplified.Api)
            {
                Away = "Cardinal on this computer is a different version.";
                Page = Page.Away;
                AwaySince = DateTime.MaxValue;
                return;
            }
            // The typed records read what a service of 0.1.27 or newer says,
            // and no older one's.
            if (!ServiceLink.NewEnough(hello.Version))
            {
                Away = Words.UpdateTheService;
                Page = Page.Away;
                // It answers: there is nothing to start in its place.
                AwaySince = DateTime.MaxValue;
                return;
            }
            var status = await LookAskAsync(new Asks.Status());
            if (status.Identity is not { } identity)
            {
                Page = Page.Setup;
                // Joining: the power the other device gives this one, said before it signs.
                PairingPower = Step == SetupStep.Pairing ? Words.JoinsAsOf(status.Pairing?.Power) : "";
                // A recovery under way on this device goes on where it was.
                if (Step == SetupStep.Start && await RecoverAsync() is { } now
                    && (now.UnderWay || now.Finished == true) && Step == SetupStep.Start)
                {
                    await LostAsync();
                }
                return;
            }
            // Back with guardians' help, the person is shown their new words
            // before anything else, though the device is theirs again already;
            // a finish makes it theirs before it answers, so the five words stay too.
            if (Page == Page.Setup && Step is SetupStep.Reading or SetupStep.Back or SetupStep.PairAgain)
            {
                return;
            }
            Sync = Words.Sync(status);
            NotSaved = Words.NotSaved(status);
            retention = status.Retention;
            Network = Network.From(status.Network);
            Api = api;
            Metered = status.Conditions.Metered;
            await LookForNewDevicesAsync(identity);
            if (Page is Page.Away or Page.Setup or Page.Refused)
            {
                Page = shownPage;
            }
            await LoadTalksAsync();
            await LoadCallAsync();
            await LoadKeptAsync();
            await LoadAppQuestionsAsync();
            switch (shownPage)
            {
                case Page.Chat when Current != null:
                    await LoadChatAsync(Current);
                    break;
                case Page.Files:
                    await LoadFilesAsync();
                    break;
                case Page.Devices or Page.Settings:
                    var now = status.Devices.Select(Device.From).ToList();
                    Replace(Devices, now);
                    var me = (await LookAskAsync(new Asks.Me())).Name;
                    if (MyName == myNameWas)
                    {
                        MyName = me;
                    }
                    myNameWas = me;
                    Copies = Words.Copies(status);
                    await LoadGuardiansAsync();
                    if (shownPage == Page.Devices)
                    {
                        break;
                    }
                    Routers = Routers.From(status.Router);
                    KeepsHistory = status.Old.Keep;
                    await LoadUsageAsync();
                    await LoadApprovalsAsync();
                    BluetoothTooOld = status.Bluetooth.TooOld == true;
                    // A service that cannot turn them off shows nothing to turn off.
                    try
                    {
                        ReadMarkersOn = (await LookAskAsync(new Asks.ReadMarkers())).On;
                    }
                    catch (ServiceError)
                    {
                        ReadMarkersOn = null;
                    }
                    break;
            }
            Identity = new Id(identity).Hex;
            Refreshed?.Invoke();
        }
        catch (IOException)
        {
            Gone();
        }
        catch (System.Net.Sockets.SocketException)
        {
            Gone();
        }
        catch (TimeoutException)
        {
            Gone();
        }
        catch (ServiceError e)
        {
            Note = e.Message;
        }
    }

    /// <summary>
    /// The group changes kept after a recovery (`recover` `kept_changes`);
    /// none from a service that has no recovery, or none to list.
    /// </summary>
    private async Task LoadKeptAsync()
    {
        // Not at every refresh: the list changes only as spaces arrive after
        // a recovery, and when the person acts on it, which draws it at once.
        var at = Environment.TickCount64;
        if (keptAskedAt is { } was && at - was < 15_000)
        {
            return;
        }
        keptAskedAt = at;
        Records.RecoverReply? now;
        try
        {
            now = await LookAskAsync(new Asks.Recover());
        }
        catch (ServiceError)
        {
            now = null;
        }
        Replace(KeptChanges, Recovery.Kept(now?.KeptChanges));
    }

    private long? keptAskedAt;

    /// <summary>Undoes one kept change: the person, as the group's owner, moves it on again.</summary>
    public async Task UndoKeptAsync(KeptChange k)
    {
        var (v, error) = await TryAsync(Asked.RecoverUndo(k.To));
        if (error != null)
        {
            Note = error;
        }
        else
        {
            Replace(KeptChanges, Recovery.Kept(v?.KeptChanges));
        }
        await RefreshAsync();
    }

    /// <summary>Dismisses the kept changes shown; one that came after stays.</summary>
    public async Task DismissKeptAsync()
    {
        var shown = KeptChanges.ToList();
        if (shown.Count == 0)
        {
            return;
        }
        var (v, error) = await TryAsync(Asked.RecoverKeptSeen(shown.Select(k => k.To)));
        if (error != null)
        {
            Note = error;
        }
        else
        {
            Replace(KeptChanges, Recovery.Kept(v?.KeptChanges));
        }
    }

    /// <summary>Each space's figures, page by page (`space-usage`); none from a service that cannot count them.</summary>
    private async Task LoadUsageAsync()
    {
        Records.SpaceUsageReply usage;
        try
        {
            // Every page, put together as they come.
            usage = await LookAskAsync(new Asks.SpaceUsage());
        }
        catch (ServiceError)
        {
            CountsHistory = false;
            SpaceUsages.Clear();
            ChatUsages.Clear();
            OtherUsages.Clear();
            return;
        }
        CountsHistory = true;
        Replace(SpaceUsages, HistoryCost.All([usage]));
        List<string> talks;
        lock (Talks)
        {
            talks = Talks.Select(t => t.Name).ToList();
        }
        var (chats, rest) = HistoryCost.ByChat(SpaceUsages, talks);
        Replace(ChatUsages, chats);
        Replace(OtherUsages, rest);
    }

    /// <summary>
    /// Keeps history for the number of days typed, or forever (`keep-old`):
    /// for one space, in place of this device's period, or where none is
    /// given, this device's, for every space not set otherwise (D85). False if
    /// it was not taken.
    /// </summary>
    public async Task<bool> KeepHistoryAsync(string typed, SpaceUsage? one = null)
    {
        if (HistoryCost.Keep(typed) is not { } keep)
        {
            HistorySaid = "Give a number of days, like 30.";
            return false;
        }
        var (v, error) = await TryAsync(Asked.KeepOld(keep, one?.Space));
        if (error != null)
        {
            HistorySaid = error;
            return false;
        }
        var kept = v?.Keep ?? "";
        if (one == null)
        {
            KeepsHistory = kept;
        }
        HistorySaid = HistoryCost.Kept(keep == "forever" ? null : kept, one?.Name);
        await RefreshAsync();
        return true;
    }

    /// <summary>
    /// Empty now cannot be undone, so it is asked first, in place: what it
    /// empties, until Yes or Cancel. Empty where nothing is asked.
    /// </summary>
    public string EmptyAsked { get => emptyAsked; private set => Set(ref emptyAsked, value); }
    private string emptyAsked = "";
    private SpaceUsage? emptying;

    /// <summary>Asks before emptying one space's history, or every space's where none is given.</summary>
    public void AskEmpty(SpaceUsage? one)
    {
        emptying = one;
        HistorySaid = "";
        EmptyAsked = HistoryCost.Asked(one?.Name);
    }

    public void CancelEmpty() => EmptyAsked = "";

    /// <summary>The person's yes to what <see cref="EmptyAsked"/> asked.</summary>
    public async Task ConfirmEmptyAsync()
    {
        if (EmptyAsked.Length == 0)
        {
            return;
        }
        EmptyAsked = "";
        await EmptyHistoryAsync(emptying);
    }

    /// <summary>Empty now, on this device: for one space, or every space where none is given (`history-empty`).</summary>
    private async Task EmptyHistoryAsync(SpaceUsage? one)
    {
        HistorySaid = "Emptying…";
        var (v, error) = await TryAsync(Asked.HistoryEmpty(one?.Space));
        HistorySaid = error ?? HistoryCost.Emptied(v!, one?.Name);
        await RefreshAsync();
    }

    private async Task LoadCallAsync()
    {
        // The clipboard shared by the person's devices (a service before 0.1.18 has none).
        try
        {
            LastClip = await LookAskAsync(new Asks.Clip());
        }
        catch (ServiceError)
        {
            LastClip = null;
        }
        LastCall = await LookAskAsync(new Asks.Call());
        var call = LastCall.Call;
        LastCallName = call?.Name;
        // A call this person made that met someone busy says so; any other
        // ending is plain to see. Not one that ended before the window looked.
        var ended = LastCall.Ended;
        var endedId = ended == null ? Id.None : new Id(ended.Id);
        var before = endedSeen;
        endedSeen = endedId;
        if (before != null && before != endedId && ended?.How == "busy")
        {
            Note = $"{ended.Name} is on another call.";
        }
        var was = CallState;
        if (call == null)
        {
            CallState = "";
            CallCount = "";
            CallHasVideo = false;
            CallTheyTakeVideo = false;
            CallTheirCamera = null;
            CallAside = false;
            NoGroupCall();
            if (Page == Page.Call)
            {
                Page = shownPage;
            }
            if (was == "live")
            {
                CallLive?.Invoke(false);
            }
            return;
        }
        var state = call.State;
        // A group made for a call is named as it is shown, here as anywhere,
        // and a group's ring is headed by who is calling, where the service says.
        var shown = await DrawGroupCallAsync(call, state);
        LastCallName = shown;
        CallName = CallHeading(call, state, shown);
        var now = CallNow.Of(call);
        // Said before the call goes live, so that its sound starts as a group's.
        CallInGroup = now.InGroup;
        // And whether it has video, so that its video starts with its sound.
        var offersVideo = VideoHere && now.OffersVideo;
        CallHasVideo = state == "live" && (CallInGroup ? VideoHere : offersVideo);
        CallTheyTakeVideo = now.TheyTakeVideo;
        CallTheirCamera = now.TheirCamera;
        CallVoices = CallVoice.OfVoices(call.Voices);
        CallState = state;
        CallStanding = now.Standing;
        CallCount = now.Count;
        // A live call stepped aside from stays aside; a ring always shows.
        if (!CallAside || state != "live")
        {
            CallAside = false;
            Page = Page.Call;
        }
        if (state == "live" && was != "live")
        {
            CallLive?.Invoke(true);
        }
    }

    /// <summary>
    /// People and groups, and what waits for an answer: groups offered first,
    /// then introductions, each as the service lists them.
    /// </summary>
    private async Task LoadTalksAsync()
    {
        var reply = await LookAskAsync(new Asks.Conversations());
        var people = reply.Conversations.Select(Person.From).ToList();
        var listed = await LookAskAsync(new Asks.Groups());
        var groups = listed.Groups.Select(Group.From).ToList();
        // Groups made for a call are shown by their people, and listed under Calls.
        var offered = listed.Offers;
        var calls = await NameCallGroupsAsync(groups, offered);
        var offers = offered.Where(o => o.ForCall != true).Select(Asking.Offer);
        var rejoins = listed.Rejoin is { } back ? back.Select(Rejoin.From).Where(r => r.Group.Length > 0).ToList() : [];
        // Someone added to a group who can see where the always-on device
        // is: the person is told, and nothing waits for their answer.
        var added = groups.Where(g => g.Reach.Added.Count > 0).Select(Asking.Added);
        var introductions = (await LookAskAsync(new Asks.Introductions())).Introductions.Select(Asking.Introduction);
        // A service that cannot host anyone says nothing of it.
        HostingList? hostingNow = null;
        try
        {
            hostingNow = HostingList.From(await LookAskAsync(new Asks.Hosting()));
        }
        catch (ServiceError)
        {
        }
        var now = Talk.Merged(people, groups.Where(g => !g.ForCall), DateTimeOffset.Now.ToUnixTimeMilliseconds());
        Replace(People, people);
        Replace(Groups, groups);
        Replace(Talks, now);
        Replace(Rejoins, rejoins);
        Replace(Calls, calls);
        Asking[] refusing = stillSees == null ? [] : [stillSees];
        // An offer to keep this person's messages is a card in its own
        // conversation only, and a notification: never here too.
        Replace(Waiting, refusing.Concat(offers).Concat(added).Concat(introductions).ToList());
        HostingNow = hostingNow;
        if (hostingNow != null)
        {
            FoldHostCards(hostingNow, now);
        }
        // An always-on device that is new is offered to the groups as they are now.
        Replace(NewDevices, NewDevices.Select(d => d with { Groups = Ticks(d, groups) }).ToList());
        if (Current != null)
        {
            // A group made for a call is open as any group is, though not among the chats.
            var all = Talk.Merged(people, groups, 0);
            var same = all.FirstOrDefault(t => t.Key == Current.Key && t.Id == Current.Id);
            // A group open here that moved on is open under its new id: the same group.
            if (same == null && Current is Group && Succession.MovedTo(groups, Current.Id) is { } moved)
            {
                same = all.FirstOrDefault(t => t.Key == "group" && t.Id == moved);
            }
            if (same == null)
            {
                Show(Page.Nobody);
            }
            else
            {
                Current = same;
                FillNaming();
            }
        }
    }

    /// <summary>
    /// The groups to tick for a device, as the service says each is shared,
    /// keeping what the person has ticked or unticked.
    /// </summary>
    private static List<GroupToTick> Ticks(NewDevice d, IEnumerable<Group> groups)
    {
        var chose = d.Groups.Where(g => g.Choice != null).ToDictionary(g => g.Id, g => g.Choice);
        return groups.Select(g => new GroupToTick(g.Id, g.Name, g.Reach)
        {
            Choice = chose.TryGetValue(g.Id, out var c) ? c : null,
        }).ToList();
    }

    private string SeenAt => System.IO.Path.Combine(
        SeenDevicesIn ?? "", "always-on-" + new string(whose.Where(char.IsAsciiLetterOrDigit).ToArray()));

    private HashSet<string>? SeenDevices()
    {
        if (seenDevices.TryGetValue(whose, out var seen))
        {
            return seen;
        }
        if (SeenDevicesIn != null && File.Exists(SeenAt))
        {
            return seenDevices[whose] = [.. File.ReadAllLines(SeenAt)];
        }
        return null;
    }

    private void NoteSeen(IEnumerable<string> keys)
    {
        var seen = seenDevices.TryGetValue(whose, out var had) ? had : seenDevices[whose] = [];
        seen.UnionWith(keys);
        if (SeenDevicesIn == null)
        {
            return;
        }
        try
        {
            Directory.CreateDirectory(SeenDevicesIn);
            File.WriteAllLines(SeenAt, seen);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not noted: the person may be asked again another day.
        }
    }

    /// <summary>
    /// Finds the always-on devices that are new since this window last
    /// looked. The service says nothing of one being new, and shares it by
    /// itself only with groups where everyone else is the person's contact
    /// (D75): the window asks once, when it is set up. A window
    /// that has never looked notes what is there and asks about none of it.
    /// With no group there is nothing to ask.
    /// </summary>
    private async Task LookForNewDevicesAsync(byte[] identity)
    {
        whose = new Id(identity).Hex;
        List<(string Name, Id Key)> now;
        try
        {
            now = NewDevice.Listed(await LookAskAsync(new Asks.RecoverySheet()));
        }
        catch (ServiceError)
        {
            // Whatever the service says against listing them, the rest is still drawn.
            return;
        }
        HaveAlwaysOn = now.Count > 0;
        var seen = SeenDevices();
        if (seen == null)
        {
            NoteSeen(now.Select(d => d.Key.Hex));
            return;
        }
        var had = NewDevices.ToDictionary(d => d.Key);
        var fresh = NewDevice.New(seen, now)
            .Select(d => had.TryGetValue(d.Key, out var was) ? was : new NewDevice(d.Name, d.Key, []));
        Replace(NewDevices, fresh.ToList());
    }

    /// <summary>
    /// The person's answer about an always-on device that was new: Share
    /// shares it with the groups ticked and stops it in a group it named
    /// itself in that they unticked; Not now changes nothing. Either way it
    /// is new no longer.
    /// </summary>
    public async Task ShareNewDeviceAsync(NewDevice device, bool share)
    {
        NoteSeen([device.Key.Hex]);
        var changes = share
            ? device.Groups.Where(g => g.Change != null).Select(g => (g.Id, g.Name, Share: g.Change!.Value)).ToList()
            : [];
        Replace(NewDevices, NewDevices.Where(d => d.Key != device.Key).ToList());
        foreach (var (id, name, to) in changes)
        {
            await Do(async () => TellIfWaiting(await service.AskAsync(Asked.GroupReach(id, to)), name));
        }
        await RefreshAsync();
    }

    /// <summary>Says, where the service answered that a yes waits for the always-on device, that it does.</summary>
    private void TellIfWaiting(Records.GroupReachReply reply, string group)
    {
        if (reply.Waiting == true)
        {
            Note = Words.WaitingForDevice(group);
        }
    }

    /// <summary>The same, of whatever an answer's request answered: a group joined says its name.</summary>
    private void TellIfWaiting(WireRecord reply, string group)
    {
        switch (reply)
        {
            case Records.GroupReachReply r:
                TellIfWaiting(r, group);
                break;
            case Records.GroupJoinReply { Waiting: true } j:
                Note = Words.WaitingForDevice(j.Name ?? group);
                break;
        }
    }

    private string GroupName(Id? id) => Groups.FirstOrDefault(g => g.Id == id)?.Name ?? "this group";

    private async Task LoadChatAsync(Talk talk)
    {
        var (key, id, name) = (talk.Key, talk.Id, talk.Name);
        var group = talk is Group;
        var reply = await LookAskAsync(new Asks.Messages(who: group ? null : id.Ref, group: group ? id.Ref : null));
        // Another was opened meanwhile: this one's are not drawn under it, nor read.
        if (!Shows(talk))
        {
            return;
        }
        var now = DateTime.Now;
        var said = reply.Messages.Select(m => Message.From(m, name, now, group)).ToList();
        said = said.Select(m => m.ReplyTo == null
            ? m
            : m with { Quote = Words.ReplyingTo(said.FirstOrDefault(o => o.Id == m.ReplyTo), name) }).ToList();
        said = said.Select(m => m.Files.Any(f => f.IsPicture)
            ? m with { Attachments = m.Files.Select(f => f.IsPicture ? f with { Picture = PictureOf(talk, f) } : f).ToList() }
            : m).ToList();
        // Hostings with them, each a card where it came.
        if (talk is Person)
        {
            said = HostCard.Among(said, HostCard.Of(hostCards, id), now);
        }
        Replace(Messages, Message.Laid(said, now));
        if (talk is Group g)
        {
            await LoadMembersAsync(g);
        }
        else
        {
            await LoadMetAsync(id);
            await LoadReachNowAsync(id, name);
        }
        if (talk.Unread > 0 && Looking && Shows(talk))
        {
            await LookAskAsync(MarkRead(talk));
        }
    }

    private async Task LoadMembersAsync(Group g)
    {
        var reply = await LookAskAsync(Asked.GroupMembers(g.Id));
        if (!Shows(g))
        {
            return;
        }
        // The service goes on listing someone who has left, and says so of
        // them. They are not among its members, and are named beneath them.
        var everyone = reply.Members.Select(Member.From).ToList();
        // Whoever was taken out when it moved on is listed too, marked, by
        // the name the others saw: named beneath, apart from who left.
        var left = everyone.Where(m => m.Left && !m.TakenOut).Select(m => m.Name).ToList();
        LeftTheGroup = left.Count > 0 ? Words.LeftTheGroup(left) : "";
        var out_ = everyone.Where(m => m.TakenOut).Select(m => m.Name).ToList();
        TakenOutLine = out_.Count > 0 ? Succession.TakenOutOf(out_) : "";
        // What this person may do about each is what their role is in it,
        // and nothing in a group that ended for them.
        var mine = !g.Open ? "" : g.Role.Length > 0 ? g.Role : everyone.FirstOrDefault(m => m.You && !m.Left)?.Role ?? "";
        myRole = (g.Id, mine);
        DrawGroupState();
        var members = everyone.Where(m => !m.Left && !m.TakenOut).Select(m => m with
        {
            Removable = false,
            CanTakeOut = Succession.MayTakeOut(mine, m.Role, m.You),
            // Make admin is its own button; Change role… offers the rest.
            CanMakeAdmin = CallGroupsHere && CallGroups.MayMakeAdmin(mine, m.Role, m.You),
            RolesOffered = m.You ? [] : WithoutAdmin(Succession.RolesOffered(mine, m.Role), m.Role,
                CallGroupsHere && CallGroups.MayMakeAdmin(mine, m.Role, m.You)),
            // Asking to meet goes through an admin, if the group introduces
            // its members and this one is to be introduced.
            Meetable = g.Introductions && m.Introduce && !m.Contact && !m.You && m.Shown != null
                && !askedToMeet.Contains((g.Id, m.Shown)),
        }).ToList();
        Replace(Members, members);
        NoRouteLine = string.Join("\n", Leaving.NoRoute(members, g.Name));
    }

    /// <summary>The roles Change role… offers where Make admin is offered beside it: the rest, or none where only the role they have is left.</summary>
    private static List<string> WithoutAdmin(List<string> roles, string theirs, bool makeAdmin)
    {
        if (!makeAdmin)
        {
            return roles;
        }
        var rest = roles.Where(r => r != "admin").ToList();
        return rest.All(r => r == theirs) ? [] : rest;
    }

    /// <summary>How this person met the one shown, as the service remembers it.</summary>
    private async Task LoadMetAsync(Id id)
    {
        var reply = await LookAskAsync(new Asks.Contacts());
        if (Current is not Person p || p.Id != id)
        {
            return;
        }
        var them = reply.Contacts.FirstOrDefault(c => id.Is(c.Identity));
        Met = Words.MetOf(them?.Met);
        // Their guardians gave them back who they are: said quietly, in the
        // service's words, under their name.
        RecoveredLine = Guardians.RecoveredOf(Current?.Name ?? "", them);
        // Their device speaks a Cardinal this one cannot read: the service's
        // sentence, plainly, until they sync.
        UnreadableLine = Words.UnreadableOf(them?.Unreadable);
    }

    /// <summary>Whether the person shown can be reached now, and whether this device keeps in touch with them (D86).</summary>
    private async Task LoadReachNowAsync(Id id, string name)
    {
        try
        {
            var status = await LookAskAsync(Asked.ContactStatus(id));
            if (Current is not Person p || p.Id != id)
            {
                return;
            }
            ReachNowLine = ReachNow.Line(status);
            NeighbourLine = ReachNow.Neighbour(status, name);
            Presence = ReachNow.Presence(status, Current is Person { Connected: true }, DateTime.Now);
        }
        catch (ServiceError)
        {
            ReachNowLine = "";
            NeighbourLine = "";
            Presence = Current?.Header ?? "";
        }
    }

    /// <summary>
    /// Under the name at the top of a conversation: Online, Connecting…,
    /// Last seen 10:42 or Not connected for a person, and how many for a group.
    /// </summary>
    public string Presence { get => presence; private set => Set(ref presence, value); }
    private string presence = "";

    /// <summary>Under "How your devices reach them": Reachable now, Looking for them now, Last seen….</summary>
    public string ReachNowLine { get => reachNowLine; private set => Set(ref reachNowLine, value); }
    private string reachNowLine = "";

    /// <summary>That this device keeps in touch with them, as a neighbour, where it does.</summary>
    public string NeighbourLine { get => neighbourLine; private set => Set(ref neighbourLine, value); }
    private string neighbourLine = "";

    // ---- Hosting a trusted contact (D87) ----

    private HostingList? hostingNow;

    /// <summary>Whom this person hosts and who hosts them, as last listed; none from a service that cannot say.</summary>
    public HostingList? HostingNow
    {
        get => hostingNow;
        private set
        {
            Set(ref hostingNow, value);
            DrawHosting();
        }
    }

    /// <summary>On the page of the person shown: hosting them, or being hosted by them.</summary>
    public ObservableCollection<Hosting> HostingOfCurrent { get; } = [];

    /// <summary>In Settings: every hosting that stands, either way.</summary>
    public ObservableCollection<Hosting> Hostings { get; } = [];

    /// <summary>The Hosting part of About a person: a trusted contact, or one a hosting stands with.</summary>
    public bool ShowsHosting { get => showsHosting; private set => Set(ref showsHosting, value); }
    private bool showsHosting;

    /// <summary>Host them…: shown for a trusted contact this person does not host yet.</summary>
    public bool OffersHost { get => offersHost; private set => Set(ref offersHost, value); }
    private bool offersHost;

    /// <summary>Whether one of this person's devices can host someone now; greyed otherwise.</summary>
    public bool CanHost { get => canHost; private set => Set(ref canHost, value); }
    private bool canHost;

    public string HostButtonLine { get => hostButtonLine; private set => Set(ref hostButtonLine, value); }
    private string hostButtonLine = "";

    /// <summary>Under it: why none can host, in the service's words; or that their contacts will learn where.</summary>
    public string HostUnder { get => hostUnder; private set => Set(ref hostUnder, value); }
    private string hostUnder = "";

    /// <summary>Settings shows Hosting only where the service can say.</summary>
    public bool ShowsHostingList { get => showsHostingList; private set => Set(ref showsHostingList, value); }
    private bool showsHostingList;

    /// <summary>Under the list: the devices that can host someone now, or why none can.</summary>
    public string HostingCanLine { get => hostingCanLine; private set => Set(ref hostingCanLine, value); }
    private string hostingCanLine = "";

    /// <summary>In Settings, where nothing stands.</summary>
    public string HostingNone { get => hostingNone; private set => Set(ref hostingNone, value); }
    private string hostingNone = "";

    private void DrawHosting()
    {
        var list = hostingNow;
        ShowsHostingList = list != null;
        Replace(Hostings, list?.All ?? []);
        HostingNone = list is { All.Count: 0 } ? Hosting.NoneHosted : "";
        HostingCanLine = list?.CanLineFor(Devices.FirstOrDefault(d => d.This)?.Name) ?? "";
        if (list == null || Current is not Person p)
        {
            ShowsHosting = false;
            OffersHost = false;
            Replace(HostingOfCurrent, []);
            return;
        }
        var mine = list.Hosts(p.Id);
        var theirs = list.HostedBy(p.Id);
        Replace(HostingOfCurrent, new[] { theirs, mine }.OfType<Hosting>().ToList());
        ShowsHosting = p.Trusted || mine != null || theirs != null;
        OffersHost = p.Trusted && mine == null;
        CanHost = list.Devices.Count > 0;
        HostButtonLine = Hosting.HostButton(p.Name);
        HostUnder = CanHost ? Hosting.Tells(p.Name) : list.Cannot;
    }

    /// <summary>
    /// Offers to host someone on the devices chosen, with the quota typed;
    /// or, where it stands, adds devices and sets the quota. False, with
    /// why, where what was typed will not do.
    /// </summary>
    public async Task<bool> OfferHostAsync(Id who, string name, IReadOnlyList<string> devices, string envelopes, string relayMb, bool changing)
    {
        if (Hosting.Typed(envelopes) is not { } n || Hosting.Typed(relayMb) is not { } mb)
        {
            Note = Hosting.Numbers;
            return false;
        }
        if (devices.Count == 0)
        {
            Note = Hosting.PickOne;
            return false;
        }
        var request = Asked.HostOffer(who, devices, n, mb);
        var done = await Do(async () =>
        {
            var reply = await service.AskAsync(request);
            var said = reply.Devices;
            var sees = reply.Sees;
            // What the person offered is told the devices see.
            Note = sees.Length > 0 ? $"{Hosting.Offered(name, said, changing)} {Hosting.OfferedSees(name, sees)}"
                : Hosting.Offered(name, said, changing);
        });
        await RefreshAsync();
        return done;
    }

    private string? HostCardsFile() => HostCardsIn == null || hostCardsWhose == null ? null
        : System.IO.Path.Combine(HostCardsIn, "host-cards-" + new string(hostCardsWhose.Where(char.IsAsciiLetterOrDigit).ToArray()) + ".json");

    private void KeepHostCards()
    {
        if (HostCardsFile() is not { } at)
        {
            return;
        }
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(at)!);
            File.WriteAllText(at, HostCard.Write(hostCards));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Folds what `hosting` lists into the cards, kept; an offer to this person new here is told of.</summary>
    private void FoldHostCards(HostingList list, IReadOnlyList<Talk> talks)
    {
        if (hostCardsWhose != whose)
        {
            hostCardsWhose = whose;
            hostCards = HostCardsFile() is { } at && File.Exists(at) ? HostCard.Read(File.ReadAllText(at)) : [];
        }
        // Where the service says when and where each came (0.1.24), its word
        // places every card, the same on every device; before, what this device saw.
        var (cards, fresh) = list.Timed
            ? HostCard.FromService(list) is var said
                ? (said, said.Where(c => !c.Mine && c.State == CardState.Offered
                    && !hostCards.Any(k => k.Is(c.Who) && !k.Mine && k.At == c.At)).ToList())
                : default
            : HostCard.Fold(hostCards, list, DateTimeOffset.Now.ToUnixTimeMilliseconds());
        if (!cards.SequenceEqual(hostCards))
        {
            hostCards = cards;
            KeepHostCards();
        }
        foreach (var offer in fresh)
        {
            if (talks.FirstOrDefault(t => t is Person && offer.Is(t.Id)) is { } t)
            {
                HostOffered?.Invoke(Telling.IdOf(t), HostCard.Told(offer.Name, offer.Mail));
            }
        }
    }

    /// <summary>Accept on a card: as on the page about the person.</summary>
    public Task AcceptHostCardAsync(HostCard c) => HostingNow?.All.FirstOrDefault(h => !h.Mine && h.Is(c.Who)) is { } h
        ? AcceptHostAsync(h) : RefreshAsync();

    /// <summary>Decline on a card.</summary>
    public Task DeclineHostCardAsync(HostCard c) => HostingNow?.All.FirstOrDefault(h => !h.Mine && h.Is(c.Who)) is { } h
        ? EndHostAsync(h) : RefreshAsync();

    /// <summary>The hosting a card shows, while it stands: what More info says.</summary>
    public Hosting? HostingOfCard(HostCard c) => HostingNow?.All.FirstOrDefault(h => h.Mine == c.Mine && h.Is(c.Who));

    /// <summary>This person says yes to a contact's offer to host them.</summary>
    public async Task AcceptHostAsync(Hosting h)
    {
        if (await Do(() => service.AskAsync(Asked.HostAccept(h.Who))))
        {
            Note = Hosting.AcceptedLine(h.Name);
        }
        await RefreshAsync();
    }

    /// <summary>Ends a hosting either way, or declines an offer; nothing undoes it.</summary>
    public async Task EndHostAsync(Hosting h)
    {
        // So that its card says who ended it.
        hostCards = hostCards.Select(c => c.Stands && c.Is(h.Who) ? c with { EndedHere = true } : c).ToList();
        KeepHostCards();
        if (await Do(() => service.AskAsync(Asked.HostEnd(h.Who))))
        {
            Note = h.IsOffer ? Hosting.Declined(h.Name) : Hosting.Ended(h.Name);
        }
        await RefreshAsync();
    }

    /// <summary>Under the name of someone whose device this one cannot read, as the service says it (`unreadable`).</summary>
    public string UnreadableLine { get => unreadableLine; private set => Set(ref unreadableLine, value); }
    private string unreadableLine = "";

    /// <summary>Under the name of someone their guardians recovered, as the service says it (`recovered`).</summary>
    public string RecoveredLine { get => recoveredLine; private set => Set(ref recoveredLine, value); }
    private string recoveredLine = "";

    private async Task LoadFilesAsync()
    {
        var folder = Path;
        var reply = await LookAskAsync(new Asks.Files(path: folder));
        // Another folder was opened meanwhile, and is asked for: this one's
        // files are not drawn in it, where what is done to one would be done
        // to its namesake there.
        if (folder != Path)
        {
            return;
        }
        var now = DateTime.Now;
        Replace(Files, reply.Files.Select(f => WithThumb(folder, FileEntry.From(f, now))).ToList());
        Place = Place.From(reply.Place);
        // Two devices changed a file apart: both versions are kept, and said.
        try
        {
            var conflicts = await LookAskAsync(new Asks.Conflicts());
            TwoVersions = Words.TwoVersions(conflicts.Conflicts.Count);
        }
        catch (ServiceError)
        {
            TwoVersions = "";
        }
    }

    /// <summary>How this device keeps the person's files, as the service says (`status`'s retention).</summary>
    private string retention = "";

    /// <summary>
    /// Draws a picture or a PDF small, from `from` into `to` at most `size`
    /// pixels on its longer side, off the window's thread; false where it
    /// cannot be read. The window gives it, as drawing is Windows' own; with
    /// none, Files shows no small pictures.
    /// </summary>
    public Func<string, bool, string, int, Task<bool>>? MakeThumb { get; set; }

    private readonly Queue<(string Folder, string Name, string Path, string To)> thumbsToMake = new();
    private readonly HashSet<string> thumbsAsked = [];
    private bool makingThumbs;

    /// <summary>
    /// The file, with its small picture where one is made already; where one
    /// should be and is not, it is asked for, and the row is drawn again
    /// when it comes.
    /// </summary>
    private FileEntry WithThumb(string folder, FileEntry f)
    {
        if (MakeThumb == null || !Thumbs.Drawn(f, retention))
        {
            return f;
        }
        var path = Words.Joined(folder, f.Name);
        var to = System.IO.Path.Combine(Kept("thumbs"), Thumbs.FileName(path, f));
        if (File.Exists(to))
        {
            return f with { Thumb = to };
        }
        if (thumbsAsked.Add(to))
        {
            thumbsToMake.Enqueue((folder, f.Name, path, to));
            _ = MakeThumbsAsync();
        }
        return f;
    }

    /// <summary>
    /// Makes the small pictures asked for, one at a time: a copy of the file
    /// is saved out of Cardinal, drawn small off the window's thread, and let go.
    /// </summary>
    private async Task MakeThumbsAsync()
    {
        if (makingThumbs || MakeThumb is not { } make)
        {
            return;
        }
        makingThumbs = true;
        try
        {
            while (thumbsToMake.TryDequeue(out var job))
            {
                var from = System.IO.Path.Combine(Kept("thumbs-from"), LocalFile.Name(job.Name));
                var made = false;
                try
                {
                    Directory.CreateDirectory(Kept("thumbs"));
                    Directory.CreateDirectory(Kept("thumbs-from"));
                    await service.AskAsync(Asked.Save(job.Path, from));
                    made = await make(from, Thumbs.IsPdf(job.Name), job.To, Thumbs.Size);
                }
                catch (Exception e) when (e is ServiceError or IOException or UnauthorizedAccessException)
                {
                }
                finally
                {
                    try
                    {
                        File.Delete(from);
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                    {
                    }
                }
                // Still shown: its row gets its picture.
                if (made && File.Exists(job.To) && job.Folder == Path)
                {
                    lock (Files)
                    {
                        for (var i = 0; i < Files.Count; i++)
                        {
                            if (Files[i].Name == job.Name && Files[i].Thumb == null
                                && Thumbs.FileName(job.Path, Files[i]) == System.IO.Path.GetFileName(job.To))
                            {
                                Files[i] = Files[i] with { Thumb = job.To };
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            makingThumbs = false;
        }
    }

    /// <summary>On Files: how many files have two versions, if any.</summary>
    public string TwoVersions { get => twoVersions; private set => Set(ref twoVersions, value); }
    private string twoVersions = "";

    /// <summary>
    /// A picture that came with a message, as a file here once fetched; until
    /// then nothing, and the conversation is drawn again when it comes.
    /// </summary>
    private string? PictureOf(Talk talk, Attached a)
    {
        var dir = Kept("pictures");
        var here = System.IO.Path.Combine(dir, $"{talk.Id}-{a.MessageId}-{a.Index}-{LocalFile.Name(a.Name)}");
        if (File.Exists(here))
        {
            return here;
        }
        if (!notFetched.Contains(here) && fetching.Add(here))
        {
            Directory.CreateDirectory(dir);
            _ = FetchPictureAsync(Asked.SaveAttachment(talk, a.MessageId, a.Index, here), here);
        }
        return null;
    }

    /// <summary>Fetches a picture, then draws the conversation again, on the thread that asked.</summary>
    private async Task FetchPictureAsync(Asks.SaveAttachment request, string here)
    {
        try
        {
            await service.AskAsync(request);
        }
        catch (Exception e) when (e is ServiceError or IOException)
        {
        }
        fetching.Remove(here);
        if (!File.Exists(here))
        {
            notFetched.Add(here);
            return;
        }
        await RefreshAsync();
    }

    /// <summary>Goes into a folder, or opens a file in the application that opens it.</summary>
    public async Task OpenAsync(FileEntry entry)
    {
        if (entry.Folder)
        {
            Path = Words.Joined(Path, entry.Name);
            LeaveLook();
            await RefreshAsync();
            return;
        }
        var dir = System.IO.Path.Combine(Kept("open"), DateTime.Now.Ticks.ToString());
        Directory.CreateDirectory(dir);
        var here = System.IO.Path.Combine(dir, LocalFile.Name(entry.Name));
        var at = Where;
        if (await Do(() => service.AskAsync(Asked.Save(Words.Joined(Path, entry.Name), here))) && Where == at)
        {
            Opening?.Invoke(here);
        }
    }

    /// <summary>Opens a file already here, such as a picture in a conversation.</summary>
    public void OpenHere(string file) => Opening?.Invoke(file);

    public void OpenFolder(FileEntry entry) => _ = OpenAsync(entry);

    /// <summary>Saves a copy at `to` on this computer.</summary>
    public async Task SaveAsAsync(FileEntry entry, string to)
    {
        if (await Do(() => service.AskAsync(Asked.Save(Words.Joined(Path, entry.Name), to))))
        {
            Note = $"Saved {System.IO.Path.GetFileName(to)}";
        }
    }

    public async Task SaveToMineAsync(FileEntry entry)
    {
        if (await Do(() => service.AskAsync(Asked.CopyToMine(Words.Joined(Path, entry.Name)))))
        {
            Note = "Saved to your files";
        }
    }

    /// <summary>Who a file can be shared with: name, id and category.</summary>
    public async Task<List<(string Name, Id Id, string Category)>> SharableAsync()
    {
        var reply = await service.AskAsync(new Asks.Contacts());
        return reply.Contacts
            .Where(c => !c.Refused)
            .Select(c => (c.Name, new Id(c.Identity), c.Category))
            .OrderBy(c => c.Item3).ThenBy(c => c.Item1, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>Puts a file in the folder shared with someone, with a message if one is written.</summary>
    public async Task ShareAsync(FileEntry entry, Id who, string name, string text)
    {
        if (await Do(() => service.AskAsync(Asked.Share(who, Words.Joined(Path, entry.Name), text.Trim()))))
        {
            Note = $"Shared with {name}";
        }
        await RefreshAsync();
    }

    public async Task RenameAsync(FileEntry entry, string to)
    {
        if (!string.IsNullOrWhiteSpace(to) && to.Trim() != entry.Name)
        {
            await Do(() => service.AskAsync(Asked.Move(Words.Joined(Path, entry.Name), Words.Joined(Path, to.Trim()))));
        }
        await RefreshAsync();
    }

    public async Task DeleteAsync(FileEntry entry)
    {
        await Do(() => service.AskAsync(Asked.Remove(Words.Joined(Path, entry.Name))));
        await RefreshAsync();
    }

    /// <summary>
    /// A file's versions, the newest first, as `history` lists them, in any
    /// folder of the one folder; or why not, in words.
    /// </summary>
    public async Task<(List<FileVersion> Versions, string? Error)> VersionsAsync(string path)
    {
        try
        {
            var reply = await service.AskAsync(Asked.History(path));
            var all = reply.Versions.Select(FileVersion.From);
            return (FileHistory.Shown(all), null);
        }
        catch (ServiceError e)
        {
            return ([], e.Message);
        }
        catch (IOException)
        {
            return ([], "Cardinal is not running");
        }
    }

    /// <summary>
    /// Opens an earlier version without bringing it back: `save` with its
    /// `version` copies it out under the file's own name, and nothing in the
    /// folder changes. Each time into a folder of its own, as a file opened
    /// is: `save` will not write over a copy opened before (one that may be
    /// open still, or changed), which stays in the temporary folder.
    /// </summary>
    public async Task OpenVersionAsync(string path, string name, long version)
    {
        var here = FileHistory.VersionFile(System.IO.Path.Combine(Kept("open"), DateTime.Now.Ticks.ToString()), path, version, name);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(here)!);
        var at = Where;
        if (await Do(() => service.AskAsync(Asked.Save(path, here, version))) && Where == at)
        {
            Opening?.Invoke(here);
        }
    }

    /// <summary>Brings an earlier version back; the one there now is kept among the versions.</summary>
    public async Task<bool> RestoreVersionAsync(string path, long version)
    {
        var ok = await Do(() => service.AskAsync(Asked.Restore(path, version)));
        if (ok)
        {
            Note = "Restored";
        }
        await RefreshAsync();
        return ok;
    }

    /// <summary>
    /// What was deleted from the folder shown, the most recent first, as
    /// `deleted` lists it (hidden names left out, as the service leaves
    /// them); or why not, in words.
    /// </summary>
    public async Task<(List<DeletedFile> Files, string? Error)> DeletedAsync(string folder)
    {
        try
        {
            var reply = await service.AskAsync(Asked.Deleted(folder));
            return (reply.Files.Select(DeletedFile.From).ToList(), null);
        }
        catch (ServiceError e)
        {
            return ([], e.Message);
        }
        catch (IOException)
        {
            return ([], "Cardinal is not running");
        }
    }

    /// <summary>
    /// Brings back something deleted from `folder`: by its name, and by its
    /// id where more than one of that name was deleted there. Beside another
    /// of its name it comes back under another, and the note says where.
    /// </summary>
    public async Task<bool> UndeleteAsync(string folder, DeletedFile d, IReadOnlyList<DeletedFile> listed)
    {
        var path = Words.Joined(folder, d.Name);
        var request = Asked.Undelete(path, FileHistory.NeedsId(listed, d.Name) ? d.Id : null);
        Records.UndeleteReply? reply = null;
        var ok = await Do(async () => reply = await service.AskAsync(request));
        if (ok)
        {
            Note = FileHistory.UndeletedNote(d.Name, reply?.Path ?? path);
        }
        await RefreshAsync();
        return ok;
    }

    public async Task NewFolderAsync(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            await Do(() => service.AskAsync(Asked.Mkdir(Words.Joined(Path, name.Trim()))));
        }
        await RefreshAsync();
    }

    /// <summary>The path of the folder shared with someone, as the service lists each category's folders.</summary>
    public async Task<string?> SharedFolderAsync(Id who)
    {
        var top = await service.AskAsync(new Asks.Files(path: ""));
        foreach (var c in top.Files.Where(f => f.Category ?? false))
        {
            var category = c.Name;
            var inside = await service.AskAsync(new Asks.Files(path: category));
            var theirs = inside.Files.FirstOrDefault(f => f.Who is { } w && who.Is(w));
            if (theirs != null)
            {
                return Words.Joined(category, theirs.Name);
            }
        }
        return null;
    }

    /// <summary>
    /// Shares files from this computer's disk (from Send to) with someone.
    /// With a message they go in it, which also puts them in the folder
    /// shared with them; without one they are copied into that folder, and
    /// the conversation shows nothing. A folder is always copied in.
    /// </summary>
    public async Task ShareFromDiskAsync(IReadOnlyList<string> given, Id who, string name, string text)
    {
        text = text.Trim();
        // A link is shared as what it leads to: the service would copy the
        // link itself, naming a place on this computer that means nothing
        // to them.
        var from = given.Select(Followed).ToList();
        var files = from.Where(File.Exists).ToList();
        var copied = text.Length == 0 ? from.ToList() : from.Where(Directory.Exists).ToList();
        var ok = true;
        // With a message it is sent, with whatever files there are.
        if (text.Length > 0)
        {
            ok = await Do(() => service.AskAsync(new Asks.Say(who: who.Ref, text: text, attach: files.ToArray())));
        }
        if (ok && copied.Count > 0)
        {
            var to = await SharedFolderAsync(who);
            if (to == null)
            {
                Note = "There is no folder shared with them yet.";
                return;
            }
            foreach (var f in copied)
            {
                ok = ok && await Do(() => service.AskAsync(Asked.Put(f, to)));
            }
        }
        if (ok)
        {
            Note = $"Shared with {name}";
        }
        await RefreshAsync();
    }

    /// <summary>Where a link finally leads; anything else as it is.</summary>
    public static string Followed(string path)
    {
        try
        {
            FileSystemInfo f = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
            return f.ResolveLinkTarget(true)?.FullName ?? path;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return path;
        }
    }

    /// <summary>
    /// Files from this computer dropped on Files (from Explorer or the
    /// desktop): added to the folder shown, as Add files adds them. A folder
    /// is not something Add files can pick, so one is said and left out; a
    /// folder of people takes nothing.
    /// </summary>
    public async Task DropAsync(IReadOnlyList<string> paths)
    {
        if (Place.Category || paths.Count == 0)
        {
            return;
        }
        var folders = paths.Where(Directory.Exists).ToList();
        var files = paths.Where(p => !Directory.Exists(p)).ToList();
        if (files.Count > 0)
        {
            await AddFilesAsync(files);
        }
        if (folders.Count > 0)
        {
            var said = Words.FolderNotAdded(System.IO.Path.GetFileName(folders[0].TrimEnd('\\', '/')));
            Note = files.Count > 0 ? $"{Note}. {said}" : said;
        }
    }

    /// <summary>Copies files from this computer into the folder shown.</summary>
    public async Task AddFilesAsync(IReadOnlyList<string> from)
    {
        var added = 0;
        foreach (var f in from)
        {
            if (await Do(() => service.AskAsync(Asked.Put(f, Path))))
            {
                added++;
            }
        }
        Note = added == 1 ? $"Added {System.IO.Path.GetFileName(from[0])}" : $"Added {added} files";
        await RefreshAsync();
    }

    public void UpFolder()
    {
        var at = Path.LastIndexOf('/');
        Path = at < 0 ? "" : Path[..at];
        LeaveLook();
        _ = RefreshAsync();
    }


    /// <summary>
    /// Sends what was typed in the conversation shown, or changes the message
    /// being edited. False where it was not taken, with why in
    /// <see cref="Note"/>: what it answered or changed, and the files with
    /// it, are then as they were, if that conversation is still open with
    /// nothing begun in it since; the text is the caller's to keep.
    /// </summary>
    public async Task<bool> SendAsync(string text)
    {
        // A Windows box ends its lines with \r\n; every other device's with \n.
        text = text.Replace("\r\n", "\n").Replace('\r', '\n');
        if (Current == null || (string.IsNullOrWhiteSpace(text) && attaching.Count == 0))
        {
            return true;
        }
        var talk = Current;
        var (to, changing) = (replying, editing);
        var files = attaching.ToArray();
        StopDoing();
        SendNoFiles();
        var sent = changing is { } change
            ? await Do(() => service.AskAsync(Asked.EditMessage(talk, change.Id, text.Trim())))
            : await Do(() => service.AskAsync(Say(talk, text.Trim(), to?.Id, files)));
        if (sent)
        {
            await RefreshAsync();
        }
        else if (Shows(talk) && replying == null && editing == null && attaching.Count == 0)
        {
            if (changing != null)
            {
                StartEdit(changing);
            }
            else if (to != null)
            {
                StartReply(to);
            }
            foreach (var f in files)
            {
                AddFile(f);
            }
        }
        return sent;
    }

    /// <summary>Whether a conversation is still the one shown: what was asked of it may be drawn.</summary>
    private bool Shows(Talk talk) => Current is { } c && c.Key == talk.Key && c.Id == talk.Id;

    /// <summary>A file to go with the next message.</summary>
    public void AddFile(string path)
    {
        attaching.Add(path);
        AttachedLine = "Sending with your message: " + string.Join(", ", attaching.Select(System.IO.Path.GetFileName));
    }

    public void SendNoFiles()
    {
        attaching.Clear();
        AttachedLine = "";
    }

    /// <summary>Saves a file that came with a message at `to`.</summary>
    public async Task SaveFileAsync(Attached file, string to)
    {
        if (Current == null)
        {
            return;
        }
        var request = Asked.SaveAttachment(Current, file.MessageId, file.Index, to);
        if (await Do(() => service.AskAsync(request)))
        {
            Note = $"Saved {System.IO.Path.GetFileName(to)}";
        }
    }

    public void StartReply(Message m)
    {
        editing = null;
        replying = m;
        var text = m.Text.Length > 60 ? m.Text[..60] : m.Text;
        Doing = $"Replying to: {text}";
    }

    public void StartEdit(Message m)
    {
        replying = null;
        editing = m;
        Doing = "Editing your message";
    }

    public void StopDoing()
    {
        replying = null;
        editing = null;
        Doing = "";
    }

    /// <summary>Sets this person's reaction to a message, or takes it away with nothing.</summary>
    public async Task ReactAsync(Id message, string text)
    {
        if (Current == null)
        {
            return;
        }
        var talk = Current;
        await Do(() => service.AskAsync(Asked.React(talk, message, text)));
        await RefreshAsync();
    }

    public async Task TakeBackAsync(Id message)
    {
        if (Current == null)
        {
            return;
        }
        var talk = Current;
        await Do(() => service.AskAsync(Asked.DeleteMessage(talk, message)));
        await RefreshAsync();
    }

    public async Task RenameAsync()
    {
        if (Current is not Person p)
        {
            return;
        }
        var (who, name) = (p.Id, Naming);
        await Do(() => service.AskAsync(Asked.ContactName(who, name)));
        await RefreshAsync();
    }

    /// <summary>Back to the name they gave themselves (D71).</summary>
    public async Task ClearNameAsync()
    {
        if (Current is not Person p)
        {
            return;
        }
        await Do(() => service.AskAsync(Asked.ContactName(p.Id, "")));
        await RefreshAsync();
    }

    /// <summary>
    /// The picture this person sees for someone, from a file on this computer;
    /// an empty path clears it. It is copied, and only their own devices see it.
    /// </summary>
    public async Task SetPictureAsync(Id who, string path)
    {
        if (await Do(() => service.AskAsync(Asked.ContactPicture(who, path))))
        {
            Note = path.Length == 0 ? "" : "Picture set";
        }
        await RefreshAsync();
    }

    /// <summary>A picture that came in the conversation shown, as the picture for its person.</summary>
    public async Task PictureFromMessageAsync(Attached a)
    {
        if (Current is not Person p)
        {
            return;
        }
        var dir = Kept("pictures");
        var here = System.IO.Path.Combine(dir, $"{p.Id}-{a.MessageId}-{a.Index}-{LocalFile.Name(a.Name)}");
        if (!File.Exists(here))
        {
            Directory.CreateDirectory(dir);
            var request = Asked.SaveAttachment(p, a.MessageId, a.Index, here);
            if (!await Do(() => service.AskAsync(request)))
            {
                return;
            }
        }
        await SetPictureAsync(p.Id, here);
    }

    /// <summary>The person's own name, on every one of their devices.</summary>
    public async Task SaveMyNameAsync()
    {
        var name = MyName.Trim();
        if (name.Length == 0)
        {
            return;
        }
        if (await Do(() => service.AskAsync(Asked.MyName(name))))
        {
            Note = "Your name is changed on all your devices.";
        }
        await RefreshAsync();
    }

    /// <summary>Renames one of the person's devices.</summary>
    public async Task RenameDeviceAsync(Device d, string name)
    {
        var request = Asked.DeviceRename(d.Key, name.Trim());
        await Do(() => service.AskAsync(request));
        await RefreshAsync();
    }

    /// <summary>A new name fills the field, unless the person is changing it.</summary>
    private void FillNaming()
    {
        if (Current is not Person)
        {
            return;
        }
        if (named.Id != Current.Id || Naming == named.Name)
        {
            Naming = Current.Name;
        }
        named = (Current.Id, Current.Name);
    }

    public async Task RegardAsync(string setting)
    {
        if (Current is not Person p)
        {
            return;
        }
        var who = p.Id;
        await Do(() => service.AskAsync(Asked.ContactSetting(who, setting)));
        await RefreshAsync();
    }

    /// <summary>
    /// The person's answer to "Is this your network?", for every device of
    /// theirs; unanswered is a no, as the service takes it (D76).
    /// </summary>
    public async Task AnswerNetworkAsync(bool mine)
    {
        Network = Network with { Ask = false };
        await Do(() => service.AskAsync(Asked.Network(mine)));
        await RefreshAsync();
        Redraw(nameof(Network));
    }

    /// <summary>
    /// Draws a setting again as the service says it, changed or not: a check
    /// box the person clicked shows what was kept, not what was clicked.
    /// </summary>
    private void Redraw(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));

    /// <summary>Asking routers, on every device of the person's or on this one alone (`router`).</summary>
    public async Task SetRoutersAsync(bool on, bool thisDevice)
    {
        var request = Asked.Router(on, thisDevice);
        await Do(async () => Routers = Routers.From(await service.AskAsync(request)));
        await RefreshAsync();
        Redraw(nameof(Routers));
    }

    /// <summary>Whether others see what this person has read, on every device of theirs (`read-markers`).</summary>
    public async Task SetReadMarkersAsync(bool on)
    {
        await Do(async () => ReadMarkersOn = (await service.AskAsync(Asked.ReadMarkers(on))).On);
        await RefreshAsync();
        Redraw(nameof(ReadMarkersOn));
    }

    /// <summary>The person says yes or no to telling the person shown where their always-on devices are (D75).</summary>
    public async Task TellWhereAsync(bool yes)
    {
        if (Current is not Person p)
        {
            return;
        }
        var (who, name) = (p.Id, p.Name);
        await Do(async () =>
        {
            var reply = await service.AskAsync(Asked.ContactSetting(who, yes ? "name-hosts" : "no-hosts"));
            if (Words.NamedLine(reply.Named, name) is { } line)
            {
                Note = line;
            }
        });
        await RefreshAsync();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Current)));
    }

    /// <summary>Takes one always-on device out, for the person shown.</summary>
    public async Task TakeOutAsync(string device)
    {
        if (Current is not Person p)
        {
            return;
        }
        var (who, name) = (p.Id, p.Name);
        await Do(async () =>
        {
            var reply = await service.AskAsync(Asked.ContactHostOut(who, device));
            if (Words.NamedLine(reply.Named, name, device) is { } line)
            {
                Note = line;
            }
        });
        await RefreshAsync();
    }

    public void AskToRefuse()
    {
        if (Current is Person)
        {
            RefuseAsks = $"This ends everything with {Current.Name} and hides them. They are not told. "
                + "What you already shared stays shared.";
        }
    }

    public void CancelRefuse() => RefuseAsks = "";

    public async Task RefuseAsync()
    {
        if (Current is not Person)
        {
            return;
        }
        var (who, name) = (Current.Id, Current.Name);
        // The service names the groups where they still see the always-on
        // device's address, now and not again: it is asked about then.
        if (await Do(async () => stillSees = Asking.StillSees(
            name, who, await service.AskAsync(Asked.ContactSetting(who, "refuse")))))
        {
            Show(Page.Nobody);
            Note = $"{name} refused. They are not told.";
        }
    }

    /// <summary>Makes a group of this person and the contacts with these ids, each offered it, and shows it.</summary>
    public async Task NewGroupAsync(string name, IReadOnlyList<Id> people)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }
        Id? made = null;
        await Do(async () =>
        {
            var reply = await service.AskAsync(Asked.GroupCreate(name.Trim(), people));
            made = new Id(reply.Group);
        });
        await ShowGroupAsync(made);
    }

    /// <summary>Shows a group once the service lists it, as it does as soon as this person is in it.</summary>
    private async Task ShowGroupAsync(Id? id)
    {
        await RefreshAsync();
        if (Groups.FirstOrDefault(g => g.Id == id) is { } group)
        {
            Show(Page.Chat, group);
        }
    }

    /// <summary>Contacts who are not in the group shown, to add to it.</summary>
    public async Task<List<(string Name, Id Id, string Category)>> AddableAsync()
    {
        var everyone = await SharableAsync();
        var inIt = Members.Select(m => m.Id).ToHashSet();
        return everyone.Where(p => !inIt.Contains(p.Id)).ToList();
    }

    /// <summary>Adds contacts to the group shown. Only an admin can; the service says so to anyone else.</summary>
    public async Task AddPeopleAsync(IReadOnlyList<Id> people)
    {
        if (Current is not Group g || people.Count == 0)
        {
            return;
        }
        await Do(() => service.AskAsync(Asked.GroupAdd(g.Id, people)));
        await RefreshAsync();
    }

    /// <summary>Takes someone out of the group shown: it moves on without them. Its owner's alone.</summary>
    public async Task RemoveAsync(Member m)
    {
        if (Current is not Group g)
        {
            return;
        }
        if (await Do(() => service.AskAsync(Asked.GroupRemove(g.Id, m.Called))))
        {
            Note = Succession.TakenOutLine(m.Name, g.Name);
        }
        await RefreshAsync();
    }

    /// <summary>Gives someone another role in the group shown; a lower one moves it on.</summary>
    public async Task ChangeRoleAsync(Member m, string role)
    {
        if (Current is not Group g || role == m.Role)
        {
            return;
        }
        if (await Do(() => service.AskAsync(Asked.GroupRole(g.Id, m.Called, role))))
        {
            Note = Succession.RoleChangedLine(m.Name, role, g.Name);
        }
        await RefreshAsync();
    }

    /// <summary>A quiet line's button: Send again what was not carried, or OK to the note that it moved on.</summary>
    public async Task GroupNoteAsync(GroupNote note)
    {
        if (Current is not Group g)
        {
            return;
        }
        switch (note.Act)
        {
            case NoteAct.PostAgain:
                await Do(() => service.AskAsync(Asked.PostAgain(g.Id)));
                break;
            case NoteAct.Seen:
                await Do(() => service.AskAsync(Asked.MovedSeen(g.Id)));
                break;
            // Another of the person's devices moved it on: their OK makes it
            // stand. Only the moves the person was shown: one that came after
            // is asked again; and where each went, so that a group moved to
            // two places is kept where it was shown going.
            case NoteAct.Confirm:
                await Do(() => service.AskAsync(Asked.ConfirmMove(g.Id, note.Moves, note.MovesTo)));
                break;
        }
        await RefreshAsync();
    }

    /// <summary>
    /// Shares where this person's always-on device is with the group shown,
    /// or stops. The service keeps the answer and says what is shared, which
    /// is then drawn again whether or not it changed.
    /// </summary>
    public async Task ShareHereAsync(bool share)
    {
        if (Current is not Group g)
        {
            return;
        }
        await Do(async () => TellIfWaiting(await service.AskAsync(Asked.GroupReach(g.Id, share)), g.Name));
        await RefreshAsync();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Current)));
    }

    /// <summary>
    /// Leave group…: asks the service first what leaving would leave behind
    /// (D89), and starts at the first thing to ask: who looks after it, the
    /// warning, or plainly. A service that cannot say is asked plainly.
    /// </summary>
    public async Task AskLeaveAsync()
    {
        if (Current is not Group g)
        {
            return;
        }
        LeaveAsk ask;
        try
        {
            ask = LeaveAsk.From(await service.AskAsync(Asked.GroupLeaving(g.Id)), g.Id, g.Name);
        }
        catch (ServiceError)
        {
            ask = LeaveAsk.Plain(g.Id, g.Name);
        }
        await NoteLeavingAsync(g);
        chosenAdmins = [];
        LeavingAsk = ask;
        LeaveStep = Leaving.First(ask);
    }

    /// <summary>Cancel, at any step: nothing is left.</summary>
    public void StopLeaving()
    {
        LeaveNote = "";
        LeavingAsk = null;
        LeaveStep = LeaveStep.None;
        chosenAdmins = [];
    }

    /// <summary>
    /// Continue, with those chosen to look after it: on to the warning,
    /// where there is one, or leaves. Nothing without one chosen.
    /// </summary>
    public async Task ChoseAdminsAsync(IReadOnlyList<Member> chosen)
    {
        if (LeavingAsk is not { } ask || chosen.Count == 0)
        {
            return;
        }
        chosenAdmins = chosen.Select(m => m.Id).ToList();
        if (Leaving.AfterChoosing(ask) == LeaveStep.Warn)
        {
            LeaveStep = LeaveStep.Warn;
            return;
        }
        await LeaveGroupAsync(anyway: false);
    }

    private List<Id> chosenAdmins = [];

    /// <summary>
    /// Leaves the group shown, with those chosen to look after it and, after
    /// the warning, `anyway`. A refusal is said in the service's words.
    /// </summary>
    public async Task LeaveGroupAsync(bool anyway = false)
    {
        if (Current is not Group g)
        {
            return;
        }
        var admins = LeavingAsk != null && chosenAdmins.Count > 0 ? chosenAdmins : null;
        Records.GroupLeaveReply? reply = null;
        var asked = Asked.GroupLeave(g.Id, admins, anyway);
        if (await Do(async () => reply = await service.AskAsync(asked)))
        {
            StopLeaving();
            chosenAdmins = [];
            Show(Page.Nobody);
            var now = Leaving.LookAfterItNow(reply?.Admins.Where(a => a.Length > 0).ToList() ?? []);
            if (now.Length > 0)
            {
                Note = now;
            }
        }
    }

    /// <summary>Rejoin, under Groups you left: back in a group this person owns or was an admin of (`group-rejoin`).</summary>
    public async Task RejoinAsync(Rejoin r)
    {
        Records.GroupRejoinReply? reply = null;
        // The id as text: node d89's group-rejoin finds a group by the text
        // it is given, and does not take an id given as bytes.
        if (await Do(async () => reply = await service.AskAsync(Asked.GroupRejoin(r.Group))))
        {
            var name = reply?.Name is { Length: > 0 } n ? n : r.Name;
            Note = $"You are back in {name}";
            await RefreshAsync();
        }
    }

    /// <summary>
    /// Asks an admin of the group shown to introduce this person to a member
    /// they do not know. The service says nothing of an ask under way, so it
    /// is not offered again while this window is open.
    /// </summary>
    public async Task AskToMeetAsync(Member m)
    {
        if (Current is not Group g || m.Shown == null)
        {
            return;
        }
        if (await Do(() => service.AskAsync(Asked.GroupConnect(g.Id, m.Shown))))
        {
            askedToMeet.Add((g.Id, m.Shown));
        }
        await RefreshAsync();
    }

    /// <summary>Contacts the person shown can be introduced to: everyone else.</summary>
    public async Task<List<(string Name, Id Id, string Category)>> IntroducibleAsync()
    {
        var everyone = await SharableAsync();
        return everyone.Where(p => p.Id != Current?.Id).ToList();
    }

    /// <summary>Introduces the person shown to another contact, who is asked first.</summary>
    public async Task IntroduceAsync(Id to, string note)
    {
        if (Current is not Person p)
        {
            return;
        }
        var request = Asked.Introduce(p.Id, to, string.IsNullOrWhiteSpace(note) ? null : note.Trim());
        await Do(() => service.AskAsync(request));
        await RefreshAsync();
    }

    /// <summary>
    /// Gives one of its answers to something that waits. A group joined is
    /// then shown.
    /// </summary>
    public async Task AnswerAsync(Asking asked, Answer answer)
    {
        // An answer about someone just refused is given once, whatever it is.
        if (asked.Kind == "refused")
        {
            stillSees = null;
        }
        var done = true;
        foreach (var request in answer.Requests)
        {
            Id? group = request switch
            {
                Asks.GroupJoin j => j.Group,
                Asks.GroupDecline d => d.Group,
                Asks.GroupReach r => r.Group,
                _ => null,
            } is Typed.Ref.Id id ? new Id(id.Bytes) : null;
            done &= await Do(async () => TellIfWaiting(await service.AskAnyAsync(request), GroupName(group)));
        }
        if (done && answer.Cmd == "group-join")
        {
            await ShowGroupAsync(asked.Id);
            return;
        }
        await RefreshAsync();
    }

    /// <summary>Gives the first answer to something that waits, or the last, which says no.</summary>
    public Task RespondAsync(Asking asked, bool yes) => AnswerAsync(asked, yes ? asked.Answers[0] : asked.Answers[^1]);

    /// <summary>
    /// Makes an invitation; <paramref name="meantFor"/>, whom it is for (D110),
    /// goes only to a service of interface 4, as one before it would drop it
    /// without a word.
    /// </summary>
    public async Task MakeInvitationAsync(bool hostsOnly, string address, string meantFor = "")
    {
        var meant = SimplifiedHere && meantFor.Trim().Length > 0 ? meantFor.Trim() : null;
        var request = Asked.Invite(hostsOnly, address, meant);
        await Do(async () =>
        {
            var reply = await service.AskAsync(request);
            Invitation = reply.Code;
            InvitationQr = Qr.Of(Invitation);
            InvitationReadyLine = Simplified.InvitationReady(meant);
        });
    }

    public void ToggleQr() => ShowingQr = !ShowingQr;

    /// <summary>Uses an invitation; <paramref name="via"/> says how it came, which the service remembers.</summary>
    /// <summary>
    /// Why the last invitation used did not work, as the service said it;
    /// said once, beside the field, never also as a note.
    /// </summary>
    public string InvitationTrouble { get; private set; } = "";

    public async Task UseInvitationAsync(string code, string via = "pasted")
    {
        InvitationTrouble = "";
        Records.AcceptReply reply;
        try
        {
            reply = await service.AskAsync(Asked.Accept(code.Trim(), via));
        }
        // A new device's invitation made before it knew whom it recovers:
        // this person, its guardian, says whom, of those they guard.
        catch (ServiceError e) when (e.NeedsFor || e.Message.Contains("say whom"))
        {
            Note = e.Message;
            AskingWhom?.Invoke(code.Trim());
            return;
        }
        catch (ServiceError e)
        {
            InvitationTrouble = e.Message.Length > 0 ? e.Message : "not an invitation";
            await RefreshAsync();
            return;
        }
        catch (IOException)
        {
            InvitationTrouble = "Cardinal is not running";
            return;
        }
        // The new device of someone this person guards: a recovery, not a
        // contact, shown with the people they guard.
        if (reply.RecoveryOf != null)
        {
            Note = Guardians.RecoveryOf;
            await RefreshAsync();
            return;
        }
        // Two who were each other's contacts already are back in touch, and
        // nothing new was made (D109).
        SayAgain(reply.Again == true ? Simplified.ReachedAgain(reply.Name) : "Connected.");
        Show(Page.Nobody);
    }

    /// <summary>
    /// Adds the device showing `code`; `at` is where it is (ip:port), for
    /// when this one cannot find it by itself. `admin` is the power it joins
    /// at, which this side chooses: an admin, or a device.
    /// </summary>
    public async Task AddDeviceAsync(string code, string at = "", bool admin = false)
    {
        await Do(async () =>
        {
            var reply = await service.AskAsync(Asked.PairType(code.Trim(), at.Trim(), admin));
            Note = $"{reply.Name} is added.";
        });
        await RefreshAsync();
    }

    public async Task BeginSetupAsync()
    {
        await Do(async () =>
        {
            var begun = await service.AskAsync(new Asks.SetupBegin());
            asked = begun.Ask.Select(a => checked((int)a)).ToArray();
            var words = begun.Words.Select((w, i) => $"{i + 1}. {w}").ToList();
            Replace(RecoveryWords, words);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FirstAsked)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SecondAsked)));
            Step = SetupStep.Words;
        });
    }

    public void WordsWritten()
    {
        RecoveryWords.Clear();
        Step = SetupStep.Check;
    }

    public async Task FinishSetupAsync(string name, string first, string second)
    {
        await Do(() => service.AskAsync(Asked.SetupFinish(name, first, second)));
        await RefreshAsync();
    }

    /// <summary>
    /// Asks what to call this device, offering the machine's name, before it
    /// is added to the person's others. Their own name is not asked again.
    /// </summary>
    public async Task NameThisDeviceAsync()
    {
        await Do(async () =>
        {
            if (DeviceName.Length == 0)
            {
                DeviceName = (await service.AskAsync(new Asks.Status())).Name;
            }
            Step = SetupStep.Device;
        });
    }

    /// <summary>What the devices page says of this person's guardians.</summary>
    public string GuardiansLine { get => guardiansLine; private set => Set(ref guardiansLine, value); }
    private string guardiansLine = "";

    /// <summary>Choose guardians…, or Change guardians… once there are some.</summary>
    public string ChooseButton { get => chooseButton; private set => Set(ref chooseButton, value); }
    private string chooseButton = "Choose guardians…";

    /// <summary>Who accepted and can be chosen, and who was asked, as the service says.</summary>
    public string ReadyLine { get => readyLine; private set => Set(ref readyLine, value); }
    private string readyLine = "";

    /// <summary>Said where the service says this identity is frozen.</summary>
    public string FrozenLine { get => frozenLine; private set => Set(ref frozenLine, value); }
    private string frozenLine = "";

    /// <summary>Whether People you guard has anything: requests, those accepted, those who no longer need them, or people guarded.</summary>
    public bool GuardsAnyone { get => guardsAnyone; private set => Set(ref guardsAnyone, value); }
    private bool guardsAnyone;

    /// <summary>Whether the service has guardians at all (one before them does not).</summary>
    public bool HasGuardians { get => hasGuardians; private set => Set(ref hasGuardians, value); }
    private bool hasGuardians;

    private async Task LoadGuardiansAsync()
    {
        Records.GuardiansReply mine;
        Records.GuardingReply theirs;
        try
        {
            mine = await LookAskAsync(new Asks.Guardians());
            theirs = await LookAskAsync(new Asks.Guarding());
        }
        catch (ServiceError)
        {
            HasGuardians = false;
            return;
        }
        HasGuardians = true;
        GuardiansLine = Guardians.Line(mine);
        ChooseButton = Guardians.ChooseButton(mine);
        ReadyLine = Guardians.Ready(mine);
        FrozenLine = Guardians.IsFrozen(mine) ? Guardians.Frozen : "";
        Replace(OwnChanges, Guardians.Changes(mine, DateTimeOffset.Now.ToUnixTimeMilliseconds()));
        Replace(MyRecoveries, Guardians.Mine(mine));
        var requests = Guardians.Asked(theirs);
        var accepted = Guardians.Accepted(theirs);
        var people = Guardians.Guarding(theirs);
        var done = Guardians.NoLongerNeeded(theirs);
        Replace(GuardRequests, requests);
        Replace(AcceptedGuarding, accepted);
        Replace(NoLongerGuarding, done);
        Replace(Guarding, people);
        GuardsAnyone = requests.Count + accepted.Count + done.Count + people.Count > 0;
        // A wait that ends offers what it held back, then.
        NextGuardianWait = Guardians.NextWait(theirs);
    }

    /// <summary>How long until a wait a guardian is shown ends, in ms, as last asked.</summary>
    public long? NextGuardianWait { get; private set; }

    /// <summary>The service's `guardians`, for the dialogs that choose and ask; null where it has none.</summary>
    public async Task<Records.GuardiansReply?> MyGuardiansAsync()
    {
        try
        {
            return await service.AskAsync(new Asks.Guardians());
        }
        catch (Exception e) when (e is ServiceError or IOException)
        {
            return null;
        }
    }

    /// <summary>The contacts who may be asked or chosen as guardians: those this person trusts.</summary>
    public async Task<List<string>> TrustedAsync()
    {
        try
        {
            var v = await service.AskAsync(new Asks.Contacts());
            return v.Contacts
                .Where(c => c.Trusted && !c.Refused)
                .Select(c => c.Name)
                .Where(n => n.Length > 0)
                .ToList();
        }
        catch (Exception e) when (e is ServiceError or IOException)
        {
            return [];
        }
    }

    /// <summary>The same, of a request held as any (a guardian's after the warning).</summary>
    private async Task<(WireRecord? Reply, string? Error)> TryAnyAsync(WireRecord request)
    {
        try
        {
            return (await service.AskAnyAsync(request), null);
        }
        catch (ServiceError e)
        {
            return (null, e.Message);
        }
        catch (IOException)
        {
            return (null, "Cardinal is not running");
        }
    }

    /// <summary>A request whose failure is said where it was made, typed: its reply if done, else the service's words.</summary>
    private async Task<(R? Reply, string? Error)> TryAsync<R>(Args<R> request) where R : WireRecord
    {
        try
        {
            return (await service.AskAsync(request), null);
        }
        catch (ServiceError e)
        {
            return (null, e.Message);
        }
        catch (IOException)
        {
            return (null, "Cardinal is not running");
        }
    }


    /// <summary>Asks a contact to be a guardian; they accept on their own device. Null if asked.</summary>
    public async Task<string?> AskGuardianAsync(string who)
    {
        var (_, error) = await TryAsync(Asked.GuardiansAsk(who));
        if (error != null)
        {
            Note = error;
        }
        return error;
    }

    /// <summary>Accepts guarding someone who asked: they can then choose this person.</summary>
    public async Task AcceptGuardingAsync(GuardRequest asked)
    {
        var (reply, error) = await TryAsync(Asked.GuardingAccept(asked.Name));
        Note = error ?? $"You accepted. {reply?.Name ?? asked.Name} can now choose you as a guardian.";
        await RefreshAsync();
    }

    /// <summary>Chooses guardians, or changes them (no words). Null if done, or what the service said is wrong.</summary>
    public async Task<string?> ChooseGuardiansAsync(IReadOnlyList<string> who, int threshold, int days, string? words)
    {
        var (reply, error) = await TryAsync(Asked.GuardiansSet(who, threshold, days, words));
        if (error != null)
        {
            return error;
        }
        Note = Guardians.SetSaid(reply);
        await RefreshAsync();
        return null;
    }

    /// <summary>Says a recovery, or a change of guardians, of this person's is not them: it waits twice as long.</summary>
    public async Task ObjectAsync(string fingerprint)
    {
        var (_, error) = await TryAsync(Asked.GuardiansObject(fingerprint));
        Note = error ?? Guardians.Objecting;
        await RefreshAsync();
    }

    /// <summary>A recovery invitation for the new device of someone this person guards; null if there is none.</summary>
    public async Task<string?> RecoveryInvitationAsync(Guarded g)
    {
        var (reply, error) = await TryAsync(Asked.GuardingInvite(g.Name));
        if (error != null)
        {
            Note = error;
        }
        return reply?.Code;
    }

    /// <summary>The warning to show before agreeing or confirming, where the service gave none with it.</summary>
    public async Task<string> CautionAsync(string who) =>
        (await TryAsync(Asked.GuardingCaution(who))).Reply?.Caution ?? "";

    /// <summary>Agrees, confirms, or confirms a change, after the warning. Null if done, else the service's words.</summary>
    public async Task<string?> HeedAsync(Heed act, string who, bool understood, string typed, string? change)
    {
        var (_, error) = await TryAnyAsync(Asked.Heeded(act, who, understood, typed, change));
        if (error == null)
        {
            Note = act.Done(who);
            await RefreshAsync();
        }
        return error;
    }

    /// <summary>Never to confirm a recovery, on all this person's devices. Null if done.</summary>
    public async Task<string?> NeverAsync(string who, string fingerprint)
    {
        var (_, error) = await TryAsync(Asked.GuardingNever(who, fingerprint));
        if (error == null)
        {
            await RefreshAsync();
        }
        return error;
    }

    /// <summary>A new device's recovery invitation, made before it knew whom it recovers: the guardian is asked whom.</summary>
    public event Action<string>? AskingWhom;

    /// <summary>The people this person guards, by the names their contacts call them.</summary>
    public async Task<List<string>> GuardedNamesAsync() =>
        ((await TryAsync(new Asks.Guarding())).Reply?.Guarding ?? []).Select(g => g.Name).Where(n => n.Length > 0).ToList();

    /// <summary>Takes up a new device's recovery invitation for someone this person guards. Null if done.</summary>
    public async Task<string?> AcceptForAsync(string code, string who)
    {
        var (_, error) = await TryAsync(Asked.AcceptFor(code.Trim(), who));
        if (error == null)
        {
            Note = Guardians.RecoveryFor(who);
            await RefreshAsync();
        }
        return error;
    }

    /// <summary>The service's `recover`, or null where it has none.</summary>
    private async Task<Records.RecoverReply?> RecoverAsync()
    {
        try
        {
            return await service.AskAsync(new Asks.Recover());
        }
        catch (ServiceError)
        {
            return null;
        }
    }

    public string RecoverSaid { get => recoverSaid; private set => Set(ref recoverSaid, value); }
    private string recoverSaid = "";

    public string FinishSaid { get => finishSaid; private set => Set(ref finishSaid, value); }
    private string finishSaid = "";

    /// <summary>The five words this device shows, which the person reads to each guardian.</summary>
    public string Fingerprint { get => fingerprint; private set => Set(ref fingerprint, value); }
    private string fingerprint = "";

    /// <summary>In effect: when the devices were lost, and Finish, are offered.</summary>
    public bool Finishing { get => finishing; private set => Set(ref finishing, value); }
    private bool finishing;

    /// <summary>"When did you lose your devices?" is asked: the recovery removes some.</summary>
    public bool AsksWhenLost { get => asksWhenLost; private set => Set(ref asksWhenLost, value); }
    private bool asksWhenLost;

    /// <summary>More guardians can be added until the recovery is in effect.</summary>
    public bool MoreGuardians { get => moreGuardians; private set => Set(ref moreGuardians, value); }
    private bool moreGuardians = true;

    /// <summary>A guardian gave the account back, as last asked.</summary>
    public bool RecoveryHeld { get; private set; }

    /// <summary>Finishing, which no look at how far it has come may interrupt.</summary>
    public bool RecoveryBusy { get => recoveryBusy; private set => Set(ref recoveryBusy, value); }
    private bool recoveryBusy;
    private bool recoveryAsking;

    /// <summary>"I lost my devices, and my guardians can help": one already under way goes on from where it was.</summary>
    public async Task LostAsync()
    {
        RecoverSaid = "";
        Step = SetupStep.Recover;
        var now = await RecoverAsync();
        if (now?.Finished == true)
        {
            ShowNewWords(now.Words, now.PairAgain, now.LostDevices);
        }
        else if (now?.UnderWay == true)
        {
            DrawProgress(now);
            Step = SetupStep.Reading;
        }
    }

    public void RecoverBack() => Step = SetupStep.Start;

    private void DrawProgress(Records.RecoverReply? v)
    {
        Fingerprint = v?.Fingerprint ?? "";
        Replace(RecoverySteps, Recovery.Steps(v));
        Finishing = Recovery.Finishing(v);
        AsksWhenLost = Recovery.AsksWhenLost(v);
        MoreGuardians = !Finishing;
        RecoveryHeld = Recovery.Held(v);
    }

    /// <summary>The new words, the devices to pair again, and what was set aside: of the finish, or of `recover` once finished.</summary>
    private void ShowNewWords(string? words, IReadOnlyList<Records.PairAgain>? pair, IReadOnlyList<Records.LostDevice>? lost)
    {
        Replace(NewWords, Recovery.NewWords(words));
        Replace(PairList, Recovery.ToPairAgain(pair));
        Replace(SetAside, Recovery.SetAside(lost));
        Step = SetupStep.Back;
    }

    /// <summary>A guardian's recovery invitation starts it, and meets that guardian. True if it did.</summary>
    public async Task<bool> StartRecoveryAsync(string code)
    {
        code = code.Trim();
        if (code.Length == 0)
        {
            return false;
        }
        RecoverSaid = Recovery.Reaching;
        var (v, error) = await TryAsync(Asked.RecoverStart(code));
        if (error != null)
        {
            RecoverSaid = error;
            return false;
        }
        RecoverSaid = "";
        FinishSaid = "";
        Fingerprint = v?.Fingerprint ?? "";
        Step = SetupStep.Reading;
        if (await RecoverAsync() is { } now)
        {
            DrawProgress(now);
        }
        return true;
    }

    /// <summary>Another guardian's recovery invitation, for the same recovery. True if taken.</summary>
    public async Task<bool> AddGuardianAsync(string code)
    {
        code = code.Trim();
        if (code.Length == 0)
        {
            return false;
        }
        var (_, error) = await TryAsync(Asked.RecoverStart(code));
        FinishSaid = error ?? Recovery.AnotherHasIt;
        return error == null;
    }

    /// <summary>
    /// An invitation made on this device for a guardian beside the person.
    /// From the first page (`first`), it starts the recovery first: the
    /// guardian's device then says whom it is for. The code, or null.
    /// </summary>
    public async Task<string?> InviteGuardianHereAsync(bool first)
    {
        void Said(string e)
        {
            if (first)
            {
                RecoverSaid = e;
            }
            else
            {
                FinishSaid = e;
            }
        }
        if (first && (await TryAsync(Asked.RecoverStart(null))).Error is { } failed)
        {
            Said(failed);
            return null;
        }
        var (v, error) = await TryAsync(new Asks.RecoverInvite());
        if (error != null)
        {
            Said(error);
            return null;
        }
        if (first)
        {
            RecoverSaid = "";
            FinishSaid = "";
            if (await RecoverAsync() is { } now)
            {
                DrawProgress(now);
            }
            Step = SetupStep.Reading;
        }
        return v?.Code;
    }

    /// <summary>While the five words are on show, how far the recovery has come; never while it finishes.</summary>
    public async Task PollRecoveryAsync()
    {
        if (Page != Page.Setup || Step != SetupStep.Reading || RecoveryBusy || recoveryAsking)
        {
            return;
        }
        recoveryAsking = true;
        Records.RecoverReply? now;
        try
        {
            now = await RecoverAsync();
        }
        catch (Exception e) when (e is IOException or TimeoutException or System.Net.Sockets.SocketException)
        {
            now = null;
        }
        finally
        {
            recoveryAsking = false;
        }
        if (now == null || Step != SetupStep.Reading || RecoveryBusy)
        {
            return;
        }
        if (now.Finished == true)
        {
            ShowNewWords(now.Words, now.PairAgain, now.LostDevices);
        }
        else if (now.UnderWay)
        {
            DrawProgress(now);
        }
    }

    /// <summary>
    /// Finishes a recovery in effect: this device becomes the person's.
    /// `lostWhen` is the choice of <see cref="Recovery.LostWhen"/>, used where asked.
    /// </summary>
    public async Task FinishRecoveryAsync(int lostWhen, bool withoutAccount)
    {
        var at = AsksWhenLost ? Recovery.LostAt(lostWhen, DateTimeOffset.Now) : null;
        RecoveryBusy = true;
        FinishSaid = "Finishing…";
        var (v, error) = await TryAsync(Asked.RecoverFinish(at, withoutAccount));
        RecoveryBusy = false;
        if (error != null)
        {
            FinishSaid = error;
            return;
        }
        FinishSaid = "";
        ShowNewWords(v!.Words, v.PairAgain, v.LostDevices);
    }

    /// <summary>The new words are written down: the devices to pair again, if the account remembers any.</summary>
    public async Task NewWordsWrittenAsync()
    {
        NewWords.Clear();
        if (PairList.Count + SetAside.Count > 0)
        {
            Step = SetupStep.PairAgain;
            return;
        }
        await PairedAgainAsync();
    }

    public async Task PairedAgainAsync()
    {
        Step = SetupStep.Start;
        await RefreshAsync();
    }

    public async Task JoinDevicesAsync()
    {
        await Do(async () =>
        {
            var shown = await service.AskAsync(Asked.PairShow(DeviceName.Trim()));
            var at = shown.Addrs.FirstOrDefault();
            PairingAt = at == null ? "" : $"If it cannot find this device, give it this place too: {at}";
            PairingCode = shown.Code;
            Step = SetupStep.Pairing;
        });
    }

    /// <summary>Calls the person shown, or everyone in the group shown.</summary>
    public async Task CallAsync()
    {
        if (Current == null)
        {
            return;
        }
        if (Current is Person { Trusted: false } p)
        {
            Note = Words.CallsOff(p.Name);
            return;
        }
        await Do(() => service.AskAsync(CallStart(Current)));
        await RefreshAsync();
    }

    /// <summary>
    /// Answers the call ringing here. Between two it takes voice alone: no
    /// picture of theirs is sent here until the person says yes
    /// (<see cref="TakeVideoAsync"/>). This person's camera is off until they
    /// turn it on, and is sent only once the other side takes video.
    /// </summary>
    public async Task AnswerAsync(bool? reach = null)
    {
        var group = LastCall?.Call?.Group != null;
        // Answering a ring that joins a group says the person was shown so
        // (`join`), and their answer about the always-on device where it was
        // asked; neither is sent unasked.
        var request = new Asks.CallAnswer(formatNames: FormatNames(group, video: false), join: CallJoins ? true : null, reach: reach);
        await Do(() => service.AskAsync(request));
        await RefreshAsync();
    }

    /// <summary>
    /// Between two, on the live call: answers again, taking video too
    /// (<paramref name="take"/>, Show video) or voice alone (Hide video), so
    /// that the other side sends theirs or stops (basics/video.md, "Turning
    /// it off"). Asked only when the person changes it: software from before
    /// ends a call on an answer it was not waiting for. False, with the
    /// service's words in <see cref="Note"/>, if it was not taken.
    /// </summary>
    public async Task<bool> TakeVideoAsync(bool take)
    {
        var request = new Asks.CallAnswer(formatNames: take ? [Formats.Voice, Formats.Video] : [Formats.Voice]);
        var done = await Do(() => service.AskAsync(request));
        if (done)
        {
            await RefreshAsync();
        }
        return done;
    }

    /// <summary>The formats a call is started or answered with, as <see cref="WithFormats"/> says them, typed; none for a group's.</summary>
    public IReadOnlyList<string>? FormatNames(bool group, bool video = true) =>
        VideoHere && !group ? video ? [Formats.Voice, Formats.Video] : [Formats.Voice] : null;

    /// <summary>A call started with the person or group shown, typed: between two, with what <see cref="FormatNames"/> says.</summary>
    public Asks.CallStart CallStart(Talk talk) => talk is Group
        ? new Asks.CallStart(group: talk.Id.Ref)
        : new Asks.CallStart(who: talk.Id.Ref, formatNames: FormatNames(false));

    /// <summary>A conversation's messages marked read, typed: by `who` for a person, `group` for a group.</summary>
    public static Asks.MarkRead MarkRead(Talk talk) => talk is Group
        ? new Asks.MarkRead(group: talk.Id.Ref)
        : new Asks.MarkRead(who: talk.Id.Ref);

    /// <summary>Something said in a conversation, typed, with the files that go with it (none is an empty list, as by name).</summary>
    public static Asks.Say Say(Talk talk, string text, Id? replyTo, IReadOnlyList<string> attach) => new(
        who: talk is Group ? null : talk.Id.Ref,
        group: talk is Group ? talk.Id.Ref : null,
        text: text,
        replyTo: replyTo?.Ref,
        attach: attach);

    public async Task EndCallAsync()
    {
        await Do(() => service.AskAsync(new Asks.CallEnd()));
        await RefreshAsync();
    }
}
