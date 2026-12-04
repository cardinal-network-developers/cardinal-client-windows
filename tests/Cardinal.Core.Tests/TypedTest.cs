using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using Cardinal.Core;
using Cardinal.Core.Typed;
using Concentus;
using Concentus.Enums;
using Xunit;
using Xunit.Abstractions;
using W = Cardinal.Core.Typed.Wire;

namespace Cardinal.Core.Tests;

/// <summary>A media connection in memory, of messages as they came: the reply to `call-media`, then each one.</summary>
internal sealed class Replay(IEnumerable<byte[]> heard) : Connection
{
    private readonly Queue<byte[]> incoming = new(heard);
    public readonly List<byte[]> Sent = [];
    private bool answered;

    public ServiceLink Link => new(_ => Task.FromResult<Connection>(this));

    public override Task SendAsync(byte[] message, CancellationToken ct = default)
    {
        lock (Sent)
        {
            Sent.Add(message);
        }
        return Task.CompletedTask;
    }

    public override Task<byte[]?> ReceiveAsync(CancellationToken ct = default)
    {
        if (!answered)
        {
            answered = true;
            return Task.FromResult<byte[]?>(new Value.Record().With(0, Interface.Ok).Encode());
        }
        return Task.FromResult(incoming.TryDequeue(out var m) ? m : null);
    }

    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>
/// The typed records (Wire/): generated from the node's export, they say
/// the bytes the way by name said, read what it read, and refuse what is
/// not as declared.
/// </summary>
public class TypedTest(ITestOutputHelper output)
{
    private static readonly string Ana = "0102030405060708", Bo = "1112131415161718";
    private static readonly string Choir = new('c', 64), Msg = new('d', 32);

    private static AppModel App(bool video) => new(new ServiceLink(_ => throw new IOException("no service"))) { VideoHere = video };

    private static Person P(string id) => new("Ana", I(id), true, true, 0, "");

    private static Group G(string id) => new("Choir", I(id), 3, false, false, 0, "");

    // ---- the generated records are the export's, and the export the tables' ----

    [Fact]
    public void TheRecordsAreTheExportsAndTheSliceIsAsTheTablesSayIt()
    {
        Assert.Equal(4, W.InterfaceVersion);
        // Every request answered, by number, as the spec's tables number them;
        // those the tables this window carries lack are the node's own or newer.
        var lacking = new List<string>();
        foreach (var q in Descs.Requests)
        {
            if (Interface.Request(q.Name) is { } spec)
            {
                Assert.Equal((ulong)q.N, spec.N);
            }
            else
            {
                lacking.Add($"{q.Name}{(q.Own ? " (the node's own)" : "")}");
            }
        }
        output.WriteLine($"{Descs.Requests.Count} requests answered; not in LocalInterface.txt: {string.Join(", ", lacking)}");
        // The slice's arguments and replies field for field, as the way by name reads them.
        string[] slice = ["hello", "conversations", "contacts", "groups", "messages", "say", "mark-read", "call", "call-start",
            "call-answer", "call-end", "call-media", "files"];
        foreach (var name in slice)
        {
            var q = Descs.Requests.Single(r => r.Name == name);
            var spec = Interface.Request(name)!;
            Assert.Equal(spec.Args.Where(a => !a.Ty.Gone).Select(a => ((int)a.N, a.Name)), q.Fields.Select(f => (f.N, f.Name)));
            Assert.Equal(spec.Reply.Where(a => !a.Ty.Gone).Select(a => ((int)a.N, a.Name)).OrderBy(x => x.Item1),
                q.ReplyDesc.Fields.Select(f => (f.N, f.Name)).OrderBy(x => x.N));
        }
    }

    // ---- (a) every request of the slice, the bytes it was by name ----

    private static void Same(JsonObject byName, byte[] typed, List<string> asked)
    {
        var old = Interface.Encode(byName);
        Assert.True(old.AsSpan().SequenceEqual(typed),
            $"{byName.ToJsonString()}:\n by name {Value.Decode(old).Render()}\n typed   {Value.Decode(typed).Render()}");
        asked.Add(Value.Decode(typed).Render());
    }

    [Fact]
    public void EveryRequestOfTheSliceIsTheBytesItWasByName()
    {
        var asked = new List<string>();
        var none = new JsonArray();
        Same(Request.Make("hello"), W.Encode(new Asks.Hello()), asked);
        Same(Request.Make("conversations"), W.Encode(new Asks.Conversations()), asked);
        Same(Request.Make("conversations", ("after", 2)), W.Encode(new Asks.Conversations(after: 2)), asked);
        Same(Request.Make("conversations", ("after", 300), ("limit", 5)), W.Encode(new Asks.Conversations(after: 300, limit: 5)), asked);
        Same(Request.Make("groups"), W.Encode(new Asks.Groups()), asked);
        Same(Request.Make("groups", ("after", 3)), W.Encode(new Asks.Groups(after: 3)), asked);
        Same(Request.Make("contacts"), W.Encode(new Asks.Contacts()), asked);
        Same(Request.Make("contacts", ("after", 1)), W.Encode(new Asks.Contacts(after: 1)), asked);
        // A conversation's messages, as the window and its notifications ask them, and page by page back.
        foreach (var talk in new Talk[] { P(Ana), G(Choir) })
        {
            Same(Request.Make("messages", (talk.Key, Interface.Id(talk.Id.Hex))), W.Encode(talk is Group
                ? new Asks.Messages(group: talk.Id.Ref)
                : new Asks.Messages(who: talk.Id.Ref)), asked);
            Same(Request.Make("messages", (talk.Key, Interface.Id(talk.Id.Hex)), ("before", Interface.Id(Msg))), W.Encode(talk is Group
                ? new Asks.Messages(group: talk.Id.Ref, before: Interface.IdOf(Msg))
                : new Asks.Messages(who: talk.Id.Ref, before: Interface.IdOf(Msg))), asked);
            Same(Request.Make("mark-read", (talk.Key, Interface.Id(talk.Id.Hex))), W.Encode(AppModel.MarkRead(talk)), asked);
            // Something said: alone, in reply with files, on several lines, of no words.
            Same(Request.Make("say", (talk.Key, Interface.Id(talk.Id.Hex)), ("text", "hi"), ("reply_to", null), ("attach", new JsonArray())),
                W.Encode(AppModel.Say(talk, "hi", null, [])), asked);
            Same(Request.Make("say", (talk.Key, Interface.Id(talk.Id.Hex)), ("text", "Two lines\nand é, 😀"), ("reply_to", Interface.Id(Msg)),
                    ("attach", new JsonArray("C:\\Users\\cardinal\\a.png", "C:\\b c\\ü.pdf"))),
                W.Encode(AppModel.Say(talk, "Two lines\nand é, 😀", I(Msg), ["C:\\Users\\cardinal\\a.png", "C:\\b c\\ü.pdf"])), asked);
            Same(Request.Make("say", (talk.Key, Interface.Id(talk.Id.Hex)), ("text", ""), ("reply_to", null), ("attach", new JsonArray("x"))),
                W.Encode(AppModel.Say(talk, "", null, ["x"])), asked);
        }
        // Send to, with a message.
        Same(Request.Make("say", ("who", Interface.Id(Ana)), ("text", "for you"), ("attach", new JsonArray("C:\\f.txt"))),
            W.Encode(new Asks.Say(who: Interface.IdOf(Ana), text: "for you", attach: ["C:\\f.txt"])), asked);
        // An id given that is empty goes as empty text, both ways.
        Same(Request.Make("mark-read", ("who", Interface.Id(""))), W.Encode(AppModel.MarkRead(P(""))), asked);
        Same(Request.Make("call"), W.Encode(new Asks.Call()), asked);
        // A call started, between two with what this computer can do, and in a group.
        foreach (var video in new[] { true, false })
        {
            var app = App(video);
            Same(app.WithFormats(Request.Make("call-start", ("who", Interface.Id(Ana))), false), W.Encode(app.CallStart(P(Ana))), asked);
            Same(app.WithFormats(Request.Make("call-start", ("group", Interface.Id(Choir))), true), W.Encode(app.CallStart(G(Choir))), asked);
            // Answered: voice alone between two, nothing of formats in a group; joining, and the always-on device's answer.
            foreach (var group in new[] { false, true })
            {
                foreach (var (join, reach) in new (bool, bool?)[] { (false, null), (true, null), (true, true), (false, false) })
                {
                    var byName = app.WithFormats(Request.Make("call-answer"), group, video: false);
                    if (join)
                    {
                        byName["join"] = true;
                    }
                    if (reach is { } r)
                    {
                        byName["reach"] = r;
                    }
                    Same(byName, W.Encode(new Asks.CallAnswer(formatNames: app.FormatNames(group, video: false), join: join ? true : null, reach: reach)), asked);
                }
            }
        }
        // Show video and Hide video.
        Same(Request.Make("call-answer", ("format_names", new JsonArray(Formats.Voice, Formats.Video))),
            W.Encode(new Asks.CallAnswer(formatNames: [Formats.Voice, Formats.Video])), asked);
        Same(Request.Make("call-answer", ("format_names", new JsonArray(Formats.Voice))),
            W.Encode(new Asks.CallAnswer(formatNames: [Formats.Voice])), asked);
        // A group's call, and ringing some of it.
        Same(Request.Make("call-start", ("group", Interface.Id(Choir))), W.Encode(new Asks.CallStart(group: Interface.IdOf(Choir))), asked);
        Same(Request.Make("call-start", ("group", Interface.Id(Choir)), ("ring", new JsonArray(Interface.Id(Ana), Interface.Id(Bo)))),
            W.Encode(new Asks.CallStart(group: Interface.IdOf(Choir), ring: new[] { Ana, Bo }.Select(Interface.IdOf).ToArray())), asked);
        Same(Request.Make("call-start", ("group", Interface.Id(Choir)), ("ring", new JsonArray(JsonValue.Create(Interface.Id(Bo))))),
            W.Encode(new Asks.CallStart(group: Interface.IdOf(Choir), ring: [Interface.IdOf(Bo)])), asked);
        Same(Request.Make("call-end"), W.Encode(new Asks.CallEnd()), asked);
        Same(Request.Make("call-media"), W.Encode(new Asks.CallMedia()), asked);
        // Files, of the top, a folder, a name of every kind, and a page.
        foreach (var path in new[] { "", "People", "People/Ana", "Ünï cødé/😀 x" })
        {
            Same(Request.Make("files", ("path", path)), W.Encode(new Asks.Files(path: path)), asked);
        }
        Same(Request.Make("files", ("path", "People"), ("after", 1000)), W.Encode(new Asks.Files(path: "People", after: 1000)), asked);
        output.WriteLine($"{asked.Count} requests, the same bytes both ways, of {asked.Select(a => a.Split(',')[0]).Distinct().Count()} kinds");
        Assert.True(asked.Count >= 50);
    }

    [Fact]
    public async Task EveryFrameIsTheBytesItWasByNameAndReadsAsItDid()
    {
        // Written: by CallLine, typed, against the frames by name.
        var wire = new Replay([]);
        await using (var line = await CallLine.OpenAsync(wire.Link))
        {
            await line.SendVideoAsync([1, 2, 3]);
            await line.SendPictureAsync([4, 5], 2);
            await line.SendLevelAsync(I(Ana), 1);
            await line.SendKeyAsync(I(Bo), 2);
            await line.SendCameraAsync(true);
            await line.SendCameraAsync(false);
            await line.SendViewportAsync(1280, 720);
        }
        Value.Record[] byName = [ByName.Video([1, 2, 3]), ByName.Picture([4, 5], 2), ByName.Level(Ana, 1), ByName.Key(Bo, 2),
            CallLineByName.CameraFrame(true), CallLineByName.CameraFrame(false), ByName.Viewport(1280, 720)];
        Assert.Equal(byName.Length + 1, wire.Sent.Count);
        Assert.Equal(Interface.Encode(Request.Make("call-media")), wire.Sent[0]);
        for (var i = 0; i < byName.Length; i++)
        {
            Assert.Equal(byName[i].Encode(), wire.Sent[i + 1]);
        }
        // Sound, numbered as it goes, as by name.
        var sound = new Replay([]);
        await using (var line = await CallLine.OpenAsync(sound.Link))
        {
            await line.SendAsync(new short[CallLine.FrameSamples]);
        }
        var audio = Value.Decode(sound.Sent[1]) as Value.Record;
        Assert.Equal(ByName.Audio(((Value.Bytes)audio![Interface.FrameData]!).B).Encode(), sound.Sent[1]);

        // Read: every kind a service sends, and what is broken or not as declared, through CallLine.
        var enc = OpusCodecFactory.CreateEncoder(CallLine.Rate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
        byte[] Opus(uint seq)
        {
            var packet = new byte[400];
            var n = enc.Encode(new short[CallLine.FrameSamples], CallLine.FrameSamples, packet, packet.Length);
            return [(byte)(seq >> 24), (byte)(seq >> 16), (byte)(seq >> 8), (byte)seq, .. packet[..n]];
        }
        var ana = Convert.FromHexString(Ana);
        var heard = new List<byte[]>
        {
            new Value.Record().With(0, Interface.Audio).With(1, Opus(0)).Encode(),
            new Value.Record().With(0, Interface.Audio).With(1, Opus(1)).With(3, ana).Encode(),
            new Value.Record().With(0, Interface.Frame).With(1, new byte[] { 9, 9 }).With(2, Formats.VideoName).Encode(),
            new Value.Record().With(0, Interface.Frame).With(1, new byte[] { 8 }).With(2, Formats.VideoName).With(3, ana).With(4, 2).Encode(),
            new Value.Record().With(0, Interface.Frame).With(1, new byte[] { 7 }).With(2, Formats.VideoName).With(4, 3).Encode(),
            new Value.Record().With(0, Interface.Frame).With(1, new byte[] { 6 }).With(2, new byte[32]).Encode(),
            new Value.Record().With(0, Interface.Viewport).With(1, 640).With(2, 480).Encode(),
            new Value.Record().With(0, Interface.Viewport).With(1, 320).With(2, 240).With(3, ana).Encode(),
            new Value.Record().With(0, Interface.Asked).With(1, 1).With(2, 0).Encode(),
            new Value.Record().With(0, Interface.Key).With(4, 2).Encode(),
            new Value.Record().With(0, Interface.Key).With(3, ana).With(4, 1).Encode(),
            new Value.Record().With(0, 99).With(1, "a later kind").Encode(),
            // Broken: not the base encoding, and of no kind.
            new byte[] { 0xff, 0xff },
            new Value.Record().With(1, 2).Encode(),
        };
        var byNameHeard = heard.Select(ByName.Heard).OfType<string>()
            .Select(h => h.StartsWith("sound", StringComparison.Ordinal) ? string.Join(' ', h.Split(' ')[..2]) : h).ToList();
        var typed = new List<string>();
        var replay = new Replay(heard);
        await using (var line = await CallLine.OpenAsync(replay.Link, group: true))
        {
            await line.ListenAsync(new MediaHeard
            {
                Sound = (from, _) => typed.Add($"sound {from}"),
                Video = (from, size, packet) => typed.Add($"video {from} {size} {Convert.ToHexStringLower(packet)}"),
                Viewport = (from, w, h) => typed.Add($"viewport {from} {w} {h}"),
                Asked = (small, large) => typed.Add($"asked {small} {large}"),
                Key = size => typed.Add($"key {size}"),
            });
        }
        Assert.Equal(byNameHeard, typed);
        output.WriteLine(string.Join("\n", typed));
    }

    // ---- (b) replies of a real service, read both ways ----

    private static IEnumerable<(string File, string Name, byte[] Request, byte[] Reply)> Captured()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "replies");
        foreach (var file in Directory.Exists(dir) ? Directory.GetFiles(dir, "*.txt").Order().ToArray() : [])
        {
            foreach (var line in File.ReadAllLines(file).Where(l => l.Length > 0))
            {
                var c = line.Split('\t');
                yield return (Path.GetFileName(file), c[0], Convert.FromHexString(c[1]), Convert.FromHexString(c[2]));
            }
        }
    }

    /// <summary>Which optional fields of which records were seen present and absent, as the replies read.</summary>
    private static void Note(WireRecord r, Dictionary<string, (int Present, int Absent)> seen)
    {
        var v = r.Values();
        for (var i = 0; i < r.WireDesc.Fields.Length; i++)
        {
            var f = r.WireDesc.Fields[i];
            if (f.Optional)
            {
                var key = $"{r.WireName}.{f.Name}";
                var (p, a) = seen.GetValueOrDefault(key);
                seen[key] = v[i].Has ? (p + 1, a) : (p, a + 1);
            }
            if (!v[i].Has)
            {
                continue;
            }
            if (v[i].O is WireRecord inner)
            {
                Note(inner, seen);
            }
            else if (v[i].O is System.Collections.IEnumerable list and not string and not byte[])
            {
                foreach (var x in list)
                {
                    if (x is WireRecord item)
                    {
                        Note(item, seen);
                    }
                }
            }
        }
    }

    /// <summary>
    /// The requests whose replies the window reads typed: each captured reply
    /// of them is read both ways and compared on what the window makes of it
    /// (<see cref="Compare"/>), and every optional field of what they hold
    /// must be seen present in one (<see cref="EveryOptionalFieldReadTypedIsSeenPresent"/>).
    /// </summary>
    internal static readonly string[] ReadTyped =
    [
        "hello", "conversations", "contacts", "groups", "messages", "call", "files",
        // The requests that only write, of which the window reads a word.
        "read-markers", "undelete", "group-create",
        // Status and this device's own.
        "status", "me", "recovery-sheet", "clip", "clip-copy", "router", "setup-begin", "pair-show", "pair-type",
        // The lists, and what writes and answers with them.
        "group-members", "contact-status", "contact", "introductions", "hosting", "host-offer", "history", "deleted",
        "conflicts", "space-usage", "keep-old", "history-empty", "group-leaving", "group-leave", "group-rejoin", "group-reach",
        "invite", "accept",
        // Guardians and recovery.
        "guardians", "guarding", "guarding-accept", "guardians-set", "guarding-invite", "guarding-caution", "recover",
        "recover-start", "recover-invite", "recover-finish", "recover-undo", "recover-kept-seen",
        // Programs (D105), at interface 4.
        "app-questions", "approvals",
    ];

    private sealed record Reading(SortedDictionary<string, int> Counts, Dictionary<string, (int Present, int Absent)> Seen,
        int Compared, int Typed, int Refused);

    private static readonly Lazy<Reading> Read = new(ReadEveryCapture);

    /// <summary>
    /// Every captured reply (the drives', and real services' in states the
    /// drives do not reach: tests/.../replies), read typed, strictly; of those
    /// the window reads typed, read by name too and compared.
    /// </summary>
    private static Reading ReadEveryCapture()
    {
        var counts = new SortedDictionary<string, int>();
        var seen = new Dictionary<string, (int Present, int Absent)>();
        var (compared, typedOnly, refused) = (0, 0, 0);
        var now = new DateTime(2026, 11, 26, 12, 0, 0, DateTimeKind.Local);
        var distinct = new HashSet<string>();
        foreach (var (file, name, request, reply) in Captured())
        {
            if (!distinct.Add(Convert.ToHexString(request) + "/" + Convert.ToHexString(reply)))
            {
                continue;
            }
            var asked = W.RequestOf(request) ?? throw new InvalidOperationException($"{file}: {name} is not answered");
            Assert.Equal(name, asked.Name);
            WireRecord? typed = null;
            ServiceError? typedNo = null;
            try
            {
                typed = ServiceLinkRead(asked, reply);
            }
            catch (ServiceError e)
            {
                typedNo = e;
            }
            counts[name] = counts.GetValueOrDefault(name) + 1;
            // Read typed, every capture is the base encoding as declared, or a refusal in the service's words.
            Assert.True(typedNo == null || typedNo.Message.Length > 0 && !typedNo.Message.StartsWith("The answer to", StringComparison.Ordinal),
                $"{file}: {name}: {typedNo?.Message}");
            if (typedNo != null)
            {
                refused++;
            }
            if (!ReadTyped.Contains(name))
            {
                typedOnly++;
                continue;
            }
            JsonObject? old = null;
            ServiceError? oldNo = null;
            try
            {
                old = Interface.Decode(Interface.Request(name)!, reply);
            }
            catch (ServiceError e)
            {
                oldNo = e;
            }
            if (oldNo != null || typedNo != null)
            {
                Assert.Equal(oldNo?.Message, typedNo?.Message);
                Assert.Equal(oldNo?.Status, typedNo?.Status);
                Assert.Equal(oldNo?.At, typedNo?.At);
                Assert.Equal(oldNo?.ItemHex(), typedNo?.ItemHex());
                continue;
            }
            Note(typed!, seen);
            compared += Compare(name, old!, typed!, now);
        }
        return new Reading(counts, seen, compared, typedOnly, refused);
    }

    [Fact]
    public void RepliesOfARealServiceReadTheSameBothWays()
    {
        var r = Read.Value;
        output.WriteLine($"replies: {string.Join(", ", r.Counts.Select(c => $"{c.Key} {c.Value}"))}; " +
            $"{r.Counts.Values.Sum()} distinct, {r.Refused} refusals; {r.Compared} things the window shows compared; " +
            $"{r.Typed} of requests whose replies the window reads nothing of (writes, and the node's own it does not ask), read typed only");
        output.WriteLine("optional fields seen (present/absent): " + string.Join(", ",
            r.Seen.OrderBy(s => s.Key).Select(s => $"{s.Key} {s.Value.Present}/{s.Value.Absent}")));
        foreach (var name in ReadTyped)
        {
            Assert.True(r.Counts.ContainsKey(name), $"no {name} reply was captured");
        }
    }

    /// <summary>
    /// Optional fields of what the window reads typed that no service sends
    /// the window, with why: each is checked to be absent from every capture,
    /// so that one seen is moved off this list.
    /// </summary>
    private static readonly Dictionary<string, string> NeverSent = new()
    {
        ["contact reply.category"] = "said only of a contact's category set (`contact`'s `category`), which the window never sets",
        ["group-reach reply.taken_out"] = "said only of one host taken out of a group by name (`group-reach`'s `host`), which the window never asks",
    };

    /// <summary>
    /// Optional fields of what the window reads typed that services do send,
    /// in states no capture brings about, with why: each is checked to be
    /// absent from every capture, so that one captured is moved off this list.
    /// </summary>
    private static readonly Dictionary<string, string> NotCaptured = new()
    {
        ["bluetooth.error"] = "what stopped a radio; no capture opens a radio",
        ["bluetooth.psm"] = "the channel a radio listens on; no capture opens a radio",
        ["device.through"] = "a device reached through a host's relay; the captures' devices meet directly",
        ["inspection.until"] = "inspection switched on for a time; the window neither turns it on nor reads it",
        ["pairing.admin"] = "the device joining, as the other shows it while they pair; too quick to catch",
        ["pairing.error"] = "a pairing that failed part of the way",
        ["pairing.power"] = "as pairing.admin: the power a joining device is given, shown (Words.JoinsAsOf) before it signs",
        ["progress.last_error"] = "a fetch that failed",
        ["redial.sparing"] = "a device that does not help (on battery or metered), sparing its redials",
        ["router.external"] = "a router that maps a port; the captures' router is on loopback, where none answers",
        ["router.protocol"] = "the same",
        ["router.seconds_left"] = "the same",
        ["router reply.external"] = "as router.external",
        ["router reply.protocol"] = "as router.external",
        ["router reply.seconds_left"] = "as router.external",
        ["status reply.mount_unavailable"] = "a folder that cannot be mounted (no FUSE)",
        ["status reply.moved_from"] = "a service that moved off a port another program took",
        ["unreadable.version"] = "the version an unreadable device says, which v0.1.18 does not say",
        ["conflicts reply.next"] = "files with two versions, more than a page of them; no capture writes one file on two devices at once",
        ["contact's device.through"] = "a contact's device reached through a host's relay; the captures' meet directly",
        ["endpoint.why_not"] = "an address in a contact's reach node this device did not try; the captures' name none",
        ["kept change.handed_to"] = "a group the old devices handed on to someone; the captures' move takes someone out",
        ["kept change.undone"] = "a kept change undone (Undone: …); on node 4320b4e the capture's undo is refused (the one "
            + "taken out had not heard of the recovery; fixed on interface-followups f03582c), and the refusals are compared",
        ["recover reply.finished"] = "a finish the service stopped before its end, said again by `recover`; no capture stops one",
        ["recover reply.words"] = "the same: the new words `recover` says again of such a finish",
    };

    /// <summary>The records a reply holds, itself among them, by name.</summary>
    private static void Held(Desc d, HashSet<string> into)
    {
        if (!into.Add(d.Name))
        {
            return;
        }
        foreach (var f in d.Fields)
        {
            var t = f.Type;
            while (t.Code == Code.List)
            {
                t = t.Item!;
            }
            if (t.Code == Code.Record)
            {
                Held(t.Desc, into);
            }
        }
    }

    /// <summary>
    /// Every optional field of every record the window reads typed is seen
    /// present in a captured reply, or said why not (<see cref="NeverSent"/>,
    /// <see cref="NotCaptured"/>): a field read typed and never seen is one
    /// whose reading nothing proves.
    /// </summary>
    [Fact]
    public void EveryOptionalFieldReadTypedIsSeenPresent()
    {
        var r = Read.Value;
        var held = new HashSet<string>();
        foreach (var q in Descs.Requests.Where(q => ReadTyped.Contains(q.Name)))
        {
            Held(q.ReplyDesc, held);
        }
        var never = new List<string>();
        var listedButSeen = new List<string>();
        var descs = new Dictionary<string, Desc>();
        foreach (var q in Descs.Requests)
        {
            void Add(Desc d)
            {
                if (descs.TryAdd(d.Name, d))
                {
                    foreach (var f in d.Fields)
                    {
                        var t = f.Type;
                        while (t.Code == Code.List)
                        {
                            t = t.Item!;
                        }
                        if (t.Code == Code.Record)
                        {
                            Add(t.Desc);
                        }
                    }
                }
            }
            Add(q.ReplyDesc);
        }
        foreach (var name in held.Order())
        {
            foreach (var f in descs[name].Fields.Where(f => f.Optional))
            {
                var key = $"{name}.{f.Name}";
                var present = r.Seen.GetValueOrDefault(key).Present;
                var listed = NeverSent.ContainsKey(key) || NotCaptured.ContainsKey(key);
                if (present == 0 && !listed)
                {
                    never.Add(key);
                }
                else if (present > 0 && listed)
                {
                    listedButSeen.Add(key);
                }
            }
        }
        output.WriteLine($"never seen present: {string.Join(", ", never)}");
        Assert.Equal([], listedButSeen);
        Assert.Equal([], never);
    }

    private static WireRecord ServiceLinkRead(RequestDesc asked, byte[] reply)
    {
        try
        {
            return W.ReplyTo(asked, reply);
        }
        catch (Malformed e)
        {
            throw new ServiceError($"The answer to {asked.Name} was not one record ({e.Rule}).");
        }
        catch (NotAsDeclared e)
        {
            throw new ServiceError($"The answer to {asked.Name} could not be read: {e.Message}.");
        }
    }

    private static void Pairs<T>(IEnumerable<T> byName, IEnumerable<T> typed, ref int n)
    {
        var a = byName.ToList();
        var b = typed.ToList();
        Assert.Equal(a.Count, b.Count);
        for (var i = 0; i < a.Count; i++)
        {
            Assert.Equal(a[i], b[i]);
            Assert.Equal(a[i]?.ToString(), b[i]?.ToString());
        }
        n += a.Count;
    }

    /// <summary>One reply, read by name and typed, compared on what the window makes of it: the count of things compared.</summary>
    private static int Compare(string name, JsonObject old, WireRecord typed, DateTime now)
    {
        var n = 0;
        switch (typed)
        {
            case Records.HelloReply h:
                Assert.Equal(old["api"]!.GetValue<int>(), (int)h.Api);
                Assert.Equal(old["version"]!.GetValue<string>(), h.Version);
                Assert.True(ServiceLink.NewEnough(h.Version), $"a service of {h.Version} is new enough");
                return 2;
            case Records.ConversationsReply c:
                Pairs(old["conversations"]!.AsArray().Select(x => PersonByName.From(x!)), c.Conversations.Select(Person.From), ref n);
                Pairs(old["conversations"]!.AsArray().Select(x => PersonByName.From(x!).Header + PersonByName.From(x!).Connection + PersonByName.From(x!).Initial),
                    c.Conversations.Select(x => Person.From(x).Header + Person.From(x).Connection + Person.From(x).Initial), ref n);
                return n;
            case Records.GroupsReply g:
                Pairs(old["groups"]!.AsArray().Select(x => GroupByName.From(x!)), g.Groups.Select(Group.From), ref n);
                Pairs(old["groups"]!.AsArray().Select(x => GroupByName.From(x!)).Select(x => x.Header + x.InIt + x.Reach.Added.Count),
                    g.Groups.Select(Group.From).Select(x => x.Header + x.InIt + x.Reach.Added.Count), ref n);
                var offers = old["offers"]?.AsArray().Select(o => o!).ToList() ?? [];
                Pairs(offers.Where(o => !Json.True(o["for_call"])).Select(AskingByName.Offer), g.Offers.Where(o => o.ForCall != true).Select(Asking.Offer), ref n);
                Pairs(offers.Where(o => Json.True(o["for_call"])).Select(o => CallGroupsByName.RowOf(o, "Bo, Cy")),
                    g.Offers.Where(o => o.ForCall == true).Select(o => CallGroups.RowOf(o, "Bo, Cy")), ref n);
                Pairs(old["rejoin"] is JsonArray back ? back.Select(RejoinByName.From) : [], g.Rejoin?.Select(Rejoin.From) ?? [], ref n);
                return n;
            case Records.ContactsReply c:
                var them = old["contacts"]!.AsArray().Select(x => x!).ToList();
                Pairs(them.Select(x => WordsByName.Met(x["met"])), c.Contacts.Select(x => Words.MetOf(x.Met)), ref n);
                Pairs(them.Select(x => GuardiansByName.Recovered("Ana", x)), c.Contacts.Select(x => Guardians.RecoveredOf("Ana", x)), ref n);
                Pairs(them.Select(x => WordsByName.Unreadable(x["unreadable"])), c.Contacts.Select(x => Words.UnreadableOf(x.Unreadable)), ref n);
                Pairs(them.Select(x => x["identity"]!.GetValue<string>()), c.Contacts.Select(x => Interface.Hex(x.Identity)), ref n);
                Pairs(ByName.Sharable(old), c.Contacts.Where(x => !x.Refused).Select(x => (x.Name, Interface.Hex(x.Identity), x.Category))
                    .OrderBy(x => x.Category).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase), ref n);
                Pairs(ByName.Trusted(old), c.Contacts.Where(x => x.Trusted && !x.Refused).Select(x => x.Name).Where(x => x.Length > 0), ref n);
                return n;
            case Records.MessagesReply m:
                foreach (var group in new[] { false, true })
                {
                    Pairs(old["messages"]!.AsArray().Select(x => MessageByName.From(x!, "Ana", now, group)),
                        m.Messages.Select(x => Message.From(x, "Ana", now, group)), ref n);
                }
                Pairs(Message.Laid(old["messages"]!.AsArray().Select(x => MessageByName.From(x!, "Ana", now)).ToList(), now),
                    Message.Laid(m.Messages.Select(x => Message.From(x, "Ana", now)).ToList(), now), ref n);
                Pairs(old["messages"]!.AsArray().Select(x => SaidByName.Of(x!)), m.Messages.Select(Said.Of), ref n);
                Pairs(old["messages"]!.AsArray().Select(x => MessageByName.From(x!, "Ana", now)).SelectMany(x => x.Files),
                    m.Messages.Select(x => Message.From(x, "Ana", now)).SelectMany(x => x.Files), ref n);
                Pairs(old["messages"]!.AsArray().Select(x => MessageByName.From(x!, "Ana", now)).SelectMany(x => x.Shown),
                    m.Messages.Select(x => Message.From(x, "Ana", now)).SelectMany(x => x.Shown), ref n);
                Assert.Equal(old["name"]?.GetValue<string>(), m.Name);
                return n + 1;
            case Records.FilesReply f:
                Pairs(old["files"]!.AsArray().Select(x => FileEntryByName.From(x!, now)), f.Files.Select(x => FileEntry.From(x, now)), ref n);
                Pairs([PlaceByName.From(old["place"])], [Place.From(f.Place)], ref n);
                Pairs([PlaceByName.From(old["place"]).Heading(old["path"]!.GetValue<string>())], [Place.From(f.Place).Heading(f.Path)], ref n);
                return n;
            case Records.CallReply r:
                var call = old["call"];
                Assert.Equal(call == null, r.Call == null);
                Pairs([CallEndedByName.From(old["ended"])], [CallEnded.From(r.Ended)], ref n);
                Pairs([old["ended"]?["id"]?.GetValue<string>() ?? "", old["ended"]?["how"]?.GetValue<string>(), old["ended"]?["name"]?.GetValue<string>()],
                    [r.Ended is { } e ? Interface.Hex(e.Id) : "", r.Ended?.How, r.Ended?.Name], ref n);
                var rang = new Ring("00", "who:00", "Sam");
                Pairs([RingByName.Of(call)], [Ring.Of(r.Call, null)], ref n);
                Pairs([NotifyByName.MissedOrNot(rang, RingByName.Of(call), null, old["ended"])], [Notify.MissedOrNotOf(rang, Ring.Of(r.Call, null), null, r.Ended)], ref n);
                if (call == null)
                {
                    return n;
                }
                Pairs([ByName.CallNow(call)], [CallNow.Of(r.Call!)], ref n);
                Pairs(CallVoiceByName.Of(call["voices"]).OrderBy(v => v.Key.Hex), CallVoice.OfVoices(r.Call!.Voices).OrderBy(v => v.Key.Hex), ref n);
                Pairs([CallGroupsByName.Caller(call)], [CallGroups.Caller(r.Call)], ref n);
                Pairs([CallGroupsByName.CallerId(call)], [CallGroups.CallerId(r.Call)], ref n);
                // Who is in the group: those on it, by their voices, and one who is not.
                var members = (r.Call!.Voices ?? []).Select(v => new Member(v.Name, null, new Id(v.Identity), v.You, v.Contact, "member", false))
                    .Append(new Member("Dee", null, I("ffffffffffffffff"), false, true, "admin", false)).ToList();
                Pairs([CallGroupsByName.RingOf(call, members)], [CallGroups.RingOf(r.Call, members)], ref n);
                Pairs(CallGroupsByName.People(members, call), CallGroups.People(members, r.Call), ref n);
                Pairs([CallGroupsByName.RingAsks(call)], [CallGroups.RingAsks(r.Call)], ref n);
                Pairs([Json.StrOrNull(call["who"]), Json.StrOrNull(call["group"]), call["state"]!.GetValue<string>()],
                    [Interface.Hex(r.Call.Who), r.Call.Group is { } gr ? Interface.Hex(gr) : null, r.Call.State], ref n);
                return n;
            case Records.ReadMarkersReply rm:
                Pairs([ReadMarkersByName.From(old["on"])], [(bool?)rm.On], ref n);
                return n;
            case Records.UndeleteReply u:
                Pairs([FileHistory.UndeletedNote("plan.txt", old["path"]?.GetValue<string>() ?? "x")],
                    [FileHistory.UndeletedNote("plan.txt", u.Path)], ref n);
                return n;
            case Records.GroupCreateReply gc:
                Pairs([old["group"]?.GetValue<string>()], [Interface.Hex(gc.Group)], ref n);
                return n;
            case Records.StatusReply st:
                Pairs([WordsByName.Sync(old), WordsByName.NotSaved(old), WordsByName.Copies(old)], [Words.Sync(st), Words.NotSaved(st), Words.Copies(st)], ref n);
                Pairs(WordsByName.Holders(old), Words.HoldersOf(st.Copies?.Holders ?? []), ref n);
                Pairs([NetworkByName.From(old["network"])], [Network.From(st.Network)], ref n);
                Pairs([NetworkByName.From(old["network"]).Line + NetworkByName.From(old["network"]).RouterLine],
                    [Network.From(st.Network).Line + Network.From(st.Network).RouterLine], ref n);
                Pairs(old["devices"]?.AsArray().Select(d => DeviceByName.From(d!)) ?? [], st.Devices.Select(Device.From), ref n);
                Pairs([RoutersByName.From(old["router"])], [Routers.From(st.Router)], ref n);
                Pairs([WordsByName.JoinsAs(old["pairing"]?["power"])], [Words.JoinsAsOf(st.Pairing?.Power)], ref n);
                Pairs([ByName.Status(old)], [(st.Identity is { } id ? Interface.Hex(id) : null, st.Retention, st.Conditions.Metered,
                    st.Old.Keep, st.Bluetooth.TooOld == true, st.Name)], ref n);
                return n;
            case Records.MeReply me:
                Pairs([old["name"]?.GetValue<string>() ?? ""], [me.Name], ref n);
                return n;
            case Records.RecoverySheetReply sheet:
                Pairs(NewDeviceByName.Listed(old), NewDevice.Listed(sheet), ref n);
                return n;
            case Records.ClipReply clip:
                Pairs([old["text"]?.GetValue<string>()], [clip.Text], ref n);
                foreach (var told in new (string, string)?[] { null, ("desk", "x"), (clip.From ?? "", clip.Text ?? "") })
                {
                    Pairs([NotifyByName.ClipIsNews(old, told)], [Notify.ClipIsNews(clip, told)], ref n);
                }
                return n;
            case Records.ClipCopyReply copied:
                Pairs([ByName.ClipCopied(old)], [copied.Devices switch
                {
                    0 => "None of your other devices is online.",
                    1 => "Copied to your other device.",
                    var d => $"Copied to your {d} other devices.",
                }], ref n);
                return n;
            case Records.RouterReply router:
                Pairs([RoutersByName.From(old)], [Routers.From(router)], ref n);
                return n;
            case Records.SetupBeginReply begun:
                var (askedOld, wordsOld) = ByName.SetupBegun(old);
                Pairs(askedOld, begun.Ask.Select(a => checked((int)a)), ref n);
                Pairs(wordsOld, begun.Words.Select((w, i) => $"{i + 1}. {w}"), ref n);
                return n;
            case Records.PairShowReply shown:
                Pairs([ByName.PairShown(old)], [(shown.Addrs.FirstOrDefault(), shown.Code)], ref n);
                return n;
            case Records.PairTypeReply typedPair:
                Pairs([ByName.PairTyped(old)], [$"{typedPair.Name} is added."], ref n);
                return n;
            case Records.GroupMembersReply gm:
                Pairs(old["members"]!.AsArray().Select(m => MemberByName.From(m!)), gm.Members.Select(Member.From), ref n);
                Pairs(old["members"]!.AsArray().Select(m => MemberByName.From(m!).ReachLine + MemberByName.From(m!).Called),
                    gm.Members.Select(m => Member.From(m).ReachLine + Member.From(m).Called), ref n);
                var everyone = gm.Members.Select(Member.From).ToList();
                var leftNow = everyone.Where(m => m.Left && !m.TakenOut).Select(m => m.Name).ToList();
                var outNow = everyone.Where(m => m.TakenOut).Select(m => m.Name).ToList();
                Pairs([ByName.MembersBeneath(old)], [(leftNow.Count > 0 ? Words.LeftTheGroup(leftNow) : "",
                    outNow.Count > 0 ? Succession.TakenOutOf(outNow) : "")], ref n);
                Pairs(Leaving.NoRoute(old["members"]!.AsArray().Select(m => MemberByName.From(m!)).ToList(), "Choir"),
                    Leaving.NoRoute(everyone, "Choir"), ref n);
                return n;
            case Records.ContactStatusReply cs:
                foreach (var connected in new[] { false, true })
                {
                    Pairs([ReachNowByName.Presence(old, connected, now)], [ReachNow.Presence(cs, connected, now)], ref n);
                }
                Pairs([ReachNowByName.Line(old), ReachNowByName.Neighbour(old, "Ana")], [ReachNow.Line(cs), ReachNow.Neighbour(cs, "Ana")], ref n);
                return n;
            case Records.ContactReply cr:
                foreach (var device in new string?[] { null, "Den" })
                {
                    Pairs([Words.NamedLine(old["named"]?.GetValue<string>(), "Ana", device)], [Words.NamedLine(cr.Named, "Ana", device)], ref n);
                }
                Pairs([AskingByName.StillSees("Ana", I("0102030405060708"), old)], [Asking.StillSees("Ana", I("0102030405060708"), cr)], ref n);
                return n;
            case Records.IntroductionsReply ir:
                Pairs(old["introductions"]?.AsArray().Select(i => AskingByName.Introduction(i!)) ?? [], ir.Introductions.Select(Asking.Introduction), ref n);
                return n;
            case Records.HostingReply hr:
                var (was, typedList) = (HostingListByName.From(old), HostingList.From(hr));
                Pairs(was.All, typedList.All, ref n);
                Pairs(was.History.Select(h => (h.OfferedAt, h.AcceptedAt, h.EndedAt, h.After, h.EndedBy, h.IsEnded, h.WasDeclined, h.Line,
                    h.QuotaLine, h.WaitingLine)), typedList.History.Select(h => (h.OfferedAt, h.AcceptedAt, h.EndedAt, h.After, h.EndedBy,
                    h.IsEnded, h.WasDeclined, h.Line, h.QuotaLine, h.WaitingLine)), ref n);
                Pairs(was.Can, typedList.Can, ref n);
                Pairs(was.Devices, typedList.Devices, ref n);
                Pairs([was.WhyNot, was.CanLine, was.CanLineFor("Den"), was.Timed.ToString()],
                    [typedList.WhyNot, typedList.CanLine, typedList.CanLineFor("Den"), typedList.Timed.ToString()], ref n);
                Pairs(HostCard.FromService(was), HostCard.FromService(typedList), ref n);
                return n;
            case Records.HostOfferReply ho:
                Pairs(old["devices"]?.AsArray().Select(d => Json.Str(d)) ?? [], ho.Devices, ref n);
                Pairs([Json.Str(old["sees"])], [ho.Sees], ref n);
                return n;
            case Records.HistoryReply hi:
                Pairs((old["versions"]?.AsArray() ?? []).Where(v => v != null).Select(v => FileVersionByName.From(v!)), hi.Versions.Select(FileVersion.From), ref n);
                Pairs(FileHistory.Shown((old["versions"]?.AsArray() ?? []).Where(v => v != null).Select(v => FileVersionByName.From(v!)))
                    .Select(v => FileHistory.VersionTitle(v, now) + FileHistory.VersionLine(v)),
                    FileHistory.Shown(hi.Versions.Select(FileVersion.From)).Select(v => FileHistory.VersionTitle(v, now) + FileHistory.VersionLine(v)), ref n);
                return n;
            case Records.DeletedReply de:
                Pairs((old["files"]?.AsArray() ?? []).Where(d => d != null).Select(d => DeletedFileByName.From(d!)), de.Files.Select(DeletedFile.From), ref n);
                return n;
            case Records.ConflictsReply co:
                Pairs([Words.TwoVersions(old["conflicts"]?.AsArray().Count ?? 0)], [Words.TwoVersions(co.Conflicts.Count)], ref n);
                return n;
            case Records.SpaceUsageReply su:
                Pairs(HistoryCostByName.All([old]), HistoryCost.All([su]), ref n);
                Pairs(HistoryCostByName.All([old]).Select(u => u.Line + u.Keeps + u.Holds), HistoryCost.All([su]).Select(u => u.Line + u.Keeps + u.Holds), ref n);
                return n;
            case Records.KeepOldReply ko:
                Pairs([Json.Str(old["keep"])], [ko.Keep], ref n);
                return n;
            case Records.HistoryEmptyReply he:
                Pairs([HistoryCostByName.Emptied(old, null), HistoryCostByName.Emptied(old, "Ana")], [HistoryCost.Emptied(he, null), HistoryCost.Emptied(he, "Ana")], ref n);
                return n;
            case Records.GroupLeavingReply gl:
                Pairs([LeaveAskByName.From(old, I("g"), "Choir")], [LeaveAsk.From(gl, I("g"), "Choir")], ref n);
                return n;
            case Records.GroupLeaveReply gle:
                Pairs([Leaving.LookAfterItNow(Json.Strings(old["admins"]))], [Leaving.LookAfterItNow(gle.Admins.Where(a => a.Length > 0).ToList())], ref n);
                return n;
            case Records.GroupRejoinReply rejoined:
                Pairs([old["name"]?.GetValue<string>() is { Length: > 0 } wasNamed ? wasNamed : "r"],
                    [rejoined.Name is { Length: > 0 } isNamed ? isNamed : "r"], ref n);
                return n;
            case Records.GroupReachReply gre:
                Pairs([old["waiting"]?.GetValue<bool>() == true], [gre.Waiting == true], ref n);
                return n;
            case Records.InviteReply iv:
                Pairs([old["code"]!.GetValue<string>()], [iv.Code], ref n);
                return n;
            case Records.AcceptReply ac:
                Pairs([old["recovery_of"] is JsonValue], [ac.RecoveryOf != null], ref n);
                // Back in touch with a contact (D109), said as such.
                Pairs([old["again"]?.GetValue<bool>() == true], [ac.Again == true], ref n);
                return n;
            case Records.AppQuestionsReply aq:
                Pairs(ProgramsByName.Questions(old), aq.Questions.Select(q => string.Join("|", q.Id, q.Asks, q.What.Trim(), q.Role ?? "",
                    string.Join(",", (q.Spaces ?? []).Select(sp => sp.Name + "=" + Convert.ToHexStringLower(sp.Space))))), ref n);
                Pairs(ProgramsByName.Questions(old).Select(q => q.Split('|')[1] == "space"),
                    aq.Questions.Select(AppQuestion.From).Select(q => q.AsksSpace), ref n);
                return n;
            case Records.ApprovalsReply ap:
                Pairs(ProgramsByName.Approvals(old), ap.Approvals.Select(a => string.Join("|", Convert.ToHexStringLower(a.Id), a.Name,
                    a.Covers, a.Space is { } sp ? Convert.ToHexStringLower(sp) : "", a.Change, a.Revoked, a.ThisDevice, a.Device ?? "")), ref n);
                return n;

            case Records.GuardiansReply mine:
                var nowMs = new DateTimeOffset(now).ToUnixTimeMilliseconds();
                Pairs([GuardiansByName.Line(old), GuardiansByName.ChooseButton(old), GuardiansByName.Ready(old), GuardiansByName.IsFrozen(old).ToString(),
                    GuardiansByName.Chosen(old).ToString()], [Guardians.Line(mine), Guardians.ChooseButton(mine), Guardians.Ready(mine),
                    Guardians.IsFrozen(mine).ToString(), Guardians.Chosen(mine).ToString()], ref n);
                foreach (var at in new[] { 0L, nowMs, long.MaxValue / 2 })
                {
                    Pairs(GuardiansByName.Changes(old, at), Guardians.Changes(mine, at), ref n);
                }
                Pairs(GuardiansByName.Mine(old), Guardians.Mine(mine), ref n);
                Pairs([GuardiansByName.ChoosingAs(old)], [Guardians.ChoosingAs(mine)], ref n);
                foreach (var someone in Json.Strings(old["names"]).Concat(Json.Strings(old["asked"]))
                    .Concat(Json.Strings(old["ready"])).Append("Nobody"))
                {
                    Pairs([GuardiansByName.ChooseNote(someone, old), GuardiansByName.AskState(someone, old)],
                        [Guardians.ChooseNote(someone, mine), Guardians.AskState(someone, mine)], ref n);
                }
                Pairs((old["names"] as JsonArray)?.Select(x => x?.ToString() ?? "") ?? [], mine.Names, ref n);
                return n;
            case Records.GuardingReply theirs:
                Pairs(GuardiansByName.Asked(old), Guardians.Asked(theirs), ref n);
                Pairs(GuardiansByName.Accepted(old), Guardians.Accepted(theirs), ref n);
                Pairs(GuardiansByName.Guarding(old), Guardians.Guarding(theirs), ref n);
                Pairs(GuardiansByName.Guarding(old).SelectMany(g => g.Recoveries.Select(r => (r.Button, r.Caution, r.CanNever, r.Fingerprint))),
                    Guardians.Guarding(theirs).SelectMany(g => g.Recoveries.Select(r => (r.Button, r.Caution, r.CanNever, r.Fingerprint))), ref n);
                Pairs(GuardiansByName.Guarding(old).SelectMany(g => g.Changes.Select(c => (c.Fingerprint, c.CanConfirm, c.Caution))),
                    Guardians.Guarding(theirs).SelectMany(g => g.Changes.Select(c => (c.Fingerprint, c.CanConfirm, c.Caution))), ref n);
                Pairs(GuardiansByName.NoLongerNeeded(old), Guardians.NoLongerNeeded(theirs), ref n);
                Pairs([GuardiansByName.NextWait(old)], [Guardians.NextWait(theirs)], ref n);
                Pairs(Json.Each(old["guarding"]).Select(g => Json.Str(g?["name"])).Where(x => x.Length > 0),
                    theirs.Guarding.Select(g => g.Name).Where(x => x.Length > 0), ref n);
                return n;
            case Records.GuardingAcceptReply ga:
                Pairs([Json.StrOrNull(old["name"]) ?? "Sam"], [ga.Name], ref n);
                return n;
            case Records.GuardiansSetReply gs:
                Pairs([GuardiansByName.SetSaid(old)], [Guardians.SetSaid(gs)], ref n);
                return n;
            case Records.GuardingInviteReply gi:
                Pairs([Json.StrOrNull(old["code"])], [gi.Code], ref n);
                return n;
            case Records.GuardingCautionReply gcr:
                Pairs([Json.Str(old["caution"])], [gcr.Caution], ref n);
                return n;
            case Records.RecoverReply rec:
                Pairs(RecoveryByName.Steps(old), Recovery.Steps(rec), ref n);
                Pairs([(RecoveryByName.Finishing(old), RecoveryByName.AsksWhenLost(old), RecoveryByName.Held(old))],
                    [(Recovery.Finishing(rec), Recovery.AsksWhenLost(rec), Recovery.Held(rec))], ref n);
                Pairs(RecoveryByName.NewWords(old), Recovery.NewWords(rec.Words), ref n);
                Pairs(RecoveryByName.ToPairAgain(old), Recovery.ToPairAgain(rec.PairAgain), ref n);
                Pairs(RecoveryByName.SetAside(old), Recovery.SetAside(rec.LostDevices), ref n);
                Pairs(RecoveryByName.Kept(old), Recovery.Kept(rec.KeptChanges), ref n);
                Pairs(RecoveryByName.Kept(old).Select(k => k.What + k.UndoneLine), Recovery.Kept(rec.KeptChanges).Select(k => k.What + k.UndoneLine), ref n);
                Pairs([ByName.Recover(old)], [(rec.UnderWay, rec.Finished == true, rec.Fingerprint ?? "")], ref n);
                return n;
            case Records.RecoverStartReply rs:
                Pairs([Json.Str(old["fingerprint"])], [rs.Fingerprint], ref n);
                return n;
            case Records.RecoverInviteReply ri:
                Pairs([Json.StrOrNull(old["code"])], [ri.Code], ref n);
                return n;
            case Records.RecoverFinishReply rf:
                Pairs(RecoveryByName.NewWords(old), Recovery.NewWords(rf.Words), ref n);
                Pairs(RecoveryByName.ToPairAgain(old), Recovery.ToPairAgain(rf.PairAgain), ref n);
                Pairs(RecoveryByName.SetAside(old), Recovery.SetAside(rf.LostDevices), ref n);
                return n;
            case Records.RecoverUndoReply ru:
                Pairs(RecoveryByName.Kept(old), Recovery.Kept(ru.KeptChanges), ref n);
                return n;
            case Records.RecoverKeptSeenReply rk:
                Pairs(RecoveryByName.Kept(old), Recovery.Kept(rk.KeptChanges), ref n);
                return n;
            default:
                throw new InvalidOperationException($"{name}: no comparison for {typed.WireName}");
        }
    }

    // ---- strict: what is not as declared is said, and never taken for something else ----

    [Fact]
    public void AReplyNotAsDeclaredIsSaidAndNotTakenForAnother()
    {
        var hello = new Asks.Hello();
        Records.HelloReply Read(Value.Record r) => Connection.Read(hello, r.Encode());
        var ok = Read(new Value.Record().With(0, 0).With(2, 3).With(3, "0.1.27").With(99, "a later field"));
        Assert.Equal((3L, "0.1.27"), (ok.Api, ok.Version));
        Assert.Equal("{api: 3, version: \"0.1.27\"}", ok.ToString());
        Assert.Contains("version is always sent",
            Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, 0).With(2, 3))).Message);
        Assert.Contains("api should be a uint",
            Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, 0).With(2, "3").With(3, "x"))).Message);
        Assert.Contains("(trailing_bytes)", Assert.Throws<ServiceError>(() =>
            Connection.Read(hello, [.. new Value.Record().With(0, 0).With(2, 3).With(3, "0.1.27").Encode(), 0])).Message);
        // A field this window does not know is read as strictly as any.
        var bad = new Value.Record().With(0, 0).With(2, 3).With(3, "x").With(9, "é").Encode();
        bad[^1] = 0xff;
        Assert.Contains("(invalid_utf8)", Assert.Throws<ServiceError>(() => Connection.Read(hello, bad)).Message);
        // Ids keep their length.
        var messages = new Asks.Messages();
        var short_ = new Value.Record().With(0, 0).With(3, new Value.List([new Value.Record().With(1, new Value.List([]))
            .With(2, 0).With(4, new byte[15]).With(5, 0).With(7, new Value.List([])).With(11, "hi")])).With(5, 0);
        Assert.Contains("message: id should be 16 bytes, not 15", Assert.Throws<ServiceError>(() => Connection.Read(messages, short_.Encode())).Message);
        // An error, by its status, with the service's words, and of error 4 which item.
        var words = Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, Interface.NeedsWords).With(1, "Type your 24 words.")));
        Assert.Equal(("Type your 24 words.", true, false), (words.Message, words.NeedsWords, words.NeedsFor));
        var large = Assert.Throws<ServiceError>(() => Connection.Read(new Asks.Conversations(), new Value.Record()
            .With(0, Interface.TooLarge).With(1, "item 3 is too large").With(2, 3).With(3, new byte[] { 0xab, 0xcd }).Encode()));
        Assert.Equal((Interface.TooLarge, 3L, "abcd", "item 3 is too large"), (large.Status, large.At, large.ItemHex(), large.Message));
        // A refusal's why is always there and text, and its `at` and `id` of
        // their types, or the reply is not as declared (the export's `why`).
        Assert.Contains("why is always sent", Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, Interface.Failed))).Message);
        Assert.Contains("why should be text",
            Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, Interface.Failed).With(1, 7))).Message);
        Assert.Contains("at should be a uint", Assert.Throws<ServiceError>(() => Read(new Value.Record()
            .With(0, Interface.TooLarge).With(1, "x").With(2, "3"))).Message);
        Assert.Contains("id should be bytes", Assert.Throws<ServiceError>(() => Read(new Value.Record()
            .With(0, Interface.TooLarge).With(1, "x").With(2, 3).With(3, "ab"))).Message);
        // A why that is empty is said as its status's name, or the export's
        // word for a status with none (as the crate's `Failed::words`).
        Assert.Equal("failed", Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, Interface.Failed).With(1, ""))).Message);
        Assert.Equal("too large", Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, Interface.TooLarge).With(1, ""))).Message);
        var seven = Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, 7).With(1, "")));
        Assert.Equal(("failed", 7L), (seven.Message, seven.Status));
        Assert.Equal("Seven says no", Assert.Throws<ServiceError>(() => Read(new Value.Record().With(0, 7).With(1, "Seven says no"))).Message);
        // What the window would send that the interface does not hold is refused before it goes.
        Assert.Throws<ArgumentException>(() => W.Encode(new Asks.Files(after: -1)));
        Assert.Throws<ArgumentException>(() => W.EncodeMessage(new Records.CallMedia.Level(1, new byte[7])));
    }

    [Fact]
    public void AServiceOlderThanTheRecordsIsToldToUpdate()
    {
        // As the crate's `new_enough` reads a version (its own tests' cases).
        Assert.Equal("0.1.27", Descs.MinService);
        foreach (var v in new[] { "0.1.27", "0.1.28", "0.1.28-rc1", "0.2.0", "1.0.0", "0.1.100", "10.0.0", "0.1.28-rc.1-a" })
        {
            Assert.True(ServiceLink.NewEnough(v), v);
        }
        foreach (var v in new[] { "0.1.26", "0.1.9", "0.0.99", "0.1", "", "x.1.27", "v0.1.27", "0.1.27-rc1", "0.1.027",
            "00.1.27", "0.01.27", "0.1.27.1", "0.1.27-", "0.1.28-", "0.1.28-rc..1", "0.1.28-r c", "0.1.28+b", " 0.1.27",
            "0.1.27 ", "0.1.-27", "0.1.2a", "0.1.27a" })
        {
            Assert.False(ServiceLink.NewEnough(v), v);
        }
        Assert.Contains("Update the service", Words.UpdateTheService);
    }

    [SkippableFact]
    public async Task TheWindowSaysToUpdateAServiceOlderThan0127AndNothingElse()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        foreach (var (version, refused) in new[] { ("0.1.26", true), ("0.1.27", false) })
        {
            await using var fake = new Fake(asked => asked.Uint(0) == 1
                ? new Value.Record().With(0, 0).With(2, 3).With(3, version)
                : new Value.Record().With(0, Interface.Failed).With(1, "not in this test"));
            var app = new AppModel(ServiceLink.At(fake.Path));
            await app.RefreshAsync();
            Assert.Equal(refused, app.Away == Words.UpdateTheService);
            // Refused, nothing more is asked of it.
            Assert.Equal(refused, fake.Asked.All(a => a == "{0: 1}"));
            if (refused)
            {
                Assert.Equal(Page.Away, app.Page);
            }
        }
    }

    // ---- pages, typed, as by name ----

    internal sealed class Fake : IAsyncDisposable
    {
        private readonly Socket listener = new(AddressFamily.Unix, SocketType.Seqpacket, ProtocolType.Unspecified);
        private readonly CancellationTokenSource stop = new();
        public readonly string Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"cw-typed-{Guid.NewGuid():N}");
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

    internal static Value.Record Talk(string name) => new Value.Record().With(1, Value.Of(false)).With(2, new byte[8])
        .With(3, Value.Of(true)).With(5, name).With(6, Value.Of(false)).With(7, Value.Of(true))
        .With(9, new Value.Record().With(1, new Value.List([])).With(2, Value.Of(false)).With(3, Value.Of(false)).With(4, Value.Of(false)))
        .With(10, Value.Of(false)).With(12, Value.Of(true)).With(13, 0);

    [SkippableFact]
    public async Task PagesComeWholeAndPastWhatIsTooLargeAsByName()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Five conversations, two to a page, Cy too large for a message on her own.
        string[] all = ["Ana", "Bo", "Cy", "Di", "Ed"];
        Value.Record Answer(Value.Record asked)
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
        }
        await using var byName = new Fake(Answer);
        await using var typed = new Fake(Answer);
        var a = ServiceLink.At(byName.Path);
        var b = ServiceLink.At(typed.Path);
        var old = await a.AskAsync(Request.Make("conversations"));
        var now = await b.AskAsync(new Asks.Conversations());
        Assert.Equal(old["conversations"]!.AsArray().Select(c => PersonByName.From(c!)), now.Conversations.Select(Person.From));
        Assert.Equal(["Ana", "Bo", "Di", "Ed"], now.Conversations.Select(c => c.Name));
        Assert.Equal(byName.Asked, typed.Asked);
        Assert.Equal(a.LeftOut, b.LeftOut);
        Assert.False(now.More);
        Assert.Null(now.Next);
        // Asked for one page, the error is the answer, both ways.
        var one = await Assert.ThrowsAsync<ServiceError>(() => b.AskAsync(new Asks.Conversations(after: 2)));
        Assert.Equal(2L, one.At);
        var page = await b.AskAsync(new Asks.Conversations(after: 0));
        Assert.Equal((true, 2L), (page.More, page.Next!.Value));
    }

    [SkippableFact]
    public async Task AConversationComesBackFromTheNewestPastWhatIsTooLargeAsByName()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Messages 1 to 5, back from the newest, and 4 too large on its own.
        var ids = Enumerable.Range(1, 5).Select(i => Enumerable.Repeat((byte)i, 16).ToArray()).ToList();
        Value.Record Answer(Value.Record asked)
        {
            var before = asked[3] is Value.Bytes bb ? bb.B[0] : 6;
            if (before == 5)
            {
                return new Value.Record().With(0, Interface.TooLarge).With(1, "item 3 is too large").With(2, 3).With(3, ids[3]);
            }
            var page = ids.Where(i => i[0] < before).TakeLast(before == 6 ? 1 : 2).ToList();
            var r = new Value.Record().With(0, 0).With(4, "Ana").With(3, new Value.List([.. page.Select(i => new Value.Record()
                .With(1, new Value.List([])).With(2, Value.Of(false)).With(4, i).With(5, Value.Of(false))
                .With(7, new Value.List([])).With(11, $"m{i[0]}"))]));
            var more = page[0][0] > 1;
            r.With(5, Value.Of(more));
            if (more)
            {
                r.With(6, page[0]);
            }
            return r;
        }
        await using var byName = new Fake(Answer);
        await using var typed = new Fake(Answer);
        var a = ServiceLink.At(byName.Path);
        var b = ServiceLink.At(typed.Path);
        var old = await a.AskAsync(Request.Make("messages", ("who", Interface.Id(Ana))));
        var now = await b.AskAsync(new Asks.Messages(who: Interface.IdOf(Ana)));
        var at = DateTime.Now;
        Assert.Equal(old["messages"]!.AsArray().Select(m => MessageByName.From(m!, "Ana", at)), now.Messages.Select(m => Message.From(m, "Ana", at)));
        Assert.Equal(["m1", "m2", "m3", "m5"], now.Messages.Select(m => m.Text));
        Assert.Equal(byName.Asked, typed.Asked);
        Assert.Equal((1, 1), (a.LeftOut, b.LeftOut));
        Assert.Equal("Ana", now.Name);
    }

    // ---- what it costs: CARDINAL_BENCH=1 ----

    private static byte[] FilesPage(int from, int count, bool more) => W.EncodeReply(new Records.FilesReply(
        [.. Enumerable.Range(from, count).Select(i => new Records.File(null, null, i % 10 == 0, null, $"photo-{i:D5}.jpg",
            i % 10 == 0 ? null : 1_000_000 + i, 1_764_000_000_000 + i, null, null, null))],
        "Pictures", new Records.Place("mine", null, null, null), more, more ? from + count : null));

    private static byte[] ConversationsPage(int count) => W.EncodeReply(new Records.ConversationsReply(
        [.. Enumerable.Range(0, count).Select(i => new Records.Conversation(i % 3 == 0, BitConverter.GetBytes((long)i), true,
            new Records.LastMessage(null, i % 2 == 0, $"Something said in conversation {i}", 1_764_000_000_000 + i), $"Person {i}",
            false, true, i % 4 == 0 ? $"/pictures/{i}.png" : null, new Records.ContactReach([], false, false, false), false, null, true, i % 5))],
        false, null));

    [SkippableFact]
    public void Bench()
    {
        Skip.IfNot(Environment.GetEnvironmentVariable("CARDINAL_BENCH") == "1", "CARDINAL_BENCH=1 measures");
        var now = DateTime.Now;
        // A folder of 5,000, in the pages a service gives (1,000 to a page, under the most a message may be).
        var pages = Enumerable.Range(0, 5).Select(p => FilesPage(p * 1000, 1000, p < 4)).ToList();
        Assert.All(pages, p => Assert.True(p.Length < Interface.MaxMessage));
        var files = Interface.Request("files")!;
        var args = new Asks.Files(path: "Pictures");
        List<FileEntry> ByNameFolder()
        {
            JsonObject? reply = null;
            foreach (var bytes in pages)
            {
                var page = Interface.Decode(files, bytes);
                if (reply == null)
                {
                    reply = page;
                    continue;
                }
                // As the pager by name joins pages.
                var had = reply["files"] as JsonArray ?? [];
                reply["files"] = new JsonArray(had.Concat((JsonArray)page["files"]!).Select(x => x?.DeepClone()).ToArray());
            }
            return reply!["files"]!.AsArray().Select(f => FileEntryByName.From(f!, now)).ToList();
        }
        List<FileEntry> TypedFolder()
        {
            Records.FilesReply? reply = null;
            foreach (var bytes in pages)
            {
                var page = W.Reply(args, bytes);
                reply = reply == null ? page : W.Joined(args, reply, page, out _);
            }
            return W.Whole(args, reply!).Files.Select(f => FileEntry.From(f, now)).ToList();
        }
        Assert.Equal(ByNameFolder(), TypedFolder());
        // A list of 300 conversations, in one page.
        var talks = ConversationsPage(300);
        var conversations = Interface.Request("conversations")!;
        List<Person> ByNameTalks() => Interface.Decode(conversations, talks)["conversations"]!.AsArray().Select(c => PersonByName.From(c!)).ToList();
        List<Person> TypedTalks() => W.Reply(new Asks.Conversations(), talks).Conversations.Select(Person.From).ToList();
        Assert.Equal(ByNameTalks(), TypedTalks());
        void Measure(string what, Func<object> f, int times)
        {
            for (var i = 0; i < 20; i++)
            {
                f();
            }
            GC.Collect();
            var before = GC.GetAllocatedBytesForCurrentThread();
            var gcs = GC.CollectionCount(0);
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < times; i++)
            {
                f();
            }
            watch.Stop();
            var bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / times;
            output.WriteLine($"{what}: {watch.Elapsed.TotalMilliseconds / times:F3} ms, {bytes:N0} bytes allocated, " +
                $"{(GC.CollectionCount(0) - gcs) / (double)times:F2} gen-0 collections, each");
            Console.WriteLine($"BENCH {what}: {watch.Elapsed.TotalMilliseconds / times:F3} ms, {bytes:N0} bytes");
        }
        Measure("folder of 5,000, by name", ByNameFolder, 50);
        Measure("folder of 5,000, typed", TypedFolder, 50);
        Measure("300 conversations, by name", ByNameTalks, 200);
        Measure("300 conversations, typed", TypedTalks, 200);
        // The bytes alone: read, and none of the window's own made of them.
        Measure("folder of 5,000, by name, read only", () => pages.Select(p => Interface.Decode(files, p)).ToList(), 50);
        Measure("folder of 5,000, typed, read only", () => pages.Select(p => W.Reply(args, p)).ToList(), 50);
    }
}
