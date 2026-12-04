using System.Text.Json;
using System.Text.Json.Nodes;
using Cardinal.Core;
using Cardinal.Core.Typed;
using static Cardinal.Core.Tests.Json;

namespace Cardinal.Core.Tests;

// The window's readers by name, as main (b5c5280) had them where the typed
// readers replaced them: kept whole here, out of the window, for the tests
// that read the same replies both ways and the tests made with JSON
// fixtures, until the typed window has been through one release's full
// drive. Each is the one of the type in its class's name; ids are read into
// the model's bytes (Interface.IdIn).

/// <summary>Of Cameras, by name.</summary>
internal static class CamerasByName
{
    /// <summary>A `camera` field: on, off, or not said.</summary>
    public static bool? Of(JsonNode? camera) =>
        camera is JsonValue v && v.TryGetValue<bool>(out var on) ? on : null;
}

/// <summary>Of CallVoice, by name.</summary>
internal static class CallVoiceByName
{
    /// <summary>The voices of a `call` reply's call, by voice.</summary>
    public static Dictionary<Id, CallVoice> Of(System.Text.Json.Nodes.JsonNode? voices)
    {
        var all = new Dictionary<Id, CallVoice>();
        if (voices is not System.Text.Json.Nodes.JsonArray list)
        {
            return all;
        }
        foreach (var v in list)
        {
            var voice = Interface.IdIn(Str(v?["voice"]));
            if (voice.Length > 0)
            {
                all[voice] = new CallVoice(voice, Str(v?["name"]), Str(v?["picture"]),
                    True(v?["you"]), True(v?["contact"]), CamerasByName.Of(v?["camera"]));
            }
        }
        return all;
    }
}

/// <summary>Of FileVersion, by name.</summary>
internal static class FileVersionByName
{
    public static FileVersion From(JsonNode v) => new(
        v["version"]?.GetValue<long>() ?? 0,
        v["current"]?.GetValue<bool>() ?? false,
        v["device"]?.GetValue<string>() ?? "",
        v["size"]?.GetValue<long>(),
        v["time"]?.GetValue<long>(),
        v["here"]?.GetValue<bool>() ?? true,
        v["by"]?.GetValue<string>());
}

/// <summary>Of DeletedFile, by name.</summary>
internal static class DeletedFileByName
{
    public static DeletedFile From(JsonNode d) => new(
        Interface.IdIn(d["id"]?.GetValue<string>() ?? ""),
        d["name"]?.GetValue<string>() ?? "",
        d["folder"]?.GetValue<bool>() ?? false,
        d["time"]?.GetValue<long>(),
        d["by"]?.GetValue<string>(),
        d["mine"]?.GetValue<bool>() ?? false,
        d["size"]?.GetValue<long>());
}

/// <summary>Of LeaveAsk, by name.</summary>
internal static class LeaveAskByName
{
    public static LeaveAsk From(JsonNode? r, Id group, string name) => new(
        StrOrNull(r?["group"]) is { Length: > 0 } g ? Interface.IdIn(g) : group,
        StrOrNull(r?["name"]) is { Length: > 0 } n ? n : name,
        Strings(r?["admins"]),
        True(r?["choose_admin"]),
        Each(r?["relayed_for"]).Select(p => new RelayedFor(Str(p?["a"]), Interface.IdIn(Str(p?["a_id"])), Str(p?["b"]), Interface.IdIn(Str(p?["b_id"])))).ToList());
}

/// <summary>Of Rejoin, by name.</summary>
internal static class RejoinByName
{
    public static Rejoin From(JsonNode? r) => new(Interface.IdIn(Str(r?["group"])), Str(r?["name"]), Long(r?["members"]));
}

/// <summary>Of CallEnded, by name.</summary>
internal static class CallEndedByName
{
    public static CallEnded? From(JsonNode? e) =>
        e is JsonObject o ? new CallEnded(Str(o["how"]), o["at"] is JsonValue v && v.TryGetValue<long>(out var at) ? at : null) : null;
}

/// <summary>Of CallGroups, by name.</summary>
internal static class CallGroupsByName
{
    /// <summary>An offered one, as a row: its answers those of any offered group.</summary>
    public static CallRow RowOf(JsonNode offer, string shown) =>
        CallGroups.RowOf(CallEndedByName.From(offer["last_call"]), Str(offer["from"]), AskingByName.Offer(offer), shown);

    /// <summary>A name in a sentence: "you" for this person.</summary>
    private static string? Named(JsonNode? m) =>
        True(m?["you"]) ? "you" : StrOrNull(m?["name"]) is { Length: > 0 } n ? n : null;

    /// <summary>
    /// Who is calling, as the service says it (`caller`): only where a ring
    /// came from one of their own devices, and never this person. Null means
    /// the heading is the group, not a guess.
    /// </summary>
    public static string? Caller(JsonNode? call)
    {
        var c = call?["caller"];
        return c is not JsonObject || True(c["you"]) ? null : Named(c);
    }

    /// <summary>The caller's id, where a caller is given.</summary>
    public static Id? CallerId(JsonNode? call) => Caller(call) != null && StrOrNull(call?["caller"]?["id"]) is { } id ? Interface.IdIn(id) : null;

    /// <summary>The lines of a ring in a group, from `call` and who is in the group, as `group-members` says.</summary>
    public static GroupRing RingOf(JsonNode? call, IEnumerable<Member> members) => CallGroups.RingOf(CallerId(call), members,
        Each(call?["admins"]).Select(Named).OfType<string>().ToList(), True(call?["joins"]), ReachByName.From(call?["reach"]));

    /// <summary>Whether answering a ring must say whether to share the always-on device: the window asks, and sends neither answer unasked.</summary>
    public static bool RingAsks(JsonNode? call) => True(call?["joins"]) && True(call?["reach"]?["ask"]);

    /// <summary>
    /// Who is in the group whose call is under way, each on the call or not,
    /// by `call`'s voices (`identity`): everyone but this person, and nobody
    /// who left.
    /// </summary>
    public static List<CallPerson> People(IEnumerable<Member> members, JsonNode? call) =>
        CallGroups.People(members, Each(call?["voices"]).Select(v => StrOrNull(v?["identity"])).OfType<string>().Select(Interface.IdIn).ToHashSet());
}

/// <summary>Of Guardians, Hosting, by name.</summary>
internal static class Json
{
    internal static long Long(JsonNode? n) => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : 0;

    internal static long? Maybe(JsonNode? n) => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : null;

    internal static bool True(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    internal static string Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    internal static string? StrOrNull(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    internal static List<string> Strings(JsonNode? n) =>
        (n as JsonArray)?.Select(Str).Where(s => s.Length > 0).ToList() ?? [];

    internal static IEnumerable<JsonNode?> Each(JsonNode? n) => (n as JsonArray) ?? [];

    internal static long? Num(JsonNode? n) => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : null;
}

/// <summary>Of Guardians, by name.</summary>
internal static class GuardiansByName
{
    /// <summary>Whether this person has guardians yet.</summary>
    public static bool Chosen(JsonNode? mine) => Long(mine?["guardians"]) > 0;

    /// <summary>Choose guardians…, or, once they have some, Change guardians….</summary>
    public static string ChooseButton(JsonNode? mine) => Chosen(mine) ? "Change guardians…" : "Choose guardians…";

    /// <summary>What the page says of this person's guardians.</summary>
    public static string Line(JsonNode? mine)
    {
        var count = Long(mine?["guardians"]);
        if (count == 0)
        {
            return Guardians.None;
        }
        var names = Strings(mine?["names"]);
        var who = names.Count == 0 ? $"{count} guardians" : Guardians.AndList(names);
        var wait = Str(mine?["delay_text"]);
        var t = Long(mine?["threshold"]);
        if (t >= count)
        {
            var all = count == 1 ? "" : ", all of them,";
            return $"{who}{all} can give you back who you are, after {wait}.";
        }
        return $"{who}: any {t} of them can give you back who you are, after {wait}.";
    }

    /// <summary>Who accepted and can be chosen, and who was asked and has not answered, as the service says.</summary>
    public static string Ready(JsonNode? mine)
    {
        var (asked, ready) = (Strings(mine?["asked"]), Strings(mine?["ready"]));
        var said = new List<string>();
        if (ready.Count > 0)
        {
            said.Add($"Accepted, and can be chosen: {Guardians.AndList(ready)}.");
        }
        if (asked.Count > 0)
        {
            said.Add($"Asked, with no answer yet: {Guardians.AndList(asked)}.");
        }
        return string.Join(" ", said);
    }

    /// <summary>Each change of this person's guardians under way; `nowMs` by this device's clock.</summary>
    public static List<OwnChange> Changes(JsonNode? mine, long nowMs) =>
        Each(mine?["changes"]).Select(c =>
        {
            var when = Maybe(c?["waits_until_ms"]) is { } t && t > nowMs
                ? $"They can confirm it in about {Guardians.WaitMs(t - nowMs)}."
                : "They can confirm it now.";
            var line = $"A change of your guardians to {Guardians.AndList(Strings(c?["names"]))}, any {Long(c?["threshold"])} of them, " +
                       $"waits for your guardians: {Long(c?["confirmed"])} of the {Long(c?["needed"])} needed confirmed. " +
                       $"{when} Until then your guardians stay as they are.";
            var objected = True(c?["objected"]);
            return new OwnChange(Str(c?["fingerprint"]), line, objected ? Guardians.YouObjected : null, !objected);
        }).ToList();

    /// <summary>Recoveries of this person's: in effect, or under way, which they can say is not them.</summary>
    public static List<MyRecovery> Mine(JsonNode? mine)
    {
        var out_ = new List<MyRecovery>();
        foreach (var r in Each(mine?["recoveries"]))
        {
            var print = Str(r?["fingerprint"]);
            if (True(r?["in_effect"]))
            {
                out_.Add(new MyRecovery(print,
                    $"Your guardians gave you back who you are, on the new device that showed “{print}”.",
                    false, null, false));
                continue;
            }
            var objected = True(r?["objected"]);
            out_.Add(new MyRecovery(print,
                $"Someone asked your guardians to recover who you are, on a new device that shows “{print}”: " +
                $"{Long(r?["endorsed"])} of them agreed, {Long(r?["confirmed"])} confirmed. If it is not you, " +
                "say so here, and tell your guardians.",
                true, objected ? Guardians.YouObjected : null, !objected));
        }
        return out_;
    }

    /// <summary>Whether the service says this identity is frozen.</summary>
    public static bool IsFrozen(JsonNode? mine) => True(mine?["frozen"]);

    /// <summary>Those who asked this person to guard them, to accept.</summary>
    public static List<GuardRequest> Asked(JsonNode? theirs) =>
        Strings(theirs?["asked"]).Select(name => new GuardRequest(name,
            $"{name} asked you to be their guardian. If they lose every device and their words, you and their " +
            "other guardians can give them back who they are.")).ToList();

    /// <summary>
    /// Those this person accepted to guard who have not chosen them, and
    /// those who named them in a change that waits. The service lists the
    /// latter apart (`named_in_change`), not among `accepted`.
    /// </summary>
    public static List<string> Accepted(JsonNode? theirs)
    {
        var named = Strings(theirs?["named_in_change"]);
        return Strings(theirs?["accepted"]).Concat(named).Distinct().Select(name => named.Contains(name)
            ? $"You accepted guarding {name}, and they named you in a change of their guardians, which waits for " +
              "their guardians now to confirm it."
            : $"You accepted guarding {name}. They have not chosen you yet.").ToList();
    }

    /// <summary>
    /// Those whose guardian this person was, and whose guardians now are
    /// others (`no_longer_needed`): "Ana no longer needs you as a guardian",
    /// as the service says it. Each is said until this person guards them again.
    /// </summary>
    public static List<string> NoLongerNeeded(JsonNode? theirs) =>
        Each(theirs?["no_longer_needed"]).Select(n => StrOrNull(n?["text"])
            ?? $"{(StrOrNull(n?["name"]) is { Length: > 0 } name ? name : "Someone")} no longer needs you as a guardian")
        .ToList();

    /// <summary>The people this person guards, from `guarding`, as of its `now_ms`.</summary>
    public static List<Guarded> Guarding(JsonNode? theirs)
    {
        var now = Long(theirs?["now_ms"]);
        var people = new List<Guarded>();
        foreach (var g in Each(theirs?["guarding"]))
        {
            var name = Str(g?["name"]);
            if (name.Length == 0)
            {
                name = "?";
            }
            var threshold = Long(g?["threshold"]);
            var line = $"{name}: one of {Long(g?["guardians"])} guardians, any {threshold} of them after {Str(g?["delay_text"])}.";
            var copy = True(g?["account_copy"])
                ? $"You hold a sealed copy of {name}'s account, which you cannot read, to give back if they recover."
                : null;
            var recoveries = Each(g?["recoveries"]).Select(r => Recovery(name, threshold, r, now)).ToList();
            var never = Strings(g?["never"]).Select(fp => $"You said never to confirm the recovery “{fp}”.").ToList();
            var changes = Each(g?["changes"]).Where(c => !True(c?["in_effect"])).Select(c => Change(name, c, now)).ToList();
            people.Add(new Guarded(name, line, copy, recoveries, StrOrNull(g?["warning"]), never, changes));
        }
        return people;
    }

    /// <summary>A recovery of someone this person guards: where it stands, and what they may do now.</summary>
    private static GuardedRecovery Recovery(string name, long threshold, JsonNode? r, long now)
    {
        var print = Str(r?["fingerprint"]);
        var caution = StrOrNull(r?["caution"]);
        if (True(r?["in_effect"]))
        {
            return new GuardedRecovery(name, print, "", $"{name} is back, on their new device.", null, null, caution, false);
        }
        var endorsed = Long(r?["endorsed"]);
        var from = Maybe(r?["confirm_from_ms"]);
        string state;
        Heed? act = null;
        if (True(r?["keeps_keys"]))
        {
            state = $"Someone asked to recover {name} keeping some of their old devices. Guardians never agree to " +
                    "that: someone else may be trying to take their identity.";
        }
        else if (True(r?["confirmed_by_me"]))
        {
            state = $"{name} is recovering on a new device. You confirmed; {Long(r?["confirmed"])} of the {threshold} needed have.";
        }
        else if (True(r?["endorsed_by_me"]) && True(r?["pending"]))
        {
            if (from is { } t && t > now)
            {
                state = $"{name} is recovering on a new device, and enough of their guardians agreed. You can confirm in " +
                        $"{Guardians.WaitMs(t - now)}, after checking with {name} again.";
            }
            else
            {
                state = $"{name} is recovering on a new device, and the wait is over. Confirm it only if it is still " +
                        "them: check with them again.";
                act = Heed.Confirm;
            }
        }
        else if (True(r?["endorsed_by_me"]))
        {
            state = $"{name} is recovering on a new device. You agreed; {endorsed} of the {threshold} needed have.";
        }
        else
        {
            state = $"{name} is recovering on a new device: {endorsed} of the {threshold} needed agreed. Agree only once " +
                    $"{name} has read you, themselves, the five words their new device shows.";
            act = Heed.Endorse;
        }
        var objected = True(r?["objected"])
            ? $"One of {name}'s own devices said it is not them, so the wait is twice as long."
            : null;
        return new GuardedRecovery(name, print, $"The new device shows “{print}”.", state, objected, act, caution, true);
    }

    /// <summary>A change of guardians asked for by someone this person guards.</summary>
    private static GuardedChange Change(string name, JsonNode? c, long now)
    {
        var what = $"{name} asked to change their guardians: {Long(c?["guardians"])} guardians, any {Long(c?["threshold"])} " +
                   $"of them after {Str(c?["delay_text"])}.";
        string state;
        var can = false;
        if (True(c?["confirmed_by_me"]))
        {
            state = $"You confirmed; {Long(c?["confirmed"])} have.";
        }
        else if (Maybe(c?["confirm_from_ms"]) is { } t && t > now)
        {
            state = $"You can confirm it in {Guardians.WaitMs(t - now)}, after checking with {name} that they asked.";
        }
        else
        {
            state = $"Confirm it once {name} tells you they asked for it.";
            can = true;
        }
        var objected = True(c?["objected"])
            ? $"One of {name}'s own devices objected, so the wait is twice as long."
            : null;
        return new GuardedChange(name, StrOrNull(c?["fingerprint"]), $"{what} {state}", objected, can, StrOrNull(c?["caution"]));
    }

    /// <summary>When the next wait a guardian is shown ends, in ms from `now_ms`, if any does.</summary>
    public static long? NextWait(JsonNode? theirs)
    {
        var now = Long(theirs?["now_ms"]);
        var ends = Each(theirs?["guarding"])
            .SelectMany(g => Each(g?["recoveries"]).Concat(Each(g?["changes"])))
            .Select(x => Maybe(x?["confirm_from_ms"]))
            .Where(t => t > now)
            .Select(t => t!.Value - now)
            .ToList();
        return ends.Count == 0 ? null : ends.Min();
    }

    /// <summary>
    /// The request choosing guardians. The first take the recovery words; a
    /// change asks none (`words` null) and waits for the guardians in office.
    /// </summary>
    public static JsonObject Set(IEnumerable<string> who, int threshold, int days, string? words)
    {
        var r = Request.Make("guardians-set",
            ("who", new JsonArray(who.Select(n => (JsonNode?)JsonValue.Create(n)).ToArray())),
            ("threshold", threshold),
            ("delay", (long)days * 86_400));
        if (words != null)
        {
            r["words"] = words.Trim();
        }
        return r;
    }

    /// <summary>What the service said of guardians set: chosen, or a change that waits.</summary>
    public static string SetSaid(JsonNode? reply) => True(reply?["pending"])
        ? "Your guardians are asked to confirm the change."
        : "Your guardians are chosen.";

    /// <summary>The request a guardian sends after the warning.</summary>
    public static JsonObject Heeded(Heed act, string who, bool understood, string typed, string? change)
    {
        if (act == Heed.Change)
        {
            var r = Request.Make("guarding-confirm-change", ("who", who), ("understood", understood));
            if (change != null)
            {
                r["fingerprint"] = change;
            }
            return r;
        }
        return Request.Make(act == Heed.Endorse ? "guarding-endorse" : "guarding-confirm",
            ("who", who), ("fingerprint", typed.Trim()), ("understood", understood));
    }

    public static Guardians.Choosing ChoosingAs(JsonNode? mine) => Chosen(mine)
        ? new Guardians.Choosing("Change guardians",
            "Choose who your guardians should be, from those who accepted. Your guardians now confirm the change, after " +
            $"{Str(mine?["delay_text"])}; until then they stay your guardians. Someone you name again accepts again first.",
            false, "Ask them to confirm")
        : new Guardians.Choosing("Choose guardians",
            "People you trust who accepted being your guardian. Nobody is told who the others are. More than half of " +
            "them must agree before anyone can take your place, and only after a wait you choose.",
            true, "Choose them");

    /// <summary>Beside each name in the choosing dialog: what the service says of them.</summary>
    public static string ChooseNote(string name, JsonNode? mine) =>
        Strings(mine?["ready"]).Contains(name) ? "accepted"
        : Strings(mine?["asked"]).Contains(name) ? "asked, no answer yet"
        : Strings(mine?["names"]).Contains(name) ? "your guardian now: kept, they accept again"
        : "not asked yet";

    /// <summary>The Ask button for someone, in the asking dialog: Ask, or what they already are.</summary>
    public static string AskState(string name, JsonNode? mine) =>
        Strings(mine?["ready"]).Contains(name) ? "Accepted"
        : Strings(mine?["asked"]).Contains(name) ? "Asked"
        : "Ask";

    /// <summary>
    /// Under a contact's name, where their guardians recovered them. Where
    /// the service says when this device first saw the guardians' policy
    /// (`recovered_seen`), they "had chosen" them "by" that day, here in the
    /// person's own time (the day in `recovered` is UTC's); where the
    /// guardians were new to this device when the recovery came
    /// (`recovered_new_guardians`), there is no day to give, and the person is
    /// to be checked with another way. The guardians' wait is
    /// `recovered_delay`, in seconds. A service that says neither is said as
    /// it says it.
    /// </summary>
    public static string Recovered(string name, JsonNode? contact) => Guardians.Recovered(name, StrOrNull(contact?["recovered"]),
        Maybe(contact?["recovered_seen"]), True(contact?["recovered_new_guardians"]), Maybe(contact?["recovered_delay"]));
}

/// <summary>Of SpaceUsage, by name.</summary>
internal static class SpaceUsageByName
{
    public static SpaceUsage From(JsonNode? u) => new(
        Interface.IdIn(Str(u?["space"])),
        SpaceUsage.Friendly(StrOrNull(u?["name"])),
        Long(u?["live_bytes"]), Long(u?["history_bytes"]), Long(u?["log_bytes"]),
        True(u?["full"]), Str(u?["retention"]), Maybe(u?["history_days"]));
}

/// <summary>Of HistoryCost, by name.</summary>
internal static class HistoryCostByName
{
    /// <summary>"Dropped 3 old versions (12 MB) on this device."</summary>
    public static string Emptied(JsonNode? r, string? space) => HistoryCost.Emptied(Long(r?["objects"]), Long(r?["bytes"]), space);

    public static List<SpaceUsage> All(IEnumerable<JsonNode?> pages) =>
        pages.SelectMany(p => Each(p?["spaces"])).Select(SpaceUsageByName.From).Where(u => u.Space.Length > 0).ToList();
}

/// <summary>Of Network, by name.</summary>
internal static class NetworkByName
{
    public static Network From(JsonNode? n) => n is not JsonObject o
        ? new Network()
        : new Network(
            o["known"]?.GetValue<bool>() ?? false,
            o["router"]?.GetValue<string>(),
            o["name"]?.GetValue<string>(),
            o["answered"]?.GetValue<bool>() ?? false,
            o["mine"]?.GetValue<bool>() ?? false,
            o["ask"]?.GetValue<bool>() ?? false,
            o["routers"]?.GetValue<bool>() ?? false);
}

/// <summary>Of Routers, by name.</summary>
internal static class RoutersByName
{
    public static Routers From(JsonNode? r) => r is not JsonObject o
        ? new Routers()
        : new Routers(
            o["on"]?.GetValue<bool>() ?? false,
            o["this_device"]?.GetValue<bool>() ?? false,
            o["everywhere"]?.GetValue<bool>() ?? false);
}

/// <summary>Of ReadMarkers, by name.</summary>
internal static class ReadMarkersByName
{
    /// <summary>
    /// Whether others see what this person has read, from `read-markers`
    /// (`{on}`), or from `status` (`read_markers`); null where the service
    /// cannot say, and nothing is shown.
    /// </summary>
    public static bool? From(JsonNode? on) =>
        on is JsonValue v && v.TryGetValue<bool>(out var b) ? b : null;
}

/// <summary>Of Hosting, by name.</summary>
internal static class HostingByName
{
    public static Hosting From(JsonNode h) => new(
        Interface.IdIn(Str(h["who"])),
        Str(h["name"]),
        True(h["mine"]),
        True(h["accepted"]),
        h["devices"]?.AsArray().Select(d => Str(d)).Where(d => d.Length > 0).ToList() ?? [],
        Num(h["envelopes"]),
        Num(h["relay_bytes"]),
        Num(h["waiting"]),
        Str(h["sees"]),
        HostableByName.All(h["serving"]))
    {
        OfferedAt = Num(h["offered_at"]),
        AcceptedAt = Num(h["accepted_at"]),
        EndedAt = Num(h["ended_at"]),
        After = Str(h["after"]) is { Length: > 0 } a ? Interface.IdIn(a) : null,
        EndedBy = Interface.IdIn(Str(h["ended_by"])),
        IsEnded = True(h["ended"]),
        WasDeclined = True(h["declined"]),
    };
}

/// <summary>Of Hostable, by name.</summary>
internal static class HostableByName
{
    public static Hostable From(JsonNode d) => new(
        Str(d["name"]),
        True(d["outside"]),
        Str(d["sees"]),
        d["services"]?.AsArray().Select(s => Str(s)).Where(s => s.Length > 0).ToList() ?? []);

    public static List<Hostable> All(JsonNode? list) =>
        list?.AsArray().Where(d => d != null).Select(d => From(d!)).ToList() ?? [];
}

/// <summary>Of HostingList, by name.</summary>
internal static class HostingListByName
{
    public static HostingList From(JsonNode reply)
    {
        var every = reply["hosting"]?.AsArray().Where(h => h != null).Select(h => HostingByName.From(h!)).ToList() ?? [];
        return new(
            reply["can"]?.AsArray().Select(d => Str(d)).Where(d => d.Length > 0).ToList() ?? [],
            every.Where(h => !h.IsEnded).ToList(),
            Str(reply["why_not"]).Trim(),
            HostableByName.All(reply["devices"]))
        {
            History = every,
        };
    }
}

/// <summary>Of ReachNow, by name.</summary>
internal static class ReachNowByName
{
    private static (List<ReachNow.Seen> Devices, bool Looking) Of(JsonNode? status) => (
        status?["devices"]?.AsArray().Where(d => d != null).Select(d => d!).Select(d => d["path"] is JsonObject p
            ? new ReachNow.Seen(True(d["online"]), Str(d["route"]), true, Num(p["confirmed_s_ago"]),
                True(p["checking"]), True(d["neighbour"]))
            : new ReachNow.Seen(True(d["online"]), Str(d["route"]), false, null, false, True(d["neighbour"]))).ToList() ?? [],
        True(status?["looking"]));

    public static string Line(JsonNode? status) => ReachNow.Line(Of(status));

    /// <summary>
    /// Presence, under their name: Online where this device is connected
    /// with them; Connecting… while it looks for them; Last seen and when a
    /// path to them last worked; else Not connected.
    /// </summary>
    public static string Presence(JsonNode? status, bool connected, DateTime now) => ReachNow.Presence(Of(status), connected, now);

    /// <summary>Where one of their devices is one this device keeps in touch with, so that news travels.</summary>
    public static string Neighbour(JsonNode? status, string name) => ReachNow.Neighbour(Of(status).Devices, name);
}

/// <summary>Of Said, by name.</summary>
internal static class SaidByName
{
    /// <summary>A message with no words says what came with it instead.</summary>
    public static Said Of(JsonNode m)
    {
        var mine = m["mine"]?.GetValue<bool>() ?? false;
        var text = m["text"]?.GetValue<string>() ?? "";
        var files = m["attachments"]?.AsArray() ?? [];
        if (text.Trim().Length == 0 && files.Count > 0)
        {
            var first = files[0]!;
            text = (first["type"]?.GetValue<string>() ?? "").StartsWith("image/", StringComparison.Ordinal)
                ? "Sent a picture"
                : first["name"]?.GetValue<string>() ?? "A file";
            if (files.Count > 1)
            {
                text = $"{text} and {files.Count - 1} more";
            }
        }
        return new Said(
            m["id"]!.GetValue<string>(),
            mine,
            text,
            m["time"]?.GetValue<long>(),
            mine ? null : m["from"]?.GetValue<string>());
    }
}

/// <summary>Of Ring, by name.</summary>
internal static class RingByName
{
    /// <summary>From the service's `call`, with its state; nothing where there is no call.</summary>
    public static (Ring Ring, string State)? Of(JsonNode? call)
    {
        var state = call?["state"]?.GetValue<string>();
        if (call == null || state == null)
        {
            return null;
        }
        var group = call["group"]?.GetValue<string>();
        var conversation = group != null ? $"group:{group}" : $"who:{call["who"]?.GetValue<string>()}";
        // In a group, who rang, where the service says (never this person).
        return (new Ring(call["id"]?.GetValue<string>() ?? "", conversation,
            call["name"]?.GetValue<string>() ?? "Someone", group != null, CallGroupsByName.Caller(call)), state);
    }
}

/// <summary>Of Notify, by name.</summary>
internal static class NotifyByName
{
    /// <summary>
    /// Whether a copy is to be told of: one made on another device, as the
    /// service says (`clip`, from 0.1.18), and not told of already.
    /// </summary>
    public static (string From, string Text)? ClipIsNews(JsonNode? clip, (string, string)? told) =>
        Notify.ClipIsNews(clip?["text"]?.GetValue<string>(), clip?["from"]?.GetValue<string>(), clip?["here"]?.GetValue<bool>(), told);

    /// <summary>
    /// A call that rang here and then ended, or gave way to another, without
    /// being answered here, was missed, unless it was declined here, or the
    /// service says how it ended (`ended`) and that was not missed: answered
    /// or declined on another of the person's devices. (A service before
    /// 0.1.18 does not say.) Given the call that was ringing and the call now:
    /// the call ringing now, and the one missed, if any.
    /// </summary>
    public static (Ring? Ringing, Ring? Missed) MissedOrNot(Ring? rang, (Ring Ring, string State)? now,
        string? declined, JsonNode? ended) =>
        Notify.MissedOrNot(rang, now, declined, ended?["id"]?.GetValue<string>(), ended?["how"]?.GetValue<string>());
}

/// <summary>Of GroupChange, by name.</summary>
internal static class GroupChangeByName
{
    public static GroupChange? From(JsonNode? c) => c is not JsonObject ? null : new GroupChange(
        Strings(c["taken_out"]),
        Each(c["roles"]).Select(r => (Str(r?["name"]), Str(r?["from"]), Str(r?["to"]))).ToList(),
        StrOrNull(c["by"]), Maybe(c["at"]), StrOrNull(c["group"]) is { } g ? Interface.IdIn(g) : null,
        StrOrNull(c["device"]) is { Length: > 0 } d ? d : null, StrOrNull(c["to"]) is { } to ? Interface.IdIn(to) : null);
}

/// <summary>Of Person, by name.</summary>
internal static class PersonByName
{
    public static Person From(JsonNode c)
    {
        var last = c["last"];
        var preview = last == null
            ? "No messages yet"
            : (last["mine"]?.GetValue<bool>() == true ? "You: " : "") + Talk.OneLine(last["text"]?.GetValue<string>());
        return new Person(
            c["name"]!.GetValue<string>(),
            Interface.IdIn(c["id"]!.GetValue<string>()),
            c["trusted"]?.GetValue<bool>() ?? false,
            c["introductions"]?.GetValue<bool>() ?? true,
            c["unread"]?.GetValue<int>() ?? 0,
            preview,
            c["connected"]?.GetValue<bool>() ?? false,
            c["relayed"]?.GetValue<bool>() ?? false,
            last?["time"]?.GetValue<long>(),
            c["picture"]?.GetValue<string>(),
            c["own"]?.GetValue<bool>() ?? true,
            c["suggested"]?.GetValue<string>(),
            c["nearby"]?.GetValue<bool>() ?? false,
            c["reach"] is JsonObject r ? ReachByName.From(r) : null);
    }
}

/// <summary>Of Group, by name.</summary>
internal static class GroupByName
{
    public static Group From(JsonNode g)
    {
        var last = g["last"];
        var who = last?["mine"]?.GetValue<bool>() == true ? "You" : last?["from"]?.GetValue<string>();
        var preview = last == null ? "No messages yet" : $"{who}: {Talk.OneLine(last["text"]?.GetValue<string>())}";
        return new Group(
            g["name"]!.GetValue<string>(),
            Interface.IdIn(g["group"]!.GetValue<string>()),
            g["members"]?.GetValue<int>() ?? 0,
            g["admin"]?.GetValue<bool>() ?? false,
            g["introductions"]?.GetValue<bool>() ?? false,
            g["unread"]?.GetValue<int>() ?? 0,
            preview,
            last?["time"]?.GetValue<long>(),
            ReachByName.From(g["reach"]))
        {
            Was = StrOrNull(g["was"]) is { } was ? Interface.IdIn(was) : null,
            Ended = StrOrNull(g["ended"]),
            HeldBack = Long(g["held_back"]),
            NotPosted = Long(g["not_posted"]),
            Moved = GroupChangeByName.From(g["moved"]),
            SaysMoved = (g as JsonObject)?.ContainsKey("moved") ?? false,
            Confirm = Strings(g["confirm"]).Select(Interface.IdIn).ToList(),
            ToConfirm = Each(g["to_confirm"]).Select(GroupChangeByName.From).OfType<GroupChange>().ToList(),
            DidNotStand = Strings(g["did_not_stand"]).Select(Interface.IdIn).ToList(),
            Role = Str(g["role"]),
            ForCall = True(g["for_call"]),
            LastCall = CallEndedByName.From(g["last_call"]),
            Said = last != null,
            DidNotStandChanges = Each(g["did_not_stand_changes"]).Select(GroupChangeByName.From)
                .OfType<GroupChange>().ToList(),
        };
    }
}

/// <summary>Of Reach, by name.</summary>
internal static class ReachByName
{
    public static Reach From(JsonNode? r)
    {
        static IReadOnlyList<string> Names(JsonNode? list) =>
            list?.AsArray().Select(n => n!.GetValue<string>()).ToList() ?? [];
        return r == null
            ? Reach.Nothing
            : new Reach(
                r["shared"]?.GetValue<bool>() ?? false,
                r["ask"]?.GetValue<bool>() ?? false,
                Names(r["who"]),
                Names(r["what"]),
                Names(r["added"]),
                r["waiting"]?.GetValue<bool>() ?? false,
                r["said_no"]?.GetValue<bool>() ?? false,
                Names(r["named"]));
    }
}

/// <summary>Of Member, by name.</summary>
internal static class MemberByName
{
    public static Member From(JsonNode m) => new(
        m["name"]!.GetValue<string>(),
        m["shown"]?.GetValue<string>(),
        Interface.IdIn(m["id"]?.GetValue<string>() ?? ""),
        m["you"]?.GetValue<bool>() ?? false,
        m["contact"]?.GetValue<bool>() ?? false,
        m["role"]?.GetValue<string>() ?? "member",
        m["introduce"]?.GetValue<bool>() ?? false,
        Left: m["left"]?.GetValue<bool>() ?? false,
        TakenOut: m["taken_out"]?.GetValue<bool>() ?? false)
    {
        Reach = m["reach"]?.GetValue<string>() is { Length: > 0 } r ? r : null,
        Through = m["through"]?.GetValue<string>() is { Length: > 0 } t ? t : null,
        ReachesYou = m["reaches_you"]?.GetValue<bool>(),
    };
}

/// <summary>Of Asking, by name.</summary>
internal static class AskingByName
{
    /// <summary>
    /// A group offered. Where the service says the person must be asked
    /// first, joining takes their answer: with it or without it.
    /// </summary>
    public static Asking Offer(JsonNode o) => Asking.Offer(
        Interface.IdIn(o["group"]!.GetValue<string>()),
        o["name"]?.GetValue<string>() ?? "",
        ReachByName.From(o["reach"]),
        o["from"]?.GetValue<string>() ?? "",
        o["members"] is JsonValue m && m.TryGetValue<long>(out var n) ? n : null);

    /// <summary>
    /// What is asked as part of refusing someone who is in groups where this
    /// person's always-on device is shared, from the service's answer to the
    /// refusal: once, then, and not again. Nothing where there is no such
    /// group.
    /// </summary>
    public static Asking? StillSees(string who, Id id, JsonNode reply) => Asking.StillSees(who, id,
        reply["reach"]?.AsArray().Select(g => (Interface.IdIn(g!["group"]!.GetValue<string>()), g["name"]?.GetValue<string>() ?? "")).ToList() ?? []);

    public static Asking Introduction(JsonNode i) => Asking.Introduction(i["from"]?.GetValue<string>() ?? "",
        i["name"]?.GetValue<string>() ?? "", i["note"]?.GetValue<string>(), Interface.IdIn(i["id"]!.GetValue<string>()), i["kind"]?.GetValue<string>());
}

/// <summary>Of NewDevice, by name.</summary>
internal static class NewDeviceByName
{
    public static List<(string Name, Id Key)> Listed(JsonNode sheet) =>
        sheet["hosts"]?.AsArray()
            .Select(h => (h!["name"]?.GetValue<string>() ?? "", Interface.IdIn(h["key"]?.GetValue<string>() ?? ""))).ToList() ?? [];
}

/// <summary>Of Store, by name.</summary>
internal static class StoreByName
{
    public static Store From(JsonNode s)
    {
        var holds = s["holds"];
        return new Store(
            s["store"]?.GetValue<string>() ?? "",
            s["written_by"]?.GetValue<string>() ?? "",
            s["refusal"]?.GetValue<string>() ?? "",
            holds?["identity"]?.GetValue<bool>() ?? false,
            holds?["spaces"]?.GetValue<long>() ?? 0,
            (holds?["bytes"]?.GetValue<long>() ?? 0) + (holds?["unsaved_bytes"]?.GetValue<long>() ?? 0),
            holds?["local"]?.GetValue<long>() ?? 0);
    }
}

/// <summary>Of Message, by name.</summary>
internal static class MessageByName
{
    /// <summary>
    /// A message in a group, by the name of who wrote it; in a group the
    /// service says, and of the person's own nothing is said.
    /// </summary>
    public static Message From(JsonNode m, string name, DateTime now, bool group = false)
    {
        var id = Interface.IdIn(m["id"]!.GetValue<string>());
        var mine = m["mine"]?.GetValue<bool>() ?? false;
        var time = m["time"]?.GetValue<long>();
        var state = m["state"]?.GetValue<string>();
        var edited = m["edited"]?.GetValue<bool>() ?? false;
        var reactions = m["reactions"]?.AsArray().Select(r => new Reactions(
            r!["text"]!.GetValue<string>(),
            r["count"]?.GetValue<int>() ?? 1,
            r["mine"]?.GetValue<bool>() ?? false,
            id)).ToList() ?? [];
        var files = m["attachments"]?.AsArray().Select((a, i) => new Attached(
            a!["name"]!.GetValue<string>(),
            a["size"]?.GetValue<long>(),
            i,
            id,
            a["type"]?.GetValue<string>() ?? "",
            InGroup: group)).ToList() ?? [];
        var writer = mine ? null : m["from"]?.GetValue<string>();
        return new Message(
            id,
            mine,
            m["text"]?.GetValue<string>() ?? "",
            time,
            state,
            Words.MessageLine(time, state, name, now, edited),
            m["reply_to"]?.GetValue<string>() is { } replyTo ? Interface.IdIn(replyTo) : null,
            edited,
            reactions,
            null,
            files,
            writer)
        {
            Sender = mine ? "You" : writer ?? name,
        };
    }
}

/// <summary>Of FileEntry, by name.</summary>
internal static class FileEntryByName
{
    public static FileEntry From(JsonNode f, DateTime now)
    {
        var folder = f["folder"]?.GetValue<bool>() ?? false;
        var facts = new List<string>();
        if (!folder && f["size"] != null)
        {
            facts.Add(Words.Size(f["size"]!.GetValue<long>()));
        }
        if (!folder && f["time"] != null)
        {
            facts.Add(Words.When(f["time"]!.GetValue<long>(), now));
        }
        return new FileEntry(
            f["name"]!.GetValue<string>(),
            folder,
            string.Join(" · ", facts),
            f["category"]?.GetValue<bool>() ?? false,
            f["who"]?.GetValue<string>() is { } who ? Interface.IdIn(who) : null,
            f["group"]?.GetValue<string>() is { } group ? Interface.IdIn(group) : null,
            f["size"]?.GetValue<long>(),
            f["time"]?.GetValue<long>());
    }
}

/// <summary>Of Place, by name.</summary>
internal static class PlaceByName
{
    public static Place From(JsonNode? p) => new(
        p?["kind"]?.GetValue<string>() ?? "",
        p?["who"]?.GetValue<string>() is { } who ? Interface.IdIn(who) : null,
        p?["name"]?.GetValue<string>(),
        p?["group"]?.GetValue<string>() is { } group ? Interface.IdIn(group) : null);
}

/// <summary>Of Device, by name.</summary>
internal static class DeviceByName
{
    public static Device From(JsonNode d)
    {
        var self = d["this"]?.GetValue<bool>() ?? false;
        var power = d["power"]?.GetValue<string>();
        var note = self ? "This device"
            : power is "admin" or "root" ? "Manages your other devices"
            : "One of your devices";
        var online = self || (d["online"]?.GetValue<bool>() ?? false);
        // It speaks a Cardinal this one cannot read: the service's sentence,
        // plainly, until the two sync (`unreadable` `says`).
        return new Device(d["name"]?.GetValue<string>() ?? "?", note, online ? "Online" : "Offline",
            Interface.IdIn(d["key"]?.GetValue<string>() ?? ""), self, WordsByName.Unreadable(d["unreadable"]?["says"]),
            d["old_software"]?.GetValue<bool>() == true ? Simplified.OldSoftware : "");
    }
}

/// <summary>What programs ask (D105), and the approvals given, by name.</summary>
internal static class ProgramsByName
{
    public static IEnumerable<string> Questions(JsonNode reply) =>
        (reply["questions"]?.AsArray() ?? []).Select(q => string.Join("|", q!["id"]!.GetValue<long>(), q["asks"]!.GetValue<string>(),
            q["what"]!.GetValue<string>().Trim(), q["role"]?.GetValue<string>() ?? "",
            string.Join(",", (q["spaces"]?.AsArray() ?? []).Select(s => s!["name"]!.GetValue<string>() + "=" + s["space"]!.GetValue<string>()))));

    public static IEnumerable<string> Approvals(JsonNode reply) =>
        (reply["approvals"]?.AsArray() ?? []).Select(a => string.Join("|", a!["id"]!.GetValue<string>(), a["name"]!.GetValue<string>(),
            a["covers"]!.GetValue<string>(), a["space"]?.GetValue<string>() ?? "", a["change"]!.GetValue<bool>(),
            a["revoked"]!.GetValue<bool>(), a["this_device"]!.GetValue<bool>(), a["device"]?.GetValue<string>() ?? ""));
}

/// <summary>Of Words, by name.</summary>
internal static class WordsByName
{
    /// <summary>
    /// That a device speaks a Cardinal this one cannot read, as the service
    /// says it (a device's `unreadable` `says`, a contact's `unreadable`), or
    /// nothing: it clears by itself once they sync.
    /// </summary>
    public static string Unreadable(JsonNode? said) =>
        said is JsonValue v && v.TryGetValue<string>(out var s) ? s.Trim() : "";

    public static string Sync(JsonNode status) =>
        Words.SyncOf(status["progress"]?["files_pending"]?.GetValue<long>() ?? 0, status["pending_changes"]?.GetValue<bool>() == true);

    /// <summary>What is said of changes in the folder that could not be saved, or nothing where every change was.</summary>
    public static string NotSaved(JsonNode status) =>
        Words.NotSavedOf(status["not_saved"]?.GetValue<long>() ?? 0, status["not_saved_undone"]?.GetValue<long>() ?? 0);

    public static string Copies(JsonNode status) =>
        Words.CopiesOf(status["copies"]?["count"]?.GetValue<long>() ?? 0, Holders(status));

    /// <summary>
    /// What is said of each device meant to keep a copy of everything that
    /// does not count as one now: one that has never passed a check is still
    /// copying, one that passed and now does not is missing pieces, and one
    /// that did not answer its last checks (`unconfirmed`, `missed` of them)
    /// is not counted for now. Silence is never said to lose a copy: one that
    /// passed lately still counts (`passed`) and is not named here.
    /// </summary>
    public static IEnumerable<string> Holders(JsonNode status) =>
        (status["copies"]?["holders"]?.AsArray() ?? []).Select(h => Words.HolderOf(h?["state"]?.GetValue<string>(),
            h?["missed"]?.GetValue<long>() ?? 0, h?["name"]?.GetValue<string>())).OfType<string>().ToList();

    /// <summary>On a device being added, once the other has its code: the power it will join at.</summary>
    public static string JoinsAs(JsonNode? power) => Words.JoinsAsOf(StrOrNull(power));

    /// <summary>
    /// How two people met, as the service remembers it, or nothing where there
    /// are no words for it.
    /// </summary>
    public static string Met(JsonNode? met) =>
        Words.Met(met?["how"]?.GetValue<string>(), met?["by"]?.GetValue<string>(), met?["group"]?.GetValue<string>());
}

/// <summary>Of Recovery, by name.</summary>
internal static class RecoveryByName
{
    /// <summary>How far a recovery has come, a line a step, as `recover` says.</summary>
    public static List<RecoveryStep> Steps(JsonNode? v)
    {
        long N(string k) => Long(v?[k]);
        var (met, threshold) = (N("guardians"), N("threshold"));
        var inEffect = True(v?["in_effect"]);
        var asked = True(v?["asked"]);
        string Of(string k) => threshold == 0 ? $"{N(k)}" : $"{N(k)} of the {threshold} needed";
        var held = N("held") > 0;
        return
        [
            new(met > 0, met switch
            {
                0 => "No guardian is in touch yet. Their device may be away; it can take a moment.",
                1 => "1 guardian is in touch.",
                _ => $"{met} guardians are in touch.",
            }),
            new(asked, asked
                ? "Asked: a guardian's device proposed your recovery."
                : "Waiting for a guardian's device to propose your recovery."),
            new(threshold > 0 && N("endorsed") >= threshold, $"Agreed: {Of("endorsed")}."),
            new(inEffect, $"Confirmed, after the wait: {Of("confirmed")}."),
            new(inEffect, inEffect
                ? "In effect: you are you again, once you finish."
                : "In effect once enough of them confirm."),
            new(held, held
                ? "Your guardians gave back what they hold of yours, your account among it."
                : "Your account comes back once a guardian who holds it and this device are in touch."),
        ];
    }

    /// <summary>In effect: when the devices were lost, and Finish, are offered.</summary>
    public static bool Finishing(JsonNode? v) => True(v?["in_effect"]);

    /// <summary>"When did you lose your devices?" is asked only where the recovery removes some.</summary>
    public static bool AsksWhenLost(JsonNode? v) => (v?["lost_devices"] as JsonArray)?.Count > 0;

    /// <summary>Whether a guardian gave the account back; with none, Finish asks before going on without.</summary>
    public static bool Held(JsonNode? v) => Long(v?["held"]) > 0;

    /// <summary>The new words, numbered as the setup page shows its own.</summary>
    public static List<string> NewWords(JsonNode? v) =>
        Str(v?["words"]).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select((w, i) => $"{i + 1}. {w}").ToList();

    /// <summary>The devices the account remembers, to pair again.</summary>
    public static List<PairAgain> ToPairAgain(JsonNode? v) =>
        Each(v?["pair_again"]).Select(p => new PairAgain(
            StrOrNull(p?["name"]) ?? "A device whose name is not remembered", Str(p?["key"]))).ToList();

    /// <summary>What was set aside of each lost device, where anything was.</summary>
    public static List<string> SetAside(JsonNode? v) =>
        Each(v?["lost_devices"]).Where(l => Long(l?["set_aside"]) > 0).Select(l =>
        {
            var name = StrOrNull(l?["name"]) ?? $"the device {Str(l?["key"])}";
            return $"{Long(l?["set_aside"])} things written with {name} are set aside, not kept, since they may not be yours.";
        }).ToList();

    /// <summary>The group changes kept after the recovery that the person has not dismissed (`kept_changes`).</summary>
    public static List<KeptChange> Kept(JsonNode? v) =>
        Each(v?["kept_changes"]).Where(k => Str(k?["to"]).Length > 0).Select(k => new KeptChange(
            StrOrNull(k?["name"]) is { Length: > 0 } n ? n : "A group",
            Interface.IdIn(Str(k?["to"])),
            Str(k?["undo"]),
            True(k?["can_undo"]),
            StrOrNull(k?["undone"]) is { Length: > 0 } u ? Interface.IdIn(u) : null,
            GroupChangeByName.From(k))).ToList();

    /// <summary>Undo of one kept change, by the group it moved to (`recover-undo`).</summary>
    public static JsonObject UndoKept(KeptChange k) => Request.Make("recover-undo", ("to", k.To.Hex));

    /// <summary>Dismisses the kept changes shown, and only those (`recover-kept-seen`).</summary>
    public static JsonObject KeptSeen(IEnumerable<KeptChange> shown) => Request.Make("recover-kept-seen",
        ("to", new JsonArray(shown.Select(k => (JsonNode?)JsonValue.Create(k.To.Hex)).ToArray())));

    /// <summary>The finishing request: when the devices were lost, where asked, and whether without the account.</summary>
    public static JsonObject Finish(long? lostAt, bool withoutAccount)
    {
        var r = Request.Make("recover-finish");
        if (lostAt is { } at)
        {
            r["lost_at"] = at;
        }
        if (withoutAccount)
        {
            r["without_account"] = true;
        }
        return r;
    }
}

/// <summary>Of CallLine, by name.</summary>
internal static class CallLineByName
{
    /// <summary>The window's word on whether this person's camera is on: `{0: 7, 1: on}` (basics/video.md, "Cameras").</summary>
    public static Value.Record CameraFrame(bool on) =>
        new Value.Record().With(0, Interface.Camera).With(Interface.CameraOn, on ? 1 : 0);
}
