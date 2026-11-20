using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>A recovery of this person's under way, which they can say is not them.</summary>
public sealed record MyRecovery(string Fingerprint, string Line, bool CanObject)
{
    /// <summary>What a screen reader says of it.</summary>
    public override string ToString() => Line;
}

/// <summary>
/// A recovery of someone this person guards: what it stands at, and what
/// this person can do now (Agree, Confirm, or nothing; with its command).
/// </summary>
public sealed record GuardedRecovery(string Who, string Line, string? Action, string? Command)
{
    public bool CanAct => Action != null;

    public override string ToString() => Line;
}

/// <summary>Someone this person guards. Equal by what it shows, so that a look
/// that changed nothing leaves the page (and a code half typed) as it is.</summary>
public sealed record Guarded(string Name, string Line, IReadOnlyList<GuardedRecovery> Recoveries)
{
    public bool Equals(Guarded? other) =>
        other is not null && Name == other.Name && Line == other.Line && Recoveries.SequenceEqual(other.Recoveries);

    public override int GetHashCode() => HashCode.Combine(Name, Line, Recoveries.Count);

    public override string ToString() => Line;
}

/// <summary>
/// Guardians, as the window shows them (as the GTK window does): this
/// person's own, a recovery of theirs under way, and the people they guard.
/// Read from the service's `guardians` and `guarding` replies.
/// </summary>
public static class Guardians
{
    public const string None =
        "If you lose every device and your 24 words, people you trust can give you back who you are. " +
        "Choose a few of them as guardians.";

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

    /// <summary>"Bo, Cy and Di".</summary>
    public static string AndList(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "",
        1 => names[0],
        _ => $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}",
    };

    private static long Long(JsonNode? n) => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : 0;

    private static bool True(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    private static string Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    /// <summary>Whether this person has guardians yet.</summary>
    public static bool Chosen(JsonNode? mine) => Long(mine?["guardians"]) > 0;

    /// <summary>What the page says of this person's guardians.</summary>
    public static string Line(JsonNode? mine)
    {
        var count = Long(mine?["guardians"]);
        if (count == 0)
        {
            return None;
        }
        var names = (mine?["names"] as JsonArray)?.Select(Str).Where(s => s.Length > 0).ToList() ?? [];
        var who = names.Count == 0 ? $"{count} guardians" : AndList(names);
        var wait = Wait(Long(mine?["delay"]));
        var t = Long(mine?["threshold"]);
        if (t >= count)
        {
            var all = count == 1 ? "" : ", all of them,";
            return $"{who}{all} can give you back who you are, after {wait}.";
        }
        return $"{who}: any {t} of them can give you back who you are, after {wait}.";
    }

    /// <summary>Recoveries of this person's that are under way, not yet in effect.</summary>
    public static List<MyRecovery> Mine(JsonNode? mine) =>
        ((mine?["recoveries"] as JsonArray) ?? [])
            .Where(r => !True(r?["in_effect"]))
            .Select(r => new MyRecovery(
                Str(r?["fingerprint"]),
                $"Someone is recovering who you are ({Str(r?["fingerprint"])}): {Long(r?["endorsed"])} of your " +
                "guardians have agreed. If it is not you, object, and it waits twice as long.",
                !True(r?["objected"])))
            .ToList();

    /// <summary>The people this person guards, from `guarding`.</summary>
    public static List<Guarded> Guarding(JsonNode? reply)
    {
        var now = Long(reply?["now_ms"]);
        var people = new List<Guarded>();
        foreach (var g in (reply?["guarding"] as JsonArray) ?? [])
        {
            var name = Str(g?["name"]);
            if (name.Length == 0)
            {
                name = "?";
            }
            var threshold = Long(g?["threshold"]);
            var line = $"{name}: one of {Long(g?["guardians"])} guardians, any {threshold} after {Wait(Long(g?["delay"]))}";
            var recoveries = new List<GuardedRecovery>();
            foreach (var r in (g?["recoveries"] as JsonArray) ?? [])
            {
                if (True(r?["in_effect"]))
                {
                    continue;
                }
                var endorsed = True(r?["endorsed_by_me"]);
                var confirmed = True(r?["confirmed_by_me"]);
                var pending = True(r?["pending"]);
                long? from = r?["confirm_from_ms"] is JsonValue v && v.TryGetValue<long>(out var t) ? t : null;
                var waitOver = from is not { } f || f <= now;
                string state;
                if (confirmed)
                {
                    state = "You have confirmed it.";
                }
                else if (endorsed && pending)
                {
                    state = waitOver
                        ? "You agreed, and the wait is over: confirm it if it is still them."
                        : $"You agreed. You can confirm it in {Wait((from!.Value - now) / 1000)}.";
                }
                else if (endorsed)
                {
                    state = "You agreed; waiting for more of their guardians.";
                }
                else
                {
                    state = "Agree only if they told you this code themselves, face to face or by voice.";
                }
                var (action, cmd) = !endorsed
                    ? ("Agree", "guarding-endorse")
                    : !confirmed && pending && waitOver ? ("Confirm", "guarding-confirm") : ((string?)null, (string?)null);
                recoveries.Add(new GuardedRecovery(name,
                    $"{name} is recovering on a new device ({Long(r?["endorsed"])} of {threshold} guardians agreed). {state}",
                    action, cmd));
            }
            people.Add(new Guarded(name, line, recoveries));
        }
        return people;
    }

    /// <summary>The least that may be asked to agree: more than half of those chosen.</summary>
    public static int Least(int chosen) => Math.Min(chosen / 2 + 1, Math.Max(chosen, 1));

    /// <summary>The waits offered, in days.</summary>
    public static readonly int[] Days = [1, 3, 7, 30];

    /// <summary>The request choosing guardians.</summary>
    public static JsonObject Set(IEnumerable<string> who, int threshold, int days, string words) =>
        Request.Make("guardians-set",
            ("who", new JsonArray(who.Select(n => (JsonNode?)JsonValue.Create(n)).ToArray())),
            ("threshold", threshold),
            ("delay", (long)days * 86_400),
            ("words", words.Trim()));

    /// <summary>A code as read out: trimmed, in capitals.</summary>
    public static string Code(string typed) => typed.Trim().ToUpperInvariant();
}
