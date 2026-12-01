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

    /// <summary>A service over a socket that answers by `answer`, given what was asked and how to send.</summary>
    private static async Task<(string At, System.Net.Sockets.Socket Listener)> Serving(
        Func<System.Net.Sockets.Socket, int, Task> answer)
    {
        var at = Path.Combine(Path.GetTempPath(), $"cw-late-{Guid.NewGuid():N}");
        var listener = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.Unix,
            System.Net.Sockets.SocketType.Seqpacket, System.Net.Sockets.ProtocolType.Unspecified);
        listener.Bind(new System.Net.Sockets.UnixDomainSocketEndPoint(at));
        listener.Listen(4);
        _ = Task.Run(async () =>
        {
            for (var n = 0; ; n++)
            {
                var s = await listener.AcceptAsync();
                var which = n;
                _ = Task.Run(async () =>
                {
                    var asked = new byte[4096];
                    while (await s.ReceiveAsync(asked) > 0)
                    {
                        await answer(s, which);
                    }
                });
            }
        });
        await Task.Yield();
        return (at, listener);
    }

    private static ServiceLink Soon(string at, int ms) =>
        new(ct => ServiceLink.OpenAsync(at, ct)) { Waits = TimeSpan.FromMilliseconds(ms) };

    private static async Task Until(Func<bool> f, string what)
    {
        for (var i = 0; i < 250 && !f(); i++)
        {
            await Task.Delay(20);
        }
        Assert.True(f(), what);
    }

    /// <summary>
    /// A reply is waited for as long as it takes, and said to be late until
    /// it came; other requests go on meanwhile; only the connection closing
    /// ends it.
    /// </summary>
    [SkippableFact]
    public async Task AReplyIsWaitedForAsLongAsItTakes()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        var gate = new TaskCompletionSource();
        var (at, listener) = await Serving(async (s, n) =>
        {
            if (n == 0)
            {
                await gate.Task;
            }
            else if (n == 2)
            {
                await Task.Delay(400);
                s.Close();
                return;
            }
            await s.SendAsync(W.EncodeReply(new Records.MeReply(name: n == 0 ? "late" : "in time", set: true)));
        });
        using (listener)
        {
            var link = Soon(at, 100);
            var lates = new List<int>();
            link.LateChanged += () => lates.Add(link.Late);
            var first = link.AskAsync(new Asks.Me());
            await Until(() => link.Late == 1, "said to be late");
            Assert.False(first.IsCompleted);
            Assert.Equal("in time", (await link.AskAsync(new Asks.Me())).Name);
            gate.SetResult();
            Assert.Equal("late", (await first).Name);
            Assert.Equal([1, 0], lates);
            // The connection closing is the end of it.
            await Assert.ThrowsAnyAsync<Exception>(() => link.AskAsync(new Asks.Me()));
            Assert.Equal(0, link.Late);
        }
    }

    /// <summary>
    /// A message whose answer is late stays sent, and is sent once: not put
    /// back while it may still be taken. One that the connection ends is.
    /// </summary>
    [Fact]
    public async Task ASlowSendIsSentOnceAndNotPutBack()
    {
        var gate = new TaskCompletionSource();
        var replies = Captured();
        replies["say"] = W.EncodeReply(new Records.SayReply(reachable: true));
        var ana = W.Reply(new Asks.Conversations(), replies["conversations"]).Conversations.Select(Person.From).First();
        replies["messages"] = W.EncodeReply(new Records.MessagesReply(group: null, messages: [], name: null, more: false, next: null));
        var sent = 0;
        var chat = new AppModel(new ServiceLink(_ => Task.FromResult<Connection>(new Held(replies, async (name, _) =>
        {
            if (name == "say")
            {
                sent += 1;
                await gate.Task;
            }
        }))) { Waits = TimeSpan.FromMilliseconds(100) });
        chat.Show(Page.Chat, ana);
        await chat.RefreshAsync();
        chat.AddFile("/tmp/film.mkv");
        var sending = chat.SendAsync("the film");
        await Until(() => chat.StillWaiting == Words.NoAnswerYet, "said to be late");
        Assert.False(sending.IsCompleted);
        Assert.Equal("", chat.AttachedLine);
        // What else is asked goes on.
        await chat.RefreshAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(chat.People);
        await Task.Delay(300);
        gate.SetResult();
        Assert.True(await sending);
        Assert.Equal((1, ""), (sent, chat.StillWaiting));
    }

    /// <summary>The same at the real 30 s, over a real connection: a say answered after 33 s is sent once (CARDINAL_SLOW=1).</summary>
    [SkippableFact]
    public async Task ASendAnsweredAfterMoreThanThirtySecondsIsSentOnce()
    {
        Skip.If(Environment.GetEnvironmentVariable("CARDINAL_SLOW") != "1", "takes 33 s: CARDINAL_SLOW=1");
        var says = 0;
        await using var service = new Silent(async (name, _) =>
        {
            if (name != "say")
            {
                return new Value.Record().With(0, 1).With(1, "not here").Encode();
            }
            says += 1;
            await Task.Delay(33_000);
            return W.EncodeReply(new Records.SayReply(reachable: true));
        });
        var model = new AppModel(service.Link());
        model.Show(Page.Chat, Someone("0102030405060708", "Ana"));
        var sending = model.SendAsync("the film");
        await Task.Delay(29_000);
        Assert.Equal("", model.StillWaiting);
        await Task.Delay(2_500);
        Assert.Equal(Words.NoAnswerYet, model.StillWaiting);
        Assert.False(sending.IsCompleted);
        Assert.True(await sending);
        Assert.Equal((1, ""), (says, model.StillWaiting));
    }

    /// <summary>A service on the channel the window uses where it runs: the named pipe in message mode on Windows, a socket elsewhere.</summary>
    private sealed class Silent : IAsyncDisposable
    {
        private readonly CancellationTokenSource stop = new();
        private readonly string at = OperatingSystem.IsWindows() ? $@"\\.\pipe\cw-{Guid.NewGuid():N}"
            : Path.Combine(Path.GetTempPath(), $"cw-{Guid.NewGuid():N}");

        /// <summary>Connections accepted, to close one from this side.</summary>
        public readonly List<IDisposable> Held = [];

        public Silent(Func<string, CancellationToken, Task<byte[]>> answer)
        {
            var ready = OperatingSystem.IsWindows() ? null : Listening();
            _ = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    Connection c;
                    if (OperatingSystem.IsWindows())
                    {
                        var pipe = new System.IO.Pipes.NamedPipeServerStream(at[9..], System.IO.Pipes.PipeDirection.InOut, 8,
                            System.IO.Pipes.PipeTransmissionMode.Message, System.IO.Pipes.PipeOptions.Asynchronous);
                        await pipe.WaitForConnectionAsync(stop.Token);
                        c = Connection.Of(pipe);
                        Held.Add(pipe);
                    }
                    else
                    {
                        var s = await ready!.AcceptAsync(stop.Token);
                        c = Connection.Of(s);
                        Held.Add(s);
                    }
                    _ = Task.Run(async () =>
                    {
                        while (await c.ReceiveAsync(stop.Token) is { } asked)
                        {
                            await c.SendAsync(await answer(W.RequestOf(asked)!.Name, stop.Token), stop.Token);
                        }
                    });
                }
            });
        }

        private System.Net.Sockets.Socket Listening()
        {
            var listener = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.Unix,
                System.Net.Sockets.SocketType.Seqpacket, System.Net.Sockets.ProtocolType.Unspecified);
            listener.Bind(new System.Net.Sockets.UnixDomainSocketEndPoint(at));
            listener.Listen(8);
            return listener;
        }

        public ServiceLink Link(int? ms = null) => ms is { } n
            ? new(ct => ServiceLink.OpenAsync(at, ct)) { Waits = TimeSpan.FromMilliseconds(n) }
            : ServiceLink.At(at);

        public async ValueTask DisposeAsync()
        {
            await stop.CancelAsync();
            Held.ForEach(h => h.Dispose());
        }
    }

    /// <summary>
    /// Over the window's own channel: a silent service is waited for and
    /// said to be late, other requests go on, its answer is taken when it
    /// comes, who leaves ends only their own, and the channel closing ends
    /// the rest.
    /// </summary>
    [Fact]
    public async Task ASilentServiceOnTheWindowsChannel()
    {
        var gate = new TaskCompletionSource();
        await using var service = new Silent(async (name, ct) =>
        {
            if (name == "me")
            {
                await gate.Task.WaitAsync(ct);
                return W.EncodeReply(new Records.MeReply(name: "late", set: true));
            }
            if (name == "clip")
            {
                await Task.Delay(Timeout.Infinite, ct);
            }
            return W.EncodeReply(new Records.ReadMarkersReply(on: true));
        });
        var link = service.Link(200);
        var first = link.AskAsync(new Asks.Me());
        await Until(() => link.Late == 1, "said to be late");
        Assert.True((await link.AskAsync(new Asks.ReadMarkers()).WaitAsync(TimeSpan.FromSeconds(5))).On);
        Assert.False(first.IsCompleted);
        using var leave = new CancellationTokenSource();
        var left = link.AskAsync(new Asks.Clip(), leave.Token);
        await Until(() => link.Late == 2, "the other late too");
        await leave.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => left.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, link.Late);
        gate.SetResult();
        Assert.Equal("late", (await first.WaitAsync(TimeSpan.FromSeconds(5))).Name);
        Assert.Equal(0, link.Late);
        var cut = link.AskAsync(new Asks.Clip());
        await Until(() => link.Late == 1, "late");
        service.Held.ForEach(h => h.Dispose());
        await Assert.ThrowsAnyAsync<Exception>(() => cut.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(0, link.Late);
    }

    /// <summary>
    /// A service there and silent is said so, with nothing started beside
    /// it; looks do not pile up behind it; and the connection's end is the
    /// end of the waiting.
    /// </summary>
    [SkippableFact]
    public async Task ASilentServiceIsSaidSo()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        var held = new List<System.Net.Sockets.Socket>();
        var (at, listener) = await Serving((s, _) =>
        {
            held.Add(s);
            return Task.Delay(Timeout.Infinite);
        });
        using (listener)
        {
            var model = new AppModel(Soon(at, 100));
            var answers = model.AnswersAsync();
            await Until(() => model.StillWaiting == Words.NoAnswerYet, "said to be late");
            Assert.False(answers.IsCompleted, "there, whatever it says: nothing is started");
            Assert.Equal((Page.Away, Words.NoAnswerYet, false), (model.Page, model.Away, model.CanStart));
            held[0].Close();
            await answers.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal("", model.StillWaiting);
        }
    }

    /// <summary>
    /// A look that is late is waited for, and others do not overlap it; left
    /// for another conversation, it is let go of and the new one is drawn.
    /// </summary>
    [Fact]
    public async Task ALateLookIsLetGoOfWhenItIsLeft()
    {
        var replies = Captured();
        var people = W.Reply(new Asks.Conversations(), replies["conversations"]).Conversations.Take(2).Select(Person.From).ToList();
        var (ana, bo) = (people[0], people[1]);
        replies["messages"] = W.EncodeReply(new Records.MessagesReply(group: null, messages: [], name: null, more: false, next: null));
        var (forAna, forBo) = (0, 0);
        var model = new AppModel(new ServiceLink(_ => Task.FromResult<Connection>(new Held(replies, (name, asked) =>
        {
            if (name == "messages" && asked.AsSpan().IndexOf(ana.Id.Bytes) >= 0)
            {
                forAna += 1;
                return Task.Delay(Timeout.Infinite);
            }
            forBo += name == "messages" ? 1 : 0;
            return Task.CompletedTask;
        }))) { Waits = TimeSpan.FromMilliseconds(100) });
        model.Show(Page.Chat, ana);
        await Until(() => model.StillWaiting.Length > 0, "said to be late");
        // Asked again meanwhile, whoever asks is not held up, and nothing more is asked of it.
        await model.RefreshAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, forAna);
        model.Show(Page.Chat, bo);
        await Until(() => forBo > 0, "the conversation opened since is asked for");
        Assert.Equal((bo.Id, ""), (model.Current!.Id, model.StillWaiting));
        await model.RefreshAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, forAna);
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
            await before(name, asked!).WaitAsync(ct);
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
