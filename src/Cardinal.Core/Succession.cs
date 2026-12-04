using static Cardinal.Core.Guardians;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// What one move of a group changed, as the service names those it
/// concerns (`moved`, `did_not_stand_changes`): who was taken out, and whose
/// role changed. `By` and `At` only for `moved` and `to_confirm`: who moved
/// it, by their clock, and `Device`, which of this person's own devices did,
/// where one did; `Group` the group it left, and `To` the one it moved to.
/// </summary>
public sealed record GroupChange(IReadOnlyList<string> TakenOut, IReadOnlyList<(string Name, string From, string To)> Roles,
    string? By = null, long? At = null, Id? Group = null, string? Device = null, Id? To = null)
{

    /// <summary>The same, typed.</summary>
    public static GroupChange? From(Records.GroupChange? c) => c == null ? null : new GroupChange(
        c.TakenOut.Where(t => t.Length > 0).ToList(),
        c.Roles.Select(r => (r.Name, r.From, r.To)).ToList(),
        c.By, c.At, Id.Of(c.Group), c.Device is { Length: > 0 } d ? d : null, Id.Of(c.To));

    /// <summary>What a kept change after a recovery changed (`kept_changes`), typed, as by name it was read as a move.</summary>
    public static GroupChange From(Records.KeptChange k) => new(
        k.TakenOut.Where(t => t.Length > 0).ToList(),
        k.Roles.Select(r => (r.Name, r.From, r.To)).ToList(),
        k.By, k.At, new Id(k.Group), k.Device is { Length: > 0 } d ? d : null, new Id(k.To));

    /// <summary>"Bo was taken out, and Cy is now a reader": what it changed, or nothing.</summary>
    public string What
    {
        get
        {
            var parts = new List<string>();
            if (TakenOut.Count > 0)
            {
                parts.Add($"{AndList(TakenOut)} {(TakenOut.Count == 1 ? "was" : "were")} taken out");
            }
            parts.AddRange(Roles.Select(r => r.Name == "You"
                ? $"you are now {Succession.ARole(r.To)}"
                : $"{r.Name} is now {Succession.ARole(r.To)}"));
            return AndList(parts);
        }
    }

    public bool Equals(GroupChange? o) => o is not null && TakenOut.SequenceEqual(o.TakenOut)
        && Roles.SequenceEqual(o.Roles) && By == o.By && At == o.At && Group == o.Group && Device == o.Device && To == o.To;

    public override int GetHashCode() => HashCode.Combine(TakenOut.Count, Roles.Count, By, At, Group, Device);
}

/// <summary>
/// Groups that move on (`spaces.md#members-and-roles`), as the window says
/// them, after the GTK window: taking someone out and changing a role, each
/// asked first; and, quietly under a group's name, that it moved on and who
/// did it, that it ended here (or waits for an update, D112), what a
/// successor did not carry with Send again (D106), what cannot be sent
/// again, and the person's changes that did not stand.
/// </summary>
public static class Succession
{
    /// <summary>Sends again what a successor did not carry (`group-post-again`), as new, written now.</summary>
    public const string PostAgain = "Send again";

    /// <summary>A group that moved on to one this version cannot follow, in the list (D112).</summary>
    public const string NeedsUpdateHeader = "Update Cardinal to follow it";

    /// <summary>
    /// Whether the group moved on to one this software cannot check (D112):
    /// the service says "Update to follow Garden club", and it is closed here
    /// until Cardinal is updated, not ended.
    /// </summary>
    public static bool NeedsUpdate(string? ended) => ended?.Trim().StartsWith("Update to ", StringComparison.Ordinal) == true;

    public const string TakeOut = "Take out";

    public const string Change = "Change";

    public const string LowerRoleSays =
        "A lower role moves the group on, as taking someone out does: everyone's devices follow by themselves, " +
        "and the group carries on as it was.";

    /// <summary>The roles in a group, as the service names them, with what each is called and may do.</summary>
    public static readonly (string Role, string Called, string What)[] Roles =
    [
        ("reader", "Reader", "Can read, and cannot write"),
        ("member", "Member", "Can read and write"),
        ("admin", "Admin", "Can also add people and rename the group"),
    ];

    /// <summary>What a role is called, from the service's name for it.</summary>
    public static string RoleName(string role) => role switch
    {
        "owner" => "Owner",
        "admin" => "Admin",
        "reader" => "Reader",
        "taken out" => "Taken out",
        _ => "Member",
    };

    public static string ARole(string role) => role switch
    {
        "admin" => "an admin",
        "owner" => "the owner",
        _ => $"a {RoleName(role).ToLowerInvariant()}",
    };

    private static int Rank(string r) => r switch
    {
        "owner" => 3,
        "admin" => 2,
        "reader" => 0,
        _ => 1,
    };

    /// <summary>
    /// The roles this person may give a member, from this person's role and
    /// theirs: the owner any, an admin only a higher one than they have; the
    /// owner's own, nobody. Empty: there is nothing to change.
    /// </summary>
    public static List<string> RolesOffered(string mine, string theirs)
    {
        if (theirs is "owner" or "taken out")
        {
            return [];
        }
        var offered = mine switch
        {
            "owner" => Roles.Select(r => r.Role).ToList(),
            "admin" => Roles.Select(r => r.Role).Where(r => Rank(r) > Rank(theirs)).ToList(),
            _ => [],
        };
        return offered.All(r => r == theirs) ? [] : offered;
    }

    /// <summary>Whether this person may take someone out: its owner alone, and not themselves, nor the owner.</summary>
    public static bool MayTakeOut(string mine, string theirs, bool them) =>
        mine == "owner" && theirs is not ("owner" or "taken out") && !them;

    public static string TakeOutTitle(string who, string group) => $"Take {who} out of {group}?";

    public static string TakeOutSays(string who, string group) =>
        $"{group} carries on without {who}, for everyone else. {who} keeps what they already have from it, and will " +
        "not see anything new. They are told the group ended for them. " + CallGroups.ReplacesLine(group);

    public static string TakenOutLine(string who, string group) => $"{who} is out of {group}. It carries on without them.";

    public static string RoleTitle(string who, string group) => $"{who}'s role in {group}";

    public static string RoleAsks(string who, string group) => $"What may {who} do in {group}?";

    public static string RoleChangedLine(string who, string role, string group) => $"{who} is now {ARole(role)} in {group}.";

    /// <summary>In place of the field, for a reader.</summary>
    public static string ReaderLine(string group) => $"You can read {group}, and not write in it.";

    /// <summary>Beneath the members: who was taken out, by the name the others saw.</summary>
    public static string TakenOutOf(IReadOnlyList<string> names) => $"Taken out: {string.Join(", ", names)}";

    private static string Things(long n) => n == 1 ? "1 thing" : $"{n} things";

    /// <summary>That a group moved on: who did it, when, and what it changed, as `moved` says.</summary>
    public static string MovedLine(Group g)
    {
        if (g.Moved is { } m)
        {
            var who = m.By is null or "You" ? "you" : m.By;
            var when = m.At is { } at ? $"On {Words.Moment(at):d MMMM}, " : "";
            var said = $"{when}{who} moved {g.Name} on";
            said = char.ToUpperInvariant(said[0]) + said[1..];
            var what = m.What;
            return what.Length > 0
                ? $"{said}: {what}. It carries on here with what it had."
                : $"{said}. It carries on here with what it had.";
        }
        // A service that says only that it did, not who changed what.
        return $"{g.Name} moved on: its owner took someone out of it, or changed what someone may do there. " +
               "It carries on here with what it had.";
    }

    /// <summary>
    /// That another of this person's devices moved a group on, asking for
    /// their OK: every move awaiting it (`to_confirm`), each with who made it,
    /// on which device, and what it changed, "Your phone removed Cy from
    /// Garden club. OK?"
    /// </summary>
    public static string ConfirmLine(Group g) =>
        string.Join(" ", g.ToConfirm.Select(m => MoveSaid(g.Name, m))) + " OK?";

    /// <summary>One move awaiting the person's OK: "Your phone removed Cy from Garden club."</summary>
    private static string MoveSaid(string group, GroupChange m)
    {
        var device = m.Device is { } d ? $"your {d}" : "another of your devices";
        var who = m.By is null or "You" ? device : $"{m.By}, on {device},";
        who = char.ToUpperInvariant(who[0]) + who[1..];
        var parts = new List<string>();
        if (m.TakenOut.Count > 0)
        {
            parts.Add($"removed {AndList(m.TakenOut)} from {group}");
        }
        // The group is named once: where nobody was removed, after the first role.
        foreach (var r in m.Roles)
        {
            var whom = r.Name == "You" ? "you" : r.Name;
            parts.Add($"made {whom} {ARole(r.To)}{(parts.Count == 0 ? $" in {group}" : "")}");
        }
        var did = parts.Count > 0 ? AndList(parts) : $"moved {group} on";
        return $"{who} {did}.";
    }

    /// <summary>Whether the line that it moved on asks for the person's OK to another of their devices' moves.</summary>
    public static bool AsksToConfirm(Group g) => g.Open && g.ToConfirm.Count > 0;

    /// <summary>Whether the line that it moved on is shown: `moved` while it lasts, or `was` from a service that has no `moved`.</summary>
    public static bool ShowsMoved(Group g) => g.Open && (g.Moved != null || (g.Was != null && !g.SaysMoved));

    /// <summary>
    /// Why a group ended here, and that it stays to read; or, for one this
    /// version cannot follow (D112), the service's sentence as it is, since
    /// updating is what brings it back.
    /// </summary>
    public static string EndedLine(Group g)
    {
        var why = g.Ended!.Trim().TrimEnd('.');
        return NeedsUpdate(why)
            ? $"{why}. Until then, what was written here stays, to read, and nothing new can be written here."
            : $"{g.Name} has ended: {why}. What was written here until then stays, to read. Nothing new can be written here.";
    }

    /// <summary>
    /// What this person wrote on this device that the group's owner did not
    /// carry when it moved on (D106): nothing is sent again on its own, so
    /// the person may send it again, as new, or leave it.
    /// </summary>
    public static string HeldBackLine(Group g)
    {
        var (was, it) = g.HeldBack == 1 ? ("was", "it") : ("were", "them");
        return $"{Things(g.HeldBack)} you wrote {was} not carried into {g.Name}. Send {it} again, and everyone in it " +
               $"will see {it}.";
    }

    /// <summary>What was not carried, which this person's role there no longer lets them send again.</summary>
    public static string NotPostedLine(Group g)
    {
        var (was, it) = g.NotPosted == 1 ? ("was", "it") : ("were", "them");
        return $"{Things(g.NotPosted)} you wrote {was} not carried into {g.Name}, and your role there no longer lets " +
               $"you send {it} again.";
    }

    /// <summary>The person's changes that did not take, each with what it would have done where the service says.</summary>
    public static List<string> DidNotStandLines(Group g)
    {
        if (g.DidNotStandChanges.Count > 0)
        {
            return g.DidNotStandChanges.Select(c => c.What.Length > 0
                ? $"A change you made to who is in {g.Name} did not take ({c.What}): another change was made at the " +
                  "same time, and that one stands. Look at who is in it now, and make it again if you still want to."
                : $"A change you made to who is in {g.Name} did not take: another change was made at the same time, " +
                  "and that one stands. Look at who is in it now, and make it again if you still want to.").ToList();
        }
        var n = g.DidNotStand.Count;
        if (n == 0)
        {
            return [];
        }
        var (what, it) = n == 1 ? ("A change you made", "it") : ($"{n} changes you made", "them");
        return [$"{what} to who is in {g.Name} did not take: another change was made at the same time, and that one " +
                $"stands. Look at who is in it now, and make {it} again if you still want to."];
    }

    /// <summary>
    /// The quiet lines under a group's name, in order, for this person in
    /// their role there: (words, what its button does, if any).
    /// </summary>
    public static List<GroupNote> Notes(Group g, string myRole)
    {
        var notes = new List<GroupNote>();
        if (g.Ended != null)
        {
            notes.Add(new GroupNote(EndedLine(g)));
        }
        // Its owner moved it on, and needs no note of that from a service
        // that says only that it did.
        if (AsksToConfirm(g))
        {
            // The moves shown, by the groups they left and, beside each, the
            // group it moved to: only these are confirmed.
            var shown = g.ToConfirm.Where(m => m.Group != null).ToList();
            notes.Add(new GroupNote(ConfirmLine(g), NoteAct.Confirm)
            {
                Moves = shown.Select(m => m.Group!.Value).ToList(),
                MovesTo = shown.All(m => m.To is { Length: > 0 }) ? shown.Select(m => m.To!.Value).ToList() : [],
            });
        }
        else if (ShowsMoved(g) && (g.Moved != null || myRole != "owner"))
        {
            notes.Add(new GroupNote(MovedLine(g), g.Moved != null ? NoteAct.Seen : NoteAct.None));
        }
        notes.AddRange(DidNotStandLines(g).Select(l => new GroupNote(l)));
        if (g.NotPosted > 0 && g.Open)
        {
            notes.Add(new GroupNote(NotPostedLine(g)));
        }
        if (g.HeldBack > 0 && g.Open)
        {
            notes.Add(new GroupNote(HeldBackLine(g), NoteAct.PostAgain));
        }
        return notes;
    }

    /// <summary>
    /// The id under which a group is listed now, where `id` is its old one,
    /// that it moved on from and is no longer listed; null where it is listed
    /// as it is, or gone.
    /// </summary>
    public static Id? MovedTo(IEnumerable<Group> groups, Id id)
    {
        var list = groups.ToList();
        return list.Any(g => g.Id == id) ? null : list.FirstOrDefault(g => g.Was == id)?.Id;
    }
}

public enum NoteAct
{
    None,
    PostAgain,
    Seen,
    Confirm,
}

/// <summary>A quiet line under a group's name, and what its button does.</summary>
public sealed record GroupNote(string Words, NoteAct Act = NoteAct.None)
{
    /// <summary>For Confirm: the moves shown, by the earlier groups they left (`moves`).</summary>
    public IReadOnlyList<Id> Moves { get; init; } = [];

    /// <summary>
    /// For Confirm: the group each of those moved to, beside it (`to`), so
    /// that a group moved to more than one place is confirmed where it was
    /// shown going; empty where the service does not say.
    /// </summary>
    public IReadOnlyList<Id> MovesTo { get; init; } = [];

    public bool Equals(GroupNote? o) => o is not null && Words == o.Words && Act == o.Act && Moves.SequenceEqual(o.Moves)
        && MovesTo.SequenceEqual(o.MovesTo);

    public override int GetHashCode() => HashCode.Combine(Words, Act, Moves.Count);

    public bool HasButton => Act != NoteAct.None;

    public string Button => Act switch
    {
        NoteAct.PostAgain => Succession.PostAgain,
        NoteAct.Seen or NoteAct.Confirm => "OK",
        _ => "",
    };

    public string ButtonName => Act switch
    {
        NoteAct.Seen => "OK, seen that it moved on",
        NoteAct.Confirm => "OK, keep how your device moved it on",
        _ => Button,
    };

    public override string ToString() => Words;
}
