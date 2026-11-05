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
        await sam.UseInvitationAsync(QrTest.Read(ana.InvitationQr!));
        await Until(async () => { await ana.RefreshAsync(); return ana.People.Count == 1; }, "ana lists sam");
        await sam.RefreshAsync();
        var toSam = ana.People[0];
        var toAna = sam.People[0];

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
