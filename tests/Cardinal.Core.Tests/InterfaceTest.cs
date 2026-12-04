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
        Assert.Equal(["devices", "left_behind", "peers", "spaces", "always_on"], Interface.Request("status")!.Lists.Select(l => l.Name));
        // A field whose type changed keeps its number, no longer used, and its
        // name is given again: the name means the one in use.
        Assert.Equal((4UL, Ty.Of.Bytes), (Interface.Request("restore-from-host")!.Arg("key")!.N, Interface.Request("restore-from-host")!.Arg("key")!.Ty.Is));
        Assert.Equal(4UL, Interface.InUse(Interface.Record("host")!, "key")!.N);
        // What the program says, and what an error says besides why.
        Assert.Equal(["holds", "refusal", "store", "written_by"], Interface.Program("--store")!.Select(f => f.Name));
        Assert.Equal("data held", Interface.Program("--store")![0].Ty.Record);
        Assert.Empty(Interface.Program("--clear")!);
        Assert.Equal([(2UL, "at", Ty.Of.Uint), (3UL, "id", Ty.Of.Bytes)],
            Interface.ErrorFields.Select(f => (f.N, f.Name, f.Ty.Is)));
    }

    [Fact]
    public void FramesAndEventsAreNumberedAsTheTablesSay()
    {
        var events = Interface.Stream("watch").ToDictionary(e => e.Name);
        var watch = events["changed"];
        Assert.Equal((Interface.Changed, "changed"), (watch.N, watch.Name));
        Assert.Equal(1UL, watch.Fields.Single(f => f.Name == "seq").N);
        // What an invitation did, told as it happens (D109, D110), as the typed records number them.
        Assert.Equal(["changed", "reached", "new contact"], events.Keys);
        Assert.Equal(2L, events["reached"].N);
        Assert.Equal(["identity", "name"], events["reached"].Fields.Select(f => f.Name));
        Assert.Equal(3L, events["new contact"].N);
        Assert.Equal(["identity", "name", "suggested", "meant_for"], events["new contact"].Fields.Select(f => f.Name));
        var media = Interface.Stream("call-media").ToDictionary(f => f.Name);
        Assert.Equal(Interface.Audio, media["audio"].N);
        Assert.Equal(Interface.Frame, media["frame"].N);
        Assert.Equal(Interface.FrameData, media["audio"].Fields.Single(f => f.Name == "audio").N);
        Assert.Equal(Interface.FrameFrom, media["audio"].Fields.Single(f => f.Name == "from").N);
        Assert.Equal(Interface.FrameData, media["frame"].Fields.Single(f => f.Name == "frame").N);
        Assert.Equal(Interface.FrameFormat, media["frame"].Fields.Single(f => f.Name == "format").N);
        // A group's pictures: their size, the level asked of a sender, the
        // sizes asked of this window, and key pictures.
        Assert.Equal(Interface.FrameSize, media["frame"].Fields.Single(f => f.Name == "size").N);
        Assert.Equal((Interface.Level, Interface.LevelLevel, Interface.FrameFrom),
            (media["level"].N, media["level"].Fields.Single(f => f.Name == "level").N, media["level"].Fields.Single(f => f.Name == "from").N));
        Assert.Equal((Interface.Asked, Interface.AskedSmall, Interface.AskedLarge),
            (media["asked"].N, media["asked"].Fields.Single(f => f.Name == "small").N, media["asked"].Fields.Single(f => f.Name == "large").N));
        Assert.Equal((Interface.Key, Interface.FrameFrom, Interface.FrameSize),
            (media["key"].N, media["key"].Fields.Single(f => f.Name == "from").N, media["key"].Fields.Single(f => f.Name == "size").N));
        // Whether this person's camera is on, from the window; whose is,
        // between two and on each voice of a group.
        Assert.Equal((Interface.Camera, Interface.CameraOn),
            (media["camera"].N, media["camera"].Fields.Single(f => f.Name == "camera").N));
        Assert.Equal(15UL, Interface.InUse(Interface.Record("call")!, "camera")!.N);
        Assert.Equal(38UL, Interface.InUse(Interface.Request("status")!.Reply, "always_on")!.N);
        // Whose each voice of a group call is.
        Assert.Equal(13UL, Interface.InUse(Interface.Record("call")!, "voices")!.N);
        Assert.Equal(14UL, Interface.InUse(Interface.Record("call")!, "they_take")!.N);
        Assert.Equal(["contact", "identity", "name", "picture", "voice", "you", "camera"],
            Interface.Record("voice")!.Select(f => f.Name));
        Assert.Equal(32, Formats.VideoName.Length);
    }

    [Fact]
    public void ARequestIsOneRecordWithNumberedArguments()
    {
        var say = Interface.Encode(Request.Make("say", ("who", "Ana"), ("text", "hi")));
        Assert.Equal("{0: 35, 1: \"Ana\", 2: \"hi\"}", Value.Decode(say).Render());
        // An id the window was given goes back as its bytes, whole or as
        // short as the service gave it; a name, or the start of an id as a
        // person types it, as text, however much it looks like hex.
        var id = new string('a', 64);
        var group = Value.Decode(Interface.Encode(Request.Make("group-members", ("group", Interface.Id(id)), ("limit", 5))));
        Assert.Equal($"{{0: 78, 1: h'{id}', 3: 5}}", group.Render());
        Assert.Equal($"{{0: 78, 1: \"{id}\"}}", Value.Decode(Interface.Encode(Request.Make("group-members", ("group", id)))).Render());
        Assert.Equal("{0: 78, 1: \"ab12\"}", Value.Decode(Interface.Encode(Request.Make("group-members", ("group", "ab12")))).Render());
        Assert.Equal("{0: 35, 1: h'0102030405060708', 2: \"hi\"}",
            Value.Decode(Interface.Encode(Request.Make("say", ("who", Interface.Id("0102030405060708")), ("text", "hi")))).Render());
        Assert.Equal("{0: 76, 1: \"Choir\", 2: [h'0a0b', \"Bo\"]}", Value.Decode(Interface.Encode(Request.Make("group-add", ("group", "Choir"),
            ("people", new JsonArray(Interface.Id("0a0b"), "Bo"))))).Render());
        Assert.Equal(id, Interface.Unmarked(Interface.Id(id)));
        Assert.Equal(Interface.Id(id), Interface.Id(Interface.Id(id)));
        Assert.Equal("", Interface.Id(""));
        Assert.Throws<ServiceError>(() => Interface.Encode(Request.Make("say", ("who", Interface.Id("Bo")), ("text", "hi"))));
        // A host's key is bytes, under its new number; the old one is never sent.
        var key = new string('c', 64);
        Assert.Equal($"{{0: 172, 1: \"w\", 2: \"10.0.0.1:7171\", 4: h'{key}'}}", Value.Decode(Interface.Encode(
            Request.Make("restore-from-host", ("words", "w"), ("at", "10.0.0.1:7171"), ("key", key)))).Render());
        // Lists, bools, and bytes held as hex.
        var call = Interface.Encode(Request.Make("call-start", ("who", "Sam"), ("formats", new JsonArray(Formats.VideoHex))));
        Assert.Equal($"{{0: 101, 1: \"Sam\", 3: [h'{Formats.VideoHex}']}}", Value.Decode(call).Render());
        Assert.Equal("{0: 3, 1: 1}", Value.Decode(Interface.Encode(Request.Make("watch", ("window", true)))).Render());
        Assert.Equal("{0: 3, 1: 1}", Value.Decode(Cardinal.Core.Typed.Wire.Encode(WindowOpen.Watch)).Render());
        // What the interface does not have is not sent.
        Assert.Throws<ServiceError>(() => Interface.Encode(Request.Make("say", ("nonsense", 1))));
        Assert.Throws<ServiceError>(() => Interface.Encode(Request.Make("recover-keep-succession")));
        Assert.Throws<ServiceError>(() => Interface.Encode(Request.Make("say", ("text", 3))));
    }

    [Fact]
    public void AReplyIsReadByNameAndAnErrorByItsNumber()
    {
        var hello = Interface.Request("hello")!;
        var reply = Interface.Decode(hello, new Value.Record().With(0, 0).With(2, 2).With(3, "0.1.19").With(99, "later").Encode());
        Assert.Equal(2, reply["api"]!.GetValue<int>());
        Assert.Equal(2L, reply["api"]!.GetValue<long>());
        Assert.Equal("0.1.19", reply["version"]!.GetValue<string>());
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
        // Error 4 to a page says which item: by its place, and its id.
        var conversations = Interface.Request("conversations")!;
        var large = Assert.Throws<ServiceError>(() => Interface.Decode(conversations, new Value.Record()
            .With(0, Interface.TooLarge).With(1, "item 3 is too large").With(2, 3).With(3, new byte[] { 0xab, 0xcd }).Encode()));
        Assert.Equal((Interface.TooLarge, 3L, "abcd", "item 3 is too large"), (large.Status, large.At, large.ItemHex(), large.Message));
        var failed = Assert.Throws<ServiceError>(() => Interface.Decode(hello, new Value.Record().With(0, Interface.Failed).With(1, "no").Encode()));
        Assert.Equal((null, null), (failed.At, failed.ItemHex()));
        // A host's key comes as bytes, in its new field; the old one is not read.
        var sheet = Interface.Decode(Interface.Request("recovery-sheet")!, new Value.Record().With(0, 0).With(2, new Value.List([
            new Value.Record().With(2, "OLD-TEXT").With(3, "nuc").With(4, new byte[] { 0xee, 0x01 })])).Encode());
        Assert.Equal("ee01", sheet["hosts"]![0]!["key"]!.GetValue<string>());
        Assert.Equal("nuc", sheet["hosts"]![0]!["name"]!.GetValue<string>());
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
    /// <summary>What the service's program writes, read by the tables (apps.md, What the program says).</summary>
    [Fact]
    public void TheProgramSaysWhatIsThereInOneRecord()
    {
        // What it holds, every field of it, as the program writes it (the export's *data held*).
        static Value.Record Holds(long bytes = 0, bool identity = false, long local = 0, long spaces = 0, long unsaved = 0) =>
            new Value.Record().With(1, bytes).With(2, Value.Of(identity)).With(3, local).With(4, 0).With(5, 0)
                .With(6, Value.Of(false)).With(7, spaces).With(8, 0).With(9, unsaved);
        var said = new Value.Record().With(0, 0).With(2, Holds(300, true, 2, 4, 20))
            .With(3, "An earlier version wrote this.").With(4, "other").With(5, "earlier").Encode();
        var earlier = Store.Said(said);
        Assert.Equal(new Store("other", "earlier", "An earlier version wrote this.", true, 4, 320, 2), earlier);
        Assert.True(earlier.Earlier);
        // Read typed, it is what it was read by name.
        Assert.Equal(StoreByName.From(Interface.DecodeProgram("--store", said)), earlier);
        var current = new Value.Record().With(0, 0).With(2, Holds()).With(4, "current").Encode();
        Assert.Equal(new Store("current"), Store.Said(current));
        Assert.Equal(StoreByName.From(Interface.DecodeProgram("--store", current)), Store.Said(current));
        // Read strictly: one without what it is declared always to say is not
        // read, and is taken as nothing to refuse, as one that cannot be read is.
        Assert.Equal(new Store(""), Store.Said(new Value.Record().With(0, 0).With(4, "current").Encode()));
        // What cannot be read refuses nothing: the service says for itself.
        Assert.Equal(new Store(""), Store.Said(System.Text.Encoding.UTF8.GetBytes("""{"store": "other"}""")));
        Assert.Equal(new Store(""), Store.Said([]));

        Assert.Null(ServiceProgram.Cleared(new Value.Record().With(0, 0).Encode()));
        Assert.Equal("Cardinal is running.", ServiceProgram.Cleared(new Value.Record().With(0, Interface.Failed).With(1, "Cardinal is running.").Encode()));
        Assert.Equal("Cardinal's data could not be removed.", ServiceProgram.Cleared(null));
        Assert.Equal("Cardinal's data could not be removed.", ServiceProgram.Cleared(System.Text.Encoding.UTF8.GetBytes("""{"ok": true}""")));
    }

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

    [SkippableFact]
    public async Task AnItemTooLargeForAMessageIsLeftOutAndTheRestAskedForPastIt()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Five conversations, two to a page, and Cy too large for a message on her own.
        string[] all = ["Ana", "Bo", "Cy", "Di", "Ed"];
        await using var fake = new Fake(asked =>
        {
            var after = (int)(asked.Uint(1) ?? 0);
            var page = all.Skip(after).TakeWhile(n => n != "Cy").Take(2).ToList();
            if (page.Count == 0 && after < all.Length)
            {
                return new Value.Record().With(0, Interface.TooLarge).With(1, $"item {after} is too large").With(2, after);
            }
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
        Assert.Equal(["Ana", "Bo", "Di", "Ed"], reply["conversations"]!.AsArray().Select(c => c!["name"]!.GetValue<string>()));
        Assert.Equal(["{0: 33}", "{0: 33, 1: 2}", "{0: 33, 1: 3}"], fake.Asked);
        Assert.Equal(1, link.LeftOut);
        // Asked for one page, the error is the answer.
        var one = await Assert.ThrowsAsync<ServiceError>(() => link.AskAsync(Request.Make("conversations", ("after", 2))));
        Assert.Equal(2L, one.At);
    }

    [SkippableFact]
    public async Task AMessageTooLargeIsLeftOutAndOlderOnesAskedForBeforeIt()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Messages 1 to 5, back from the newest, and 4 too large on its own.
        var ids = Enumerable.Range(1, 5).Select(i => Enumerable.Repeat((byte)i, 16).ToArray()).ToList();
        await using var fake = new Fake(asked =>
        {
            var before = asked[3] is Value.Bytes b ? b.B[0] : 6;
            if (before == 5)
            {
                return new Value.Record().With(0, Interface.TooLarge).With(1, "item 3 is too large").With(2, 3).With(3, ids[3]);
            }
            var page = ids.Where(i => i[0] < before).TakeLast(before == 6 ? 1 : 2).ToList();
            var r = new Value.Record().With(0, 0)
                .With(3, new Value.List([.. page.Select(i => new Value.Record().With(4, i).With(11, $"m{i[0]}"))]));
            var more = page[0][0] > 1;
            r.With(5, Value.Of(more));
            if (more)
            {
                r.With(6, page[0]);
            }
            return r;
        });
        var link = ServiceLink.At(fake.Path);
        var reply = await link.AskAsync(Request.Make("messages", ("who", Interface.Id("0102030405060708"))));
        Assert.Equal(["m1", "m2", "m3", "m5"], reply["messages"]!.AsArray().Select(m => m!["text"]!.GetValue<string>()));
        Assert.Equal(1, link.LeftOut);
        var hex = (int i) => Convert.ToHexStringLower(ids[i]);
        Assert.Equal(["{0: 34, 1: h'0102030405060708'}", $"{{0: 34, 1: h'0102030405060708', 3: h'{hex(4)}'}}",
            $"{{0: 34, 1: h'0102030405060708', 3: h'{hex(3)}'}}", $"{{0: 34, 1: h'0102030405060708', 3: h'{hex(1)}'}}"], fake.Asked);
    }
}
