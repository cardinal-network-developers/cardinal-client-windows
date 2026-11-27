using System.Text.Json.Nodes;
using static Cardinal.Core.Guardians;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>One step of a recovery on the new device: done or not, in words.</summary>
public sealed record RecoveryStep(bool Done, string Words)
{
    public string Mark => Done ? "✓" : "○";

    public override string ToString() => Done ? $"Done: {Words}" : Words;
}

/// <summary>A device the account remembers, to pair again after a recovery.</summary>
public sealed record PairAgain(string Name, string Key)
{
    public override string ToString() => $"{Name}, {Key}";
}

/// <summary>
/// A group change another of the person's old devices made and one
/// confirmed before the loss, which stands after the recovery (D84): what
/// it changed, who and on which device, and what Undo does, in the
/// service's words (`kept_changes`). `To`, the group it moved to, names it
/// to `recover-undo` and `recover-kept-seen`; `Undone`, the group an undo
/// made, once one did.
/// </summary>
public sealed record KeptChange(string Name, Id To, string Undo, bool CanUndo, Id? Undone, GroupChange? Change)
{
    /// <summary>"Your phone removed Cy from Garden club, on 3 November.", as a move awaiting an OK is said.</summary>
    public string What
    {
        get
        {
            var c = Change;
            var device = c?.Device is { } d ? $"your {d}" : "another of your old devices";
            var who = c?.By is null or "You" ? device : $"{c.By}, on {device},";
            who = char.ToUpperInvariant(who[0]) + who[1..];
            var what = c is { What.Length: > 0 } ? $"moved {Name} on: {c.What}" : $"moved {Name} on";
            var when = c?.At is { } at ? $", on {DateTimeOffset.FromUnixTimeMilliseconds(at).ToLocalTime():d MMMM}" : "";
            return $"{who} {what}{when}.";
        }
    }

    /// <summary>Undo is offered where it can put it right and has not yet.</summary>
    public bool Undoable => CanUndo && Undone == null;

    /// <summary>Said once undone, in place of the button.</summary>
    public string UndoneLine => Undone == null ? "" : $"Undone: {Name} moved on again.";

    public override string ToString() => What;
}

/// <summary>
/// Recovery on a new device, from the welcome page (D77-D80), as the GTK
/// window shows it: a guardian's invitation starts it, or one made here for a
/// guardian who is there; the five words to read out and how far it has
/// come, from `recover`; when the devices were lost; Finish; the new words;
/// and the devices to pair again.
/// </summary>
public static class Recovery
{
    public const string Lost = "I lost my devices, and my guardians can help";

    public const string AskingHow =
        "Ask one of your guardians for a recovery invitation. They make it in Cardinal, under People you guard, and " +
        "send it to you or show it to you. Paste or type it here.";

    public const string Here = "A guardian is here with me…";

    public const string HereTip = "Invite a guardian beside you from this device";

    public const string ReadHow =
        "Out loud, face to face or by voice, so they know it is you. Each of them types these five words before " +
        "agreeing, and again before confirming, after the wait you chose.";

    public const string LostHow =
        "What they wrote before then is kept. Anything written with them after that is set aside, since someone else " +
        "may have them now.";

    public const string AnotherHow =
        "Paste another guardian's recovery invitation, or, if they are here with you, make one for them to take up " +
        "in Cardinal.";

    public const string InviteHere = "Invite a guardian who is here…";

    public const string HereSays =
        "They take it up in Cardinal, under New chat, Use an invitation, or by scanning it, and choose whom it is for. Only someone " +
        "who guards you can use it; anyone else's device tells them so, and sends nothing back.";

    public const string BackSays =
        "Your old 24 words no longer work. These are the only way back in if you lose all your devices again. They " +
        "will not be shown again.";

    public const string PairHow =
        "The recovery kept none of your old devices, always-on ones included, since nobody could tell which of them " +
        "someone else might hold. Pair each one you still have again, as a new device, from Your devices. Forget any " +
        "that was lost.";

    public const string Reaching = "Reaching your guardian's device…";

    public const string AnotherHasIt = "That guardian has your recovery too.";

    public const string NoAccountYet =
        "It comes back once a guardian who holds it and this device are in touch, so waiting a little may be enough. " +
        "Going on without it starts you with an empty account, for good: no contacts, conversations or settings " +
        "come back.";

    /// <summary>When the person says they lost their devices, as offered (`recover-finish`, `lost_at`).</summary>
    public static readonly string[] LostWhen =
    [
        "I am not sure, or more than a week ago",
        "Within the last hour",
        "Earlier today",
        "Yesterday",
        "In the last week",
    ];

    /// <summary>
    /// The moment, in ms, the choice made of <see cref="LostWhen"/> stands for,
    /// as of `now` on this computer: the start of the hour or day, so that
    /// nothing after the loss is kept. Null for not sure.
    /// </summary>
    public static long? LostAt(int choice, DateTimeOffset now)
    {
        DateTimeOffset Midnight(DateTimeOffset d) => new(d.Year, d.Month, d.Day, 0, 0, 0, d.Offset);
        DateTimeOffset? at = choice switch
        {
            1 => now.AddHours(-1),
            2 => Midnight(now),
            3 => Midnight(now.AddDays(-1)),
            4 => Midnight(now.AddDays(-7)),
            _ => null,
        };
        return at?.ToUnixTimeSeconds() * 1000;
    }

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

    /// <summary>Above the kept group changes after a recovery (D84), as the spec words it.</summary>
    public const string KeptHeading =
        "These changes were confirmed by your old devices before you lost them. Undo any you don't recognise.";

    /// <summary>The group changes kept after the recovery that the person has not dismissed (`kept_changes`).</summary>
    public static List<KeptChange> Kept(JsonNode? v) =>
        Each(v?["kept_changes"]).Where(k => Str(k?["to"]).Length > 0).Select(k => new KeptChange(
            StrOrNull(k?["name"]) is { Length: > 0 } n ? n : "A group",
            Interface.IdIn(Str(k?["to"])),
            Str(k?["undo"]),
            True(k?["can_undo"]),
            StrOrNull(k?["undone"]) is { Length: > 0 } u ? Interface.IdIn(u) : null,
            GroupChange.From(k))).ToList();

    // ---- the same, of `recover` and `recover-finish` typed ----

    public static List<RecoveryStep> Steps(Records.RecoverReply? v)
    {
        var (met, threshold) = (v?.Guardians ?? 0, v?.Threshold ?? 0);
        var inEffect = v?.InEffect == true;
        var asked = v?.Asked == true;
        string Of(long n) => threshold == 0 ? $"{n}" : $"{n} of the {threshold} needed";
        var held = (v?.Held ?? 0) > 0;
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
            new(threshold > 0 && (v?.Endorsed ?? 0) >= threshold, $"Agreed: {Of(v?.Endorsed ?? 0)}."),
            new(inEffect, $"Confirmed, after the wait: {Of(v?.Confirmed ?? 0)}."),
            new(inEffect, inEffect
                ? "In effect: you are you again, once you finish."
                : "In effect once enough of them confirm."),
            new(held, held
                ? "Your guardians gave back what they hold of yours, your account among it."
                : "Your account comes back once a guardian who holds it and this device are in touch."),
        ];
    }

    public static bool Finishing(Records.RecoverReply? v) => v?.InEffect == true;

    public static bool AsksWhenLost(Records.RecoverReply? v) => v?.LostDevices?.Count > 0;

    public static bool Held(Records.RecoverReply? v) => (v?.Held ?? 0) > 0;

    /// <summary>The new words, of the finish or of `recover` once finished.</summary>
    public static List<string> NewWords(string? words) =>
        (words ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select((w, i) => $"{i + 1}. {w}").ToList();

    public static List<PairAgain> ToPairAgain(IReadOnlyList<Records.PairAgain>? pair) => (pair ?? []).Select(p => new PairAgain(
        p.Name ?? "A device whose name is not remembered", new Id(p.Key).Hex)).ToList();

    public static List<string> SetAside(IReadOnlyList<Records.LostDevice>? lost) =>
        (lost ?? []).Where(l => (l.SetAside ?? 0) > 0).Select(l =>
        {
            var name = l.Name ?? $"the device {new Id(l.Key)}";
            return $"{l.SetAside} things written with {name} are set aside, not kept, since they may not be yours.";
        }).ToList();

    public static List<KeptChange> Kept(IReadOnlyList<Records.KeptChange>? kept) =>
        (kept ?? []).Where(k => k.To.Length > 0).Select(k => new KeptChange(
            k.Name is { Length: > 0 } n ? n : "A group",
            new Id(k.To),
            k.Undo,
            k.CanUndo,
            k.Undone is { Length: > 0 } u ? new Id(u) : null,
            GroupChange.From(k))).ToList();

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
