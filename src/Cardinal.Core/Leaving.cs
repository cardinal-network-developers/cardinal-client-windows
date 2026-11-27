using System.Text.Json.Nodes;
using static Cardinal.Core.Guardians;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>Two members this device has been passing messages between, by name and id (`relayed_for`).</summary>
public sealed record RelayedFor(string A, Id AId, string B, Id BId);

/// <summary>
/// What leaving a group would leave behind (`group-leaving`, D89): who else
/// looks after it, whether the person must choose someone to, and whom this
/// device has been passing messages between where neither names an
/// always-on device there. The window asks in that order: who looks after
/// it, then the warning, then plainly.
/// </summary>
public sealed record LeaveAsk(Id Group, string Name, IReadOnlyList<string> Admins, bool ChooseAdmin,
    IReadOnlyList<RelayedFor> RelayedFor)
{
    /// <summary>What `group-leaving` says, typed.</summary>
    public static LeaveAsk From(Records.GroupLeavingReply r, Id group, string name) => new(
        r.Group.Length > 0 ? new Id(r.Group) : group,
        r.Name.Length > 0 ? r.Name : name,
        r.Admins.Where(a => a.Length > 0).ToList(),
        r.ChooseAdmin,
        r.RelayedFor.Select(p => new RelayedFor(p.A, new Id(p.AId), p.B, new Id(p.BId))).ToList());

    public static LeaveAsk From(JsonNode? r, Id group, string name) => new(
        StrOrNull(r?["group"]) is { Length: > 0 } g ? Interface.IdIn(g) : group,
        StrOrNull(r?["name"]) is { Length: > 0 } n ? n : name,
        Strings(r?["admins"]),
        True(r?["choose_admin"]),
        Each(r?["relayed_for"]).Select(p => new RelayedFor(Str(p?["a"]), Interface.IdIn(Str(p?["a_id"])), Str(p?["b"]), Interface.IdIn(Str(p?["b_id"])))).ToList());

    /// <summary>Where the service cannot say (one before D89): only the plain question.</summary>
    public static LeaveAsk Plain(Id group, string name) => new(group, name, [], false, []);

    /// <summary>Whether there is a warning to give before leaving.</summary>
    public bool Warns => RelayedFor.Count > 0;

    public bool Equals(LeaveAsk? o) => o is not null && Group == o.Group && Name == o.Name
        && Admins.SequenceEqual(o.Admins) && ChooseAdmin == o.ChooseAdmin && RelayedFor.SequenceEqual(o.RelayedFor);

    public override int GetHashCode() => HashCode.Combine(Group, Name, ChooseAdmin, RelayedFor.Count);
}

/// <summary>The step leaving is at, in Details of a group.</summary>
public enum LeaveStep { None, Choose, Warn, Confirm }

/// <summary>A group this person left and may come back to: they own it, or were an admin (`groups`' `rejoin`).</summary>
public sealed record Rejoin(Id Group, string Name, long Members)
{
    public static Rejoin From(JsonNode? r) => new(Interface.IdIn(Str(r?["group"])), Str(r?["name"]), Long(r?["members"]));

    /// <summary>The same, typed.</summary>
    public static Rejoin From(Records.Rejoin r) => new(new Id(r.Group), r.Name, r.Members);

    public string Line => Words.People((int)Members);

    public string RejoinName => $"Rejoin {Name}";
}

/// <summary>Leaving a group and coming back (D89), in words. The window draws them.</summary>
public static class Leaving
{
    public const string GroupsYouLeft = "Groups you left";
    public const string RejoinButton = "Rejoin";
    public const string LeaveAnyway = "Leave anyway";
    public const string Continue = "Continue";

    /// <summary>The question an owner leaving with nobody else to look after a group is asked.</summary>
    public static string WhoLooksAfter(string group) => $"Who looks after {group}?";

    /// <summary>Beneath it: why, and what choosing does.</summary>
    public static string WhoLooksAfterWhy(string group) =>
        $"You own {group}. Once you leave, nobody in it can add anyone, you included. Whoever you choose becomes its admin.";

    /// <summary>The plain question, where nothing else needs asking.</summary>
    public static string Plain(string group) =>
        $"Leave {group}? The others will see that you left, and you will no longer get its messages.";

    /// <summary>
    /// Whom this device has been passing messages between, said before
    /// leaving. It is a guess, so it says "may". Nothing where there is nobody.
    /// </summary>
    public static string Warning(IReadOnlyList<RelayedFor> pairs, string group)
    {
        if (pairs.Count == 0)
        {
            return "";
        }
        var between = string.Join(", and between ", pairs.Select(p => $"{p.A} and {p.B}"));
        var neither = pairs.Count == 1 ? "neither has" : "none of them has";
        var they = pairs.Count == 1 ? "They may not reach each other" : "Some may not reach each other";
        return $"Your devices have been passing messages between {between}, and {neither} shared an always-on device " +
            $"with {group}. {they} once you leave.";
    }

    /// <summary>What the window says once the chosen look after it (the reply's `admins`).</summary>
    public static string LookAfterItNow(IReadOnlyList<string> admins) =>
        admins.Count == 0 ? "" : $"{AndList(admins)} {(admins.Count == 1 ? "looks" : "look")} after it now";

    /// <summary>The members who may be chosen to look after a group: in it, and not this person.</summary>
    public static IReadOnlyList<Member> MayLookAfter(IEnumerable<Member> members) =>
        members.Where(m => !m.You && !m.Left && !m.TakenOut).ToList();

    /// <summary>The step after the one the person is at: choosing comes first, then the warning, then plainly.</summary>
    public static LeaveStep First(LeaveAsk ask) =>
        ask.ChooseAdmin ? LeaveStep.Choose : ask.Warns ? LeaveStep.Warn : LeaveStep.Confirm;

    /// <summary>After someone is chosen: the warning where there is one, else leaving.</summary>
    public static LeaveStep AfterChoosing(LeaveAsk ask) => ask.Warns ? LeaveStep.Warn : LeaveStep.None;

    /// <summary>
    /// How what this person writes gets to one member, in words, from this
    /// device's own view (`reach`, `through`, `reaches_you`). Nothing for
    /// this person, for who left, or where the service does not say.
    /// </summary>
    public static string ReachWords(Member m)
    {
        if (m.You || m.Left || m.TakenOut || m.Reach == null)
        {
            return "";
        }
        var way = m.Reach switch
        {
            "contact" => "Reached directly",
            "host" => "Reached through their always-on device",
            "through" => $"Reached through {(string.IsNullOrEmpty(m.Through) ? "someone in the group" : m.Through)}",
            "none" => "Can't be reached: nobody in the group connects you",
            _ => "",
        };
        if (way.Length > 0 && m.ReachesYou == false && m.Reach != "none")
        {
            way += "; they can't reach you";
        }
        return way;
    }

    /// <summary>
    /// What a group's conversation says, quietly above the entry, of the
    /// members nothing connects this person with: silence would be wrong.
    /// One line each.
    /// </summary>
    public static IReadOnlyList<string> NoRoute(IEnumerable<Member> members, string group) => members
        .Where(m => !m.You && !m.Left && !m.TakenOut)
        .Select(m => m.Reach == "none"
            ? $"You can't reach {m.Name} right now: nobody in {group} connects you."
            : m.ReachesYou == false
                ? $"{m.Name} can't reach you right now: nobody in {group} connects you."
                : "")
        .Where(l => l.Length > 0)
        .ToList();
}
