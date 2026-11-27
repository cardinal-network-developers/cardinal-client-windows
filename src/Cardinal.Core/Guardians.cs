using System.Text.Json.Nodes;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>What a guardian is about to do, after the service's warning (`caution`).</summary>
public enum Heed
{
    Endorse,
    Confirm,
    Change,
}

public static class HeedWords
{
    /// <summary>The button that opens the warning.</summary>
    public static string Button(this Heed act) => act switch
    {
        Heed.Endorse => "Agree…",
        Heed.Confirm => "Confirm…",
        _ => "Confirm the change…",
    };

    /// <summary>The button under the warning that does it.</summary>
    public static string Go(this Heed act) => act.Button().TrimEnd('…');

    public static string Title(this Heed act, string name) => act switch
    {
        Heed.Endorse => $"Agree to {name}'s recovery",
        Heed.Confirm => $"Confirm {name}'s recovery",
        _ => $"Confirm {name}'s change of guardians",
    };

    public static string Done(this Heed act, string name) => act switch
    {
        Heed.Endorse => $"You agreed to {name}'s recovery.",
        Heed.Confirm => $"You confirmed {name}'s recovery.",
        _ => $"You confirmed {name}'s change of guardians.",
    };

    /// <summary>A recovery asks for the five words the person reads out; a change does not.</summary>
    public static bool AsksWords(this Heed act) => act != Heed.Change;
}

/// <summary>
/// A recovery of this person's own: under way, which they can say is not
/// them, or in effect. <see cref="Objected"/> is said beneath it once they did.
/// </summary>
public sealed record MyRecovery(string Fingerprint, string Line, bool Warning, string? Objected, bool CanObject)
{
    /// <summary>What a screen reader says of it.</summary>
    public override string ToString() => Line;
}

/// <summary>A change of this person's guardians under way, waiting for the guardians in office.</summary>
public sealed record OwnChange(string Fingerprint, string Line, string? Objected, bool CanObject)
{
    public override string ToString() => Line;
}

/// <summary>Someone who asked this person to be their guardian, unanswered.</summary>
public sealed record GuardRequest(string Name, string Line)
{
    public string AcceptName => $"Accept guarding {Name}";

    public override string ToString() => Line;
}

/// <summary>
/// A recovery of someone this person guards: the five words its new device
/// shows, where it stands, and what this person may do now (Agree or
/// Confirm, after the warning; Never confirm this one).
/// </summary>
public sealed record GuardedRecovery(
    string Who,
    string Fingerprint,
    string Shows,
    string State,
    string? Objected,
    Heed? Action,
    string? Caution,
    bool CanNever)
{
    public bool CanAct => Action != null;

    public string Button => Action?.Button() ?? "";

    public override string ToString() => Shows.Length == 0 ? State : $"{Shows} {State}";
}

/// <summary>A change of guardians asked for by someone this person guards.</summary>
public sealed record GuardedChange(string Who, string? Fingerprint, string Line, string? Objected, bool CanConfirm, string? Caution)
{
    public string Button => Heed.Change.Button();

    public override string ToString() => Line;
}

/// <summary>Someone this person guards, with all that is shown of them. Equal by
/// what it shows, so that a look that changed nothing leaves the page as it is.</summary>
public sealed record Guarded(
    string Name,
    string Line,
    string? Copy,
    IReadOnlyList<GuardedRecovery> Recoveries,
    string? Warning,
    IReadOnlyList<string> Never,
    IReadOnlyList<GuardedChange> Changes)
{
    public string InviteName => $"A recovery invitation for {Name}";

    public string InviteTip => $"For {Name}'s new device, if they lose all of theirs";

    public bool Equals(Guarded? other) =>
        other is not null && Name == other.Name && Line == other.Line && Copy == other.Copy && Warning == other.Warning
        && Recoveries.SequenceEqual(other.Recoveries) && Never.SequenceEqual(other.Never)
        && Changes.SequenceEqual(other.Changes);

    public override int GetHashCode() => HashCode.Combine(Name, Line, Recoveries.Count, Changes.Count);

    public override string ToString() => Line;
}

/// <summary>
/// Guardians, as the window shows them (as the GTK window does, D77-D80):
/// this person's own, a change or a recovery of theirs under way, and the
/// people they guard. Read from the service's `guardians` and `guarding`.
/// </summary>
public static class Guardians
{
    public const string None =
        "If you lose every device and your 24 words, people you trust can give you back who you are. " +
        "Ask a few of them, and once they accept, choose them as your guardians.";

    public const string Frozen =
        "Your identity is frozen: it was told two things that cannot both be true, so nothing can change it now. " +
        "Start again with a new identity, and have each of your contacts recognize it in person.";

    public const string YouObjected = "You said it is not you, so your guardians wait twice as long.";

    public const string Objecting = "Your guardians now wait twice as long. Tell them it is not you.";

    /// <summary>How long a wait is, in words: "3 days", "5 hours", "20 minutes".</summary>
    public static string Wait(long secs)
    {
        var (n, unit) = secs switch
        {
            < 60 => (Math.Max(1, secs), "second"),
            < 3600 => ((secs + 59) / 60, "minute"),
            _ when secs % 86_400 == 0 => (secs / 86_400, "day"),
            < 172_800 => ((secs + 3599) / 3600, "hour"),
            _ => ((secs + 86_399) / 86_400, "day"),
        };
        return $"{n} {unit}{(n == 1 ? "" : "s")}";
    }

    /// <summary>A wait in ms, said in whole seconds, rounded up.</summary>
    private static string WaitMs(long ms) => Wait((ms + 999) / 1000);

    /// <summary>"Bo, Cy and Di".</summary>
    public static string AndList(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "",
        1 => names[0],
        _ => $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}",
    };

    internal static long Long(JsonNode? n) => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : 0;

    internal static long? Maybe(JsonNode? n) => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : null;

    internal static bool True(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    internal static string Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    internal static string? StrOrNull(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    internal static List<string> Strings(JsonNode? n) =>
        (n as JsonArray)?.Select(Str).Where(s => s.Length > 0).ToList() ?? [];

    internal static IEnumerable<JsonNode?> Each(JsonNode? n) => (n as JsonArray) ?? [];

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
            return None;
        }
        var names = Strings(mine?["names"]);
        var who = names.Count == 0 ? $"{count} guardians" : AndList(names);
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
            said.Add($"Accepted, and can be chosen: {AndList(ready)}.");
        }
        if (asked.Count > 0)
        {
            said.Add($"Asked, with no answer yet: {AndList(asked)}.");
        }
        return string.Join(" ", said);
    }

    /// <summary>Each change of this person's guardians under way; `nowMs` by this device's clock.</summary>
    public static List<OwnChange> Changes(JsonNode? mine, long nowMs) =>
        Each(mine?["changes"]).Select(c =>
        {
            var when = Maybe(c?["waits_until_ms"]) is { } t && t > nowMs
                ? $"They can confirm it in about {WaitMs(t - nowMs)}."
                : "They can confirm it now.";
            var line = $"A change of your guardians to {AndList(Strings(c?["names"]))}, any {Long(c?["threshold"])} of them, " +
                       $"waits for your guardians: {Long(c?["confirmed"])} of the {Long(c?["needed"])} needed confirmed. " +
                       $"{when} Until then your guardians stay as they are.";
            var objected = True(c?["objected"]);
            return new OwnChange(Str(c?["fingerprint"]), line, objected ? YouObjected : null, !objected);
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
                true, objected ? YouObjected : null, !objected));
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
                        $"{WaitMs(t - now)}, after checking with {name} again.";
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
            state = $"You can confirm it in {WaitMs(t - now)}, after checking with {name} that they asked.";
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

    // ---- the same, of `guardians` and `guarding` typed ----

    private static List<string> Named(IReadOnlyList<string>? names) => names?.Where(s => s.Length > 0).ToList() ?? [];

    /// <summary>Whether this person has guardians yet.</summary>
    public static bool Chosen(Records.GuardiansReply? mine) => (mine?.Guardians ?? 0) > 0;

    public static string ChooseButton(Records.GuardiansReply? mine) => Chosen(mine) ? "Change guardians…" : "Choose guardians…";

    public static string Line(Records.GuardiansReply? mine)
    {
        var count = mine?.Guardians ?? 0;
        if (count == 0)
        {
            return None;
        }
        var names = Named(mine!.Names);
        var who = names.Count == 0 ? $"{count} guardians" : AndList(names);
        var wait = mine.DelayText;
        var t = mine.Threshold;
        if (t >= count)
        {
            var all = count == 1 ? "" : ", all of them,";
            return $"{who}{all} can give you back who you are, after {wait}.";
        }
        return $"{who}: any {t} of them can give you back who you are, after {wait}.";
    }

    public static string Ready(Records.GuardiansReply? mine)
    {
        var (asked, ready) = (Named(mine?.Asked), Named(mine?.Ready));
        var said = new List<string>();
        if (ready.Count > 0)
        {
            said.Add($"Accepted, and can be chosen: {AndList(ready)}.");
        }
        if (asked.Count > 0)
        {
            said.Add($"Asked, with no answer yet: {AndList(asked)}.");
        }
        return string.Join(" ", said);
    }

    public static List<OwnChange> Changes(Records.GuardiansReply? mine, long nowMs) =>
        (mine?.Changes ?? []).Select(c =>
        {
            var when = c.WaitsUntilMs is { } t && t > nowMs
                ? $"They can confirm it in about {WaitMs(t - nowMs)}."
                : "They can confirm it now.";
            var line = $"A change of your guardians to {AndList(Named(c.Names))}, any {c.Threshold} of them, " +
                       $"waits for your guardians: {c.Confirmed} of the {c.Needed ?? 0} needed confirmed. " +
                       $"{when} Until then your guardians stay as they are.";
            return new OwnChange(c.Fingerprint, line, c.Objected ? YouObjected : null, !c.Objected);
        }).ToList();

    public static List<MyRecovery> Mine(Records.GuardiansReply? mine)
    {
        var out_ = new List<MyRecovery>();
        foreach (var r in mine?.Recoveries ?? [])
        {
            var print = r.Fingerprint;
            if (r.InEffect)
            {
                out_.Add(new MyRecovery(print,
                    $"Your guardians gave you back who you are, on the new device that showed “{print}”.",
                    false, null, false));
                continue;
            }
            out_.Add(new MyRecovery(print,
                $"Someone asked your guardians to recover who you are, on a new device that shows “{print}”: " +
                $"{r.Endorsed} of them agreed, {r.Confirmed} confirmed. If it is not you, " +
                "say so here, and tell your guardians.",
                true, r.Objected ? YouObjected : null, !r.Objected));
        }
        return out_;
    }

    public static bool IsFrozen(Records.GuardiansReply? mine) => mine?.Frozen == true;

    public static List<GuardRequest> Asked(Records.GuardingReply? theirs) =>
        Named(theirs?.Asked).Select(name => new GuardRequest(name,
            $"{name} asked you to be their guardian. If they lose every device and their words, you and their " +
            "other guardians can give them back who they are.")).ToList();

    public static List<string> Accepted(Records.GuardingReply? theirs)
    {
        var named = Named(theirs?.NamedInChange);
        return Named(theirs?.Accepted).Concat(named).Distinct().Select(name => named.Contains(name)
            ? $"You accepted guarding {name}, and they named you in a change of their guardians, which waits for " +
              "their guardians now to confirm it."
            : $"You accepted guarding {name}. They have not chosen you yet.").ToList();
    }

    public static List<string> NoLongerNeeded(Records.GuardingReply? theirs) =>
        (theirs?.NoLongerNeeded ?? []).Select(n => n.Text).ToList();

    public static List<Guarded> Guarding(Records.GuardingReply? theirs)
    {
        var now = theirs?.NowMs ?? 0;
        var people = new List<Guarded>();
        foreach (var g in theirs?.Guarding ?? [])
        {
            var name = g.Name.Length == 0 ? "?" : g.Name;
            var line = $"{name}: one of {g.Guardians} guardians, any {g.Threshold} of them after {g.DelayText}.";
            var copy = g.AccountCopy
                ? $"You hold a sealed copy of {name}'s account, which you cannot read, to give back if they recover."
                : null;
            var recoveries = g.Recoveries.Select(r => Recovery(name, g.Threshold, r, now)).ToList();
            var never = Named(g.Never).Select(fp => $"You said never to confirm the recovery “{fp}”.").ToList();
            var changes = g.Changes.Where(c => c.InEffect != true).Select(c => Change(name, c, now)).ToList();
            people.Add(new Guarded(name, line, copy, recoveries, g.Warning, never, changes));
        }
        return people;
    }

    private static GuardedRecovery Recovery(string name, long threshold, Records.Recovery r, long now)
    {
        var print = r.Fingerprint;
        if (r.InEffect)
        {
            return new GuardedRecovery(name, print, "", $"{name} is back, on their new device.", null, null, r.Caution, false);
        }
        var endorsed = r.Endorsed;
        var from = r.ConfirmFromMs;
        string state;
        Heed? act = null;
        if (r.KeepsKeys == true)
        {
            state = $"Someone asked to recover {name} keeping some of their old devices. Guardians never agree to " +
                    "that: someone else may be trying to take their identity.";
        }
        else if (r.ConfirmedByMe == true)
        {
            state = $"{name} is recovering on a new device. You confirmed; {r.Confirmed} of the {threshold} needed have.";
        }
        else if (r.EndorsedByMe == true && r.Pending == true)
        {
            if (from is { } t && t > now)
            {
                state = $"{name} is recovering on a new device, and enough of their guardians agreed. You can confirm in " +
                        $"{WaitMs(t - now)}, after checking with {name} again.";
            }
            else
            {
                state = $"{name} is recovering on a new device, and the wait is over. Confirm it only if it is still " +
                        "them: check with them again.";
                act = Heed.Confirm;
            }
        }
        else if (r.EndorsedByMe == true)
        {
            state = $"{name} is recovering on a new device. You agreed; {endorsed} of the {threshold} needed have.";
        }
        else
        {
            state = $"{name} is recovering on a new device: {endorsed} of the {threshold} needed agreed. Agree only once " +
                    $"{name} has read you, themselves, the five words their new device shows.";
            act = Heed.Endorse;
        }
        var objected = r.Objected
            ? $"One of {name}'s own devices said it is not them, so the wait is twice as long."
            : null;
        return new GuardedRecovery(name, print, $"The new device shows “{print}”.", state, objected, act, r.Caution, true);
    }

    private static GuardedChange Change(string name, Records.GuardianChange c, long now)
    {
        var what = $"{name} asked to change their guardians: {c.Guardians} guardians, any {c.Threshold} " +
                   $"of them after {c.DelayText}.";
        string state;
        var can = false;
        if (c.ConfirmedByMe == true)
        {
            state = $"You confirmed; {c.Confirmed} have.";
        }
        else if (c.ConfirmFromMs is { } t && t > now)
        {
            state = $"You can confirm it in {WaitMs(t - now)}, after checking with {name} that they asked.";
        }
        else
        {
            state = $"Confirm it once {name} tells you they asked for it.";
            can = true;
        }
        var objected = c.Objected
            ? $"One of {name}'s own devices objected, so the wait is twice as long."
            : null;
        return new GuardedChange(name, c.Fingerprint, $"{what} {state}", objected, can, c.Caution);
    }

    public static long? NextWait(Records.GuardingReply? theirs)
    {
        var now = theirs?.NowMs ?? 0;
        var ends = (theirs?.Guarding ?? [])
            .SelectMany(g => g.Recoveries.Select(r => r.ConfirmFromMs).Concat(g.Changes.Select(c => c.ConfirmFromMs)))
            .Where(t => t > now)
            .Select(t => t!.Value - now)
            .ToList();
        return ends.Count == 0 ? null : ends.Min();
    }

    public static string SetSaid(Records.GuardiansSetReply? reply) => reply?.Pending == true
        ? "Your guardians are asked to confirm the change."
        : "Your guardians are chosen.";

    public static Choosing ChoosingAs(Records.GuardiansReply? mine) => Chosen(mine)
        ? new Choosing("Change guardians",
            "Choose who your guardians should be, from those who accepted. Your guardians now confirm the change, after " +
            $"{mine!.DelayText}; until then they stay your guardians. Someone you name again accepts again first.",
            false, "Ask them to confirm")
        : new Choosing("Choose guardians",
            "People you trust who accepted being your guardian. Nobody is told who the others are. More than half of " +
            "them must agree before anyone can take your place, and only after a wait you choose.",
            true, "Choose them");

    public static string ChooseNote(string name, Records.GuardiansReply? mine) =>
        Named(mine?.Ready).Contains(name) ? "accepted"
        : Named(mine?.Asked).Contains(name) ? "asked, no answer yet"
        : Named(mine?.Names).Contains(name) ? "your guardian now: kept, they accept again"
        : "not asked yet";

    public static string AskState(string name, Records.GuardiansReply? mine) =>
        Named(mine?.Ready).Contains(name) ? "Accepted"
        : Named(mine?.Asked).Contains(name) ? "Asked"
        : "Ask";

    /// <summary>The words of a fingerprint as typed: letters only, any separator.</summary>
    public static int TypedWords(string text) =>
        new string(text.Select(c => char.IsLetter(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>Whether the warning's button goes on: "I understand" ticked, and for a recovery five words typed.</summary>
    public static bool CanGo(Heed act, bool understood, string typed) =>
        understood && (!act.AsksWords() || TypedWords(typed) == 5);

    /// <summary>The least that may be asked to agree: more than half of those chosen.</summary>
    public static int Least(int chosen) => Math.Min(chosen / 2 + 1, Math.Max(chosen, 1));

    /// <summary>The waits offered, in days.</summary>
    public static readonly int[] Days = [1, 3, 7, 30];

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

    /// <summary>How the choosing dialog reads: choosing the first guardians, or changing them.</summary>
    public sealed record Choosing(string Heading, string Why, bool AsksWords, string Button);

    public static Choosing ChoosingAs(JsonNode? mine) => Chosen(mine)
        ? new Choosing("Change guardians",
            "Choose who your guardians should be, from those who accepted. Your guardians now confirm the change, after " +
            $"{Str(mine?["delay_text"])}; until then they stay your guardians. Someone you name again accepts again first.",
            false, "Ask them to confirm")
        : new Choosing("Choose guardians",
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

    public const string AskWhy =
        "Someone you trust, who would know it is really you. They are asked on their own device; once they accept, " +
        "you can choose them. Nobody is told who your other guardians are.";

    public const string AddSomeoneFirst = "Guardians are people you trust. Invite someone first.";

    /// <summary>The words with a guardian's recovery invitation.</summary>
    public static string InvitationSays(string name) =>
        $"Send {name} this invitation, or show it to them. On their new device they choose “I lost my devices, and my " +
        "guardians can help” and paste it. Their device then shows five words, which they read to you themselves " +
        "before you agree.";

    public static string NeverAsks(string name) => $"Never confirm this recovery of {name}?";

    public static string NeverSays(string name, string print) =>
        $"Do this when {name} tells you this one is not theirs, or that they lost that new device and started over. " +
        $"All your devices keep to it, and it cannot be undone. Its five words: “{print}”.";

    public const string WhomSays =
        "This is the new device of someone you guard, here with you. Choose who they are. Their device then shows " +
        "five words for them to read to you.";

    public const string RecoveryOf =
        "That is the new device of someone you guard. Their recovery is under People you guard, on Your devices.";

    public static string RecoveryFor(string name) =>
        $"That is {name}'s new device. Their recovery is under People you guard, on Your devices.";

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
    public static string Recovered(string name, JsonNode? contact) => Recovered(name, StrOrNull(contact?["recovered"]),
        Maybe(contact?["recovered_seen"]), True(contact?["recovered_new_guardians"]), Maybe(contact?["recovered_delay"]));

    /// <summary>The same, of a contact as `contacts` lists them, typed.</summary>
    public static string RecoveredOf(string name, Records.Contact? contact) => Recovered(name, contact?.Recovered,
        contact?.RecoveredSeen, contact?.RecoveredNewGuardians == true, contact?.RecoveredDelay);

    private static string Recovered(string name, string? recovered, long? seen, bool isNew, long? wait)
    {
        if (recovered is not { } r)
        {
            return "";
        }
        if (seen == null && !isNew)
        {
            return $"{name} {r}";
        }
        // The guardians' wait, from its own field (`recovered_delay`, in
        // seconds); the text is not read for it.
        var delay = wait is { } secs ? $", after {Wait(secs)}" : "";
        return isNew
            ? $"{name} was recovered by guardians{delay}. These guardians were new to this device when the recovery " +
              $"came. Check with {name} another way."
            : $"{name} was recovered by guardians they had chosen by " +
              $"{DateTimeOffset.FromUnixTimeMilliseconds(seen!.Value).ToLocalTime():d MMMM yyyy}{delay}. " +
              "If in doubt, check with them in person.";
    }
}
