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
    internal static string WaitMs(long ms) => Wait((ms + 999) / 1000);

    /// <summary>"Bo, Cy and Di".</summary>
    public static string AndList(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "",
        1 => names[0],
        _ => $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}",
    };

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

    /// <summary>How the choosing dialog reads: choosing the first guardians, or changing them.</summary>
    public sealed record Choosing(string Heading, string Why, bool AsksWords, string Button);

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

    /// <summary>The same, of a contact as `contacts` lists them, typed.</summary>
    public static string RecoveredOf(string name, Records.Contact? contact) => Recovered(name, contact?.Recovered,
        contact?.RecoveredSeen, contact?.RecoveredNewGuardians == true, contact?.RecoveredDelay);

    internal static string Recovered(string name, string? recovered, long? seen, bool isNew, long? wait)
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
