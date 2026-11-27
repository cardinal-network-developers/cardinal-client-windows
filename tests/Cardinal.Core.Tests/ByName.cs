using System.Text.Json.Nodes;
using Cardinal.Core;

namespace Cardinal.Core.Tests;

/// <summary>
/// The way by name, as main (b5c5280) had it where the typed way replaced
/// it, kept whole to compare with: what the window worked out of a `call`
/// reply, wrote as `call-media` frames and made of each frame it read, and
/// how it listed contacts to share with and to choose as guardians. The
/// rest of the way by name is still the client's own (Interface, the
/// converters `From(JsonNode)`), and is compared where it stands.
/// </summary>
internal static class ByName
{
    /// <summary>AppModel.LoadCallAsync's sums, by name.</summary>
    public static CallNow CallNow(JsonNode call)
    {
        var state = call["state"]!.GetValue<string>();
        static bool Names(JsonNode? list) => list is JsonArray l && l.Any(f => f?.GetValue<string>() == Formats.VideoHex);
        var inGroup = call["group"] != null;
        var people = call["people"]?.GetValue<int>() ?? call["linked"]?.GetValue<int>() + 1;
        return new CallNow(
            inGroup,
            Names(call["offered"]),
            state == "live" && !inGroup && Names(call["they_take"] ?? call["taken"]),
            state == "live" && !inGroup ? Cameras.Of(call["camera"]) : null,
            state == "ringing" && inGroup ? "" : Words.CallLine(state, call["seconds"]?.GetValue<long>() ?? 0),
            state == "live" && people is { } n ? Words.OnTheCall(n) : "");
    }

    /// <summary>AppModel.SharableAsync, by name.</summary>
    public static List<(string Name, string Id, string Category)> Sharable(JsonObject reply) =>
        reply["contacts"]!.AsArray()
            .Where(c => !(c!["refused"]?.GetValue<bool>() ?? false))
            .Select(c => (c!["name"]!.GetValue<string>(), c["identity"]!.GetValue<string>(), c["category"]?.GetValue<string>() ?? "People"))
            .OrderBy(c => c.Item3).ThenBy(c => c.Item1, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>AppModel.TrustedAsync, by name.</summary>
    public static List<string> Trusted(JsonObject v) =>
        Guardians.Each(v["contacts"])
            .Where(c => Guardians.True(c?["trusted"]) && !Guardians.True(c?["refused"]))
            .Select(c => Guardians.Str(c?["name"]))
            .Where(n => n.Length > 0)
            .ToList();

    // ---- call-media, as CallLine wrote and read it ----

    public static Value.Record Audio(byte[] frame) => new Value.Record().With(0, Interface.Audio).With(Interface.FrameData, frame);

    public static Value.Record Video(byte[] packet) =>
        new Value.Record().With(0, Interface.Frame).With(Interface.FrameData, packet).With(Interface.FrameFormat, Formats.VideoName);

    public static Value.Record Picture(byte[] packet, int size) =>
        new Value.Record().With(0, Interface.Frame).With(Interface.FrameData, packet)
            .With(Interface.FrameFormat, Formats.VideoName).With(Interface.FrameSize, size);

    public static Value.Record Level(string voice, int level) =>
        new Value.Record().With(0, Interface.Level).With(Interface.LevelLevel, level).With(Interface.FrameFrom, Convert.FromHexString(voice));

    public static Value.Record Key(string voice, int size) =>
        new Value.Record().With(0, Interface.Key).With(Interface.FrameFrom, Convert.FromHexString(voice)).With(Interface.FrameSize, size);

    public static Value.Record Viewport(int width, int height) =>
        new Value.Record().With(0, Interface.Viewport).With(Interface.ViewportWidth, width).With(Interface.ViewportHeight, height);

    /// <summary>
    /// What CallLine.ListenAsync handed on of one message, by name, as a
    /// line: the call it made, or nothing. Sound is said as the voice and
    /// the frame's bytes, before they are decoded.
    /// </summary>
    public static string? Heard(byte[] message)
    {
        Value.Record said;
        try
        {
            said = Value.Decode(message) as Value.Record ?? new Value.Record();
        }
        catch (Malformed)
        {
            return null;
        }
        var kind = said.Uint(0);
        if (kind == Interface.Viewport)
        {
            return said[Interface.ViewportWidth] is Value.Int w && said[Interface.ViewportHeight] is Value.Int h
                ? $"viewport {(said[Interface.FrameFrom] is Value.Bytes v ? Convert.ToHexStringLower(v.B) : "")} {w.N} {h.N}"
                : null;
        }
        if (kind == Interface.Frame)
        {
            if (said[Interface.FrameData] is Value.Bytes packet
                && said[Interface.FrameFormat] is Value.Bytes format && format.B.AsSpan().SequenceEqual(Formats.VideoName))
            {
                var size = said[Interface.FrameSize] is Value.Int { N: >= 0 and <= 2 } z ? (int)z.N : 0;
                return $"video {(said[Interface.FrameFrom] is Value.Bytes v ? Convert.ToHexStringLower(v.B) : "")} {size} "
                    + Convert.ToHexStringLower(packet.B);
            }
            return null;
        }
        if (kind == Interface.Asked)
        {
            return $"asked {said[Interface.AskedSmall] is Value.Int { N: 1 }} {said[Interface.AskedLarge] is Value.Int { N: 1 }}";
        }
        if (kind == Interface.Key)
        {
            return said[Interface.FrameFrom] == null && said[Interface.FrameSize] is Value.Int { N: 1 or 2 } k ? $"key {k.N}" : null;
        }
        if (kind != Interface.Audio || said[Interface.FrameData] is not Value.Bytes audio || audio.B.Length < 4)
        {
            return null;
        }
        var from = said[Interface.FrameFrom] is Value.Bytes whose ? Convert.ToHexStringLower(whose.B) : "";
        return $"sound {from} {Convert.ToHexStringLower(audio.B)}";
    }

    // ---- the requests that only write, as main (b5c5280) made them, each
    // as its place in AppModel made it from what it held ----

    private static (string, JsonNode?) Whose(Talk talk) => (talk.Key, Interface.Id(talk.Id.Hex));

    public static JsonObject SaveAttachment(Talk talk, string message, long index, string to) =>
        Request.Make("save-attachment", Whose(talk), ("id", Interface.Id(message)), ("index", index), ("to", to));

    public static JsonObject EditMessage(Talk talk, string message, string text) =>
        Request.Make("edit-message", Whose(talk), ("id", Interface.Id(message)), ("text", text));

    public static JsonObject React(Talk talk, string message, string text) =>
        Request.Make("react", Whose(talk), ("id", Interface.Id(message)), ("text", text));

    public static JsonObject DeleteMessage(Talk talk, string message) =>
        Request.Make("delete-message", Whose(talk), ("id", Interface.Id(message)));

    public static JsonObject Save(string path, string to, long? version = null) => version is { } v
        ? Request.Make("save", ("path", path), ("to", to), ("version", v))
        : Request.Make("save", ("path", path), ("to", to));

    public static JsonObject CopyToMine(string path) => Request.Make("copy", ("from", path), ("to", ""));

    public static JsonObject Share(string who, string path, string text)
    {
        var paths = new JsonArray(JsonValue.Create(path));
        return Request.Make("share", ("who", Interface.Id(who)), ("paths", paths), ("text", text));
    }

    public static JsonObject Move(string from, string to) => Request.Make("move", ("from", from), ("to", to));

    public static JsonObject Remove(string path) => Request.Make("remove", ("path", path));

    public static JsonObject Restore(string path, long version) => Request.Make("restore", ("path", path), ("version", version));

    public static JsonObject Undelete(string path, string? id)
    {
        var request = Request.Make("undelete", ("path", path));
        if (id != null)
        {
            request["id"] = Interface.Id(id);
        }
        return request;
    }

    public static JsonObject Mkdir(string path) => Request.Make("mkdir", ("path", path));

    public static JsonObject Put(string from, string to) => Request.Make("put", ("from", from), ("to", to));

    public static JsonObject ContactName(string who, string name) => Request.Make("contact", ("who", Interface.Id(who)), ("name", name));

    public static JsonObject ContactPicture(string who, string path) => Request.Make("contact", ("who", Interface.Id(who)), ("picture", path));

    public static JsonObject ContactSetting(string who, string setting) =>
        Request.Make("contact", ("who", Interface.Id(who)), ("setting", setting));

    public static JsonObject Introduce(string who, string to, string? note)
    {
        var request = Request.Make("introduce", ("who", Interface.Id(who)), ("to", Interface.Id(to)));
        if (note != null)
        {
            request["note"] = note;
        }
        return request;
    }

    public static JsonObject MyName(string name) => Request.Make("me", ("name", name));

    public static JsonObject DeviceRename(string key, string name) => Request.Make("device-rename", ("device", Interface.Id(key)), ("name", name));

    public static JsonObject Network(bool mine) => Request.Make("network", ("mine", mine));

    public static JsonObject ReadMarkers(bool? on) => on is { } o ? Request.Make("read-markers", ("on", o)) : Request.Make("read-markers");

    public static JsonObject SetupFinish(string name, string first, string second)
    {
        var answers = new JsonArray(first, second);
        return Request.Make("setup-finish", ("name", name), ("answers", answers));
    }

    private static JsonArray Ids(IReadOnlyList<string> people) =>
        new(people.Select(p => (JsonNode?)JsonValue.Create(Interface.Id(p))).ToArray());

    public static JsonObject GroupCreate(string name, IReadOnlyList<string> people) =>
        Request.Make("group-create", ("name", name), ("people", Ids(people)));

    public static JsonObject GroupAdd(string group, IReadOnlyList<string> people) =>
        Request.Make("group-add", ("group", Interface.Id(group)), ("people", Ids(people)));

    public static JsonObject GroupRemove(string group, string who) => Request.Make("group-remove", ("group", Interface.Id(group)), ("who", who));

    public static JsonObject GroupRole(string group, string who, string role) =>
        Request.Make("group-role", ("group", Interface.Id(group)), ("who", who), ("role", role));

    public static JsonObject KeepForGood(string group, string name) =>
        Request.Make("group-set", ("group", Interface.Id(group)), ("name", name), ("for_call", false));

    public static JsonObject PostAgain(string group) => Request.Make("group-post-again", ("group", Interface.Id(group)));

    public static JsonObject MovedSeen(string group) => Request.Make("group-moved-seen", ("group", Interface.Id(group)));

    public static JsonObject ConfirmMove(string group, IReadOnlyList<string> moves, IReadOnlyList<string> movesTo)
    {
        var list = new JsonArray(moves.Select(m => (JsonNode?)JsonValue.Create(m)).ToArray());
        var request = Request.Make("group-confirm-move", ("group", Interface.Id(group)), ("moves", list));
        if (movesTo.Count == moves.Count && movesTo.Count > 0)
        {
            request["to"] = new JsonArray(movesTo.Select(m => (JsonNode?)JsonValue.Create(m)).ToArray());
        }
        return request;
    }

    public static JsonObject GroupConnect(string group, string shown) =>
        Request.Make("group-connect", ("group", Interface.Id(group)), ("who", shown));

    // ---- status and this device's own, as main made them ----

    public static JsonObject Conditions(bool plugged) => Request.Make("conditions", ("plugged_in", plugged), ("metered", false));

    public static JsonObject ClipCopy(string text) => Request.Make("clip-copy", ("text", text.Replace("\r\n", "\n")));

    public static JsonObject Router(bool on, bool thisDevice) => thisDevice
        ? Request.Make("router", ("on", on), ("this_device", true))
        : Request.Make("router", ("on", on));

    public static JsonObject PairShow(string deviceName)
    {
        var request = Request.Make("pair-show");
        if (deviceName.Trim().Length > 0)
        {
            request["device"] = deviceName.Trim();
        }
        return request;
    }

    public static JsonObject PairType(string code, string at, bool admin)
    {
        var request = Request.Make("pair-type", ("code", code.Trim()));
        if (at.Trim().Length > 0)
        {
            request["at"] = at.Trim();
        }
        if (admin)
        {
            request["admin"] = true;
        }
        return request;
    }

    /// <summary>What AppModel.RefreshAsync made of `status` by name, beside the readers it called.</summary>
    public static (string? Identity, string Retention, bool Metered, string Keeps, bool TooOld, string Name) Status(JsonNode status) => (
        status["identity"]?.ToString(),
        status["retention"]?.GetValue<string>() ?? "",
        Guardians.True(status["conditions"]?["metered"]),
        Guardians.Str(status["old"]?["keep"]),
        Guardians.True(status["bluetooth"]?["too_old"]),
        status["name"]?.GetValue<string>() ?? "");

    /// <summary>BeginSetupAsync, ShowPairingAsync and PairAsync's readings by name.</summary>
    public static (int[] Asked, List<string> Words) SetupBegun(JsonNode begun) => (
        begun["ask"]!.AsArray().Select(a => a!.GetValue<int>()).ToArray(),
        begun["words"]!.AsArray().Select((w, i) => $"{i + 1}. {w}").ToList());

    public static (string? At, string Code) PairShown(JsonNode shown) => (
        shown["addrs"]?.AsArray().Select(a => a!.GetValue<string>()).FirstOrDefault(), shown["code"]!.GetValue<string>());

    public static string PairTyped(JsonNode reply) => $"{reply["name"]?.GetValue<string>()} is added.";

    public static string ClipCopied(JsonNode reply) => (reply["devices"]?.GetValue<int>() ?? 0) switch
    {
        0 => "None of your other devices is online.",
        1 => "Copied to your other device.",
        var n => $"Copied to your {n} other devices.",
    };

    // ---- the lists, and what writes and answers with them, as main made them ----

    public static JsonObject GroupMembers(string group) => Request.Make("group-members", ("group", Interface.Id(group)));

    public static JsonObject ContactStatus(string who) => Request.Make("contact-status", ("who", Interface.Id(who)));

    public static JsonObject ContactHostOut(string who, string device) =>
        Request.Make("contact", ("who", Interface.Id(who)), ("setting", "no-host"), ("host", device));

    public static JsonObject GroupReach(string group, bool share) => Request.Make("group-reach", ("group", Interface.Id(group)), ("share", share));

    public static JsonObject GroupLeaving(string group) => Request.Make("group-leaving", ("group", Interface.Id(group)));

    public static JsonObject GroupLeave(string group, IReadOnlyList<string>? chosen, bool anyway)
    {
        var admins = chosen != null ? new JsonArray(chosen.Select(id => (JsonNode?)Interface.Id(id)).ToArray()) : null;
        return Request.Make("group-leave", ("group", Interface.Id(group)), ("admins", admins), ("anyway", anyway ? true : null));
    }

    public static JsonObject GroupRejoin(string group) => Request.Make("group-rejoin", ("group", group));

    public static JsonObject GroupForCall(string name, IReadOnlyList<string> people) =>
        Request.Make("group-create", ("name", name), ("people", Ids(people)), ("for_call", true));

    public static JsonObject Invite(bool hostsOnly, string address)
    {
        var request = Request.Make("invite", ("hosts_only", hostsOnly));
        if (!string.IsNullOrWhiteSpace(address))
        {
            request["address"] = address.Trim();
        }
        return request;
    }

    public static JsonObject Accept(string code, string via) => Request.Make("accept", ("code", code), ("via", via));

    public static JsonObject History(string path) => Request.Make("history", ("path", path));

    public static JsonObject Deleted(string folder) => Request.Make("deleted", ("path", folder));

    public static JsonObject KeepOld(string keep, string? space)
    {
        var request = Request.Make("keep-old", ("keep", keep));
        if (space != null)
        {
            request["space"] = Interface.Id(space);
        }
        return request;
    }

    public static JsonObject HistoryEmpty(string? space)
    {
        var request = Request.Make("history-empty");
        if (space != null)
        {
            request["space"] = Interface.Id(space);
        }
        return request;
    }

    public static JsonObject HostOffer(string who, IReadOnlyList<string> devices, long n, long mb)
    {
        var on = new JsonArray(devices.Select(d => (JsonNode?)JsonValue.Create(d)).ToArray());
        return Request.Make("host-offer", ("who", Interface.Id(who)), ("devices", on), ("envelopes", n), ("relay_mb", mb));
    }

    public static JsonObject HostAccept(string who) => Request.Make("host-accept", ("who", Interface.Id(who)));

    public static JsonObject HostEnd(string who) => Request.Make("host-end", ("who", Interface.Id(who)));

    /// <summary>LoadMembersAsync's lines beneath the members, by name.</summary>
    public static (string Left, string TakenOut) MembersBeneath(JsonNode reply)
    {
        var everyone = reply["members"]!.AsArray().Select(m => Member.From(m!)).ToList();
        var left = everyone.Where(m => m.Left && !m.TakenOut).Select(m => m.Name).ToList();
        var out_ = everyone.Where(m => m.TakenOut).Select(m => m.Name).ToList();
        return (left.Count > 0 ? Words.LeftTheGroup(left) : "", out_.Count > 0 ? Succession.TakenOutOf(out_) : "");
    }

    // ---- the answers to what waits, as main held them: requests by name ----

    public sealed record OldAnswer(string Words, IReadOnlyList<JsonObject> Requests, bool Suggested = false);

    private static OldAnswer Of(string words, string cmd, params (string Key, JsonNode? Value)[] fields) =>
        new(words, [Request.Make(cmd, fields)]);

    private static OldAnswer First(string words, string cmd, params (string Key, JsonNode? Value)[] fields) =>
        Of(words, cmd, fields) with { Suggested = true };

    /// <summary>Asking.Offer's answers, by name.</summary>
    public static List<OldAnswer> OfferAnswers(string id, bool ask)
    {
        var group = Interface.Id(id);
        var no = Of(Words.NoThanks, "group-decline", ("group", group));
        return ask
            ?
            [
                First(Words.JoinSharing, "group-join", ("group", group), ("reach", true)),
                Of(Words.JoinNotSharing, "group-join", ("group", group), ("reach", false)),
                no,
            ]
            : [First("Join", "group-join", ("group", group)), no];
    }

    /// <summary>Asking.StillSees's answers, by name.</summary>
    public static List<OldAnswer> StillSeesAnswers(IEnumerable<string> groups) =>
    [
        new(Words.StopSharingThere, groups.Select(g => Request.Make("group-reach", ("group", Interface.Id(g)), ("share", false))).ToList(), true),
        new(Words.KeepSharing, []),
    ];

    /// <summary>Asking.Added's answers, by name.</summary>
    public static List<OldAnswer> AddedAnswers(string id) =>
    [
        First(Words.KeepSharing, "group-reach", ("group", Interface.Id(id)), ("share", true)),
        Of(Words.StopSharing, "group-reach", ("group", Interface.Id(id)), ("share", false)),
    ];

    /// <summary>Asking.Introduction's answers, by name.</summary>
    public static List<OldAnswer> IntroductionAnswers(string id, bool introduced)
    {
        var no = Of(Words.NoThanks, "introduction-decline", ("id", Interface.Id(id)));
        return [First(introduced ? "Connect" : "Meet", "introduction-accept", ("id", Interface.Id(id))), no];
    }

    // ---- guardians and recovery, as main made them (Guardians.Set, Heeded and
    // Recovery's builders are main's own, still in the client until the tree goes) ----

    public static JsonObject GuardiansAsk(string who) => Request.Make("guardians-ask", ("who", who));

    public static JsonObject GuardingAccept(string who) => Request.Make("guarding-accept", ("who", who));

    public static JsonObject GuardiansObject(string fingerprint) => Request.Make("guardians-object", ("fingerprint", fingerprint));

    public static JsonObject GuardingInvite(string who) => Request.Make("guarding-invite", ("who", who));

    public static JsonObject GuardingCaution(string who) => Request.Make("guarding-caution", ("who", who));

    public static JsonObject GuardingNever(string who, string fingerprint) =>
        Request.Make("guarding-never", ("who", who), ("fingerprint", fingerprint));

    public static JsonObject AcceptFor(string code, string who) => Request.Make("accept", ("code", code), ("for", who));

    public static JsonObject RecoverStart(string? code) => code == null ? Request.Make("recover-start") : Request.Make("recover-start", ("code", code));

    /// <summary>What AppModel made of `recover` by name, beside the readers it called.</summary>
    public static (bool UnderWay, bool Finished, string Fingerprint) Recover(JsonNode v) =>
        (Guardians.True(v["under_way"]), Guardians.True(v["finished"]), Guardians.Str(v["fingerprint"]));
}
