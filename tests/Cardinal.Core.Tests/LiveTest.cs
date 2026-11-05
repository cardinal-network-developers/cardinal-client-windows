using System.Diagnostics;
using System.Net.Sockets;
using Cardinal.Core;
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

    public static bool Available => File.Exists(Bin);

    public Daemon(string root, string name)
    {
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
        return info;
    }

    public string Cli(params string[] args)
    {
        using var p = Process.Start(Info(args))!;
        var said = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return said;
    }

    public void Dispose()
    {
        process.Kill();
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

    /// <summary>Sets up a person the way the window does.</summary>
    private static async Task SetUp(AppModel app, Daemon d, string name)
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
            var said = await b.Link.AskAsync(Request.Make("messages", ("who", samsAna)));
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
        await a.Link.AskAsync(Request.Make("contact", ("who", toSam.Id), ("name", "Sam")));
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
            await them.Link.AskAsync(Request.Make("contact", ("who", id), ("name", name)));
        }
        foreach (var (them, d) in new[] { (ana, a), (ben, b) })
        {
            await d.Link.AskAsync(Request.Make("contact", ("who", them.People.Single().Id), ("name", "Carol")));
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
        Assert.Equal("Members", carol.SideButton);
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
        Assert.DoesNotContain(ben.Members, m => m.Removable);
        await Settled(carol);
        Assert.True(carol.Members.Where(m => !m.You).All(m => m.Removable));
        // Only an admin takes anyone out, and the service says why.
        await ben.RemoveAsync(ben.Members.Single(m => m.Name == "Ana"));
        Assert.Contains("admin", ben.Note);

        // Carol calls everyone; both ring with the group's name, and answer.
        await carol.CallAsync();
        Assert.Equal("Ringing", carol.CallStanding);
        foreach (var them in new[] { ana, ben })
        {
            await Until(async () => { await them.RefreshAsync(); return them.Page == Page.Call; }, "it rings");
            Assert.Equal("Garden", them.CallName);
            Assert.Equal("Is calling you", them.CallStanding);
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
        var heard = people.Select(_ => new Dictionary<string, List<short>>()).ToArray();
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

        // Ben leaves the group, and the others see two in it.
        ben.Show(Page.Chat, ben.Groups.Single());
        await Settled(ben);
        await ben.LeaveGroupAsync();
        Assert.Equal(Page.Nobody, ben.Page);
        await Settled(ben);
        Assert.Empty(ben.Groups);
        await Until(async () => { await carol.RefreshAsync(); return carol.Groups.Single().Members == 2; }, "carol sees ben gone");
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
