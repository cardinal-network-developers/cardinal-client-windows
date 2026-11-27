using System.Text.Json.Nodes;
using static Cardinal.Core.Guardians;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// A call that ended on this device, as the service says it (*call ended*):
/// how, and when, in milliseconds by this device's clock. The device keeps it
/// for itself (D92): another of the person's devices may say otherwise.
/// </summary>
public sealed record CallEnded(string How, long? At)
{
    public static CallEnded? From(JsonNode? e) =>
        e is JsonObject o ? new CallEnded(Str(o["how"]), o["at"] is JsonValue v && v.TryGetValue<long>(out var at) ? at : null) : null;

    /// <summary>The same, typed.</summary>
    public static CallEnded? From(Records.CallEnded? e) => e == null ? null : new CallEnded(e.How, e.At);

    public bool Missed => How == "missed";
}

/// <summary>
/// What the window draws of the call under way, from the service's `call`:
/// whether it is a group's, whether it offers and takes video (between
/// two), the other side's camera, the line under its name and how many are
/// on it. Worked out in one place, so that what is drawn is tested.
/// </summary>
public sealed record CallNow(bool InGroup, bool OffersVideo, bool TheyTakeVideo, bool? TheirCamera, string Standing, string Count)
{
    /// <summary>What a list of formats names: the video format, by its 32-byte name.</summary>
    public static bool NamesVideo(IReadOnlyList<byte[]>? formats) =>
        formats != null && formats.Any(f => f.AsSpan().SequenceEqual(Formats.VideoName));

    public static CallNow Of(Records.Call call)
    {
        var state = call.State;
        var group = call.Group != null;
        // The service counts the devices this one links with; this person is on it too.
        // How many the service can tell are on it; an older one says only
        // how many this device is linked with.
        var people = (int?)call.People ?? (int?)call.Linked + 1;
        return new CallNow(
            group,
            NamesVideo(call.Offered),
            state == "live" && !group && NamesVideo(call.TheyTake ?? call.Taken),
            state == "live" && !group ? call.Camera : null,
            // A group's ring says it is a group call in its own lines: "Is calling you" is not said too.
            state == "ringing" && group ? "" : Words.CallLine(state, call.Seconds ?? 0),
            state == "live" && people is { } n ? Words.OnTheCall(n) : "");
    }
}

/// <summary>
/// Someone in the group whose call is under way, in Who is in it: by name
/// with their role mark, and "On the call", or Ring beside a contact who is
/// not on it (D94; the arrangement Daniel chose for all three clients).
/// </summary>
public sealed record CallPerson(Id Id, string Name, bool OnCall, bool Contact, string Role = "member")
{
    /// <summary>Their name, with Owner, Admin or Reader beside it.</summary>
    public string Label => Role switch
    {
        "owner" => $"{Name} · Owner",
        "admin" => $"{Name} · Admin",
        "reader" => $"{Name} · Reader",
        _ => Name,
    };

    /// <summary>Ring beside them: a contact who is not on the call.</summary>
    public bool CanRing => !OnCall && Contact;

    /// <summary>"On the call", where they are; nothing otherwise.</summary>
    public string Standing => OnCall ? CallGroups.OnTheCall : "";

    public string RingName => $"Ring {Name}";

    public override string ToString() => Standing.Length > 0 ? $"{Label}, {Standing}" : Label;
}

/// <summary>
/// One row under Calls: a group made for a call, by its people, with how its
/// last call here ended and Call; or one offered, with Join and No thanks as
/// any offered group has.
/// </summary>
public sealed record CallRow(Group? Group, Asking? Offer, string Name, string Line, bool Missed, CallEnded? Last)
{
    public Id Id => Group?.Id ?? Offer?.Id ?? Id.None;
    public bool IsOffer => Offer != null;
    public bool IsGroup => Group != null;

    /// <summary>Call again: only in a group still open to this person.</summary>
    public bool CanCall => Group is { Open: true };

    public string CallName => $"Call {Name}";
    public string MoreName => $"More about {Name}";

    /// <summary>For its picture: the group, under the name it is shown by.</summary>
    public Talk Face => Group is { } g
        ? g with { Name = Name }
        : new Group(Name, Id, 0, false, false, 0, "");

    /// <summary>What a screen reader says of the row: who, and how the last call ended.</summary>
    public override string ToString() => $"{Name}: {Line}";
}

/// <summary>
/// While a group call rings, the lines under its heading, the same on every
/// client: "Group call with Bo and Cy" (the others, leaving out this person
/// and whoever calls), or "Group call" with nobody else; who looks after it,
/// always; that answering adds this person to it, where it does; and the
/// always-on device's question, where it must be asked.
/// </summary>
public sealed record GroupRing(string With, string? Admins, string? Joins, string? Ask)
{
    public IReadOnlyList<string> Lines => new[] { With, Admins, Joins, Ask }.OfType<string>().ToList();
}

/// <summary>
/// Calls with several people (D92 to D94): a call with more than two people
/// is a call in a group, one made for the call where no group holds just
/// the people wanted (`profiles.md#a-group-made-for-a-call`). The words are
/// clients.md's, and the GTK window's where it gives none.
/// </summary>
public static class CallGroups
{
    /// <summary>The interface with groups made for a call and ringing some of a group.</summary>
    public const int Api = 3;

    public const string Calls = "Calls";
    public const string NewGroupCall = "New group call";
    public const string AddPeople = "Add people";
    /// <summary>Add people, in the compact row over a call's picture.</summary>
    public const string AddShort = "Add";
    public const string Ring = "Ring";
    /// <summary>On a group call, the button that opens who is in the group.</summary>
    public const string WhoIsInIt = "Who is in it";
    public const string OnTheCall = "On the call";
    public const string KeepGroup = "Keep this group";
    public const string RemoveFromCalls = "Remove from calls";
    public const string MakeAdmin = "Make admin";
    public const string GroupCall = "Group call";
    public const string AnswerSharing = "Answer and share it";
    public const string AnswerNotSharing = "Answer without sharing it";
    public const string Widen = "Start group call";
    public const string AddAndRing = "Add and ring";
    public const string KeepTitle = "Keep this group?";
    public const string Keep = "Keep";
    public const string KeepSays = "It is listed with groups from now on, for everyone in it, and is no longer a call's. " +
        "This cannot be undone.";
    public const string JoinsLine = "Answering adds you to this group.";
    public const string NoCallsHere = "No calls on this device";

    /// <summary>
    /// The name a group made for a call is made with: the names its people
    /// suggest for themselves, the person's own first, joined with ", "; with
    /// more than four, the first three and how many others. Never a petname:
    /// the name is the group's, and everyone in it sees it.
    /// </summary>
    public static string Name(IReadOnlyList<string> names) =>
        names.Count > 4 ? $"{string.Join(", ", names.Take(3))} and {names.Count - 3} others" : string.Join(", ", names);

    /// <summary>
    /// How a group made for a call is shown to this person: its other people,
    /// by what this person calls them ("Bo, Cy", "Bo, Cy and 2 others"),
    /// leaving this person out; null with nobody else in it.
    /// </summary>
    public static string? Shown(IReadOnlyList<string> others) => others.Count switch
    {
        0 => null,
        > 3 => $"{string.Join(", ", others.Take(2))} and {others.Count - 2} others",
        _ => string.Join(", ", others),
    };

    private static bool Still(Member m) => !m.Left && !m.TakenOut;

    /// <summary>The others in a group, by what this person calls them: nobody who left or was taken out.</summary>
    public static List<string> OthersIn(IEnumerable<Member> members) =>
        members.Where(m => !m.You && Still(m)).Select(m => m.Name).ToList();

    /// <summary>
    /// The group made for a call whose people are exactly <paramref name="wanted"/>
    /// (contacts' ids) and this person: one this person has not left, that
    /// has not ended for them, and is still one made for a call. Its id.
    /// </summary>
    public static Id? Find(IEnumerable<(Group Group, IReadOnlyList<Member> Members)> groups, IEnumerable<Id> wanted)
    {
        var want = wanted.ToHashSet();
        return groups.FirstOrDefault(g => g.Group.ForCall && g.Group.Open
            && g.Members.Any(m => m.You && Still(m))
            && g.Members.Where(m => !m.You && Still(m)).Select(m => m.Id).ToHashSet().SetEquals(want)).Group?.Id;
    }

    /// <summary>
    /// Under Calls, the groups made for a call and those offered, the most
    /// recent call on this device first; those with none here last, in the
    /// order the service gave them.
    /// </summary>
    public static List<CallRow> Listed(IEnumerable<CallRow> rows) =>
        rows.Select((r, i) => (r, i)).OrderByDescending(x => x.r.Last?.At ?? long.MinValue).ThenBy(x => x.i)
            .Select(x => x.r).ToList();

    /// <summary>How a call ended, in a word or two, as `call` says it (`ended`, `how`).</summary>
    public static string EndedHow(string how) => how switch
    {
        "missed" => "Missed",
        "answered_elsewhere" => "Answered on another device",
        "declined_elsewhere" => "Declined on another device",
        "declined" => "Declined",
        "not_answered" => "No answer",
        "they_declined" => "They declined",
        "busy" => "Busy",
        "cancelled" => "Cancelled",
        _ => "Ended",
    };

    /// <summary>The line under a call group's name under Calls: how its last call here ended, and when.</summary>
    public static string RowLine(CallEnded? last, DateTime now) => last switch
    {
        null => NoCallsHere,
        { At: { } at } => $"{EndedHow(last.How)} · {Words.Short(at, now)}",
        _ => EndedHow(last.How),
    };

    /// <summary>What an offered group made for a call says under Calls: a call missed from whoever added this person, or that they were added.</summary>
    public static string OfferedLine(string from, CallEnded? last, string shown) =>
        last is { Missed: true } ? $"Missed group call from {from}" : $"{from} added you to {shown}.";

    /// <summary>A group made for a call, as a row under Calls.</summary>
    public static CallRow RowOf(Group g, DateTime now) =>
        new(g, null, g.Name, RowLine(g.LastCall, now), g.LastCall is { Missed: true }, g.LastCall);

    /// <summary>An offered one, as a row: its answers those of any offered group.</summary>
    public static CallRow RowOf(JsonNode offer, string shown) =>
        RowOf(CallEnded.From(offer["last_call"]), Str(offer["from"]), Asking.Offer(offer), shown);

    /// <summary>The same, of an offer as `groups` lists it, typed.</summary>
    public static CallRow RowOf(Records.Offer offer, string shown) =>
        RowOf(CallEnded.From(offer.LastCall), offer.From, Asking.Offer(offer), shown);

    private static CallRow RowOf(CallEnded? last, string from, Asking asked, string shown)
    {
        var line = OfferedLine(from, last, shown);
        return new CallRow(null, asked with { Text = line, Group = shown }, shown, line, last is { Missed: true }, last);
    }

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

    /// <summary>A name in a sentence, of a member as a typed `call` names one: "you" for this person.</summary>
    private static string? Named(Records.Member? m) => m?.You == true ? "you" : m?.Name is { Length: > 0 } n ? n : null;

    /// <summary>Who is calling, of a typed `call`.</summary>
    public static string? Caller(Records.Call? call) => call?.Caller is not { } c || c.You ? null : Named(c);

    /// <summary>The caller's id, of a typed `call`, where a caller is given.</summary>
    public static Id? CallerId(Records.Call? call) => Caller(call) != null ? new Id(call!.Caller!.Id) : null;

    /// <summary>"A, B and C", for a sentence.</summary>
    public static string And(IReadOnlyList<string> names) =>
        names.Count <= 1 ? string.Join("", names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";

    /// <summary>The lines of a ring in a group, from `call` and who is in the group, as `group-members` says.</summary>
    public static GroupRing RingOf(JsonNode? call, IEnumerable<Member> members) => RingOf(CallerId(call), members,
        Each(call?["admins"]).Select(Named).OfType<string>().ToList(), True(call?["joins"]), Reach.From(call?["reach"]));

    /// <summary>The same, of a typed `call`.</summary>
    public static GroupRing RingOf(Records.Call? call, IEnumerable<Member> members) => RingOf(CallerId(call), members,
        (call?.Admins ?? []).Select(Named).OfType<string>().ToList(), call?.Joins == true, Reach.From(call?.Reach));

    private static GroupRing RingOf(Id? callerId, IEnumerable<Member> members, List<string> admins, bool joins, Reach reach)
    {
        var others = members.Where(m => !m.You && Still(m) && m.Id != callerId).Select(m => m.Name).ToList();
        var with = others.Count == 0 ? GroupCall : $"{GroupCall} with {And(others)}";
        return new GroupRing(
            with,
            admins.Count > 0 ? $"Looked after by {And(admins)}" : null,
            joins ? JoinsLine : null,
            joins && reach.Ask ? Words.NotConnected(reach.Who, reach.What) : null);
    }

    /// <summary>Whether answering a ring must say whether to share the always-on device: the window asks, and sends neither answer unasked.</summary>
    public static bool RingAsks(JsonNode? call) => True(call?["joins"]) && True(call?["reach"]?["ask"]);

    /// <summary>The same, of a typed `call`.</summary>
    public static bool RingAsks(Records.Call? call) => call?.Joins == true && call.Reach?.Ask == true;

    /// <summary>Whether this person may add people to a group, and so to its call: its owner and its admins.</summary>
    public static bool MayAddPeople(string role) => role is "owner" or "admin";

    /// <summary>Where this person may not add people: who may.</summary>
    public static string WhoAddsLine(IReadOnlyList<string> admins) =>
        admins.Count == 0 ? "Only the people who look after this group can add people." : $"Only {And(admins)} can add people.";

    /// <summary>Before a call between two becomes a group call: what will happen.</summary>
    public const string WidenTitle = "Start a group call?";

    public static string WidenSays(string other, IReadOnlyList<string> added)
    {
        var all = new List<string> { other };
        all.AddRange(added);
        return $"A group call with {And(all)} is started, and this call ends. Everyone, {other} included, is rung and joins by answering.";
    }

    /// <summary>Before people are added to a group whose call is under way.</summary>
    public static string AddToCallTitle(string group) => $"Add people to {group}?";

    public static string AddToCallSays(IReadOnlyList<string> added, string group) =>
        $"{And(added)} can read what {group} already holds, its messages and files. They are rung into this call.";

    /// <summary>Said once it is kept.</summary>
    public static string KeptLine(string name) => $"{name} is kept as a group.";

    public static string MakeAdminTitle(string who) => $"Make {who} an admin?";

    public static string MakeAdminSays(string who, string group) =>
        $"An admin can add people to {group}, and so to its calls. {who} stays an admin unless the group is replaced: " +
        "this cannot be taken back otherwise.";

    /// <summary>What lowering a role or taking someone out does to a group and its call.</summary>
    public static string ReplacesLine(string group) => $"This replaces {group} for everyone, and a call under way in it ends.";

    /// <summary>Said before leaving a group made for a call that holds messages or files; null where it holds neither.</summary>
    public static string? LeavingLine(bool messages, bool files) => (messages, files) switch
    {
        (true, true) => "Its messages and files go with it, on all your devices.",
        (true, false) => "Its messages go with it, on all your devices.",
        (false, true) => "Its files go with it, on all your devices.",
        _ => null,
    };

    /// <summary>
    /// The name a contact suggests for themselves, for the name of a group
    /// everyone in it sees: never what this person calls them, which is
    /// theirs alone. "Someone" where they have suggested none.
    /// </summary>
    public static string SuggestedName(Person p) =>
        p.Suggested?.Trim() is { Length: > 0 } s ? s : !p.Own ? p.Name : "Someone";

    /// <summary>Whether Make admin is offered for a member: by the owner or an admin, for anyone not yet one, not themselves.</summary>
    public static bool MayMakeAdmin(string mine, string theirs, bool them) =>
        MayAddPeople(mine) && !them && theirs is not ("owner" or "admin" or "taken out");

    /// <summary>
    /// Who is in the group whose call is under way, each on the call or not,
    /// by `call`'s voices (`identity`): everyone but this person, and nobody
    /// who left.
    /// </summary>
    public static List<CallPerson> People(IEnumerable<Member> members, JsonNode? call) =>
        People(members, Each(call?["voices"]).Select(v => StrOrNull(v?["identity"])).OfType<string>().Select(Interface.IdIn).ToHashSet());

    /// <summary>The same, of a typed `call`.</summary>
    public static List<CallPerson> People(IEnumerable<Member> members, Records.Call? call) =>
        People(members, (call?.Voices ?? []).Select(v => new Id(v.Identity)).ToHashSet());

    private static List<CallPerson> People(IEnumerable<Member> members, HashSet<Id> on) =>
        members.Where(m => !m.You && Still(m)).Select(m => new CallPerson(m.Id, m.Name, on.Contains(m.Id), m.Contact, m.Role)).ToList();

    /// <summary>What a ring says, as its notification's title and body: in a group, that it is a group call, and who is calling where the service says (a ring passed on names no caller, and none is guessed: the group is said instead).</summary>
    public static (string Title, string Body) RingSays(Ring r) => (r.Group, r.Caller) switch
    {
        (false, _) => (Notify.RingingLine(r.Name), "Cardinal call"),
        (true, { } caller) => (Notify.RingingLine(caller), $"{GroupCall} · {r.Name}"),
        _ => (r.Name, GroupCall),
    };

    /// <summary>What a call that rang here and was not answered says.</summary>
    public static string MissedLine(Ring r) => (r.Group, r.Caller) switch
    {
        (false, _) => Notify.MissedCallLine(r.Name),
        (true, { } caller) => $"Missed group call from {caller}",
        _ => $"Missed group call in {r.Name}",
    };
}
