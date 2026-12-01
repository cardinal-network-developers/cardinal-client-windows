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

    /// <summary>
    /// Another conversation opened while one's messages were on their way:
    /// the first's are not drawn under the second, nor marked read.
    /// </summary>
    [Fact]
    public async Task MessagesOfAConversationLeftAreNotDrawnInAnother()
    {
        var replies = new Dictionary<string, byte[]>();
        byte[]? two = null;
        foreach (var line in File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "replies", "drive-2026-11-27.txt")))
        {
            var f = line.Split('\t');
            var reply = Convert.FromHexString(f[2]);
            if (f[0] == "conversations" && W.Reply(new Asks.Conversations(), reply) is { Conversations.Count: >= 2 })
            {
                two = reply;
            }
            if (f[0] is "hello" or "status" or "groups" or "introductions" or "hosting" or "recovery-sheet" or "call")
            {
                replies[f[0]] = reply;
            }
        }
        replies["conversations"] = two!;
        var people = W.Reply(new Asks.Conversations(), two!).Conversations.Take(2).Select(Person.From).ToList();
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
        model.Show(Page.Chat, bo);
        for (var i = 0; i < 100 && model.Messages.Count == 0; i++)
        {
            await Task.Delay(50);
        }
        Assert.Equal(["from bo"], model.Messages.Select(m => m.Text));
        gate.SetResult();
        await Task.Delay(300);
        Assert.Equal(["from bo"], model.Messages.Select(m => m.Text));
        Assert.Equal(bo.Id, model.Current!.Id);
        Assert.DoesNotContain(read, r => r.Contains(ana.Id.Hex, StringComparison.OrdinalIgnoreCase));
    }
}
