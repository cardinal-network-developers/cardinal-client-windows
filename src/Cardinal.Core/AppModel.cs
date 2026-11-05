using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace Cardinal.Core;

public enum Page { Nobody, Chat, Files, Devices, Add, Away, Setup, Call }

public enum SetupStep { Start, Words, Check, Pairing }

/// <summary>
/// What is on show. It holds what the service last said and asks again when
/// the service says something changed, so it cannot drift from the service. It
/// holds no opinion of its own: the window draws this and nothing more.
/// </summary>
public sealed class AppModel(ServiceLink service) : INotifyPropertyChanged
{
    private Page shownPage = Page.Nobody;
    private Page page = Page.Away;
    private Person? current;
    private string sync = "";
    private string away = "Starting Cardinal";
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
    private (string Id, string Name) named = ("", "");
    private SetupStep step = SetupStep.Start;
    private string pairingCode = "";
    private int[] asked = [];
    private string callName = "";
    private string callLine = "";
    private string callState = "";
    private bool looking = true;

    public event PropertyChangedEventHandler? PropertyChanged;
    /// <summary>A file is here to open in the application that opens such files.</summary>
    public event Action<string>? Opening;
    /// <summary>A call has gone live, or stopped being.</summary>
    public event Action<bool>? CallLive;

    public ObservableCollection<Person> People { get; } = [];
    public ObservableCollection<Message> Messages { get; } = [];
    public ObservableCollection<FileEntry> Files { get; } = [];
    public ObservableCollection<Device> Devices { get; } = [];
    public ObservableCollection<string> RecoveryWords { get; } = [];

    public Page Page { get => page; private set => Set(ref page, value); }
    public Person? Current { get => current; private set => Set(ref current, value); }
    public string Sync { get => sync; private set => Set(ref sync, value); }
    public string Away { get => away; private set => Set(ref away, value); }
    public string Note { get => note; private set => Set(ref note, value); }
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
    public SetupStep Step { get => step; private set => Set(ref step, value); }
    public string PairingCode { get => pairingCode; private set => Set(ref pairingCode, value); }
    public string FirstAsked => asked.Length == 2 ? $"Word number {asked[0] + 1}" : "";
    public string SecondAsked => asked.Length == 2 ? $"Word number {asked[1] + 1}" : "";
    public string CallName { get => callName; private set => Set(ref callName, value); }
    public string CallStanding { get => callLine; private set => Set(ref callLine, value); }
    public string CallState { get => callState; private set => Set(ref callState, value); }
    public bool Looking { get => looking; set => looking = value; }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    private static void Replace<T>(ObservableCollection<T> list, IReadOnlyList<T> items)
    {
        if (list.SequenceEqual(items))
        {
            return;
        }
        list.Clear();
        foreach (var item in items)
        {
            list.Add(item);
        }
    }

    /// <summary>Follows the service until cancelled.</summary>
    public async Task RunAsync(CancellationToken ct)
    {
        await foreach (var alive in service.NewsAsync(ct))
        {
            if (alive)
            {
                await RefreshAsync();
            }
            else
            {
                Sync = "";
                Away = "Starting Cardinal";
                Page = Page.Away;
            }
        }
    }

    public void Show(Page next, Person? person = null)
    {
        shownPage = next;
        Current = person;
        FillNaming();
        Messages.Clear();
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

    public async Task RefreshAsync()
    {
        try
        {
            var hello = await service.AskAsync(Request.Make("hello"));
            if (hello["api"]?.GetValue<int>() != ServiceLink.Api)
            {
                Away = "Cardinal on this computer is a different version.";
                Page = Page.Away;
                return;
            }
            var status = await service.AskAsync(Request.Make("status"));
            if (status["identity"] == null)
            {
                Page = Page.Setup;
                return;
            }
            Sync = Words.Sync(status);
            if (Page is Page.Away or Page.Setup)
            {
                Page = shownPage;
            }
            await LoadCallAsync();
            await LoadPeopleAsync();
            switch (shownPage)
            {
                case Page.Chat when Current != null:
                    await LoadChatAsync(Current.Id);
                    break;
                case Page.Files:
                    await LoadFilesAsync();
                    break;
                case Page.Devices:
                    var now = status["devices"]?.AsArray().Select(d => Device.From(d!)).ToList() ?? [];
                    Replace(Devices, now);
                    Copies = Words.Copies(status);
                    break;
            }
        }
        catch (IOException)
        {
            Away = "Starting Cardinal";
            Page = Page.Away;
        }
        catch (System.Net.Sockets.SocketException)
        {
            Away = "Starting Cardinal";
            Page = Page.Away;
        }
        catch (TimeoutException)
        {
            Away = "Starting Cardinal";
            Page = Page.Away;
        }
        catch (ServiceError e)
        {
            Note = e.Message;
        }
    }

    private async Task LoadCallAsync()
    {
        var call = (await service.AskAsync(Request.Make("call")))["call"];
        var was = CallState;
        if (call == null)
        {
            CallState = "";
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
        var state = call["state"]!.GetValue<string>();
        CallName = call["name"]!.GetValue<string>();
        CallState = state;
        CallStanding = Words.CallLine(state, call["seconds"]?.GetValue<long>() ?? 0);
        Page = Page.Call;
        if (state == "live" && was != "live")
        {
            CallLive?.Invoke(true);
        }
    }

    private async Task LoadPeopleAsync()
    {
        var reply = await service.AskAsync(Request.Make("conversations"));
        var now = reply["conversations"]!.AsArray().Select(c => Person.From(c!)).ToList();
        Replace(People, now);
        if (Current != null)
        {
            var same = now.FirstOrDefault(p => p.Id == Current.Id);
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

    private async Task LoadChatAsync(string id)
    {
        var name = Current?.Name ?? "";
        var reply = await service.AskAsync(Request.Make("messages", ("who", id)));
        var now = DateTime.Now;
        var said = reply["messages"]!.AsArray().Select(m => Message.From(m!, name, now)).ToList();
        said = said.Select(m => m.ReplyTo == null
            ? m
            : m with { Quote = Words.ReplyingTo(said.FirstOrDefault(o => o.Id == m.ReplyTo), name) }).ToList();
        said = said.Select(m => m.Files.Any(f => f.IsPicture)
            ? m with { Attachments = m.Files.Select(f => f.IsPicture ? f with { Picture = PictureOf(id, f) } : f).ToList() }
            : m).ToList();
        Replace(Messages, said);
        if ((Current?.Unread ?? 0) > 0 && Looking)
        {
            await service.AskAsync(Request.Make("mark-read", ("who", id)));
        }
    }

    private async Task LoadFilesAsync()
    {
        var reply = await service.AskAsync(Request.Make("files", ("path", Path)));
        var now = DateTime.Now;
        Replace(Files, reply["files"]!.AsArray().Select(f => FileEntry.From(f!, now)).ToList());
        Place = Place.From(reply["place"]);
    }

    /// <summary>
    /// A picture that came with a message, as a file here once fetched; until
    /// then nothing, and the conversation is drawn again when it comes.
    /// </summary>
    private string? PictureOf(string who, Attached a)
    {
        var dir = Kept("pictures");
        var here = System.IO.Path.Combine(dir, $"{who}-{a.MessageId}-{a.Index}-{System.IO.Path.GetFileName(a.Name)}");
        if (File.Exists(here))
        {
            return here;
        }
        if (fetching.Add(here))
        {
            Directory.CreateDirectory(dir);
            var request = Request.Make("save-attachment", ("who", who), ("id", a.MessageId), ("index", a.Index), ("to", here));
            _ = FetchPictureAsync(request, here);
        }
        return null;
    }

    /// <summary>Fetches a picture, then draws the conversation again, on the thread that asked.</summary>
    private async Task FetchPictureAsync(JsonObject request, string here)
    {
        try
        {
            await service.AskAsync(request);
        }
        catch (Exception e) when (e is ServiceError or IOException)
        {
        }
        fetching.Remove(here);
        await RefreshAsync();
    }

    /// <summary>Goes into a folder, or opens a file in the application that opens it.</summary>
    public async Task OpenAsync(FileEntry entry)
    {
        if (entry.Folder)
        {
            Path = Words.Joined(Path, entry.Name);
            await RefreshAsync();
            return;
        }
        var dir = System.IO.Path.Combine(Kept("open"), DateTime.Now.Ticks.ToString());
        Directory.CreateDirectory(dir);
        var here = System.IO.Path.Combine(dir, System.IO.Path.GetFileName(entry.Name));
        if (await Do(() => service.AskAsync(Request.Make("save", ("path", Words.Joined(Path, entry.Name)), ("to", here)))))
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
        if (await Do(() => service.AskAsync(Request.Make("save", ("path", Words.Joined(Path, entry.Name)), ("to", to)))))
        {
            Note = $"Saved {System.IO.Path.GetFileName(to)}";
        }
    }

    public async Task SaveToMineAsync(FileEntry entry)
    {
        if (await Do(() => service.AskAsync(Request.Make("copy", ("from", Words.Joined(Path, entry.Name)), ("to", "")))))
        {
            Note = "Saved to your files";
        }
    }

    /// <summary>Who a file can be shared with: name, id and category.</summary>
    public async Task<List<(string Name, string Id, string Category)>> SharableAsync()
    {
        var reply = await service.AskAsync(Request.Make("contacts"));
        return reply["contacts"]!.AsArray()
            .Where(c => !(c!["refused"]?.GetValue<bool>() ?? false))
            .Select(c => (c!["name"]!.GetValue<string>(), c["identity"]!.GetValue<string>(), c["category"]?.GetValue<string>() ?? "People"))
            .OrderBy(c => c.Item3).ThenBy(c => c.Item1, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>Puts a file in the folder shared with someone, with a message if one is written.</summary>
    public async Task ShareAsync(FileEntry entry, string who, string name, string text)
    {
        var paths = new JsonArray(JsonValue.Create(Words.Joined(Path, entry.Name)));
        if (await Do(() => service.AskAsync(Request.Make("share", ("who", who), ("paths", paths), ("text", text.Trim())))))
        {
            Note = $"Shared with {name}";
        }
        await RefreshAsync();
    }

    public async Task RenameAsync(FileEntry entry, string to)
    {
        if (!string.IsNullOrWhiteSpace(to) && to.Trim() != entry.Name)
        {
            await Do(() => service.AskAsync(Request.Make("move", ("from", Words.Joined(Path, entry.Name)), ("to", Words.Joined(Path, to.Trim())))));
        }
        await RefreshAsync();
    }

    public async Task DeleteAsync(FileEntry entry)
    {
        await Do(() => service.AskAsync(Request.Make("remove", ("path", Words.Joined(Path, entry.Name)))));
        await RefreshAsync();
    }

    public async Task NewFolderAsync(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            await Do(() => service.AskAsync(Request.Make("mkdir", ("path", Words.Joined(Path, name.Trim())))));
        }
        await RefreshAsync();
    }

    /// <summary>Copies files from this computer into the folder shown.</summary>
    public async Task AddFilesAsync(IReadOnlyList<string> from)
    {
        var added = 0;
        foreach (var f in from)
        {
            if (await Do(() => service.AskAsync(Request.Make("put", ("from", f), ("to", Path)))))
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
        _ = RefreshAsync();
    }

    public async Task SendAsync(string text)
    {
        if (Current == null || (string.IsNullOrWhiteSpace(text) && attaching.Count == 0))
        {
            return;
        }
        var who = Current.Id;
        var (to, changing) = (replying?.Id, editing?.Id);
        var files = new JsonArray(attaching.Select(p => (JsonNode?)JsonValue.Create(p)).ToArray());
        StopDoing();
        SendNoFiles();
        var request = changing != null
            ? Request.Make("edit-message", ("who", who), ("id", changing), ("text", text.Trim()))
            : Request.Make("say", ("who", who), ("text", text.Trim()), ("reply_to", to), ("attach", files));
        await Do(() => service.AskAsync(request));
        await RefreshAsync();
    }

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
        var who = Current.Id;
        var request = Request.Make("save-attachment", ("who", who), ("id", file.MessageId), ("index", file.Index), ("to", to));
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
    public async Task ReactAsync(string message, string text)
    {
        if (Current == null)
        {
            return;
        }
        var who = Current.Id;
        await Do(() => service.AskAsync(Request.Make("react", ("who", who), ("id", message), ("text", text))));
        await RefreshAsync();
    }

    public async Task TakeBackAsync(string message)
    {
        if (Current == null)
        {
            return;
        }
        var who = Current.Id;
        await Do(() => service.AskAsync(Request.Make("delete-message", ("who", who), ("id", message))));
        await RefreshAsync();
    }

    public async Task RenameAsync()
    {
        if (Current == null)
        {
            return;
        }
        var (who, name) = (Current.Id, Naming);
        await Do(() => service.AskAsync(Request.Make("contact", ("who", who), ("name", name))));
        await RefreshAsync();
    }

    /// <summary>A new name fills the field, unless the person is changing it.</summary>
    private void FillNaming()
    {
        if (Current == null)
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
        if (Current == null)
        {
            return;
        }
        var who = Current.Id;
        await Do(() => service.AskAsync(Request.Make("contact", ("who", who), ("setting", setting))));
        await RefreshAsync();
    }

    public void AskToRefuse()
    {
        if (Current != null)
        {
            RefuseAsks = $"This ends everything with {Current.Name} and hides them. They are not told. "
                + "What you already shared stays shared.";
        }
    }

    public void CancelRefuse() => RefuseAsks = "";

    public async Task RefuseAsync()
    {
        if (Current == null)
        {
            return;
        }
        var (who, name) = (Current.Id, Current.Name);
        if (await Do(() => service.AskAsync(Request.Make("contact", ("who", who), ("setting", "refuse")))))
        {
            Show(Page.Nobody);
            Note = $"{name} refused. They are not told.";
        }
    }

    public async Task MakeInvitationAsync(bool hostsOnly, string address)
    {
        var request = Request.Make("invite", ("hosts_only", hostsOnly));
        if (!string.IsNullOrWhiteSpace(address))
        {
            request["address"] = address.Trim();
        }
        await Do(async () =>
        {
            var reply = await service.AskAsync(request);
            Invitation = reply["code"]!.GetValue<string>();
            InvitationQr = Qr.Of(Invitation);
        });
    }

    public void ToggleQr() => ShowingQr = !ShowingQr;

    public async Task UseInvitationAsync(string code)
    {
        if (await Do(() => service.AskAsync(Request.Make("accept", ("code", code.Trim())))))
        {
            Note = "Connected.";
            Show(Page.Nobody);
        }
    }

    public async Task AddDeviceAsync(string code)
    {
        await Do(async () =>
        {
            var reply = await service.AskAsync(Request.Make("pair-type", ("code", code.Trim()))); 
            Note = $"{reply["name"]?.GetValue<string>()} is added.";
        });
        await RefreshAsync();
    }

    public async Task BeginSetupAsync()
    {
        await Do(async () =>
        {
            var begun = await service.AskAsync(Request.Make("setup-begin"));
            asked = begun["ask"]!.AsArray().Select(a => a!.GetValue<int>()).ToArray();
            var words = begun["words"]!.AsArray().Select((w, i) => $"{i + 1}. {w}").ToList();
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
        var answers = new JsonArray(first, second);
        await Do(() => service.AskAsync(Request.Make("setup-finish", ("name", name), ("answers", answers))));
        await RefreshAsync();
    }

    public async Task JoinDevicesAsync()
    {
        await Do(async () =>
        {
            var shown = await service.AskAsync(Request.Make("pair-show"));
            PairingCode = shown["code"]!.GetValue<string>();
            Step = SetupStep.Pairing;
        });
    }

    public async Task CallAsync()
    {
        if (Current == null)
        {
            return;
        }
        if (!Current.Trusted)
        {
            Note = Words.CallsOff(Current.Name);
            return;
        }
        var who = Current.Id;
        await Do(() => service.AskAsync(Request.Make("call-start", ("who", who))));
        await RefreshAsync();
    }

    public async Task AnswerAsync()
    {
        await Do(() => service.AskAsync(Request.Make("call-answer")));
        await RefreshAsync();
    }

    public async Task EndCallAsync()
    {
        await Do(() => service.AskAsync(Request.Make("call-end")));
        await RefreshAsync();
    }
}
