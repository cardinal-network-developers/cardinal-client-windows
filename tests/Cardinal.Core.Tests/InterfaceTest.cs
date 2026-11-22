using System.Net.Sockets;
using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>The local interface: the spec's tables, and messages to and from them.</summary>
public class InterfaceTest
{
    [Fact]
    public void TheTablesAreReadWhole()
    {
        var requests = Interface.Requests.ToList();
        Assert.True(requests.Count > 100, $"{requests.Count} requests");
        Assert.Equal(requests.Count, requests.Select(r => r.N).Distinct().Count());
        Assert.Equal(1UL, Interface.Request("hello")!.N);
        Assert.Equal(3UL, Interface.Request("watch")!.N);
        Assert.Equal(104UL, Interface.Request("call-media")!.N);
        Assert.True(Interface.Request("recover-keep-succession")!.Gone);
        foreach (var r in requests)
        {
            Assert.All(r.Args, a => Assert.True(a.N >= 1, $"{r.Name}.{a.Name}"));
            Assert.All(r.Reply, f => Assert.True(f.N >= 2, $"{r.Name}.{f.Name}"));
            Assert.Equal(r.Args.Count, r.Args.Select(a => a.N).Distinct().Count());
            Assert.Equal(r.Reply.Count, r.Reply.Select(a => a.N).Distinct().Count());
        }
        // Every record a field names is in the records table.
        var named = requests.SelectMany(r => r.Reply.Concat(r.Args)).Select(f => f.Ty)
            .Concat(Interface.RecordNames.SelectMany(n => Interface.Record(n)!).Select(f => f.Ty))
            .Select(t => t.IsList ? t.Item! : t).Select(t => t.IsList ? t.Item! : t)
            .Where(t => t.Is == Ty.Of.Record).Select(t => t.Record!).Distinct().ToList();
        Assert.All(named, n => Assert.NotNull(Interface.Record(n)));
        Assert.Equal(Paging.Before, Interface.Request("messages")!.Paging);
        Assert.Equal(Paging.After, Interface.Request("conversations")!.Paging);
        Assert.Equal(Paging.Whole, Interface.Request("say")!.Paging);
        Assert.Equal(["devices", "left_behind", "peers", "spaces"], Interface.Request("status")!.Lists.Select(l => l.Name));
    }

    [Fact]
    public void FramesAndEventsAreNumberedAsTheTablesSay()
    {
        var watch = Interface.Stream("watch").Single();
        Assert.Equal((Interface.Changed, "changed"), (watch.N, watch.Name));
        Assert.Equal(1UL, watch.Fields.Single(f => f.Name == "seq").N);
        var media = Interface.Stream("call-media").ToDictionary(f => f.Name);
        Assert.Equal(Interface.Audio, media["audio"].N);
        Assert.Equal(Interface.Frame, media["frame"].N);
        Assert.Equal(Interface.FrameData, media["audio"].Fields.Single(f => f.Name == "audio").N);
        Assert.Equal(Interface.FrameFrom, media["audio"].Fields.Single(f => f.Name == "from").N);
        Assert.Equal(Interface.FrameData, media["frame"].Fields.Single(f => f.Name == "frame").N);
        Assert.Equal(Interface.FrameFormat, media["frame"].Fields.Single(f => f.Name == "format").N);
        Assert.Equal(32, Formats.VideoName.Length);
    }

    [Fact]
    public void ARequestIsOneRecordWithNumberedArguments()
    {
        var say = Interface.Encode(Request.Make("say", ("who", "Ana"), ("text", "hi")));
        Assert.Equal("{0: 35, 1: \"Ana\", 2: \"hi\"}", Value.Decode(say).Render());
        // An id the window was given goes back as its bytes; a name, or the
        // start of an id as a person types it, as text.
        var id = new string('a', 64);
        var group = Value.Decode(Interface.Encode(Request.Make("group-members", ("group", id), ("limit", 5))));
        Assert.Equal($"{{0: 78, 1: h'{id}', 3: 5}}", group.Render());
        Assert.Equal("{0: 78, 1: \"ab12\"}", Value.Decode(Interface.Encode(Request.Make("group-members", ("group", "ab12")))).Render());
        // Lists, bools, and bytes held as hex.
        var call = Interface.Encode(Request.Make("call-start", ("who", "Sam"), ("formats", new JsonArray(Formats.VideoHex))));
        Assert.Equal($"{{0: 101, 1: \"Sam\", 3: [h'{Formats.VideoHex}']}}", Value.Decode(call).Render());
        Assert.Equal("{0: 3, 1: 1}", Value.Decode(Interface.Encode(WindowOpen.Watch)).Render());
        // What the interface does not have is not sent.
        Assert.Throws<ServiceError>(() => Interface.Encode(Request.Make("say", ("nonsense", 1))));
        Assert.Throws<ServiceError>(() => Interface.Encode(Request.Make("recover-keep-succession")));
        Assert.Throws<ServiceError>(() => Interface.Encode(Request.Make("say", ("text", 3))));
    }

    [Fact]
    public void AReplyIsReadByNameAndAnErrorByItsNumber()
    {
        var hello = Interface.Request("hello")!;
        var reply = Interface.Decode(hello, new Value.Record().With(0, 0).With(2, 2).With(3, "0.1.18").With(99, "later").Encode());
        Assert.Equal(2, reply["api"]!.GetValue<int>());
        Assert.Equal(2L, reply["api"]!.GetValue<long>());
        Assert.Equal("0.1.18", reply["version"]!.GetValue<string>());
        Assert.Equal(2, reply.Count);

        var recover = Interface.Request("recover")!;
        var r = Interface.Decode(recover, new Value.Record().With(0, 0).With(9, new byte[] { 1, 0xab })
            .With(15, new Value.List([])).With(10, 1).With(13, new Value.List([new Value.Record().With(1, new byte[] { 2 }).With(2, "laptop")])).Encode());
        Assert.Equal("01ab", r["identity"]!.GetValue<string>());
        Assert.True(r["in_effect"]!.GetValue<bool>());
        Assert.Null(r["successions"]);
        Assert.Equal("02", r["pair_again"]![0]!["key"]!.GetValue<string>());
        Assert.Equal("laptop", r["pair_again"]![0]!["name"]!.GetValue<string>());

        var words = Assert.Throws<ServiceError>(() => Interface.Decode(recover,
            new Value.Record().With(0, Interface.NeedsWords).With(1, "Type your 24 words.").Encode()));
        Assert.True(words.NeedsWords);
        Assert.False(words.NeedsFor);
        Assert.Equal("Type your 24 words.", words.Message);
        var whom = Assert.Throws<ServiceError>(() => Interface.Decode(recover, new Value.Record().With(0, Interface.NeedsFor).Encode()));
        Assert.True(whom.NeedsFor);
        Assert.Equal("needs for", whom.Message);
        Assert.Throws<ServiceError>(() => Interface.Decode(hello, [0x08, 0x08]));
        Assert.Throws<ServiceError>(() => Interface.Decode(hello, new Value.Record().With(0, 0).With(2, "two").Encode()));
    }
}

/// <summary>
/// Pages, against a service of the test's own on a Unix socket of type
/// SOCK_SEQPACKET, as the service listens on Linux.
/// </summary>
public class PagesTest
{
    private sealed class Fake : IAsyncDisposable
    {
        private readonly Socket listener = new(AddressFamily.Unix, SocketType.Seqpacket, ProtocolType.Unspecified);
        private readonly CancellationTokenSource stop = new();
        public readonly string Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"cw-pages-{Guid.NewGuid():N}");
        public readonly List<string> Asked = [];

        public Fake(Func<Value.Record, Value.Record> answer)
        {
            listener.Bind(new UnixDomainSocketEndPoint(Path));
            listener.Listen(4);
            _ = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    using var s = await listener.AcceptAsync(stop.Token);
                    var buffer = new byte[Interface.MaxMessage];
                    while (true)
                    {
                        var n = await s.ReceiveAsync(buffer, SocketFlags.None, stop.Token);
                        if (n == 0)
                        {
                            break;
                        }
                        var asked = (Value.Record)Value.Decode(buffer.AsSpan(0, n));
                        lock (Asked)
                        {
                            Asked.Add(asked.Render());
                        }
                        await s.SendAsync(answer(asked).Encode(), SocketFlags.None, stop.Token);
                    }
                }
            });
        }

        public async ValueTask DisposeAsync()
        {
            await stop.CancelAsync();
            listener.Dispose();
            File.Delete(Path);
        }
    }

    private static Value.Record Talk(string name) => new Value.Record().With(5, name);

    [SkippableFact]
    public async Task AListThatComesInPagesComesWhole()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Five conversations, two to a page.
        string[] all = ["Ana", "Bo", "Cy", "Di", "Ed"];
        await using var fake = new Fake(asked =>
        {
            var after = (int)(asked.Uint(1) ?? 0);
            var page = all.Skip(after).Take(2).ToList();
            var r = new Value.Record().With(0, 0).With(2, new Value.List([.. page.Select(Talk)]));
            var more = after + page.Count < all.Length;
            r.With(3, Value.Of(more));
            if (more)
            {
                r.With(4, after + page.Count);
            }
            return r;
        });
        var link = ServiceLink.At(fake.Path);
        var reply = await link.AskAsync(Request.Make("conversations"));
        Assert.Equal(all, reply["conversations"]!.AsArray().Select(c => c!["name"]!.GetValue<string>()));
        Assert.Equal(["{0: 33}", "{0: 33, 1: 2}", "{0: 33, 1: 4}"], fake.Asked);
        // One page, where the request asks for one.
        var one = await link.AskAsync(Request.Make("conversations", ("after", 2)));
        Assert.Equal(["Cy", "Di"], one["conversations"]!.AsArray().Select(c => c!["name"]!.GetValue<string>()));
        Assert.True(one["more"]!.GetValue<bool>());
    }

    [SkippableFact]
    public async Task AConversationComesBackFromTheNewestAndReadsOldestFirst()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Messages 1 to 5, of ids 0101… to 0505…, two to a page back from the newest.
        var ids = Enumerable.Range(1, 5).Select(i => Enumerable.Repeat((byte)i, 32).ToArray()).ToList();
        await using var fake = new Fake(asked =>
        {
            var before = asked[3] is Value.Bytes b ? b.B[0] : 6;
            var page = ids.Where(i => i[0] < before).TakeLast(2).ToList();
            var r = new Value.Record().With(0, 0).With(4, "Ana")
                .With(3, new Value.List([.. page.Select(i => new Value.Record().With(4, i).With(11, $"m{i[0]}"))]));
            var more = page[0][0] > 1;
            r.With(5, Value.Of(more));
            if (more)
            {
                r.With(6, page[0]);
            }
            return r;
        });
        var reply = await ServiceLink.At(fake.Path).AskAsync(Request.Make("messages", ("who", "Ana")));
        Assert.Equal(["m1", "m2", "m3", "m4", "m5"], reply["messages"]!.AsArray().Select(m => m!["text"]!.GetValue<string>()));
        Assert.Equal(Convert.ToHexStringLower(ids[0]), reply["messages"]![0]!["id"]!.GetValue<string>());
        Assert.Equal("Ana", reply["name"]!.GetValue<string>());
        Assert.Null(reply["more"]);
        Assert.Equal(["{0: 34, 1: \"Ana\"}", $"{{0: 34, 1: \"Ana\", 3: h'{Convert.ToHexStringLower(ids[3])}'}}",
            $"{{0: 34, 1: \"Ana\", 3: h'{Convert.ToHexStringLower(ids[1])}'}}"], fake.Asked);
    }
}
