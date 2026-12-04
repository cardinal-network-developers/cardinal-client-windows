using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// What the simplified specification (D102 to D113) brings to the window,
/// at interface 4 (`interface.md`): programs asking for one space (D105),
/// reaching a contact again (D109), whom an invitation is meant for (D110),
/// and a device on software this one cannot sync with (D113). Words and
/// what may be done; the pages draw them. The same words as the GTK and
/// Android windows.
/// </summary>
public static class Simplified
{
    /// <summary>
    /// The interface with all of it (`hello`'s `api`). Against an older
    /// service the window asks nothing of programs and sends no `meant_for`:
    /// one that says 3 would drop the name without a word.
    /// </summary>
    public const int Api = 4;

    // ---- reaching a contact again (D109), and whom it was meant for (D110) ----

    /// <summary>An invitation put the person back in touch with a contact they had: nothing new was made.</summary>
    public static string ReachedAgain(string name) => $"Reached {name} again.";

    /// <summary>
    /// An invitation made someone a contact: where it was meant for someone
    /// and they call themselves otherwise, both, so that the person sees whom
    /// they expected beside whom they reached; otherwise nothing, since the
    /// new contact is in the list. Names differing only in case are one name.
    /// </summary>
    public static string? NewContactLine(string? meantFor, string? suggested)
    {
        var meant = meantFor?.Trim();
        var theirs = suggested?.Trim();
        if (string.IsNullOrEmpty(meant) || string.IsNullOrEmpty(theirs)
            || string.Equals(meant, theirs, StringComparison.CurrentCultureIgnoreCase))
        {
            return null;
        }
        return $"You meant this for {meant}. They call themselves {theirs}.";
    }

    /// <summary>Under Invite someone: whom it is for, kept with the invitation and offered as their name when used.</summary>
    public const string MeantFor = "Who is it for? (optional)";

    /// <summary>Beneath the field: what the name is for.</summary>
    public const string MeantForWhy = "Only you see this. It is the name they get in your list when they use it.";

    /// <summary>Once the invitation is made: whom it is for, where the person said.</summary>
    public static string InvitationReady(string? meantFor) =>
        meantFor?.Trim() is { Length: > 0 } m
            ? $"Your invitation for {m} is ready. Send it the way you would send a house key: whoever uses it becomes your contact."
            : "Send it the way you would send a house key: whoever uses it becomes your contact.";

    // ---- your devices (D113) ----

    /// <summary>Under one of the person's devices seen running software from before this one's way of syncing.</summary>
    public const string OldSoftware = "Runs an older version, which cannot sync with this one: update it.";

    // ---- programs (D105) ----

    public const string Allow = "Allow";
    public const string Share = "Share";
    public const string DontAllow = "Don't allow";

    /// <summary>Above the spaces a program may be allowed to use: one to pick.</summary>
    public const string Which = "Which one?";

    /// <summary>Above the people a program's space may be shared with.</summary>
    public const string ShareWith = "Share with:";

    /// <summary>What those it is shared with may do, as the service names it, and in words.</summary>
    public static readonly (string Role, string Words)[] Roles =
    [
        ("reader", "They can see it"),
        ("writer", "They can see and change it"),
    ];

    /// <summary>A space the person never named, in the picker.</summary>
    public const string Unnamed = "(unnamed)";

    /// <summary>Settings' category of the programs the person allowed.</summary>
    public const string Programs = "Programs";

    /// <summary>Above the approvals.</summary>
    public const string ApprovalsWhy = "Programs on your devices you have allowed to see or change something of yours, "
        + "under what each may see. Revoke one, and it sees nothing more there.";

    /// <summary>Where there are none.</summary>
    public const string ApprovalsNone = "You have not allowed any program to see anything of yours.";

    /// <summary>Where the service cannot say (before interface 4).</summary>
    public const string ApprovalsUnknown = "Cardinal on this computer cannot say which programs may use your things.";

    /// <summary>The heading of approvals made before an approval was for one space: they cover nothing now.</summary>
    public const string OldApprovals = "Allowed before a program was given one thing at a time: these cover nothing now";

    public const string Revoke = "Revoke";
}

/// <summary>One of the person's spaces a program asks to use, as the picker lists it (`app space`).</summary>
public sealed record AppSpace(string Name, Id Space)
{
    public override string ToString() => Name;
}

/// <summary>
/// A program's question, waiting for the person's answer (`app-questions`):
/// the service's words (`what`), shown as they are, and what is to be
/// picked for a yes: one space of those listed (`space`), or whom to share
/// with and as what (`share`).
/// </summary>
public sealed record AppQuestion(
    long Id,
    string Name,
    string Program,
    string Asks,
    string What,
    string? Role,
    IReadOnlyList<AppSpace> Spaces)
{
    public static AppQuestion From(Records.AppQuestion q) => new(
        q.Id,
        string.IsNullOrWhiteSpace(q.Name) ? "A program" : q.Name.Trim(),
        q.Program,
        q.Asks,
        q.What.Trim(),
        q.Role,
        (q.Spaces ?? []).Select(s => new AppSpace(string.IsNullOrWhiteSpace(s.Name) ? Simplified.Unnamed : s.Name, new Id(s.Space)))
            .ToList());

    /// <summary>The same if it asks the same: the spaces by what is in them.</summary>
    public bool Equals(AppQuestion? o) => o is not null && Id == o.Id && Name == o.Name && Program == o.Program
        && Asks == o.Asks && What == o.What && Role == o.Role && Spaces.SequenceEqual(o.Spaces);

    public override int GetHashCode() => HashCode.Combine(Id, Asks, What, Spaces.Count);

    public bool AsksSpace => Asks == "space";
    public bool AsksShare => Asks == "share";

    /// <summary>The dialog's title.</summary>
    public string Title => Asks switch
    {
        "space" => $"{Name} asks to use one of your things",
        "new-space" => $"{Name} asks to start something new",
        "share" => $"{Name} asks to share",
        _ => $"{Name} asks",
    };

    /// <summary>Under the service's words: which program asks, by what this device names it.</summary>
    public string AskedBy => $"Asked by {Program}";

    /// <summary>The yes button's words.</summary>
    public string Yes => AsksShare ? Simplified.Share : Simplified.Allow;

    /// <summary>The space picked: the person's pick where it is still listed, or the only one listed.</summary>
    public Id? Picked(Id? picked) =>
        picked is { } p && Spaces.Any(s => s.Space == p) ? p
        : Spaces.Count == 1 ? Spaces[0].Space
        : null;

    /// <summary>Whether yes can be said with what is picked: a space listed, or someone to share with.</summary>
    public bool CanSayYes(Id? space, int people) => Asks switch
    {
        "space" => Picked(space) != null,
        "share" => people > 0,
        _ => true,
    };

    /// <summary>The role offered first for a share: the program's, or else to see it.</summary>
    public int RoleAt => Math.Max(0, Array.FindIndex(Simplified.Roles, r => r.Role == Role));

    /// <summary>
    /// The person's answer: a yes to `space` names the space picked, to a
    /// share the people and the role; a no says nothing else.
    /// </summary>
    public Asks.AppAnswer Answer(bool yes, Id? space = null, IReadOnlyList<Id>? people = null, string? role = null) => new(
        id: Id,
        yes: yes,
        people: yes && AsksShare ? (people ?? []).Select(p => p.Ref).ToArray() : null,
        role: yes && AsksShare ? role : null,
        space: yes && AsksSpace && Picked(space) is { } s ? s.Ref : null);
}

/// <summary>An approval of the person's, made on one of their devices (`approvals`).</summary>
public sealed record Approval(
    Id Id,
    string Name,
    string Program,
    string Covers,
    Id? Space,
    bool Change,
    string? Device,
    bool ThisDevice,
    bool Revoked)
{
    public static Approval From(Records.Approval a) => new(
        new Id(a.Id),
        string.IsNullOrWhiteSpace(a.Name) ? "A program" : a.Name.Trim(),
        a.Program,
        a.Covers,
        a.Space is { } s ? new Id(s) : null,
        a.Change,
        string.IsNullOrWhiteSpace(a.Device) ? null : a.Device,
        a.ThisDevice,
        a.Revoked);

    /// <summary>What it may do and on which device, or that it was revoked.</summary>
    public string Line
    {
        get
        {
            var may = Space == null ? "Covers nothing" : Change ? "May see and change it" : "May see it";
            var on = ThisDevice ? "on this device" : Device != null ? $"on {Device}" : "on another of your devices";
            return Revoked ? $"Revoked: {char.ToLowerInvariant(may[0])}{may[1..]}, {on}" : $"{may}, {on}";
        }
    }

    public bool CanRevoke => !Revoked;

    /// <summary>What Revoke is called, to a screen reader.</summary>
    public string RevokeName => $"Revoke {Name}";
}

/// <summary>The approvals of one space, under the person's name for it.</summary>
public sealed record ApprovedSpace(string Heading, IReadOnlyList<Approval> Approvals)
{
    public bool Equals(ApprovedSpace? o) => o is not null && Heading == o.Heading && Approvals.SequenceEqual(o.Approvals);

    public override int GetHashCode() => HashCode.Combine(Heading, Approvals.Count);

    /// <summary>
    /// The approvals by the space each covers, in the order the service lists
    /// them; those made before approvals were for one space, which cover
    /// nothing, together and last.
    /// </summary>
    public static List<ApprovedSpace> By(IEnumerable<Approval> all)
    {
        var list = all.ToList();
        var spaces = list.Where(a => a.Space != null).GroupBy(a => a.Space!.Value)
            .Select(g => new ApprovedSpace(g.First().Covers, g.ToList()));
        var old = list.Where(a => a.Space == null).ToList();
        return [.. spaces, .. old.Count > 0 ? [new ApprovedSpace(Simplified.OldApprovals, old)] : Array.Empty<ApprovedSpace>()];
    }
}

/// <summary>What `watch` tells (interface.md, Watching): that something changed, or what an invitation did.</summary>
public abstract record News
{
    /// <summary>Something changed, or the service has just been found.</summary>
    public sealed record Changed : News;

    /// <summary>The service went away.</summary>
    public sealed record Gone : News;

    /// <summary>
    /// An invitation put this person back in touch with a contact they had
    /// (D109): the start of their identity, the 8 bytes `contacts` and
    /// `conversations` list them by, and the name they see them by.
    /// </summary>
    public sealed record Reached(Id Who, string Name) : News;

    /// <summary>
    /// An invitation made someone a contact (D110): the start of their
    /// identity, as the lists give it, the name recorded, the one they
    /// suggest, and whom it was meant for.
    /// </summary>
    public sealed record NewContact(Id Who, string Name, string? Suggested, string? MeantFor) : News;

    /// <summary>
    /// What one event says; null for one this window does not know, which
    /// says nothing, and for one not as the tables declare it, such as a
    /// whole 32-byte identity where the start of it is declared.
    /// </summary>
    public static News? Of(byte[] message)
    {
        WireRecord? said;
        try
        {
            said = Wire.Read(message, Records.Watch.Kinds);
        }
        catch (Exception e) when (e is Malformed or NotAsDeclared)
        {
            return null;
        }
        return said switch
        {
            Records.Watch.Changed => new Changed(),
            Records.Watch.Reached r => new Reached(new Id(r.Identity), r.Name),
            Records.Watch.NewContact c => new NewContact(new Id(c.Identity), c.Name, c.Suggested, c.MeantFor),
            _ => null,
        };
    }

    /// <summary>What the window says of it, once, as it happens; nothing for news that is only a change.</summary>
    public string? Said => this switch
    {
        Reached r => Simplified.ReachedAgain(r.Name),
        NewContact c => Simplified.NewContactLine(c.MeantFor, c.Suggested),
        _ => null,
    };
}
