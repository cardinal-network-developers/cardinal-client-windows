using Cardinal.Core;
using Cardinal.Core.Typed;
using Xunit;
using W = Cardinal.Core.Typed.Wire;

namespace Cardinal.Core.Tests;

/// <summary>
/// What another device sends, or a service that goes while it is asked,
/// stops nothing in the window (review of 2026-12-01).
/// </summary>
public class RobustTest
{
    private static Person Someone(string id, string name) => new(name, Id.FromHex(id), true, true, 0, "");

    private static AppModel Away() => new(ServiceLink.At(Path.Combine(Path.GetTempPath(), $"cw-none-{Guid.NewGuid():N}")));

    /// <summary>A message's time is its writer's clock, unbounded: one past the calendar is drawn, not an error.</summary>
    [Theory]
    [InlineData(253_402_300_800_000)]
    [InlineData((1L << 60) - 1)]
    [InlineData(long.MaxValue)]
    public void AMomentPastTheCalendarIsDrawn(long ms)
    {
        var now = new DateTime(2026, 12, 1, 10, 0, 0);
        Assert.Equal(9999, Words.Moment(ms).Year);
        foreach (var said in new[] { Words.When(ms, now), Words.Short(ms, now), Words.Clock(ms), Words.Day(ms, now), Words.LastSeen(ms, now) })
        {
            Assert.NotEqual("", said);
        }
        var m = Message.From(new Records.Message(attachments: [], edited: false, id: new byte[16], mine: false, reactions: [], text: "hi",
            from: null, picture: null, readBy: null, replyTo: null, state: null, time: ms), "Ana", now);
        var laid = Message.Laid([m, m with { Time = 1 }], now);
        Assert.Equal(2, laid.Count);
        Assert.NotEqual("", laid[0].Clock);
        Assert.NotEqual("", new Person("Ana", Id.None, true, true, 0, "", Time: ms).TimeShort);
    }

    /// <summary>What comes as sound and is none is let go, and the voice goes on.</summary>
    [Fact]
    public void APacketThatIsNoSoundIsLetGo()
    {
        var voice = new Voice(spurts: false);
        var encoder = Concentus.OpusCodecFactory.CreateEncoder(CallLine.Rate, 1, Concentus.Enums.OpusApplication.OPUS_APPLICATION_VOIP);
        byte[] Good()
        {
            var packet = new byte[400];
            return packet[..encoder.Encode(new short[CallLine.FrameSamples], CallLine.FrameSamples, packet, packet.Length)];
        }
        Assert.Single(voice.Take(0, Good()));
        var random = new Random(7);
        uint at = 1;
        // No frames, a frame count past its length, 60 ms where 20 is room for, and noise.
        var bad = new List<byte[]> { new byte[] { 0xff }, new byte[] { 0x03, 0x3f }, new byte[] { 0x1b, 0x00 }, new byte[] { 0x18, 1, 2, 3 } };
        for (var i = 0; i < 2000; i++)
        {
            var b = new byte[random.Next(0, 60)];
            random.NextBytes(b);
            bad.Add(b);
        }
        foreach (var b in bad)
        {
            voice.Take(at++, b);
        }
        Assert.Single(voice.Take(at, Good()));
    }

    /// <summary>Between two people too, a frame numbered far from the one awaited begins afresh there: it is not waited for frame by frame.</summary>
    [Fact]
    public void AFrameNumberedFarAwayBeginsAfresh()
    {
        foreach (var spurts in new[] { false, true })
        {
            var j = new Jitter(spurts);
            Assert.Single(j.Push(5, [1]));
            foreach (var far in new uint[] { 900, 4_000_000_000, uint.MaxValue - 1 })
            {
                Assert.Single(j.Push(far, [2]));
            }
        }
        // Between two, their window started its sound again: not one frame
        // from long ago, but one after another.
        var two = new Jitter();
        Assert.Single(two.Push(5000, [1]));
        Assert.Empty(two.Push(7, [2]));
        Assert.Single(two.Push(5001, [1]));
        Assert.Equal(0, two.Push(0, [3]).Count + two.Push(1, [3]).Count + two.Push(2, [3]).Count);
        Assert.Single(two.Push(3, [3]));
        Assert.Single(two.Push(4, [3]));
    }

    /// <summary>A packet numbered half the numbers away is a fresh start, not an error.</summary>
    [Fact]
    public void AVideoPacketHalfTheNumbersAwayIsTaken()
    {
        byte[] Packet(ushort seq) => [0x80, 0x80 | 96, (byte)(seq >> 8), (byte)seq, 0, 0, 0, 1, 0, 0, 0, 9, 0x10, 0, 0, 0];
        var r = new Vp8Reassembler();
        Assert.Single(r.Push(Packet(0)));
        Assert.Single(r.Push(Packet(0x8000)));
    }

    /// <summary>With no service there, what the person does says so, and throws nothing.</summary>
    [SkippableFact]
    public async Task AskingWithNoServiceThereSaysSo()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        await Assert.ThrowsAsync<IOException>(() => ServiceLink.OpenAsync(Path.Combine(Path.GetTempPath(), $"cw-{Guid.NewGuid():N}"), default));
        var model = Away();
        model.PluggedIn = () => true;
        await model.TellConditionsAsync();
        Assert.Null(await model.ClipAsync());
        Assert.Equal("Cardinal is not running", model.Note);
        model.Say("");
        await model.CopyToDevicesAsync("x");
        Assert.Equal("Cardinal is not running", model.Note);
    }

    /// <summary>A service that answers, and is too old, is not offered to be started: its words stay.</summary>
    [Fact]
    public async Task AServiceTooOldIsNotSaidNotToRun()
    {
        var there = false;
        var old = W.EncodeReply(new Records.HelloReply(api: 2, version: "0.1.26"));
        var model = new AppModel(new ServiceLink(_ => there
            ? Task.FromResult<Connection>(new Held(new() { ["hello"] = old }, (_, _) => Task.CompletedTask))
            : throw new IOException("no service")));
        await model.StartNowAsync();
        Assert.True(model.AwaySince < DateTime.MaxValue);
        there = true;
        await model.RefreshAsync();
        Assert.Equal((Page.Away, Words.UpdateTheService, DateTime.MaxValue), (model.Page, model.Away, model.AwaySince));
    }

    /// <summary>A message not taken is not lost: what it answers and its files are as they were, in that conversation alone.</summary>
    [SkippableFact]
    public async Task AMessageNotTakenIsKept()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        var model = Away();
        model.Show(Page.Chat, Someone("0102030405060708", "Ana"));
        model.StartReply(new Message(Id.FromHex("0a"), false, "lunch?", null, null, ""));
        model.AddFile("/tmp/menu.pdf");
        Assert.False(await model.SendAsync("yes"));
        Assert.Equal("Cardinal is not running", model.Note);
        Assert.Equal("Replying to: lunch?", model.Doing);
        Assert.Contains("menu.pdf", model.AttachedLine);
        model.StopDoing();
        model.SendNoFiles();
        model.StartEdit(new Message(Id.FromHex("0b"), true, "lunsh", null, null, ""));
        Assert.False(await model.SendAsync("lunch"));
        Assert.NotNull(model.Editing);
    }

    /// <summary>A service of captured replies: the last of each request's, and Ana's messages when they are let go.</summary>
    private sealed class Held(Dictionary<string, byte[]> replies, Func<string, byte[], Task> before) : Connection
    {
        private byte[]? asked;

        public override Task SendAsync(byte[] message, CancellationToken ct = default)
        {
            asked = message;
            return Task.CompletedTask;
        }

        public override async Task<byte[]?> ReceiveAsync(CancellationToken ct = default)
        {
            var name = W.RequestOf(asked!)!.Name;
            await before(name, asked!);
            return replies.TryGetValue(name, out var r) ? r : new Value.Record().With(0, 1).With(1, "not here").Encode();
        }

        public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    /// <summary>The last captured reply of each request a look at the service asks; two people at least to talk to.</summary>
    private static Dictionary<string, byte[]> Captured()
    {
        var replies = new Dictionary<string, byte[]>();
        foreach (var line in File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "replies", "drive-2026-11-27.txt")))
        {
            var f = line.Split('\t');
            var reply = Convert.FromHexString(f[2]);
            if (f[0] == "conversations" ? W.Reply(new Asks.Conversations(), reply) is { Conversations.Count: >= 2 }
                : f[0] is "hello" or "status" or "groups" or "introductions" or "hosting" or "recovery-sheet" or "call")
            {
                replies[f[0]] = reply;
            }
        }
        return replies;
    }

    /// <summary>
    /// Looks at the service come one at a time: asked for during one, one
    /// more follows it, however often, and whoever asked waits for that one.
    /// </summary>
    [Fact]
    public async Task LooksAtTheServiceDoNotOverlap()
    {
        var replies = Captured();
        var gates = new List<TaskCompletionSource>();
        var (under, most, hellos) = (0, 0, 0);
        var model = new AppModel(new ServiceLink(_ => Task.FromResult<Connection>(new Held(replies, async (name, _) =>
        {
            if (name == "hello")
            {
                hellos += 1;
                most = Math.Max(most, Interlocked.Increment(ref under));
                var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                gates.Add(gate);
                await gate.Task;
                Interlocked.Decrement(ref under);
            }
        }))));
        var first = model.RefreshAsync();
        var rest = Enumerable.Range(0, 5).Select(_ => model.RefreshAsync()).ToList();
        Assert.Single(gates);
        gates[0].SetResult();
        await first.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.All(rest, t => Assert.False(t.IsCompleted, "waits for a look begun after it was asked for"));
        // One asked for now is of a look not begun yet either way: the second is under way, or about to be.
        for (var i = 0; i < 100 && gates.Count < 2; i++)
        {
            await Task.Delay(20);
        }
        var late = model.RefreshAsync();
        gates[1].SetResult();
        await Task.WhenAll(rest).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.False(late.IsCompleted);
        for (var i = 0; i < 100 && gates.Count < 3; i++)
        {
            await Task.Delay(20);
        }
        gates[2].SetResult();
        await late.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal((1, 3), (most, hellos));
        Assert.NotEmpty(model.People);
    }

    /// <summary>A look that stops on something unforeseen says so to whoever waits, and the next one looks.</summary>
    [Fact]
    public async Task ALookThatStopsDoesNotStopTheNext()
    {
        var replies = Captured();
        var fails = true;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var model = new AppModel(new ServiceLink(_ => Task.FromResult<Connection>(new Held(replies, async (name, _) =>
        {
            if (name == "hello" && fails)
            {
                await gate.Task;
                throw new InvalidOperationException("unforeseen");
            }
        }))));
        var first = model.RefreshAsync();
        var second = model.RefreshAsync();
        gate.SetResult();
        await Assert.ThrowsAsync<InvalidOperationException>(() => first);
        await Assert.ThrowsAsync<InvalidOperationException>(() => second);
        fails = false;
        await model.RefreshAsync().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.NotEmpty(model.People);
    }

    /// <summary>A file from another system has a name here that Windows can hold.</summary>
    [Theory]
    [InlineData("photo.jpg", "photo.jpg")]
    [InlineData("what?.jpg", "what_.jpg")]
    [InlineData("10:42 \"x\" <a|b>*.png", "10_42 _x_ _a_b__.png")]
    [InlineData("../../evil.txt", "evil.txt")]
    [InlineData("a\\b.txt", "b.txt")]
    [InlineData("CON", "_CON")]
    [InlineData("nul.txt", "_nul.txt")]
    [InlineData("dots. . ", "dots")]
    [InlineData("..", "file")]
    public void AFilesNameHereIsOneWindowsCanHold(string name, string here) => Assert.Equal(here, LocalFile.Name(name));

    /// <summary>A picture that cannot be fetched is asked for once, not over and over, and again when the conversation is next opened.</summary>
    [Fact]
    public async Task APictureThatCannotBeFetchedIsNotAskedForOverAndOver()
    {
        var replies = Captured();
        var ana = W.Reply(new Asks.Conversations(), replies["conversations"]).Conversations.Select(Person.From).First();
        replies["messages"] = W.EncodeReply(new Records.MessagesReply(group: null, messages:
            [new Records.Message(attachments: [new Records.Attachment(name: "what?.png", size: 1, type: "image/png")], edited: false,
                id: new byte[16], mine: false, reactions: [], text: "", from: null, picture: null, readBy: null, replyTo: null,
                state: null, time: 1)], more: false, name: null, next: null));
        var fetches = 0;
        var model = new AppModel(new ServiceLink(_ => Task.FromResult<Connection>(new Held(replies, (name, _) =>
        {
            fetches += name == "save-attachment" ? 1 : 0;
            return Task.CompletedTask;
        }))));
        model.Show(Page.Chat, ana);
        await Task.Delay(700);
        Assert.Equal(1, fetches);
        await model.RefreshAsync();
        Assert.Equal(1, fetches);
        model.Show(Page.Chat, ana);
        await Task.Delay(300);
        Assert.Equal(2, fetches);
    }

    /// <summary>Another folder opened while one's files were on their way: the first's are not drawn under the second.</summary>
    [Fact]
    public async Task FilesOfAFolderLeftAreNotDrawnInAnother()
    {
        var replies = Captured();
        static byte[] Holding(string name) => W.EncodeReply(new Records.FilesReply(files:
            [new Records.File(addedBy: null, category: null, folder: false, group: null, mine: null, name: name, size: 1, time: 1, versions: null, who: null)],
            path: "", place: new Records.Place(kind: "mine", name: null, who: null, group: null), more: false, next: null));
        var gate = new TaskCompletionSource();
        var asksTop = new TaskCompletionSource();
        var link = new ServiceLink(_ =>
        {
            var mine = new Dictionary<string, byte[]>(replies);
            return Task.FromResult<Connection>(new Held(mine, async (name, asked) =>
            {
                if (name != "files")
                {
                    return;
                }
                var trip = asked.AsSpan().IndexOf("Trip"u8) >= 0;
                mine["files"] = Holding(trip ? "in Trip" : "at the top");
                if (!trip)
                {
                    asksTop.TrySetResult();
                    await gate.Task;
                }
            }));
        });
        var model = new AppModel(link);
        model.Show(Page.Files);
        await asksTop.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var drawn = new List<string>();
        model.Files.CollectionChanged += (_, e) => drawn.AddRange((e.NewItems ?? Array.Empty<object>()).Cast<FileEntry>().Select(f => f.Name));
        model.OpenFolder(new FileEntry("Trip", true, ""));
        gate.SetResult();
        await model.RefreshAsync();
        Assert.Equal(["in Trip"], drawn);
        Assert.Equal("Trip", model.Path);
        Assert.Equal(["in Trip"], model.Files.Select(f => f.Name));
    }

    /// <summary>
    /// Another conversation opened while one's messages were on their way:
    /// the first's are not drawn under the second, nor marked read.
    /// </summary>
    [Fact]
    public async Task MessagesOfAConversationLeftAreNotDrawnInAnother()
    {
        var replies = Captured();
        var two = replies["conversations"];
        var people = W.Reply(new Asks.Conversations(), two).Conversations.Take(2).Select(Person.From).ToList();
        var (ana, bo) = (people[0], people[1]);
        static byte[] Saying(string text) => W.EncodeReply(new Records.MessagesReply(group: null, messages:
            [new Records.Message(attachments: [], edited: false, id: new byte[16], mine: false, reactions: [], text: text,
                from: null, picture: null, readBy: null, replyTo: null, state: null, time: 1)], more: false, name: null, next: null));
        var gate = new TaskCompletionSource();
        var asksAna = new TaskCompletionSource();
        var read = new List<string>();
        var link = new ServiceLink(_ =>
        {
            var mine = new Dictionary<string, byte[]>(replies);
            return Task.FromResult<Connection>(new Held(mine, async (name, asked) =>
            {
                if (name == "mark-read")
                {
                    read.Add(Convert.ToHexString(asked));
                }
                if (name != "messages")
                {
                    return;
                }
                var forAna = asked.AsSpan().IndexOf(ana.Id.Bytes) >= 0;
                mine["messages"] = Saying(forAna ? "from ana" : "from bo");
                if (forAna)
                {
                    asksAna.TrySetResult();
                    await gate.Task;
                }
            }));
        });
        var model = new AppModel(link);
        model.Show(Page.Chat, ana);
        await asksAna.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var drawn = new List<string>();
        model.Messages.CollectionChanged += (_, e) => drawn.AddRange((e.NewItems ?? Array.Empty<object>()).Cast<Message>().Select(m => m.Text));
        model.Show(Page.Chat, bo);
        gate.SetResult();
        await model.RefreshAsync();
        Assert.Equal(["from bo"], drawn);
        Assert.Equal(["from bo"], model.Messages.Select(m => m.Text));
        Assert.Equal(bo.Id, model.Current!.Id);
        Assert.DoesNotContain(read, r => r.Contains(ana.Id.Hex, StringComparison.OrdinalIgnoreCase));
    }
}
