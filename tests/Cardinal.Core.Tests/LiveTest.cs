using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using Cardinal.Core;
using Cardinal.Core.Typed;
using Xunit;
using Xunit.Abstractions;

namespace Cardinal.Core.Tests;

/// <summary>
/// This client's logic against real daemons, over the same interface a window
/// uses. Each has its own home under a temporary directory. Skipped unless
/// CARDINAL_BIN names a `cardinal` binary.
/// </summary>
public sealed class Daemon : IDisposable
{
    private static readonly string Bin = Environment.GetEnvironmentVariable("CARDINAL_BIN") ?? "";
    private readonly Process process;
    public readonly string Home;
    public readonly int Port;
    public readonly ServiceLink Link;
    public readonly string Socket;
    private readonly IReadOnlyDictionary<string, string> environment;

    public static bool Available => File.Exists(Bin);

    /// <summary>
    /// The service alone, as a window that starts it has it: `cardinald`,
    /// built beside `cardinal`.
    /// </summary>
    public static string Alone => Path.Combine(Path.GetDirectoryName(Bin) ?? "", "cardinald");

    /// <summary>
    /// A service of its own. It sees no router unless `environment` names
    /// one (CARDINAL_TEST_ROUTER_MAC), and then asks one only on loopback,
    /// where nothing answers: no real router is ever asked.
    /// </summary>
    public Daemon(string root, string name, IReadOnlyDictionary<string, string>? environment = null)
    {
        this.environment = new Dictionary<string, string>
        {
            ["CARDINAL_TEST_ROUTER_MAC"] = "none",
            ["CARDINAL_TEST_GATEWAY"] = "127.0.0.1:9",
            // Nothing is said on this machine's networks: a service up to
            // 0.1.28 advertises a pairing code by multicast DNS even with
            // --no-discovery. Nor are releases looked for on the internet:
            // asked through loopback, where nothing answers.
            ["CARDINAL_TEST_MDNS_INTERFACE"] = "127.0.0.1",
            ["ALL_PROXY"] = "http://127.0.0.1:9",
        };
        foreach (var (k, v) in environment ?? new Dictionary<string, string>())
        {
            ((Dictionary<string, string>)this.environment)[k] = v;
        }
        Home = Path.Combine(root, name);
        Directory.CreateDirectory(Path.Combine(Home, "files"));
        var listener = new TcpSocket();
        Port = listener.Port;
        Socket = Path.Combine(Home, "s");
        var start = Info("daemon", "--no-discovery", "--listen", $"127.0.0.1:{Port}", "--no-mount");
        process = Process.Start(start)!;
        for (var i = 0; i < 200 && !File.Exists(Socket); i++)
        {
            Thread.Sleep(25);
        }
        Link = ServiceLink.At(Socket);
    }

    private ProcessStartInfo Info(params string[] args)
    {
        var info = new ProcessStartInfo(Bin) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args)
        {
            info.ArgumentList.Add(a);
        }
        info.Environment["CARDINAL_HOME"] = Home;
        info.Environment["CARDINAL_SOCKET"] = Socket;
        info.Environment["HOME"] = Home;
        foreach (var (k, v) in environment)
        {
            info.Environment[k] = v;
        }
        return info;
    }

    public string Cli(params string[] args)
    {
        using var p = Process.Start(Info(args))!;
        var errors = p.StandardError.ReadToEndAsync();
        var said = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return said + errors.Result;
    }

    public void Dispose()
    {
        if (!process.HasExited)
        {
            process.Kill();
        }
        process.WaitForExit();
    }
}

/// <summary>A free port.</summary>
public sealed class TcpSocket
{
    public int Port { get; }

    public TcpSocket()
    {
        var l = new TcpListener(System.Net.IPAddress.Loopback, 0);
        l.Start();
        Port = ((System.Net.IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
    }
}

public class LiveTest(ITestOutputHelper output)
{
    private static async Task Until(Func<Task<bool>> check, string what, int seconds = 20)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < end)
        {
            if (await check())
            {
                return;
            }
            await Task.Delay(100);
        }
        throw new TimeoutException(what);
    }

    /// <summary>Sets up a person the way the window does; their 24 words.</summary>
    private static async Task<string> SetUp(AppModel app, Daemon d, string name)
    {
        await app.RefreshAsync();
        Assert.Equal(Page.Setup, app.Page);
        await app.BeginSetupAsync();
        Assert.Equal(SetupStep.Words, app.Step);
        Assert.Equal(24, app.RecoveryWords.Count);
        var words = app.RecoveryWords.Select(w => w.Split(' ')[1]).ToList();
        var first = int.Parse(app.FirstAsked.Split(' ')[2]) - 1;
        var second = int.Parse(app.SecondAsked.Split(' ')[2]) - 1;
        app.WordsWritten();
        Assert.Empty(app.RecoveryWords);
        await app.FinishSetupAsync(name, "wrong", "words");
        Assert.Equal(Page.Setup, app.Page);
        await app.FinishSetupAsync(name, words[first], words[second]);
        await Until(async () => { await app.RefreshAsync(); return app.Page != Page.Setup; }, "setup");
        await Task.Yield();
        _ = d;
        return string.Join(" ", words);
    }

    /// <summary>
    /// After a call that starts a refresh and returns: a window does all on
    /// one thread, but here the refresh it started would run beside the next.
    /// </summary>
    private static async Task Settled(AppModel app)
    {
        await Task.Delay(300);
        await app.RefreshAsync();
    }

    /// <summary>
    /// "Is this your network?" asked where the service says, answered no and
    /// then marked in Settings; routers off and on for all devices and this
    /// one; read markers off (Ben does not see Ana read) and on: each judged
    /// by the service. A window's watch that says it is open is taken.
    /// </summary>
    [SkippableFact]
    public async Task TheNetworkQuestionAndSettingsAsTheServiceSaysThem()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana", new Dictionary<string, string>
        {
            ["CARDINAL_TEST_ROUTER_MAC"] = "02:00:00:00:00:76",
        });
        using var b = new Daemon(root, "Ben");
        var ana = new AppModel(a.Link);
        var ben = new AppModel(b.Link);
        await SetUp(ana, a, "Ana");
        await SetUp(ben, b, "Ben");
        Assert.True(ana.Network.Known);
        Assert.True(ana.Network.Ask);
        Assert.True(ana.AskingNetwork);
        // Ben's service sees no router: nothing is asked, and nothing is offered to mark.
        Assert.False(ben.Network.Known);
        Assert.False(ben.AskingNetwork);
        Assert.StartsWith("This computer cannot tell", ben.Network.Line);

        await ana.AnswerNetworkAsync(false);
        Assert.False(ana.AskingNetwork);
        var said = await a.Link.AskAsync(Request.Make("network"));
        Assert.True(said["answered"]!.GetValue<bool>());
        Assert.False(said["mine"]!.GetValue<bool>());
        Assert.Equal("The network this computer is on is not yours.", ana.Network.Line);

        ana.Show(Page.Settings);
        await Settled(ana);
        Assert.False(ana.AskingNetwork);
        Assert.Equal("Its router: 02:00:00:00:00:76", ana.Network.RouterLine);
        await ana.AnswerNetworkAsync(true);
        Assert.True((await a.Link.AskAsync(Request.Make("network")))["mine"]!.GetValue<bool>());
        Assert.Equal("The network this computer is on is yours.", ana.Network.Line);

        Assert.True(ana.Routers.Everywhere);
        await ana.SetRoutersAsync(false, thisDevice: false);
        Assert.False((await a.Link.AskAsync(Request.Make("router")))["everywhere"]!.GetValue<bool>());
        Assert.False(ana.Routers.Everywhere);
        Assert.False(ana.Routers.On);
        await ana.SetRoutersAsync(true, thisDevice: false);
        Assert.True((await a.Link.AskAsync(Request.Make("router")))["everywhere"]!.GetValue<bool>());
        await ana.SetRoutersAsync(false, thisDevice: true);
        Assert.False((await a.Link.AskAsync(Request.Make("router")))["this_device"]!.GetValue<bool>());
        Assert.False(ana.Routers.ThisDevice);
        Assert.True(ana.Routers.Everywhere);
        await ana.SetRoutersAsync(true, thisDevice: true);
        Assert.True((await a.Link.AskAsync(Request.Make("router")))["this_device"]!.GetValue<bool>());
        Assert.True(ana.Routers.ThisDevice);

        // Read markers: on unless turned off.
        Assert.True(ana.ReadMarkersSaid);
        Assert.True(ana.ReadMarkersOn);
        await ana.SetReadMarkersAsync(false);
        Assert.False(ana.ReadMarkersOn);
        Assert.False((await a.Link.AskAsync(Request.Make("status")))["read_markers"]!.GetValue<bool>());

        await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
        await ben.UseInvitationAsync(ana.Invitation);
        await Until(async () => { await ana.RefreshAsync(); return ana.People.Count == 1; }, "ana lists ben");
        await Until(async () => { await ben.RefreshAsync(); return ben.People.Count == 1; }, "ben lists ana");
        // The service says what Ana is told of Ben's always-on devices; he has none, so nothing is shown.
        Assert.True(ben.People[0].ReachSaid);
        ben.Show(Page.Chat, ben.People[0]);
        Assert.False(ben.HaveAlwaysOn);
        Assert.False(ben.ShowsHosts);

        await ben.SendAsync("did you read this?");
        await Until(async () => { await ana.RefreshAsync(); return ana.People[0].Unread == 1; }, "the message at Ana's");
        ana.Show(Page.Chat, ana.People[0]);
        await Until(async () => { await ana.RefreshAsync(); return ana.People[0].Unread == 0; }, "read at Ana's");
        await Task.Delay(3000);
        await ben.RefreshAsync();
        Assert.NotEqual("read", ben.Messages.Single().State);

        ana.Show(Page.Settings);
        await Settled(ana);
        await ana.SetReadMarkersAsync(true);
        Assert.True(ana.ReadMarkersOn);
        await ben.SendAsync("and this?");
        ana.Show(Page.Chat, ana.People[0]);
        await Until(async () =>
        {
            await ana.RefreshAsync();
            await ben.RefreshAsync();
            return ben.Messages.Count == 2 && ben.Messages[^1].State == "read";
        }, "read travels back once on", 30);

        // A watch that says a window is open is a watch: news comes on it,
        // after what was kept while no window watched: Ben, made a contact
        // by Ana's invitation (`new contact`, 3).
        await using var watch = await a.Link.StreamAsync(WindowOpen.Watch);
        var kept = (Value.Record)Value.Decode((await watch.ReceiveAsync())!);
        Assert.Equal(3L, kept.Uint(0));
        var first = (Value.Record)Value.Decode((await watch.ReceiveAsync())!);
        Assert.Equal(Interface.Changed, first.Uint(0));
        Assert.NotNull(first.Uint(1));
    }

    /// <summary>A call that meets someone on another call says so.</summary>
    [SkippableFact]
    public async Task ACallThatMeetsSomeoneOnAnotherCallSaysSo()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Sam");
        using var c = new Daemon(root, "Cy");
        var ana = new AppModel(a.Link);
        var sam = new AppModel(b.Link);
        var cy = new AppModel(c.Link);
        await SetUp(ana, a, "Ana");
        await SetUp(sam, b, "Sam");
        await SetUp(cy, c, "Cy");
        await sam.MakeInvitationAsync(false, $"127.0.0.1:{b.Port}");
        await ana.UseInvitationAsync(sam.Invitation);
        await sam.MakeInvitationAsync(false, $"127.0.0.1:{b.Port}");
        await cy.UseInvitationAsync(sam.Invitation);
        await Until(async () => { await ana.RefreshAsync(); await cy.RefreshAsync(); return ana.People.Count == 1 && cy.People.Count == 1; }, "they meet Sam");
        await c.Link.AskAsync(Request.Make("call-start", ("who", cy.People.Single().Id.Hex)));
        await Until(async () => (await b.Link.AskAsync(Request.Make("call")))["call"]?["state"]?.GetValue<string>() == "ringing", "Cy rings Sam");
        await ana.RefreshAsync();
        await a.Link.AskAsync(Request.Make("call-start", ("who", ana.People.Single().Id.Hex)));
        await Until(async () => { await ana.RefreshAsync(); return ana.Note == "Sam is on another call."; }, "said Sam is busy");
        await c.Link.AskAsync(Request.Make("call-end"));
    }

    /// <summary>Files from this computer's disk, from Send to: copied in quietly, or sent with a word.</summary>
    [SkippableFact]
    public async Task FilesSentToCardinalAreSharedWithOrWithoutAMessage()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Sam");
        var ana = new AppModel(a.Link);
        var sam = new AppModel(b.Link);
        await SetUp(ana, a, "Ana");
        await SetUp(sam, b, "Sam");
        await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
        await sam.UseInvitationAsync(ana.Invitation);
        await Until(async () => { await ana.RefreshAsync(); await sam.RefreshAsync(); return ana.People.Count == 1 && sam.People.Count == 1; }, "they meet");
        var samsAna = sam.People.Single().Id;
        async Task<List<string>> AtSams() =>
            [.. (await b.Link.AskAsync(Request.Make("files", ("path", "People/Ana"))))["files"]!.AsArray()
                .Select(f => f!["name"]!.GetValue<string>())];
        async Task<JsonArray> Said() =>
            (await b.Link.AskAsync(Request.Make("messages", ("who", samsAna.Hex))))["messages"]!.AsArray();

        var report = Path.Combine(root, "report.txt");
        File.WriteAllText(report, "the report\n");
        var trip = Directory.CreateDirectory(Path.Combine(root, "trip")).FullName;
        File.WriteAllText(Path.Combine(trip, "plan.txt"), "the plan\n");
        var who = (await ana.SharableAsync()).Single();
        Assert.Equal("People/Sam", await ana.SharedFolderAsync(who.Id));

        await ana.ShareFromDiskAsync([report, trip], who.Id, who.Name, " ");
        Assert.Equal("Shared with Sam", ana.Note);
        await Until(async () => (await AtSams()) is var at && at.Contains("report.txt") && at.Contains("trip"), "both at Sam's");
        Assert.Empty(await Said());

        var letter = Path.Combine(root, "letter.txt");
        File.WriteAllText(letter, "a letter\n");
        await ana.ShareFromDiskAsync([letter], who.Id, who.Name, "for you");
        await Until(async () => (await Said()).Any(m => m!["text"]!.GetValue<string>() == "for you"
            && m["attachments"]!.AsArray().Single()!["name"]!.GetValue<string>() == "letter.txt"), "the letter, said");
        await Until(async () => (await AtSams()).Contains("letter.txt"), "the letter in the folder too");

        // A link is shared as what it leads to, not as a link to a place on this computer.
        var notes = Path.Combine(root, "notes.txt");
        File.WriteAllText(notes, "some notes\n");
        var link = Path.Combine(root, "notes-link");
        File.CreateSymbolicLink(link, notes);
        await ana.ShareFromDiskAsync([link], who.Id, who.Name, "");
        await Until(async () => (await AtSams()).Contains("notes.txt"), "what the link leads to at Sam's");
        var listed = (await b.Link.AskAsync(Request.Make("files", ("path", "People/Ana"))))["files"]!.AsArray()
            .Single(f => f!["name"]!.GetValue<string>() == "notes.txt");
        Assert.Equal(11, listed!["size"]!.GetValue<long>());

        // A message with only a folder is still said.
        var album = Directory.CreateDirectory(Path.Combine(root, "album")).FullName;
        File.WriteAllText(Path.Combine(album, "a.txt"), "a\n");
        await ana.ShareFromDiskAsync([album], who.Id, who.Name, "the album");
        await Until(async () => (await Said()).Any(m => m!["text"]!.GetValue<string>() == "the album"), "the album's message");
        await Until(async () => (await AtSams()).Contains("album"), "the album in the folder");
    }

    [SkippableFact]
    public async Task FilesGoBetweenTwoPeople()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Sam");
        var ana = new AppModel(a.Link);
        var sam = new AppModel(b.Link);
        await SetUp(ana, a, "Ana");
        await SetUp(sam, b, "Sam");
        await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
        await sam.UseInvitationAsync(ana.Invitation);
        await Until(async () => { await ana.RefreshAsync(); await sam.RefreshAsync(); return ana.People.Count == 1 && sam.People.Count == 1; }, "they meet");

        // Sam adds a file to the folder he shares with Ana.
        var plan = Path.Combine(root, "plan.txt");
        File.WriteAllText(plan, "the plan\n");
        sam.Show(Page.Files);
        await Settled(sam);
        Assert.Equal("Files", sam.FilesTitle);
        Assert.True(sam.Files.Single().Category);
        await sam.OpenAsync(sam.Files.Single());
        Assert.True(sam.Place.Category);
        await sam.OpenAsync(sam.Files.Single());
        Assert.True(sam.Place.Shared);
        Assert.StartsWith("Shared with", sam.FilesNote);
        await sam.AddFilesAsync([plan]);
        Assert.Contains(sam.Files, f => f.Name == "plan.txt");

        // Ana opens it, and keeps a copy.
        ana.Show(Page.Files);
        await Settled(ana);
        await ana.OpenAsync(ana.Files.Single());
        await ana.OpenAsync(ana.Files.Single());
        await Until(async () => { await ana.RefreshAsync(); return ana.Files.Any(f => f.Name == "plan.txt"); }, "the plan at Ana's");
        string? opened = null;
        ana.Opening += f => opened = f;
        await ana.OpenAsync(ana.Files.Single(f => f.Name == "plan.txt"));
        Assert.Equal("the plan\n", File.ReadAllText(opened!));
        await ana.SaveToMineAsync(ana.Files.Single(f => f.Name == "plan.txt"));
        Assert.Equal("Saved to your files", ana.Note);

        // At the top of her files: share it with a word, rename, delete, a folder.
        ana.UpFolder();
        await Settled(ana);
        ana.UpFolder();
        await Settled(ana);
        var mine = ana.Files.Single(f => f.Name == "plan.txt");
        var who = (await ana.SharableAsync()).Single();
        await ana.ShareAsync(mine, who.Id, who.Name, "here it is");
        var samsAna = sam.People.Single().Id;
        await Until(async () =>
        {
            var said = await b.Link.AskAsync(Request.Make("messages", ("who", samsAna.Hex)));
            return said["messages"]!.AsArray().Any(m => m!["text"]!.GetValue<string>() == "here it is"
                && m["attachments"]!.AsArray().Single()!["name"]!.GetValue<string>() == "plan.txt");
        }, "the message at Sam's");
        await ana.RenameAsync(mine, "plan-2.txt");
        Assert.Contains(ana.Files, f => f.Name == "plan-2.txt");
        await ana.DeleteAsync(ana.Files.Single(f => f.Name == "plan-2.txt"));
        Assert.DoesNotContain(ana.Files, f => f.Name.StartsWith("plan", StringComparison.Ordinal));
        await ana.NewFolderAsync("trip");
        Assert.Contains(ana.Files, f => f.Name == "trip" && f.Folder);

        // A picture that comes with a message is shown.
        var picture = Path.Combine(root, "photo.png");
        File.WriteAllBytes(picture, Enumerable.Range(0, 30_000).Select(n => (byte)(n * 7 % 251)).ToArray());
        sam.Show(Page.Chat, sam.People.Single());
        sam.AddFile(picture);
        await sam.SendAsync("a picture");
        ana.Show(Page.Chat, ana.People.Single());
        await Until(async () => { await ana.RefreshAsync(); return ana.Messages.Any(m => m.Files.Any(f => f.Picture != null)); }, "the picture here");
        var shown = ana.Messages.SelectMany(m => m.Files).Single(f => f.IsPicture);
        Assert.Equal(File.ReadAllBytes(picture), File.ReadAllBytes(shown.Picture!));
    }

    /// <summary>
    /// Versions… and Recently deleted, against the service: an earlier
    /// version opened without bringing it back, then restored; a file
    /// deleted and brought back; two deleted of one name beside a third,
    /// each brought back, one under another name (D90), with no id asked for
    /// the last.
    /// </summary>
    [SkippableFact]
    public async Task VersionsAndRecentlyDeletedBringFilesBack()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        var ana = new AppModel(a.Link);
        await SetUp(ana, a, "Ana");
        ana.Show(Page.Files);
        await Settled(ana);
        var plan = Path.Combine(root, "plan.txt");
        File.WriteAllText(plan, "the plan\n");
        await ana.AddFilesAsync([plan]);
        File.WriteAllText(plan, "a changed plan\n");
        await a.Link.AskAsync(Request.Make("write", ("from", plan), ("path", "plan.txt")));
        string Content()
        {
            var to = Path.Combine(root, $"saved-{Guid.NewGuid()}");
            a.Link.AskAsync(Request.Make("save", ("path", "plan.txt"), ("to", to))).GetAwaiter().GetResult();
            return File.ReadAllText(to);
        }
        Assert.Equal("a changed plan\n", Content());

        var (versions, error) = await ana.VersionsAsync("plan.txt");
        Assert.Null(error);
        Assert.Equal(2, versions.Count);
        Assert.True(versions[0].Current);
        Assert.All(versions, v => Assert.StartsWith("From ", FileHistory.VersionLine(v)));
        string? opened = null;
        ana.Opening += f => opened = f;
        await ana.OpenVersionAsync("plan.txt", "plan.txt", versions[1].Version);
        Assert.Equal("plan.txt", Path.GetFileName(opened));
        Assert.Equal("the plan\n", File.ReadAllText(opened!));
        // Opened again, after its copy was changed where it was opened: a
        // copy of that version again, where before `save` refused ("… is
        // there already"), the copy opened first being still there.
        var first = opened!;
        File.WriteAllText(first, "changed where it was opened\n");
        opened = null;
        await ana.OpenVersionAsync("plan.txt", "plan.txt", versions[1].Version);
        Assert.NotNull(opened);
        Assert.NotEqual(first, opened);
        Assert.Equal("plan.txt", Path.GetFileName(opened));
        Assert.Equal("the plan\n", File.ReadAllText(opened!));
        Assert.Equal("changed where it was opened\n", File.ReadAllText(first));
        Assert.Equal("a changed plan\n", Content());
        Assert.True(await ana.RestoreVersionAsync("plan.txt", versions[1].Version));
        Assert.Equal("Restored", ana.Note);
        Assert.Equal("the plan\n", Content());
        Assert.Equal(3, (await ana.VersionsAsync("plan.txt")).Versions.Count);

        await ana.DeleteAsync(ana.Files.Single(f => f.Name == "plan.txt"));
        var (gone, _) = await ana.DeletedAsync("");
        var d = gone.Single(g => g.Name == "plan.txt");
        Assert.True(d.Mine);
        Assert.StartsWith("Deleted ", FileHistory.DeletedLine(d, DateTime.Now));
        Assert.True(await ana.UndeleteAsync("", d, gone));
        Assert.Equal("Restored plan.txt", ana.Note);
        Assert.Equal("the plan\n", Content());

        // Two of one name deleted, beside a third.
        var at = Path.Combine(root, "a.txt");
        async Task Put(string words)
        {
            File.WriteAllText(at, words);
            await a.Link.AskAsync(Request.Make("put", ("from", at), ("to", "")));
        }
        await Put("first\n");
        await a.Link.AskAsync(Request.Make("move", ("from", "a.txt"), ("to", "keep.txt")));
        foreach (var words in new[] { "second\n", "third\n" })
        {
            await Put(words);
            await a.Link.AskAsync(Request.Make("remove", ("path", "a.txt")));
        }
        await a.Link.AskAsync(Request.Make("move", ("from", "keep.txt"), ("to", "a.txt")));
        (gone, _) = await ana.DeletedAsync("");
        Assert.Equal(2, gone.Count(g => g.Name == "a.txt"));
        Assert.True(await ana.UndeleteAsync("", gone.First(g => g.Name == "a.txt"), gone));
        Assert.StartsWith("Restored as a (", ana.Note);
        (gone, _) = await ana.DeletedAsync("");
        Assert.True(await ana.UndeleteAsync("", gone.Single(g => g.Name == "a.txt"), gone));
        await Settled(ana);
        Assert.Equal(3, ana.Files.Count(f => f.Name.StartsWith("a", StringComparison.Ordinal)));
    }

    [SkippableFact]
    public async Task TwoPeopleMeetTalkAndCall()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Sam");
        var ana = new AppModel(a.Link);
        var sam = new AppModel(b.Link);
        await SetUp(ana, a, "Ana");
        await SetUp(sam, b, "Sam");

        await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
        Assert.StartsWith("cardinal:", ana.Invitation);
        Assert.False(ana.ShowingQr);
        ana.ToggleQr();
        Assert.Equal("Hide QR code", ana.QrButton);
        // Sam reads the invitation off Ana's screen.
        await sam.UseInvitationAsync(QrTest.Read(ana.InvitationQr!), "QR code");
        await Until(async () => { await ana.RefreshAsync(); return ana.People.Count == 1; }, "ana lists sam");
        await sam.RefreshAsync();
        var toSam = ana.People[0];
        var toAna = sam.People[0];
        var samsAna = (await b.Link.AskAsync(Request.Make("contacts")))["contacts"]!.AsArray().Single();
        Assert.Equal("QR code", samsAna!["met"]?["via"]?.GetValue<string>());

        ana.Show(Page.Chat, toSam);
        await ana.SendAsync("hello from Windows");
        sam.Show(Page.Chat, toAna);
        await Until(async () =>
        {
            await sam.RefreshAsync();
            return sam.Messages.Count == 1;
        }, "the message arrives");
        Assert.Equal("hello from Windows", sam.Messages[0].Text);
        await Until(async () =>
        {
            await ana.RefreshAsync();
            return ana.Messages.Count == 1 && ana.Messages[0].State == "read";
        }, "read travels back");
        Assert.EndsWith("· Read", ana.Messages[0].Line);

        // What Ana calls Sam fills the field, typing is not undone by news, and
        // Sam is told nothing.
        Assert.Equal(toSam.Name, ana.Naming);
        ana.Naming = "Samuel";
        await ana.RefreshAsync();
        Assert.Equal("Samuel", ana.Naming);
        await ana.RenameAsync();
        Assert.Equal("Samuel", ana.Current!.Name);
        var listed = await a.Link.AskAsync(Request.Make("contacts"));
        Assert.Equal("Samuel", listed["contacts"]![0]!["name"]!.GetValue<string>());
        await sam.RefreshAsync();
        Assert.Equal(toAna.Name, sam.People[0].Name);
        // A reply, an edit, a reaction and taking a message back.
        var hers = ana.Messages[0];
        sam.StartReply(sam.Messages[0]);
        await sam.SendAsync("hi back");
        await Until(async () => { await ana.RefreshAsync(); return ana.Messages.Count == 2; }, "the reply");
        Assert.Equal("Replying to you: hello from Windows", ana.Messages[1].Quote);
        ana.StartEdit(hers);
        Assert.Equal("Editing your message", ana.Doing);
        await ana.SendAsync("hello, from Windows");
        Assert.Equal("", ana.Doing);
        await Until(async () => { await sam.RefreshAsync(); return sam.Messages[0].Text == "hello, from Windows"; }, "the edit");
        Assert.Contains("Edited", sam.Messages[0].Line);
        await sam.ReactAsync(sam.Messages[0].Id, "👍");
        await Until(async () => { await ana.RefreshAsync(); return ana.Messages[0].HasReactions; }, "the reaction");
        Assert.Equal("👍", ana.Messages[0].Shown[0].Label);
        Assert.False(ana.Messages[0].Shown[0].Mine);
        await ana.TakeBackAsync(hers.Id);
        await Until(async () => { await sam.RefreshAsync(); return sam.Messages.Count == 1; }, "taken back");
        Assert.Equal("Replying to a message that was deleted", sam.Messages[0].Quote);

        // A file with a message, saved whole on the other side.
        var plans = System.IO.Path.Combine(root, "plans.pdf");
        await File.WriteAllBytesAsync(plans, Enumerable.Range(0, 300_000).Select(i => (byte)(i * 7)).ToArray());
        ana.AddFile(plans);
        Assert.Equal("Sending with your message: plans.pdf", ana.AttachedLine);
        await ana.SendAsync("the plans");
        Assert.Equal("", ana.AttachedLine);
        await Until(async () => { await sam.RefreshAsync(); return sam.Messages.Any(m => m.Files.Count == 1); }, "the file");
        var file = sam.Messages.First(m => m.Files.Count == 1).Files[0];
        Assert.Equal("plans.pdf · 300.0 kB", file.Line);
        var got = System.IO.Path.Combine(root, "got.pdf");
        await sam.SaveFileAsync(file, got);
        Assert.Equal(await File.ReadAllBytesAsync(plans), await File.ReadAllBytesAsync(got));

        // A name changed elsewhere, on another of Ana's devices, fills it too.
        await a.Link.AskAsync(Request.Make("contact", ("who", toSam.Id.Hex), ("name", "Sam")));
        await ana.RefreshAsync();
        Assert.Equal("Sam", ana.Naming);

        await Until(async () =>
        {
            var c = await a.Link.AskAsync(Request.Make("contacts"));
            return c["contacts"]![0]!["connected"]?.GetValue<bool>() == true;
        }, "connected");
        await ana.CallAsync();
        await Until(async () => { await sam.RefreshAsync(); return sam.Page == Page.Call; }, "it rings");
        Assert.Equal("Is calling you", sam.CallStanding);
        await sam.AnswerAsync();
        await Until(async () => { await ana.RefreshAsync(); return ana.CallState == "live"; }, "answered");

        await using var lineA = await CallLine.OpenAsync(a.Link);
        await using var lineS = await CallLine.OpenAsync(b.Link);
        var heard = new List<short>();
        var stop = new CancellationTokenSource();
        var listening = Task.Run(async () =>
        {
            try
            {
                await lineS.ListenAsync(pcm => { lock (heard) { heard.AddRange(pcm); } }, stop.Token);
            }
            catch (OperationCanceledException)
            {
            }
        });
        await Task.Delay(200);
        var tone = new short[CallLine.FrameSamples];
        for (var f = 0; f < 100; f++)
        {
            for (var i = 0; i < tone.Length; i++)
            {
                var t = (f * tone.Length + i) / (double)CallLine.Rate;
                tone[i] = (short)(9000 * Math.Sin(2 * Math.PI * 440 * t));
            }
            await lineA.SendAsync(tone);
            await Task.Delay(20);
        }
        await Task.Delay(300);
        await stop.CancelAsync();
        await listening;
        output.WriteLine($"heard {lineS.Frames} frames, lost {lineS.Lost}");
        Assert.True(lineS.Frames >= 90, $"heard {lineS.Frames}");
        Assert.True(Strength(heard, 440) > 10 * Strength(heard, 880));

        await ana.EndCallAsync();
        await Until(async () => { await sam.RefreshAsync(); return sam.CallState == ""; }, "hung up");
    }

    /// <summary>Three people the way the window makes them: Carol knows Ana and Ben, who do not know each other.</summary>
    private static async Task<(AppModel Carol, AppModel Ana, AppModel Ben)> ThreeAsync(Daemon c, Daemon a, Daemon b)
    {
        var (carol, ana, ben) = (new AppModel(c.Link), new AppModel(a.Link), new AppModel(b.Link));
        await SetUp(carol, c, "Carol");
        await SetUp(ana, a, "Ana");
        await SetUp(ben, b, "Ben");
        await carol.MakeInvitationAsync(false, $"127.0.0.1:{c.Port}");
        await ana.UseInvitationAsync(carol.Invitation);
        await carol.MakeInvitationAsync(false, $"127.0.0.1:{c.Port}");
        await ben.UseInvitationAsync(carol.Invitation);
        await Until(async () =>
        {
            await carol.RefreshAsync();
            await ana.RefreshAsync();
            await ben.RefreshAsync();
            return carol.People.Count == 2 && ana.People.Count == 1 && ben.People.Count == 1;
        }, "they meet");
        // What Carol calls them is what the others see of them in her groups.
        foreach (var (them, name) in new[] { (c, "Ana"), (c, "Ben") })
        {
            var id = carol.People.Single(p => p.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase)).Id;
            await them.Link.AskAsync(Request.Make("contact", ("who", id.Hex), ("name", name)));
        }
        foreach (var (them, d) in new[] { (ana, a), (ben, b) })
        {
            await d.Link.AskAsync(Request.Make("contact", ("who", them.People.Single().Id.Hex), ("name", "Carol")));
        }
        await Until(async () =>
        {
            await carol.RefreshAsync();
            var connected = await c.Link.AskAsync(Request.Make("contacts"));
            return connected["contacts"]!.AsArray().All(x => x!["connected"]?.GetValue<bool>() == true);
        }, "carol is connected to both");
        await ana.RefreshAsync();
        await ben.RefreshAsync();
        return (carol, ana, ben);
    }

    [SkippableFact]
    public async Task TheWindowSaysWhetherTheMachineIsPluggedIn()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var d = new Daemon(root, "Ana");
        var plugged = false;
        var app = new AppModel(d.Link) { PluggedIn = () => plugged };
        await app.TellConditionsAsync();
        var said = await d.Link.AskAsync(Request.Make("conditions"));
        Assert.False(said["plugged_in"]!.GetValue<bool>());
        Assert.False(said["helps"]!.GetValue<bool>());
        plugged = true;
        await app.TellConditionsAsync();
        said = await d.Link.AskAsync(Request.Make("conditions"));
        Assert.True(said["helps"]!.GetValue<bool>());
        // A window that cannot tell says nothing.
        app.PluggedIn = () => null;
        await app.TellConditionsAsync();
        said = await d.Link.AskAsync(Request.Make("conditions"));
        Assert.True(said["plugged_in"]!.GetValue<bool>());
    }

    [SkippableFact]
    public async Task AGroupIsMadeOfferedJoinedTalkedInAndCalled()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var c = new Daemon(root, "Carol");
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Ben");
        var (carol, ana, ben) = await ThreeAsync(c, a, b);
        var (toAna, toBen) = (carol.People.Single(p => p.Name == "Ana"), carol.People.Single(p => p.Name == "Ben"));

        // Carol makes it, and is shown it.
        await carol.NewGroupAsync("Garden", [toAna.Id, toBen.Id]);
        Assert.Equal(Page.Chat, carol.Page);
        var garden = Assert.IsType<Group>(carol.Current);
        Assert.Equal("Garden", garden.Name);
        Assert.Equal("3 people", garden.Header);
        Assert.Equal("Call everyone", carol.CallButton);
        Assert.Equal("Details", carol.SideButton);
        Assert.Contains(carol.Talks, t => t is Group { Name: "Garden" });

        // Each is offered it above everything, and joins.
        foreach (var them in new[] { ana, ben })
        {
            await Until(async () => { await them.RefreshAsync(); return them.Waiting.Any(w => w.IsOffer); }, "offered");
            var offer = them.Waiting.Single();
            Assert.Equal("Carol added you to Garden.", offer.Text);
            Assert.Equal("Join", offer.Yes);
            Assert.Empty(them.Groups);
            await them.RespondAsync(offer, true);
            Assert.Empty(them.Waiting);
            Assert.Equal("Garden", them.Current?.Name);
            Assert.IsType<Group>(them.Current);
            Assert.Equal(Page.Chat, them.Page);
        }

        // Ana writes; Ben, who does not know her, has it through Carol, by the name Carol gave her.
        await ana.SendAsync("hello garden");
        await Until(async () => { await ben.RefreshAsync(); return ben.Messages.Any(m => m.Text == "hello garden"); }, "it reaches ben");
        var hers = ben.Messages.Single(m => m.Text == "hello garden");
        Assert.Equal("Ana", hers.Writer);
        Assert.Equal("Garden", ben.Talks[0].Name);
        Assert.Equal("Ana: hello garden", ben.Talks[0].Preview);
        carol.Show(Page.Chat, carol.Groups.Single());
        await Until(async () => { await carol.RefreshAsync(); return carol.Messages.Any(m => m.Text == "hello garden"); }, "it reaches carol");
        Assert.Equal("Ana", carol.Messages.Single().Writer);
        // Ana's own names nobody, and is read once both opened it.
        await Until(async () => { await ana.RefreshAsync(); return ana.Messages.Single().State == "read"; }, "read by both");
        Assert.Null(ana.Messages.Single().Writer);
        Assert.EndsWith("Read", ana.Messages.Single().Line);

        // A reply, a reaction, an edit and a delete, in a group.
        ben.StartReply(hers);
        await ben.SendAsync("hi ana");
        await Until(async () => { await ana.RefreshAsync(); return ana.Messages.Any(m => m.Text == "hi ana"); }, "the reply");
        var reply = ana.Messages.Single(m => m.Text == "hi ana");
        Assert.Equal("Ben", reply.Writer);
        Assert.Equal("Replying to you: hello garden", reply.Quote);
        await Until(async () => { await carol.RefreshAsync(); return carol.Messages.Any(m => m.Text == "hi ana"); }, "carol has the reply");
        Assert.Equal("Replying to Ana: hello garden", carol.Messages.Single(m => m.Text == "hi ana").Quote);
        await carol.ReactAsync(reply.Id, "👍");
        await Until(async () => { await ben.RefreshAsync(); return ben.Messages.Any(m => m.HasReactions); }, "the reaction");
        Assert.Equal("👍", ben.Messages.Single(m => m.Text == "hi ana").Shown.Single().Label);
        ana.StartEdit(ana.Messages.Single(m => m.Mine));
        await ana.SendAsync("hello, garden");
        await Until(async () => { await ben.RefreshAsync(); return ben.Messages.Any(m => m.Text == "hello, garden"); }, "the edit");
        Assert.Contains("Edited", ben.Messages.Single(m => m.Text == "hello, garden").Line);
        await ben.TakeBackAsync(ben.Messages.Single(m => m.Mine).Id);
        await Until(async () => { await ana.RefreshAsync(); return ana.Messages.All(m => m.Text != "hi ana"); }, "taken back");

        // Who is in it, and what can be done about each.
        await Settled(ben);
        Assert.Equal(["Ana", "Carol", "You"], ben.Members.Select(m => m.Name).Order());
        Assert.True(ben.Members.Single(m => m.Name == "Ana").Meetable);
        Assert.False(ben.Members.Single(m => m.Name == "Carol").Meetable);
        // A member may change nothing about anyone; the owner may take out
        // anyone else and change their role (AGroupMovesOn does both).
        Assert.DoesNotContain(ben.Members, m => m.CanTakeOut || m.CanChangeRole);
        Assert.False(ben.CanAddPeople);
        await Settled(carol);
        Assert.True(carol.Members.Where(m => !m.You).All(m => m.CanTakeOut && m.CanChangeRole));
        // Make admin is a button of its own (D92's group-role); Change role… offers the rest.
        Assert.Equal(["reader", "member"], carol.Members.First(m => !m.You).RolesOffered);
        Assert.True(carol.Members.Where(m => !m.You).All(m => m.CanMakeAdmin));
        Assert.DoesNotContain(ben.Members, m => m.CanMakeAdmin);
        Assert.DoesNotContain(carol.Members.Where(m => m.You), m => m.CanTakeOut || m.CanChangeRole);
        // Only its owner takes someone out: the service says so in words,
        // which are shown, and nobody is taken out.
        await ben.RemoveAsync(ben.Members.Single(m => m.Name == "Ana"));
        Assert.Contains("only the owner of Garden", ben.Note);
        await Settled(carol);
        Assert.Equal(3, carol.Members.Count);
        Assert.Equal(3, carol.Groups.Single().Members);
        Assert.Empty(carol.GroupNotes);

        // Carol calls everyone; both ring headed by Carol, saying it is a
        // group call, with whom, and who looks after it (api 3), and answer.
        await carol.CallAsync();
        Assert.Equal("Ringing", carol.CallStanding);
        foreach (var them in new[] { ana, ben })
        {
            await Until(async () => { await them.RefreshAsync(); return them.Page == Page.Call; }, "it rings");
            Assert.Equal("Carol", them.CallName);
            Assert.Equal("", them.CallStanding);
            Assert.Equal($"Group call with {(them == ana ? "Ben" : "Ana")}", them.RingWith);
            Assert.Equal("Looked after by Carol", them.RingLookedAfter);
            Assert.Equal("", them.RingJoins);
            Assert.True(them.ShowsAnswer);
            Assert.True(them.CallInGroup);
            Assert.Equal("Leave call", them.EndButton);
            await them.AnswerAsync();
        }
        await Until(async () => { await carol.RefreshAsync(); return carol.CallCount == "3 on the call"; }, "carol links both");

        // Every voice reaches everyone else, apart: Ana and Ben through Carol.
        (string Name, ServiceLink Link, double Hz)[] people = [("Carol", c.Link, 330.0), ("Ana", a.Link, 440.0), ("Ben", b.Link, 660.0)];
        var lines = new List<CallLine>();
        foreach (var p in people)
        {
            lines.Add(await CallLine.OpenAsync(p.Link, group: true));
        }
        var heard = people.Select(_ => new Dictionary<Id, List<short>>()).ToArray();
        var stop = new CancellationTokenSource();
        var listening = lines.Select((l, i) => Task.Run(async () =>
        {
            try
            {
                await l.ListenAsync((voice, pcm) =>
                {
                    lock (heard[i])
                    {
                        if (!heard[i].TryGetValue(voice, out var got))
                        {
                            heard[i][voice] = got = [];
                        }
                        got.AddRange(pcm);
                    }
                }, stop.Token);
            }
            catch (OperationCanceledException)
            {
            }
        })).ToList();
        await Task.Delay(300);
        // Ben is silent for half a second first, and nothing of it goes.
        const int silent = 25;
        const int spoken = 100;
        for (var f = 0; f < silent + spoken; f++)
        {
            for (var i = 0; i < people.Length; i++)
            {
                var talking = i != 2 || f >= silent;
                var pcm = new short[CallLine.FrameSamples];
                for (var n = 0; talking && n < pcm.Length; n++)
                {
                    pcm[n] = (short)(9000 * Math.Sin(2 * Math.PI * people[i].Hz * (f * pcm.Length + n) / CallLine.Rate));
                }
                await lines[i].SendAsync(pcm);
            }
            await Task.Delay(20);
        }
        await Task.Delay(500);
        await stop.CancelAsync();
        await Task.WhenAll(listening);
        for (var i = 0; i < people.Length; i++)
        {
            var voices = heard[i];
            output.WriteLine($"{people[i].Name} heard {voices.Count} voices: "
                + string.Join(", ", voices.Select(v => $"{v.Key} {v.Value.Count / CallLine.FrameSamples} frames")));
            var others = people.Where((_, j) => j != i).Select(p => p.Hz).ToList();
            Assert.Equal(2, voices.Count);
            // Each voice is one of the others, alone.
            var whose = voices.Values.Select(v => others.MaxBy(hz => Strength(v, hz))).ToList();
            Assert.Equal(others.Order(), whose.Order());
            foreach (var v in voices.Values)
            {
                var hz = others.MaxBy(h => Strength(v, h));
                Assert.True(others.Where(h => h != hz).All(h => Strength(v, hz) > 10 * Strength(v, h)), $"{people[i].Name} heard voices mixed");
            }
        }
        var bensAtCarol = heard[0].Values.Single(v => Strength(v, 660) > Strength(v, 440)).Count / CallLine.FrameSamples;
        Assert.True(bensAtCarol <= spoken + Speaking.Before + 5, $"Ben's silence was sent: {bensAtCarol} frames");
        foreach (var l in lines)
        {
            await l.DisposeAsync();
        }

        // Ben leaves; Carol and Ana go on.
        await ben.EndCallAsync();
        Assert.Equal("", ben.CallState);
        await Until(async () => { await carol.RefreshAsync(); return carol.CallCount == "2 on the call"; }, "ben has left");
        await ana.RefreshAsync();
        Assert.Equal("live", ana.CallState);
        await carol.EndCallAsync();
        await ana.EndCallAsync();

        // Ben asks to meet Ana, and Carol's devices introduce them through the group.
        ben.Show(Page.Chat, ben.Groups.Single());
        await Settled(ben);
        await ben.AskToMeetAsync(ben.Members.Single(m => m.Name == "Ana"));
        Assert.False(ben.Members.Single(m => m.Name == "Ana").Meetable);
        await Until(async () => { await ana.RefreshAsync(); return ana.Waiting.Any(w => w.Kind == "meet"); }, "ana is asked");
        var asked = ana.Waiting.Single(w => w.Kind == "meet");
        Assert.Equal("Carol would like you to meet Ben.", asked.Text);
        await ana.RespondAsync(asked, true);
        await Until(async () =>
        {
            await ana.RefreshAsync();
            await ben.RefreshAsync();
            return ana.People.Count == 2 && ben.People.Count == 2;
        }, "they are contacts");
        ben.Show(Page.Chat, ben.People.Single(p => p.Name != "Carol"));
        await Settled(ben);
        Assert.Equal("Carol introduced you in Garden", ben.Met);

        // Ben leaves the group, and the others see two in it. The service
        // goes on listing him, as having left: he is not among its members,
        // and is named beneath them.
        ben.Show(Page.Chat, ben.Groups.Single());
        await Settled(ben);
        await ben.LeaveGroupAsync();
        Assert.Equal(Page.Nobody, ben.Page);
        await Settled(ben);
        Assert.Empty(ben.Groups);
        await Until(async () => { await carol.RefreshAsync(); return carol.Groups.Single().Members == 2; }, "carol sees ben gone");
        Assert.Equal("2 people", carol.Groups.Single().Header);
        carol.Show(Page.Chat, carol.Groups.Single());
        await Settled(carol);
        Assert.Equal(["Ana", "You"], carol.Members.Select(m => m.Name).Order());
        Assert.Equal("Left the group: Ben", carol.LeftTheGroup);
        var listed = await c.Link.AskAsync(Request.Make("group-members", ("group", carol.Groups.Single().Id.Hex)));
        Assert.True(listed["members"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == "Ben")!["left"]!.GetValue<bool>());
    }

    /// <summary>
    /// Makes this device its person's always-on device, as `cardinal host`
    /// does: no window sets one up yet. Returns its address.
    /// </summary>
    private static async Task<string> AlwaysOnAsync(Daemon d)
    {
        var at = $"127.0.0.1:{d.Port}";
        await d.Link.AskAsync(Request.Make("host", ("addresses", new JsonArray(at))));
        return at;
    }

    [SkippableFact]
    public async Task AGroupWithSomeoneNotConnectedWithAsksBeforeSharingAndJoinsEitherWay()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var c = new Daemon(root, "Carol");
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Ben");
        var (carol, ana, ben) = await ThreeAsync(c, a, b);
        var (toAna, toBen) = (carol.People.Single(p => p.Name == "Ana"), carol.People.Single(p => p.Name == "Ben"));
        var at = await AlwaysOnAsync(b);

        // Carol adds both to a group. Ana has no always-on device, so there
        // is nothing to ask her. Ben has one, and has not connected with Ana.
        await carol.NewGroupAsync("Garden", [toAna.Id, toBen.Id]);
        await Until(async () => { await ana.RefreshAsync(); return ana.Waiting.Any(w => w.IsOffer); }, "ana is offered it");
        var plain = ana.Waiting.Single();
        Assert.Equal("", plain.Question);
        Assert.Equal(["Join", "No thanks"], plain.Answers.Select(x => x.Words));
        await ana.RespondAsync(plain, true);
        Assert.IsType<Group>(ana.Current);
        Assert.False(ana.Groups.Single().Reach.Shared);

        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(w => w.IsOffer); }, "ben is offered it");
        var asks = ben.Waiting.Single();
        Assert.Equal("Carol added you to Garden.", asks.Text);
        Assert.Equal(
            $"You have not connected with Ana. If you share your always-on device with this group, they and anyone added later can see its address, {at}.",
            asks.Question);
        Assert.Equal(["Join and share it", "Join without sharing it", "No thanks"], asks.Answers.Select(x => x.Words));
        // What a window that did not ask would send joins nothing, and writes nothing.
        await Assert.ThrowsAsync<ServiceError>(() => b.Link.AskAsync(Request.Make("group-join", ("group", asks.Id.Hex))));
        await ben.RefreshAsync();
        Assert.Empty(ben.Groups);
        Assert.Single(ben.Waiting);

        // Without sharing it: he is in, and the group is not shown the address.
        await ben.AnswerAsync(asks, asks.Answers.Single(x => x.Words == "Join without sharing it"));
        Assert.Empty(ben.Waiting);
        var garden = Assert.IsType<Group>(ben.Current);
        Assert.Equal("Garden", garden.Name);
        Assert.False(garden.Reach.Shared);
        Assert.False(garden.Reach.Ask);
        await ben.SendAsync("hello garden");
        await Until(async () => { await ana.RefreshAsync(); return ana.Messages.Any(m => m.Text == "hello garden"); }, "ben's message reaches ana");
        await Settled(ben);
        Assert.False(ben.Groups.Single().Reach.Shared);

        // And sharing it: a second group asks afresh, and is shown it.
        await carol.NewGroupAsync("Choir", [toAna.Id, toBen.Id]);
        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(w => w.IsOffer); }, "ben is offered the other");
        var again = ben.Waiting.Single();
        Assert.NotEqual("", again.Question);
        await ben.AnswerAsync(again, again.Answers.Single(x => x.Words == "Join and share it"));
        var choir = Assert.IsType<Group>(ben.Current);
        Assert.Equal("Choir", choir.Name);
        await Until(async () => { await ben.RefreshAsync(); return ben.Groups.Single(g => g.Name == "Choir").Reach.Shared; }, "the address is shared");
        Assert.Equal([at], ben.Groups.Single(g => g.Name == "Choir").Reach.What);
        Assert.False(ben.Groups.Single(g => g.Name == "Garden").Reach.Shared);
        Assert.Empty(ben.Waiting);

        // The same choice later, in About the group, both ways. It is there
        // because he has an always-on device to share.
        ben.Show(Page.Chat, ben.Groups.Single(g => g.Name == "Garden"));
        await Settled(ben);
        Assert.True(Assert.IsType<Group>(ben.Current).CanShare);
        await ben.ShareHereAsync(true);
        Assert.True(Assert.IsType<Group>(ben.Current).Reach.Shared);
        await ben.ShareHereAsync(false);
        Assert.False(Assert.IsType<Group>(ben.Current).Reach.Shared);
        Assert.True(ben.Groups.Single(g => g.Name == "Choir").Reach.Shared);
        // Ana has no always-on device, so she is offered no such choice.
        Assert.All(ana.Groups, g => Assert.False(g.CanShare));
        Assert.False(Assert.IsType<Group>(ana.Current).CanShare);
    }

    [SkippableFact]
    public async Task SomeoneNewInAGroupIsToldOfAndSharingIsKeptOrStopped()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var c = new Daemon(root, "Carol");
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Ben");
        using var d = new Daemon(root, "Dan");
        var (carol, ana, ben) = await ThreeAsync(c, a, b);
        var dan = new AppModel(d.Link);
        await SetUp(dan, d, "Dan");
        await carol.MakeInvitationAsync(false, $"127.0.0.1:{c.Port}");
        await dan.UseInvitationAsync(carol.Invitation);
        await Until(async () => { await carol.RefreshAsync(); return carol.People.Count == 3; }, "carol knows dan");
        var newest = carol.People.Single(p => p.Name != "Ana" && p.Name != "Ben");
        await c.Link.AskAsync(Request.Make("contact", ("who", newest.Id.Hex), ("name", "Dan")));
        await carol.RefreshAsync();
        var (toAna, toBen, toDan) = (carol.People.Single(p => p.Name == "Ana"), carol.People.Single(p => p.Name == "Ben"),
            carol.People.Single(p => p.Name == "Dan"));
        var at = await AlwaysOnAsync(b);

        // Carol and Ben alone: everyone there is someone Ben has connected
        // with, so nothing is asked, and the group is shown his always-on device.
        await carol.NewGroupAsync("Choir", [toBen.Id]);
        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(w => w.IsOffer); }, "ben is offered it");
        Assert.Equal("", ben.Waiting.Single().Question);
        await ben.RespondAsync(ben.Waiting.Single(), true);
        await Until(async () => { await ben.RefreshAsync(); return ben.Groups.Single().Reach.Shared; }, "shared among those he knows");
        Assert.Empty(ben.Waiting);

        // Carol adds Ana, whom Ben has not connected with, and who can now
        // see the address. He is told, above everything, until he answers.
        carol.Show(Page.Chat, carol.Groups.Single());
        await Settled(carol);
        await carol.AddPeopleAsync([toAna.Id]);
        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(w => w.Kind == "added"); }, "ben is told of ana");
        var told = ben.Waiting.Single();
        Assert.Equal(
            "Ana was added to Choir, and you are not connected with them. They can see your always-on device's address.",
            told.Text);
        Assert.Equal(["Keep sharing it", "Stop sharing it"], told.Answers.Select(x => x.Words));
        Assert.Equal([at], ben.Groups.Single().Reach.What);
        // Nothing answers for him.
        await Task.Delay(2000);
        await ben.RefreshAsync();
        Assert.Single(ben.Waiting);
        Assert.True(ben.Groups.Single().Reach.Shared);
        // He keeps sharing it: told once, and not again.
        await ben.AnswerAsync(told, told.Answers.Single(x => x.Words == "Keep sharing it"));
        Assert.Empty(ben.Waiting);
        Assert.True(ben.Groups.Single().Reach.Shared);
        await Task.Delay(2000);
        await ben.RefreshAsync();
        Assert.Empty(ben.Waiting);

        // Carol adds Dan. This time Ben stops sharing it, and the group is shown nothing.
        await carol.AddPeopleAsync([toDan.Id]);
        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(w => w.Kind == "added"); }, "ben is told of dan");
        told = ben.Waiting.Single();
        Assert.StartsWith("Dan was added to Choir, and you are not connected with them.", told.Text);
        await ben.AnswerAsync(told, told.Answers.Single(x => x.Words == "Stop sharing it"));
        Assert.Empty(ben.Waiting);
        Assert.False(ben.Groups.Single().Reach.Shared);
        await Task.Delay(2000);
        await ben.RefreshAsync();
        Assert.False(ben.Groups.Single().Reach.Shared);
        Assert.Empty(ben.Waiting);
        _ = ana;
    }

    [SkippableFact]
    public async Task ANewAlwaysOnDeviceIsOfferedToTheGroupsOnceAndRefusingAsksWhereItIsStillSeen()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var c = new Daemon(root, "Carol");
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Ben");
        var (carol, ana, ben) = await ThreeAsync(c, a, b);
        var toBen = carol.People.Single(p => p.Name == "Ben");

        // Ben joins a group with Carol while he has no always-on device.
        await carol.NewGroupAsync("Family", [toBen.Id]);
        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(w => w.IsOffer); }, "ben is offered it");
        // Only the offer is answered: something else may wait beside it.
        await ben.RespondAsync(ben.Waiting.Single(w => w.IsOffer), true);
        await ben.RefreshAsync();
        Assert.False(ben.Groups.Single().Reach.Shared);
        Assert.Empty(ben.NewDevices);

        // He sets one up. Everyone else in Family is his contact, so it names
        // itself there unasked (D75); the window asks once, with Family
        // ticked as the service says it is shared.
        await AlwaysOnAsync(b);
        await Until(async () => { await ben.RefreshAsync(); return ben.NewDevices.Count == 1; }, "the new device, asked about");
        var device = ben.NewDevices.Single();
        Assert.StartsWith("Share ", device.Asks);
        Assert.EndsWith(" with your groups?", device.Asks);
        Assert.Equal(["Family"], device.Groups.Select(g => g.Name));
        await Until(async () =>
        {
            await ben.RefreshAsync();
            return ben.Groups.Single().Reach.Shared && ben.NewDevices.Single().Groups.Single().Ticked;
        }, "shared with Family at once, and ticked");
        // His choice holds while news comes: unticked stays unticked.
        ben.NewDevices.Single().Groups.Single().Ticked = false;
        await ben.RefreshAsync();
        Assert.False(ben.NewDevices.Single().Groups.Single().Ticked);
        Assert.Equal(false, ben.NewDevices.Single().Groups.Single().Change);
        ben.NewDevices.Single().Groups.Single().Ticked = true;
        await ben.RefreshAsync();
        Assert.True(ben.NewDevices.Single().Groups.Single().Ticked);
        Assert.Null(ben.NewDevices.Single().Groups.Single().Change);
        // Share leaves it shared.
        await ben.ShareNewDeviceAsync(ben.NewDevices.Single(), true);
        await Task.Delay(2000);
        await ben.RefreshAsync();
        Assert.True(ben.Groups.Single().Reach.Shared);
        Assert.Empty(ben.NewDevices);
        await ben.RefreshAsync();
        Assert.Empty(ben.NewDevices);

        // He refuses Carol, who is in Family and still sees the address
        // there. The window asks about that then, and nothing is answered for him.
        ben.Show(Page.Chat, ben.People.Single(p => p.Name == "Carol"));
        await Settled(ben);
        await ben.RefuseAsync();
        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(w => w.Kind == "refused"); }, "asked about the address still seen");
        var still = ben.Waiting.Single(w => w.Kind == "refused");
        Assert.Equal("Carol is in Family and can still see your always-on device's address there.", still.Text);
        Assert.Equal(["Stop sharing it there", "Keep sharing it"], still.Answers.Select(x => x.Words));
        Assert.True(ben.Groups.Single().Reach.Shared);
        await ben.AnswerAsync(still, still.Answers[0]);
        await Until(async () => { await ben.RefreshAsync(); return !ben.Groups.Single().Reach.Shared; }, "sharing stopped there");
        Assert.DoesNotContain(ben.Waiting, w => w.Kind == "refused");
        _ = ana;
    }

    /// <summary>Every file under a folder: its path, its length, and when it was last written.</summary>
    private static List<(string, long, DateTime)> Everything(string home) =>
        Directory.EnumerateFiles(home, "*", SearchOption.AllDirectories)
            .Where(f => Path.GetFileName(f) != "s")
            .Select(f => (f, new FileInfo(f).Length, File.GetLastWriteTimeUtc(f)))
            .OrderBy(f => f.Item1, StringComparer.Ordinal)
            .ToList();

    [SkippableFact]
    public async Task DataFromAnotherVersionIsRefusedInWordsAndStartingAgainAsksFirst()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        Skip.IfNot(File.Exists(Daemon.Alone), "there is no cardinald beside CARDINAL_BIN");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        var home = Path.Combine(root, "Ana");
        Directory.CreateDirectory(home);
        // Nothing of this is shown as a folder: the test has no use for one.
        File.WriteAllText(Path.Combine(home, "config.toml"), "[daemon]\nmount = \"\"\n");
        var socket = Path.Combine(home, "s");
        // The window starts the service itself, as on Windows: the program, and where its data is.
        var program = new ServiceProgram(
            Daemon.Alone,
            ["--no-discovery", "--listen", $"127.0.0.1:{new TcpSocket().Port}"],
            new Dictionary<string, string> { ["CARDINAL_HOME"] = home, ["CARDINAL_SOCKET"] = socket, ["HOME"] = home, ["ALL_PROXY"] = "http://127.0.0.1:9" });
        try
        {
            // On nothing, it starts the service, which opens on setup.
            var first = new AppModel(ServiceLink.At(socket), program);
            Assert.False(await first.AnswersAsync());
            await first.AwayAsync();
            Assert.Equal(Page.Away, first.Page);
            await Until(async () => { await first.RefreshAsync(); return first.Page == Page.Setup; }, "the service starts");
            await first.BeginSetupAsync();
            var words = first.RecoveryWords.Select(w => w.Split(' ')[1]).ToList();
            var (one, two) = (int.Parse(first.FirstAsked.Split(' ')[2]) - 1, int.Parse(first.SecondAsked.Split(' ')[2]) - 1);
            first.WordsWritten();
            await first.FinishSetupAsync("Ana", words[one], words[two]);
            await Until(async () => { await first.RefreshAsync(); return first.Page == Page.Nobody; }, "setup");
            program.Stop();

            // Data a later version wrote, and data whose version cannot be
            // told: each is said in its own words, nothing is started, and
            // starting again is not offered, nor done if asked for anyway.
            foreach (var (marker, says) in new[] { ("7\n", Words.LaterData), ("two\n", Words.OtherData) })
            {
                File.WriteAllText(Path.Combine(home, "format"), marker);
                var untouched = Everything(home);
                var other = new AppModel(ServiceLink.At(socket), program);
                await other.AwayAsync();
                Assert.Equal(Page.Refused, other.Page);
                Assert.Equal(says, other.RefusedSays);
                Assert.False(other.CanStartAgain);
                other.AskToStartAgain();
                Assert.Equal("", other.StartAgainAsks);
                await other.StartAgainAsync();
                Assert.Equal(Page.Refused, other.Page);
                Assert.False(await other.AnswersAsync());
                Assert.Equal(untouched, Everything(home));
                // The program itself clears such data if told to, so it is the window that must not ask.
                Assert.Contains(untouched, f => f.Item1.EndsWith("identity.log", StringComparison.Ordinal));
            }

            // What an earlier version left: everything, and no word of its format.
            File.Delete(Path.Combine(home, "format"));
            var before = Everything(home);
            Assert.Contains(before, f => f.Item1.EndsWith("identity.log", StringComparison.Ordinal));

            // The window says so in words, and starts nothing on it.
            var app = new AppModel(ServiceLink.At(socket), program);
            await app.AwayAsync();
            Assert.Equal(Page.Refused, app.Page);
            Assert.Equal(Words.OldData, app.RefusedSays);
            Assert.True(app.CanStartAgain);
            Assert.Equal("", app.StartAgainAsks);
            await Task.Delay(1500);
            Assert.False(await app.AnswersAsync());
            // Looking again, as a window does when it is turned to, changes nothing of that.
            await app.RefreshAsync();
            await app.AwayAsync();
            Assert.Equal(Page.Refused, app.Page);
            Assert.Equal(before, Everything(home));

            // Start again says what will be removed, and asks first.
            await app.StartAgainAsync();
            Assert.Equal(before, Everything(home));
            app.AskToStartAgain();
            Assert.StartsWith(
                "Start again on this device? This removes Cardinal's data from this device: who you are on it, ",
                app.StartAgainAsks);
            Assert.Contains("the people you know and your conversations", app.StartAgainAsks);
            Assert.EndsWith("It cannot be undone.", app.StartAgainAsks);
            Assert.Equal(before, Everything(home));
            app.CancelStartAgain();
            Assert.Equal("", app.StartAgainAsks);
            await app.StartAgainAsync();
            Assert.Equal(Page.Refused, app.Page);
            Assert.Equal(before, Everything(home));

            // On the person's word it is removed, and the service starts on nothing: setup.
            app.AskToStartAgain();
            await app.StartAgainAsync();
            Assert.Equal("", app.RefusedSays);
            await Until(async () => { await app.RefreshAsync(); return app.Page == Page.Setup; }, "it starts again");
            var status = await ServiceLink.At(socket).AskAsync(Request.Make("status"));
            Assert.Null(status["identity"]);
            // Nothing of the old data is left, and the settings are.
            Assert.DoesNotContain(Everything(home), f => before.Any(b => b.Item1 == f.Item1 && b.Item3 == f.Item3)
                && Path.GetFileName(f.Item1) != "config.toml");
            var spaces = Path.Combine(home, "spaces");
            Assert.True(!Directory.Exists(spaces) || !Directory.EnumerateFileSystemEntries(spaces).Any());
            Assert.True(File.Exists(Path.Combine(home, "config.toml")));
        }
        finally
        {
            program.Stop();
        }
    }

    /// <summary>
    /// Added to a person's other devices, a device is asked what to call it,
    /// offered the machine's name, and is listed so on all of them (D71).
    /// </summary>
    [SkippableFact]
    public async Task ADeviceAddedToAPersonsOthersIsNamedAsAsked()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Tablet");
        var ana = new AppModel(a.Link);
        var tablet = new AppModel(b.Link);
        await SetUp(ana, a, "Ana");
        await tablet.RefreshAsync();
        Assert.Equal(Page.Setup, tablet.Page);
        await tablet.NameThisDeviceAsync();
        Assert.Equal(SetupStep.Device, tablet.Step);
        Assert.NotEqual("", tablet.DeviceName);
        tablet.DeviceName = "Ana's tablet";
        await tablet.JoinDevicesAsync();
        Assert.Equal(SetupStep.Pairing, tablet.Step);
        var at = tablet.PairingAt.Split(": ")[^1];
        output.WriteLine(tablet.PairingAt);
        var typed = a.Cli("pair", tablet.PairingCode, "--at", at);
        output.WriteLine(typed);
        await Until(async () =>
        {
            var devices = (await a.Link.AskAsync(Request.Make("status")))["devices"]!.AsArray();
            return devices.Any(d => d!["name"]?.GetValue<string>() == "Ana's tablet");
        }, "the tablet listed as named", 40);
    }

    /// <summary>
    /// A message from someone is told of once, with their words; reading it
    /// takes it away; a call rung and given up is missed; nothing is told of
    /// what was there before telling began.
    /// </summary>
    [SkippableFact]
    public async Task NewMessagesAndMissedCallsAreToldOf()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Sam");
        var ana = new AppModel(a.Link);
        var sam = new AppModel(b.Link);
        await SetUp(ana, a, "Ana");
        await SetUp(sam, b, "Sam");
        await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
        await sam.UseInvitationAsync(ana.Invitation, "Sam");
        await Until(async () => { await ana.RefreshAsync(); return ana.People.Count == 1; }, "ana lists sam");
        await sam.RefreshAsync();
        sam.Show(Page.Chat, sam.People[0]);
        await sam.SendAsync("before telling began");
        await Until(async () => { await ana.RefreshAsync(); return ana.People[0].Unread == 1; }, "the first message");

        var toasts = new ToastsSeen();
        var notices = new Notices(a.Link, toasts, Path.Combine(root, "told.json"));
        var me = (await a.Link.AskAsync(Request.Make("status")))["identity"]!.ToString();
        await notices.LookAsync(me, ana.Talks, null);
        Assert.Empty(toasts.Said);
        Assert.Equal(1, toasts.Cleared);

        await sam.SendAsync("are you there?");
        await Until(async () => { await ana.RefreshAsync(); return ana.People[0].Unread == 2; }, "the second message");
        await notices.LookAsync(me, ana.Talks, null);
        Assert.Equal(["Sam: are you there?\n2 new messages (sound)"], toasts.Said);
        await notices.LookAsync(me, ana.Talks, null);
        Assert.Single(toasts.Said);
        // Started again, it remembers what it told of.
        var after = new Notices(a.Link, toasts, Path.Combine(root, "told.json"));
        await after.LookAsync(me, ana.Talks, null);
        Assert.Single(toasts.Said);

        ana.Show(Page.Chat, ana.People[0]);
        await ana.RefreshAsync();
        await after.LookAsync(me, ana.Talks, Telling.IdOf(ana.People[0]));
        Assert.Empty(toasts.Up);

        await sam.CallAsync();
        Records.CallReply? call = null;
        await Until(async () =>
        {
            call = await a.Link.AskAsync(new Asks.Call());
            return call.Call?.State == "ringing";
        }, "it rings");
        after.Call(call, null, null);
        Assert.Equal("Sam", toasts.Ring?.Name);
        await sam.EndCallAsync();
        await Until(async () =>
        {
            call = await a.Link.AskAsync(new Asks.Call());
            return call.Call == null;
        }, "it stops");
        after.Call(call, null, null);
        Assert.Null(toasts.Ring);
        Assert.Equal("Sam", Assert.Single(toasts.Missed).Name);
    }

    [SkippableFact]
    public async Task AnIntroductionSaidYesToOnBothSidesConnectsTwoPeople()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var c = new Daemon(root, "Carol");
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Ben");
        var (carol, ana, ben) = await ThreeAsync(c, a, b);
        var (toAna, toBen) = (carol.People.Single(p => p.Name == "Ana"), carol.People.Single(p => p.Name == "Ben"));

        // How each met Carol is shown in About them.
        carol.Show(Page.Chat, toAna);
        await Settled(carol);
        Assert.Equal("They used your invitation", carol.Met);
        ana.Show(Page.Chat, ana.People.Single());
        await Settled(ana);
        Assert.Equal("You used their invitation", ana.Met);
        var anasCarol = (await a.Link.AskAsync(Request.Make("contacts")))["contacts"]!.AsArray().Single();
        Assert.Equal("pasted", anasCarol!["met"]?["via"]?.GetValue<string>());

        // No thanks says no: it goes, and Ana is never asked.
        Assert.Equal(toBen.Id, (await carol.IntroducibleAsync()).Single().Id);
        await carol.IntroduceAsync(toBen.Id, "");
        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(); }, "ben is asked");
        Assert.Null(ben.Waiting.Single().Note);
        await ben.RespondAsync(ben.Waiting.Single(), false);
        Assert.Empty(ben.Waiting);

        // Carol introduces Ana to Ben again, and he is asked first.
        await carol.IntroduceAsync(toBen.Id, "you both garden");
        await Until(async () => { await ben.RefreshAsync(); return ben.Waiting.Any(); }, "ben is asked");
        var asked = ben.Waiting.Single();
        Assert.Equal("meet", asked.Kind);
        Assert.Equal("Carol would like you to meet Ana.", asked.Text);
        Assert.Equal("you both garden", asked.Note);
        Assert.Equal("Meet", asked.Yes);
        await ana.RefreshAsync();
        Assert.Empty(ana.Waiting);
        await ben.RespondAsync(asked, true);
        output.WriteLine("Ben's waiting after he said yes: " + string.Join(" | ", ben.Waiting.Select(w => $"{w.Kind}: {w.Text}")));

        // Ana hears that Ben said yes, and connects.
        await Until(async () => { await ana.RefreshAsync(); return ana.Waiting.Any(); }, "ana is told");
        var told = ana.Waiting.Single();
        Assert.Equal("Carol introduced you to Ben, who said yes.", told.Text);
        Assert.Equal("Connect", told.Yes);
        await ana.RespondAsync(told, true);
        await Until(async () =>
        {
            await ana.RefreshAsync();
            await ben.RefreshAsync();
            return ana.People.Count == 2 && ben.People.Count == 2;
        }, "they are contacts");
        Assert.Empty(ana.Waiting);
        Assert.Empty(ben.Waiting);

        // How they met is shown, on both sides.
        var anasBen = ana.People.Single(p => p.Name == "Ben");
        ana.Show(Page.Chat, anasBen);
        await Settled(ana);
        Assert.Equal("Carol introduced you", ana.Met);
        var bensAna = ben.People.Single(p => p.Name != "Carol");
        ben.Show(Page.Chat, bensAna);
        await Settled(ben);
        Assert.Equal("Carol introduced you", ben.Met);

        // And they talk.
        await ana.SendAsync("hello ben");
        await Until(async () => { await ben.RefreshAsync(); return ben.Messages.Any(m => m.Text == "hello ben"); }, "ben has it");
        Assert.Null(ben.Messages.Single().Writer);
    }

    /// <summary>
    /// A whole recovery through two guardians who are strangers to each
    /// other, with no host (D77-D80), as the windows do it. Ana asks Bo and
    /// Cy; each accepts under People you guard; she names them (2 of 2, a 4 s
    /// wait), and each comes to hold a sealed copy of her account. Her one
    /// device is then gone. A new device, from the welcome page ("I lost my
    /// devices…"), makes an invitation for Cy, who is there, before it knows
    /// whom it recovers; Cy takes it up and says whom it is for. Bo's
    /// recovery invitation is added. Bo agrees and confirms after the
    /// warning, with the five words, refused without "I understand" or with
    /// other words; Cy too. The new device shows how far it has come, asks
    /// when the devices were lost, and Finish makes it Ana's: new words, her
    /// contacts back, her old words dead, and her lost device to pair again.
    /// Bo's About Ana says, quietly, that her guardians recovered her.
    /// </summary>
    [SkippableFact]
    public async Task AWholeRecoveryThroughTwoGuardiansWhoAreStrangers()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Bo");
        using var c = new Daemon(root, "Cy");
        var ana = new AppModel(a.Link);
        var bo = new AppModel(b.Link);
        var cy = new AppModel(c.Link);
        try
        {
            var words = await SetUp(ana, a, "Ana");
            await SetUp(bo, b, "Bo");
            await SetUp(cy, c, "Cy");
            foreach (var g in new[] { bo, cy })
            {
                await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
                await g.UseInvitationAsync(ana.Invitation);
            }
            await Until(async () => (await ana.TrustedAsync()).Count == 2, "Ana meets Bo and Cy", 30);
            var trusted = await ana.TrustedAsync();
            string Called(string who) => trusted.Single(n => n.StartsWith(who, StringComparison.OrdinalIgnoreCase));

            // Ana asks both in the window; each accepts in theirs.
            ana.Show(Page.Devices);
            await Settled(ana);
            Assert.Equal(Guardians.None, ana.GuardiansLine);
            Assert.Equal("Choose guardians…", ana.ChooseButton);
            foreach (var who in new[] { "Bo", "Cy" })
            {
                Assert.Equal("Ask", Guardians.AskState(Called(who), await ana.MyGuardiansAsync()));
                Assert.Null(await ana.AskGuardianAsync(Called(who)));
            }
            Assert.Equal("Asked", Guardians.AskState(Called("Bo"), await ana.MyGuardiansAsync()));
            foreach (var g in new[] { bo, cy })
            {
                g.Show(Page.Devices);
                await Until(async () => { await g.RefreshAsync(); return g.GuardRequests.Count == 1; }, "asked", 30);
                Assert.True(g.GuardsAnyone);
                var asked = g.GuardRequests.Single();
                Assert.StartsWith("Ana asked you to be their guardian.", asked.Line);
                await g.AcceptGuardingAsync(asked);
                Assert.Equal("You accepted. Ana can now choose you as a guardian.", g.Note);
                await Settled(g);
                Assert.Equal(["You accepted guarding Ana. They have not chosen you yet."], g.AcceptedGuarding);
            }
            await Until(async () =>
            {
                await ana.RefreshAsync();
                return ana.ReadyLine.StartsWith("Accepted, and can be chosen: ") && !ana.ReadyLine.Contains("Asked");
            }, "both ready", 30);
            Assert.Equal("accepted", Guardians.ChooseNote(Called("Cy"), await ana.MyGuardiansAsync()));

            // Named with a short wait, through the service, as the dialog
            // offers days only.
            await Until(async () =>
            {
                var set = GuardiansByName.Set([Called("Bo"), Called("Cy")], 2, 1, words);
                set["delay"] = 4;
                try
                {
                    return (await a.Link.AskAsync(set))["pending"]?.GetValue<bool>() == false;
                }
                catch (ServiceError)
                {
                    return false;
                }
            }, "Ana names Bo and Cy", 60);
            await Settled(ana);
            Assert.Equal("Change guardians…", ana.ChooseButton);
            Assert.EndsWith("all of them, can give you back who you are, after 4 seconds.", ana.GuardiansLine);
            // In touch as contacts, each guardian takes her account, sealed.
            foreach (var (g, who) in new[] { (bo, "Bo"), (cy, "Cy") })
            {
                await Until(async () =>
                {
                    a.Cli("say", Called(who), "you guard me now");
                    await g.RefreshAsync();
                    return g.Guarding.SingleOrDefault()?.Copy != null;
                }, $"{who} holds her account", 90);
                Assert.Equal("Ana: one of 2 guardians, any 2 of them after 4 seconds.", g.Guarding.Single().Line);
            }
            var strangers = (await bo.TrustedAsync()).Concat(await cy.TrustedAsync()).ToList();
            Assert.Equal(["Ana", "Ana"], strangers.Select(n => n[..3]).ToList());
            var anaStatus = await a.Link.AskAsync(Request.Make("status"));
            var anaId = anaStatus["identity_id"]!.GetValue<string>();
            var anaDevice = anaStatus["devices"]!.AsArray().First(d => d?["this"]?.GetValue<bool>() == true)!["name"]!
                .GetValue<string>();
            a.Dispose();

            // A new device, with Cy beside it, from the welcome page.
            using var n = new Daemon(root, "New");
            var fresh = new AppModel(n.Link);
            await fresh.RefreshAsync();
            Assert.Equal((Page.Setup, SetupStep.Start), (fresh.Page, fresh.Step));
            await fresh.LostAsync();
            Assert.Equal(SetupStep.Recover, fresh.Step);
            var here = await fresh.InviteGuardianHereAsync(first: true);
            Assert.StartsWith("cardinal:", here);
            Assert.Equal(SetupStep.Reading, fresh.Step);
            Assert.Null((await n.Link.AskAsync(Request.Make("recover")))["identity"]?.GetValue<string>());
            string? whom = null;
            cy.AskingWhom += code => whom = code;
            cy.Show(Page.Add);
            await cy.UseInvitationAsync(here!);
            Assert.Equal(here, whom);
            Assert.Equal(["Ana"], await cy.GuardedNamesAsync());
            Assert.Null(await cy.AcceptForAsync(here!, "Ana"));
            Assert.Equal(Guardians.RecoveryFor("Ana"), cy.Note);
            await Until(async () =>
                (await n.Link.AskAsync(Request.Make("recover")))["identity"]?.GetValue<string>() is { } id
                && anaId.StartsWith(id[..16]), "the new device learns it recovers Ana", 60);
            Assert.DoesNotContain(await cy.TrustedAsync(), x => x.Contains("ecover"));
            await Until(async () =>
            {
                await fresh.PollRecoveryAsync();
                return fresh.RecoverySteps.Count == 6 && fresh.RecoverySteps[1].Done;
            }, "Cy's device proposes it", 60);
            var fp = fresh.Fingerprint;
            Assert.Equal(5, fp.Split(' ').Length);
            Assert.Equal("1 guardian is in touch.", fresh.RecoverySteps[0].Words);
            Assert.False(fresh.Finishing);
            Assert.True(fresh.MoreGuardians);

            // Bo, elsewhere, gives an invitation, which the new device adds.
            await Until(async () => { await bo.RefreshAsync(); return bo.Guarding.Count == 1; }, "Bo guards Ana");
            var invitation = await bo.RecoveryInvitationAsync(bo.Guarding.Single());
            Assert.StartsWith("cardinal:", invitation);
            Assert.True(await fresh.AddGuardianAsync(invitation!));
            Assert.Equal(Recovery.AnotherHasIt, fresh.FinishSaid);
            await Until(async () =>
            {
                await fresh.PollRecoveryAsync();
                return fresh.RecoverySteps[0].Words == "2 guardians are in touch.";
            }, "the new device is in touch with both", 60);

            // Each agrees after the warning, with the five words read out.
            async Task<GuardedRecovery> Shown(AppModel g, Func<GuardedRecovery, bool> ready, string what)
            {
                GuardedRecovery? r = null;
                if (g.Page != Page.Devices)
                {
                    g.Show(Page.Devices);
                }
                await Until(async () =>
                {
                    await g.RefreshAsync();
                    r = g.Guarding.SingleOrDefault()?.Recoveries.SingleOrDefault();
                    return r != null && r.Fingerprint == fp && ready(r);
                }, what, 60);
                return r!;
            }
            var seen = await Shown(bo, r => r.Action == Heed.Endorse, "Bo's device sees it");
            Assert.Equal($"The new device shows “{fp}”.", seen.Shows);
            var caution = seen.Caution ?? await bo.CautionAsync("Ana");
            Assert.False(string.IsNullOrWhiteSpace(caution));
            Assert.Equal(caution, await bo.CautionAsync("Ana"));
            Assert.NotNull(await bo.HeedAsync(Heed.Endorse, "Ana", false, fp, null));
            var wrong = await bo.HeedAsync(Heed.Endorse, "Ana", true, "abandon ability able about above", null);
            Assert.NotNull(wrong);
            output.WriteLine($"other words: {wrong}");
            // Read out loud and typed as heard: capitals and dashes do not matter.
            Assert.Null(await bo.HeedAsync(Heed.Endorse, "Ana", true, fp.ToUpperInvariant().Replace(' ', '-'), null));
            Assert.Equal("You agreed to Ana's recovery.", bo.Note);
            await Shown(cy, r => r.Action == Heed.Endorse, "Cy's device sees it");
            Assert.Null(await cy.HeedAsync(Heed.Endorse, "Ana", true, fp, null));
            await Until(async () =>
            {
                await fresh.PollRecoveryAsync();
                return fresh.RecoverySteps[2].Done;
            }, "the new device sees both agreed", 60);
            Assert.Equal("Agreed: 2 of the 2 needed.", fresh.RecoverySteps[2].Words);

            // After the wait, each confirms.
            foreach (var (g, who) in new[] { (bo, "Bo"), (cy, "Cy") })
            {
                await Shown(g, r => r.Action == Heed.Confirm, $"{who} may confirm");
                Assert.NotNull(await g.HeedAsync(Heed.Confirm, "Ana", false, fp, null));
                Assert.Null(await g.HeedAsync(Heed.Confirm, "Ana", true, fp, null));
            }
            await Until(async () =>
            {
                await fresh.PollRecoveryAsync();
                return fresh.Finishing && fresh.RecoveryHeld;
            }, "in effect, the account given back", 90);
            Assert.All(fresh.RecoverySteps, s => Assert.True(s.Done));
            Assert.False(fresh.MoreGuardians);
            Assert.True(fresh.AsksWhenLost);

            // Within the last hour; Finish makes the device Ana's.
            await fresh.FinishRecoveryAsync(1, withoutAccount: false);
            Assert.Equal(SetupStep.Back, fresh.Step);
            Assert.Equal(24, fresh.NewWords.Count);
            var status = await n.Link.AskAsync(Request.Make("status"));
            Assert.Equal(anaId, status["identity_id"]!.GetValue<string>());
            // The window stays on the new words, though the device is hers already.
            await fresh.RefreshAsync();
            Assert.Equal((Page.Setup, SetupStep.Back), (fresh.Page, fresh.Step));
            await Assert.ThrowsAsync<ServiceError>(() => n.Link.AskAsync(Request.Make("recovery-check", ("words", words))));
            var again = fresh.NewWords.Select(w => w.Split(' ')[1]);
            await n.Link.AskAsync(Request.Make("recovery-check", ("words", string.Join(" ", again))));
            Assert.Contains(fresh.PairList, p => p.Name == anaDevice);
            await fresh.NewWordsWrittenAsync();
            Assert.Equal(SetupStep.PairAgain, fresh.Step);
            await fresh.PairedAgainAsync();
            Assert.Equal(SetupStep.Start, fresh.Step);
            Assert.NotEqual(Page.Setup, fresh.Page);
            await Until(async () =>
            {
                var back = await fresh.TrustedAsync();
                return back.Count == 2;
            }, "her contacts are back, from what her guardians held", 60);

            // Bo is told, quietly, under her name.
            await Until(async () =>
            {
                await bo.RefreshAsync();
                var her = bo.People.FirstOrDefault(p => p.Name.StartsWith("Ana"));
                if (her == null)
                {
                    return false;
                }
                bo.Show(Page.Chat, her);
                await Settled(bo);
                return bo.RecoveredLine.Length > 0;
            }, "Bo's window says Ana was recovered", 60);
            output.WriteLine(bo.RecoveredLine);
            Assert.StartsWith("Ana was recovered by guardians", bo.RecoveredLine);
            // Either Bo's device saw her guardians chosen, by a day, or they were new to it.
            Assert.True(bo.RecoveredLine.Contains(" they had chosen by ")
                || bo.RecoveredLine.Contains("These guardians were new to this device when the recovery came. Check with Ana another way."),
                bo.RecoveredLine);
        }
        finally
        {
            try
            {
                a.Dispose();
            }
            catch (InvalidOperationException)
            {
            }
        }
    }

    /// <summary>
    /// A change of guardians and a recovery that is not hers, as the windows
    /// show them (D77-D80). Ana's guardians are Bo and Cy (4 s wait); she
    /// changes them to Bo and Di with no words, which waits for Bo and Cy: her
    /// page shows the change with It is not me, Di's says she named him, and
    /// Bo confirms after the warning, refused without "I understand". Then a
    /// device that is not Ana's starts a recovery with Bo's invitation: Ana's
    /// page warns of it and she says it is not her; Bo's shows it with the
    /// objection, and he says never to confirm it.
    /// </summary>
    [SkippableFact]
    public async Task AChangeOfGuardiansAndARecoveryThatIsNotHers()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Bo");
        using var c = new Daemon(root, "Cy");
        using var d = new Daemon(root, "Di");
        var ana = new AppModel(a.Link);
        var (bo, cy, di) = (new AppModel(b.Link), new AppModel(c.Link), new AppModel(d.Link));
        var words = await SetUp(ana, a, "Ana");
        foreach (var (g, name) in new[] { (bo, "Bo"), (cy, "Cy"), (di, "Di") })
        {
            await SetUp(g, g == bo ? b : g == cy ? c : d, name);
            await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
            await g.UseInvitationAsync(ana.Invitation);
        }
        await Until(async () => (await ana.TrustedAsync()).Count == 3, "Ana meets them", 30);
        var trusted = await ana.TrustedAsync();
        string Called(string who) => trusted.Single(n => n.StartsWith(who, StringComparison.OrdinalIgnoreCase));
        foreach (var (g, who) in new[] { (bo, "Bo"), (cy, "Cy"), (di, "Di") })
        {
            Assert.Null(await ana.AskGuardianAsync(Called(who)));
            g.Show(Page.Devices);
            await Until(async () => { await g.RefreshAsync(); return g.GuardRequests.Count == 1; }, $"{who} is asked", 30);
            await g.AcceptGuardingAsync(g.GuardRequests.Single());
        }
        await Until(async () =>
        {
            var set = GuardiansByName.Set([Called("Bo"), Called("Cy")], 2, 1, words);
            set["delay"] = 4;
            try
            {
                return (await a.Link.AskAsync(set))["pending"]?.GetValue<bool>() == false;
            }
            catch (ServiceError)
            {
                return false;
            }
        }, "Ana names Bo and Cy", 60);
        await Until(async () => { await bo.RefreshAsync(); return bo.Guarding.Count == 1; }, "Bo guards her", 60);
        await Until(async () => { await cy.RefreshAsync(); return cy.Guarding.Count == 1; }, "Cy guards her", 60);

        // A device that is not hers starts a recovery with Bo's invitation.
        var code = await bo.RecoveryInvitationAsync(bo.Guarding.Single());
        using var x = new Daemon(root, "Someone");
        var fp = (await x.Link.AskAsync(Request.Make("recover-start", ("code", code))))["fingerprint"]!.GetValue<string>();
        ana.Show(Page.Devices);
        try
        {
            await Until(async () =>
            {
                await ana.RefreshAsync();
                return ana.MyRecoveries.Any(r => r.Fingerprint == fp && r.CanObject);
            }, "Ana's page warns of it", 60);
        }
        catch (TimeoutException)
        {
            output.WriteLine("recover: " + (await x.Link.AskAsync(Request.Make("recover"))).ToJsonString());
            output.WriteLine("bo: " + (await b.Link.AskAsync(Request.Make("guarding"))).ToJsonString());
            output.WriteLine("di: " + (await d.Link.AskAsync(Request.Make("guarding"))).ToJsonString());
            output.WriteLine("ana: " + (await a.Link.AskAsync(Request.Make("guardians"))).ToJsonString());
            throw;
        }
        Assert.True(ana.MyRecoveries.Single(r => r.Fingerprint == fp).Warning);
        await ana.ObjectAsync(fp);
        Assert.Equal(Guardians.Objecting, ana.Note);
        await Settled(ana);
        Assert.Equal(Guardians.YouObjected, ana.MyRecoveries.Single(r => r.Fingerprint == fp).Objected);
        GuardedRecovery? theirs = null;
        await Until(async () =>
        {
            await bo.RefreshAsync();
            theirs = bo.Guarding.Single().Recoveries.SingleOrDefault(r => r.Fingerprint == fp);
            return theirs?.Objected != null;
        }, "Bo sees she objected", 60);
        Assert.True(theirs!.CanNever);
        Assert.Null(await bo.NeverAsync("Ana", fp));
        await Settled(bo);
        Assert.Equal([$"You said never to confirm the recovery “{fp}”."], bo.Guarding.Single().Never);

        // The change, chosen in the window with no words: Bo, kept, accepts again.
        await b.Link.AskAsync(Request.Make("guarding-accept", ("who", "Ana")));
        ana.Show(Page.Devices);
        await Settled(ana);
        var choosing = Guardians.ChoosingAs(await ana.MyGuardiansAsync());
        Assert.False(choosing.AsksWords);
        await Until(async () => await ana.ChooseGuardiansAsync([Called("Bo"), Called("Di")], 2, 1, null) == null,
            "the change is asked for", 30);
        Assert.Equal("Your guardians are asked to confirm the change.", ana.Note);
        await Settled(ana);
        var change = Assert.Single(ana.OwnChanges);
        Assert.Contains($"A change of your guardians to {Called("Bo")} and {Called("Di")}, any 2 of them", change.Line);
        Assert.True(change.CanObject);
        Assert.StartsWith(Called("Bo"), ana.GuardiansLine);
        Assert.Contains(Called("Cy"), ana.GuardiansLine);
        await Until(async () =>
        {
            await di.RefreshAsync();
            return di.AcceptedGuarding.Any(l => l.Contains("named you in a change"));
        }, "Di is told she named him", 30);

        // Bo confirms after the wait and the warning; Cy through the service.
        GuardedChange? asked = null;
        await Until(async () =>
        {
            await bo.RefreshAsync();
            asked = bo.Guarding.Single().Changes.SingleOrDefault();
            return asked?.CanConfirm == true;
        }, "Bo may confirm the change", 60);
        Assert.StartsWith("Ana asked to change their guardians: 2 guardians, any 2 of them after 1 day.", asked!.Line);
        Assert.NotNull(await bo.HeedAsync(Heed.Change, "Ana", false, "", asked.Fingerprint));
        Assert.Null(await bo.HeedAsync(Heed.Change, "Ana", true, "", asked.Fingerprint));
        Assert.Equal("You confirmed Ana's change of guardians.", bo.Note);
        await Until(async () =>
        {
            try
            {
                await c.Link.AskAsync(Request.Make("guarding-confirm-change", ("who", "Ana"), ("understood", true)));
                return true;
            }
            catch (ServiceError)
            {
                return false;
            }
        }, "Cy confirms", 30);
        await Until(async () =>
        {
            await ana.RefreshAsync();
            return ana.OwnChanges.Count == 0 && ana.GuardiansLine.Contains(Called("Di"));
        }, "her guardians are Bo and Di", 60);
        // Cy, left out, is told so on his own page, and guards her no more.
        cy.Show(Page.Devices);
        await Until(async () =>
        {
            await cy.RefreshAsync();
            return cy.NoLongerGuarding.Count == 1 && cy.Guarding.Count == 0;
        }, "Cy is told she no longer needs him", 90);
        Assert.Equal("Ana no longer needs you as a guardian", cy.NoLongerGuarding.Single());
        Assert.True(cy.GuardsAnyone);
    }

    /// <summary>
    /// A group that moves on (spaces.md#members-and-roles), as the windows
    /// do it, with three services. Carol, its owner, takes Ben out: the group
    /// moves on, and Ana's window follows it to its new id by itself, says
    /// quietly who moved it and what changed until she says OK, and she and
    /// Carol go on talking. Ben's Choir has ended, saying why: kept to read,
    /// with nothing to write in, call or leave, and what was said after does
    /// not reach him. Then Carol lowers Ana to a reader: it moves on again,
    /// and Ana's window follows, with no field, saying she can read and not
    /// write. Ben is listed as taken out.
    /// </summary>
    [SkippableFact]
    public async Task AGroupMovesOnWhenSomeoneIsTakenOutOrLowered()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var c = new Daemon(root, "Carol");
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Ben");
        var (carol, ana, ben) = await ThreeAsync(c, a, b);
        await carol.NewGroupAsync("Choir", [carol.People.Single(p => p.Name == "Ana").Id,
            carol.People.Single(p => p.Name == "Ben").Id]);
        var first = carol.Current!.Id;
        foreach (var them in new[] { ana, ben })
        {
            await Until(async () => { await them.RefreshAsync(); return them.Waiting.Any(w => w.IsOffer); }, "offered");
            await them.RespondAsync(them.Waiting.Single(), true);
        }
        await ben.SendAsync("ben was here");
        await Until(async () => { await carol.RefreshAsync(); return carol.Messages.Any(m => m.Text == "ben was here"); },
            "carol has it");
        Assert.Empty(ana.GroupNotes);
        Assert.True(ana.CanWrite);

        // Carol takes Ben out.
        await Settled(carol);
        var benThere = carol.Members.Single(m => m.Name == "Ben");
        Assert.True(benThere.CanTakeOut);
        await carol.RemoveAsync(benThere);
        Assert.Equal("Ben is out of Choir. It carries on without them.", carol.Note);
        await Until(async () => { await carol.RefreshAsync(); return carol.Current?.Id != first; }, "carol follows", 30);
        var second = carol.Current!.Id;
        Assert.Equal(first, ((Group)carol.Current).Was);
        await Settled(carol);
        Assert.Equal(2, carol.Members.Count);
        Assert.Equal("Taken out: Ben", carol.TakenOutLine);
        Assert.Equal("", carol.LeftTheGroup);

        // Ana's window follows by itself, and says how it moved on.
        await Until(async () => { await ana.RefreshAsync(); return ana.Current?.Id == second; }, "ana follows", 60);
        await Settled(ana);
        var moved = Assert.Single(ana.GroupNotes, n => n.Act == NoteAct.Seen);
        output.WriteLine(moved.Words);
        Assert.StartsWith("On ", moved.Words);
        Assert.Contains(", Carol moved Choir on: ", moved.Words);
        Assert.EndsWith(": Ben was taken out. It carries on here with what it had.", moved.Words);
        Assert.Contains(ana.Messages, m => m.Text == "ben was here");
        Assert.True(ana.CanWrite);
        await ana.GroupNoteAsync(moved);
        await Settled(ana);
        Assert.DoesNotContain(ana.GroupNotes, n => n.Act == NoteAct.Seen);
        await ana.SendAsync("still singing");
        await Until(async () => { await carol.RefreshAsync(); return carol.Messages.Any(m => m.Text == "still singing"); },
            "they go on talking", 30);

        // Ben's Choir has ended, kept to read.
        await Until(async () => { await ben.RefreshAsync(); return ben.Groups.Single().Ended != null; }, "ended for ben", 60);
        await Settled(ben);
        var ended = (Group)ben.Current!;
        Assert.Equal(first, ended.Id);
        Assert.Equal("Ended", ended.Header);
        var why = Assert.Single(ben.GroupNotes);
        output.WriteLine(why.Words);
        Assert.StartsWith("Choir has ended: ", why.Words);
        Assert.EndsWith("What was written here until then stays, to read. Nothing new can be written here.", why.Words);
        Assert.False(ben.CanWrite);
        Assert.False(ben.CurrentOpen);
        Assert.False(ben.CanAddPeople);
        Assert.DoesNotContain(ben.Members, m => m.CanTakeOut || m.CanChangeRole);
        Assert.DoesNotContain(ben.Messages, m => m.Text == "still singing");

        // Carol lowers Ana to a reader: it moves on again.
        await Settled(carol);
        var anaThere = carol.Members.Single(m => m.Name == "Ana");
        Assert.Contains("reader", anaThere.RolesOffered);
        await carol.ChangeRoleAsync(anaThere, "reader");
        Assert.Equal("Ana is now a reader in Choir.", carol.Note);
        await Until(async () => { await carol.RefreshAsync(); return carol.Current?.Id != second; }, "it moves on again", 30);
        var third = carol.Current!.Id;
        await Settled(carol);
        Assert.Equal("Reader", carol.Members.Single(m => m.Name == "Ana").RoleLabel);
        await Until(async () => { await ana.RefreshAsync(); return ana.Current?.Id == third; }, "ana follows again", 60);
        await Until(async () => { await ana.RefreshAsync(); return !ana.CanWrite; }, "ana reads", 30);
        Assert.Equal("You can read Choir, and not write in it.", ana.ReaderLine);
        var lowered = Assert.Single(ana.GroupNotes, n => n.Act == NoteAct.Seen);
        output.WriteLine(lowered.Words);
        Assert.EndsWith(": you are now a reader. It carries on here with what it had.", lowered.Words);
        Assert.DoesNotContain(ana.Members, m => m.CanTakeOut || m.CanChangeRole);
    }

    /// <summary>
    /// A window says the shape it shows their picture in; the other side's
    /// is given it on its call's connection, again every five seconds, and as
    /// soon as it changes (basics/video.md, viewports).
    /// </summary>
    [SkippableFact]
    public async Task AViewportReachesTheOneSendingVideo()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Sam");
        var ana = new AppModel(a.Link) { VideoHere = true };
        var sam = new AppModel(b.Link) { VideoHere = true };
        await SetUp(ana, a, "Ana");
        await SetUp(sam, b, "Sam");
        await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
        await sam.UseInvitationAsync(ana.Invitation);
        await Until(async () => { await ana.RefreshAsync(); return ana.People.Count == 1; }, "ana lists sam");
        await Until(async () =>
        {
            var c = await a.Link.AskAsync(Request.Make("contacts"));
            return c["contacts"]![0]!["connected"]?.GetValue<bool>() == true;
        }, "connected", 60);
        ana.Show(Page.Chat, ana.People[0]);
        await ana.CallAsync();
        await Until(async () => { await sam.RefreshAsync(); return sam.Page == Page.Call; }, "it rings");
        await sam.AnswerAsync();
        await Until(async () => { await ana.RefreshAsync(); return ana.CallState == "live" && ana.CallHasVideo; }, "answered");
        // Answered with voice alone; Sam's Show video takes video too, and Ana is told.
        Assert.False(ana.CallTheyTakeVideo);
        Assert.True(await sam.TakeVideoAsync(true));
        await Until(async () => { await ana.RefreshAsync(); return ana.CallTheyTakeVideo; }, "sam takes video");

        await using var lineA = await CallLine.OpenAsync(a.Link);
        await using var lineS = await CallLine.OpenAsync(b.Link);
        var seenA = new List<(Id, long, long)>();
        var seenS = new List<(Id, long, long)>();
        var stop = new CancellationTokenSource();
        Task Listen(CallLine line, List<(Id, long, long)> seen) => Task.Run(async () =>
        {
            try
            {
                await line.ListenAsync((_, _) => { }, stop.Token, _ => { }, (from, w, h) => { lock (seen) { seen.Add((from, w, h)); } });
            }
            catch (OperationCanceledException)
            {
            }
        });
        var listening = new[] { Listen(lineA, seenA), Listen(lineS, seenS) };
        await Task.Delay(200);
        await lineS.SendViewportAsync(9, 16);
        await Until(() => { lock (seenA) { return Task.FromResult(seenA.Count >= 2); } }, "said now and again", 15);
        lock (seenA)
        {
            Assert.All(seenA, v => Assert.Equal((Id.None, 9L, 16L), v));
        }
        await lineS.SendViewportAsync(16, 9);
        await Until(() => { lock (seenA) { return Task.FromResult(seenA[^1] == (Id.None, 16L, 9L)); } }, "the new shape", 5);
        await stop.CancelAsync();
        await Task.WhenAll(listening);
        Assert.Empty(seenS);
        await ana.EndCallAsync();
    }

    /// <summary>
    /// One space keeps history for its own period, in place of the device's,
    /// which the rest keep (D85, node a935a2c): `space-usage` says each one's.
    /// </summary>
    [SkippableFact]
    public async Task OneSpaceKeepsHistoryForItsOwnPeriod()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        var ana = new AppModel(a.Link);
        await SetUp(ana, a, "Ana");
        ana.Show(Page.Settings);
        await Until(async () => { await ana.RefreshAsync(); return ana.SpaceUsages.Count > 0; }, "the spaces counted");
        Assert.True(await ana.KeepHistoryAsync("10"));
        Assert.Equal("History is kept for 10 days on this device.", ana.HistorySaid);
        var one = ana.SpaceUsages[0];
        Assert.True(await ana.KeepHistoryAsync("forever", one));
        Assert.Equal($"All history of {one.Name} is kept on this device.", ana.HistorySaid);
        await Until(async () =>
        {
            await ana.RefreshAsync();
            return ana.SpaceUsages.FirstOrDefault(u => u.Space == one.Space)?.Retention == "history";
        }, "that space keeps all its history");
        // The device's period is as it was, for every other space.
        var status = await a.Link.AskAsync(Request.Make("status"));
        Assert.Equal("10 days", status["old"]?["keep"]?.GetValue<string>());
        Assert.Equal("10 days", ana.KeepsHistory);
        Assert.All(ana.SpaceUsages.Where(u => u.Space != one.Space && u.Retention.StartsWith("history")),
            u => Assert.Equal(10L, u.Days));
        Assert.True(await ana.KeepHistoryAsync("3", one));
        await Until(async () =>
        {
            await ana.RefreshAsync();
            return ana.SpaceUsages.FirstOrDefault(u => u.Space == one.Space)?.Days == 3;
        }, "that space's 3 days");
        Assert.Equal("10 days", ana.KeepsHistory);
    }

    /// <summary>
    /// What an invitation did is said from the watch with `window`
    /// (interface.md, Watching): with no window open the service keeps it,
    /// and the next window hears it after the reply, once, naming the
    /// contact by the 8 bytes the list does, so that Open finds them; a
    /// window open then hears it as it happens, and nothing is kept for the
    /// next; the watch without `window` tells only that something changed.
    /// </summary>
    [SkippableFact]
    public async Task WhatNoWindowHeardIsSaidByTheNextOnceAndOpensTheContact()
    {
        Skip.IfNot(Daemon.Available, "CARDINAL_BIN is not set");
        var root = Directory.CreateTempSubdirectory("cw").FullName;
        using var a = new Daemon(root, "Ana");
        using var b = new Daemon(root, "Ben");
        var ana = new AppModel(a.Link);
        var ben = new AppModel(b.Link);
        await SetUp(ana, a, "Ana");
        await SetUp(ben, b, "Ben");
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        var heard = new List<News>();
        var following = Task.Run(async () =>
        {
            try
            {
                await foreach (var n in a.Link.NewsAsync(stop.Token))
                {
                    lock (heard)
                    {
                        heard.Add(n);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
        });

        // No window open: Ben takes up an invitation Ana made for "Bob".
        await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}", "Bob");
        await ben.UseInvitationAsync(ana.Invitation);
        await Until(async () => { await ana.RefreshAsync(); return ana.People.Count == 1; }, "ana lists ben");
        var told = new List<News>();
        var window = new WindowOpen(a.Link);
        window.Told += n =>
        {
            lock (told)
            {
                told.Add(n);
            }
        };
        window.Opened();
        await Until(() => Task.FromResult(told.Count >= 1), "the next window hears what was kept");
        var made = Assert.IsType<News.NewContact>(told.Single());
        Assert.Equal(ana.People[0].Id, made.Who);
        Assert.Equal(8, made.Who.Length);
        ana.Tell(made);
        Assert.Equal("You meant this for Bob. They call themselves Ben.", ana.Note);
        Assert.Equal(ana.People[0], ana.PersonOf(ana.NoteOpens));

        // A window open: told as it happens, once.
        await ana.MakeInvitationAsync(false, $"127.0.0.1:{a.Port}");
        await ben.UseInvitationAsync(ana.Invitation);
        await Until(() => Task.FromResult(told.Count >= 2), "the open window hears Ben reached again", 40);
        var reached = Assert.IsType<News.Reached>(told[1]);
        Assert.Equal(ana.People[0].Id, reached.Who);
        // By the name Ana's list gives him: the one her invitation was for.
        Assert.Equal("Reached Bob again.", reached.Said);
        window.Closed();

        // Heard then, so nothing kept for the next window.
        var next = new WindowOpen(a.Link);
        var toldNext = 0;
        next.Told += _ => Interlocked.Increment(ref toldNext);
        next.Opened();
        await Task.Delay(3000);
        next.Closed();
        Assert.Equal(0, toldNext);
        Assert.Equal(2, told.Count);
        stop.Cancel();
        await following;
        lock (heard)
        {
            Assert.NotEmpty(heard);
            Assert.All(heard, n => Assert.True(n is News.Changed or News.Gone, n.GetType().Name));
        }
    }

    private static double Strength(List<short> pcm, double hz)
    {
        var w = 2 * Math.PI * hz / CallLine.Rate;
        var (re, im) = (0.0, 0.0);
        for (var n = 0; n < pcm.Count; n++)
        {
            re += pcm[n] * Math.Cos(w * n);
            im += pcm[n] * Math.Sin(w * n);
        }
        return Math.Sqrt(re * re + im * im) / Math.Max(1, pcm.Count);
    }
}
