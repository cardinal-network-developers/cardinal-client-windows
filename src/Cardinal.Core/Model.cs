using System.Globalization;
using System.Text.Json.Nodes;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// Someone or a group to talk to: what the list on the left holds, the most
/// recent first.
/// </summary>
public abstract record Talk(string Name, Id Id, int Unread, string Preview, long? Time)
{
    public string Initial => Name.Length > 0 ? Name[..1].ToUpperInvariant() : "?";
    public bool HasUnread => Unread > 0;
    public bool IsGroup => this is Group;

    /// <summary>The picture this person sees for them, a file here, if any.</summary>
    public virtual string? PictureFile => null;

    /// <summary>Something said, on one line, for the list of people.</summary>
    public static string OneLine(string? text) =>
        string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// What a screen reader says of it in the list: its name, what is new,
    /// and the last thing said.
    /// </summary>
    public sealed override string ToString() =>
        Unread > 0 ? $"{Name}, {UnreadName}: {Preview}" : $"{Name}: {Preview}";

    /// <summary>The badge, as a screen reader says it: "4 unread".</summary>
    public string UnreadName => $"{Unread} unread";

    /// <summary>The time of the last message, on the right of its row: 10:42, Yesterday, Tue, 12 Nov.</summary>
    public string TimeShort => Time is { } t ? Words.Short(t, DateTime.Now) : "";

    /// <summary>
    /// The colour of its picture where there is none: the same for this id in
    /// every client (the first four bytes of the id, big-endian, mod 8).
    /// </summary>
    public int Hue => HueFrom is { } text ? Words.HueOf(text) : Words.HueOf(Id);

    /// <summary>
    /// For one that stands in for whoever a call is with, found by no id: the
    /// text its colour is taken from, as an id's would be (the call's name).
    /// </summary>
    public string? HueFrom { get; init; }

    /// <summary>What a request names it by: `who` for a person, `group` for a group.</summary>
    public abstract string Key { get; }

    /// <summary>The line under its name, at the top of the conversation.</summary>
    public abstract string Header { get; }

    /// <summary>How many are in it, beside its name in the list: nothing for a person.</summary>
    public virtual string InIt => "";

    /// <summary>What a group anyone can read says of itself: nothing for any other.</summary>
    public virtual string PublicLine => "";

    /// <summary>
    /// People and groups as one list, most recent first, each list keeping the
    /// service's order. A time ahead of now counts as now, as the service
    /// counts it, so that a fast clock pins nobody to the top.
    /// </summary>
    public static List<Talk> Merged(IEnumerable<Talk> people, IEnumerable<Talk> groups, long now) =>
        people.Concat(groups).OrderByDescending(t => t.Time is { } at ? Math.Min(at, now) : long.MinValue).ToList();
}

/// <summary>One person this person talks to.</summary>
public sealed record Person(
    string Name,
    Id Id,
    bool Trusted,
    bool Introductions,
    int Unread,
    string Preview,
    bool Connected = false,
    bool Relayed = false,
    long? Time = null,
    string? Picture = null,
    bool Own = true,
    string? Suggested = null,
    bool Nearby = false,
    Reach? Told = null) : Talk(Name, Id, Unread, Preview, Time)
{
    public override string? PictureFile => Picture;

    // Nearby: found on the local network, a session with one of their
    // devices there, not a tag seen alone (hosts.md#local-discovery, D74).
    // Told: what they are told of this person's always-on devices (D75), as
    // the service says it; a service that says nothing is not taken to say
    // "nothing".

    /// <summary>What they are told of this person's always-on devices.</summary>
    public Reach Reach => Told ?? Reach.Nothing;

    /// <summary>The service said what they are told (`reach`), so that it can be shown.</summary>
    public bool ReachSaid => Told != null;

    /// <summary>
    /// Whether About them shows what they are told of this person's
    /// always-on devices: only where the service says, and there is
    /// something to tell or something told.
    /// </summary>
    public bool ShowsHosts(bool haveAlwaysOn) =>
        ReachSaid && (haveAlwaysOn || Reach.Shared || Reach.Waiting || Reach.SaidNo || Reach.Named.Count > 0);

    /// <summary>Whether the person's yes to telling them stands, as the service says it.</summary>
    public bool TellsWhere => (Reach.Shared || Reach.Waiting || Reach.Named.Count > 0) && !Reach.SaidNo;

    /// <summary>The choice in About them.</summary>
    public string TellWhereLine => Words.TellWhere(Name);

    /// <summary>The no the person gave, under it, or nothing.</summary>
    public string SaidNoLine => Reach.SaidNo ? Words.SaidNo : "";

    /// <summary>
    /// Under what this person calls them: the name they gave themselves,
    /// where it is another, or that the name shown is theirs (D71).
    /// </summary>
    public string? TheirNameLine => !Own
        ? "This is the name they gave themselves."
        : Suggested?.Trim() is { Length: > 0 } theirs && theirs != Name ? $"Their name: {theirs}" : null;

    /// <summary>The name shown is one this person gave them, which can be cleared.</summary>
    public bool CanClearName => Own;

    // glossary:technical-begin (Details › Connection)
    public string Standing => Trusted ? "Directly" : "Through always-on devices only";

    /// <summary>How this device is in touch with them right now.</summary>
    public string Connection => (Connected, Relayed, Nearby) switch
    {
        (false, _, _) => "Not connected right now",
        (true, true, _) => "Connected through an always-on device",
        (true, false, true) => "Connected nearby, on this network",
        (true, false, false) => "Connected directly",
    };

    // glossary:technical-end

    public override string Key => "who";

    /// <summary>
    /// Under their name, at the top of the conversation: presence only. How
    /// they are reached is in Details › Connection.
    /// </summary>
    public override string Header => Connected ? Words.Online : Words.NotConnectedNow;

    public static Person From(JsonNode c)
    {
        var last = c["last"];
        var preview = last == null
            ? "No messages yet"
            : (last["mine"]?.GetValue<bool>() == true ? "You: " : "") + OneLine(last["text"]?.GetValue<string>());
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
            c["reach"] is JsonObject r ? Reach.From(r) : null);
    }

    /// <summary>A conversation as `conversations` lists it, typed.</summary>
    public static Person From(Records.Conversation c)
    {
        var last = c.Last;
        var preview = last == null ? "No messages yet" : (last.Mine ? "You: " : "") + OneLine(last.Text);
        return new Person(c.Name, new Id(c.Id), c.Trusted, c.Introductions, (int)c.Unread, preview, c.Connected,
            c.Relayed, last?.Time, c.Picture, c.Own, c.Suggested, c.Nearby, Reach.From(c.Reach));
    }
}

/// <summary>A group this person is in.</summary>
public sealed record Group(
    string Name,
    Id Id,
    int Members,
    bool Admin,
    bool Introductions,
    int Unread,
    string Preview,
    long? Time = null,
    bool Public = false,
    Reach? Told = null) : Talk(Name, Id, Unread, Preview, Time)
{
    // Groups that move on (`groups`): the id it took the place of; why it
    // ended here, with nothing in its place; what this device holds back,
    // or did not post again; who moved it here and what that changed, until
    // seen; and this person's changes that did not stand.
    public Id? Was { get; init; }
    public string? Ended { get; init; }
    public long HeldBack { get; init; }
    public long NotPosted { get; init; }
    public GroupChange? Moved { get; init; }
    /// <summary>The service says `moved` at all (one before it does not).</summary>
    public bool SaysMoved { get; init; }
    /// <summary>
    /// The earlier groups left by a move another of this person's devices
    /// made, which nothing of theirs keeps yet (`confirm`): while there are
    /// any, OK confirms the move (`group-confirm-move`).
    /// </summary>
    public IReadOnlyList<Id> Confirm { get; init; } = [];
    /// <summary>Each of those moves (`to_confirm`): who made it, on which device, what it changed, and from what group.</summary>
    public IReadOnlyList<GroupChange> ToConfirm { get; init; } = [];
    public IReadOnlyList<Id> DidNotStand { get; init; } = [];
    public IReadOnlyList<GroupChange> DidNotStandChanges { get; init; } = [];
    /// <summary>This person's role in it, where the service says (`role`); empty where it does not.</summary>
    public string Role { get; init; } = "";
    /// <summary>A group made for a call (D92): listed with calls, not with groups.</summary>
    public bool ForCall { get; init; }
    /// <summary>The last call in it that ended on this device, and how: this device's own (D92).</summary>
    public CallEnded? LastCall { get; init; }
    /// <summary>For a group made for a call, the name it was made with: `Name` is then what this person calls its people.</summary>
    public string? Stored { get; init; }
    /// <summary>Whether anything has been said in it.</summary>
    public bool Said { get; init; }

    /// <summary>Whether this person can still write here: not in a group that ended for them.</summary>
    public bool Open => Ended == null;

    public bool Equals(Group? o) => o is not null && Name == o.Name && Id == o.Id && Members == o.Members
        && Admin == o.Admin && Introductions == o.Introductions && Unread == o.Unread && Preview == o.Preview
        && Time == o.Time && Public == o.Public && Equals(Told, o.Told) && Was == o.Was && Ended == o.Ended
        && HeldBack == o.HeldBack && NotPosted == o.NotPosted && Equals(Moved, o.Moved) && SaysMoved == o.SaysMoved
        && Confirm.SequenceEqual(o.Confirm) && ToConfirm.SequenceEqual(o.ToConfirm)
        && DidNotStand.SequenceEqual(o.DidNotStand) && DidNotStandChanges.SequenceEqual(o.DidNotStandChanges)
        && Role == o.Role && ForCall == o.ForCall && Equals(LastCall, o.LastCall) && Stored == o.Stored && Said == o.Said;

    public override int GetHashCode() => HashCode.Combine(Id, Name, Members, Unread, Preview, Ended, HeldBack);

    public override string Key => "group";
    public override string Header => Ended != null ? "Ended" : Words.People(Members);
    public override string InIt => Words.People(Members);
    public override string PublicLine => Public ? Words.PublicGroup(Name) : "";

    /// <summary>What the group's people are told of this person's always-on device.</summary>
    public Reach Reach => Told ?? Reach.Nothing;

    /// <summary>
    /// Whether there is an always-on device to share with the group, and so
    /// a choice to offer in About it.
    /// </summary>
    public bool CanShare => Reach.What.Count > 0;

    /// <summary>
    /// Whether the choice is shown in About the group: where there is an
    /// always-on device to share, and where one is shared or a yes waits, so
    /// that it can be stopped.
    /// </summary>
    public bool ShowsSharing => CanShare || Reach.Shared || Reach.Waiting;

    /// <summary>Whether the person has said yes: shared, or waiting to be.</summary>
    public bool SaidYes => Reach.Shared || Reach.Waiting;

    /// <summary>A yes that waits for the always-on device, said under the choice, or nothing.</summary>
    public string WaitingLine => Reach.Waiting ? Words.WaitingForDevice(Name) : "";

    public static Group From(JsonNode g)
    {
        var last = g["last"];
        var who = last?["mine"]?.GetValue<bool>() == true ? "You" : last?["from"]?.GetValue<string>();
        var preview = last == null ? "No messages yet" : $"{who}: {OneLine(last["text"]?.GetValue<string>())}";
        return new Group(
            g["name"]!.GetValue<string>(),
            Interface.IdIn(g["group"]!.GetValue<string>()),
            g["members"]?.GetValue<int>() ?? 0,
            g["admin"]?.GetValue<bool>() ?? false,
            g["introductions"]?.GetValue<bool>() ?? false,
            g["unread"]?.GetValue<int>() ?? 0,
            preview,
            last?["time"]?.GetValue<long>(),
            g["public"]?.GetValue<bool>() ?? false,
            Reach.From(g["reach"]))
        {
            Was = Guardians.StrOrNull(g["was"]) is { } was ? Interface.IdIn(was) : null,
            Ended = Guardians.StrOrNull(g["ended"]),
            HeldBack = Guardians.Long(g["held_back"]),
            NotPosted = Guardians.Long(g["not_posted"]),
            Moved = GroupChange.From(g["moved"]),
            SaysMoved = (g as JsonObject)?.ContainsKey("moved") ?? false,
            Confirm = Guardians.Strings(g["confirm"]).Select(Interface.IdIn).ToList(),
            ToConfirm = Guardians.Each(g["to_confirm"]).Select(GroupChange.From).OfType<GroupChange>().ToList(),
            DidNotStand = Guardians.Strings(g["did_not_stand"]).Select(Interface.IdIn).ToList(),
            Role = Guardians.Str(g["role"]),
            ForCall = Guardians.True(g["for_call"]),
            LastCall = CallEnded.From(g["last_call"]),
            Said = last != null,
            DidNotStandChanges = Guardians.Each(g["did_not_stand_changes"]).Select(GroupChange.From)
                .OfType<GroupChange>().ToList(),
        };
    }

    /// <summary>A group as `groups` lists it, typed.</summary>
    public static Group From(Records.Group g)
    {
        var last = g.Last;
        var who = last?.Mine == true ? "You" : last?.From;
        var preview = last == null ? "No messages yet" : $"{who}: {OneLine(last.Text)}";
        return new Group(g.Name, new Id(g.Group_), (int)g.Members, g.Admin, g.Introductions, (int)g.Unread, preview,
            last?.Time, g.Public, Reach.From(g.Reach))
        {
            Was = Id.Of(g.Was),
            Ended = g.Ended,
            HeldBack = g.HeldBack,
            NotPosted = g.NotPosted,
            Moved = GroupChange.From(g.Moved),
            SaysMoved = g.Moved != null,
            Confirm = g.Confirm?.Select(c => new Id(c)).ToList() ?? [],
            ToConfirm = g.ToConfirm?.Select(GroupChange.From).OfType<GroupChange>().ToList() ?? [],
            DidNotStand = g.DidNotStand.Select(d => new Id(d)).ToList(),
            Role = g.Role ?? "",
            ForCall = g.ForCall == true,
            LastCall = CallEnded.From(g.LastCall),
            Said = last != null,
            DidNotStandChanges = g.DidNotStandChanges.Select(GroupChange.From).OfType<GroupChange>().ToList(),
        };
    }
}

/// <summary>
/// What the people in a group are told of where this person's always-on
/// device is, as the service says it (hosts.md, telling others where to reach
/// you). The service says when to ask, who would see what, and of whom the
/// person is to be told; the window only asks, and sends the answer.
/// </summary>
public sealed record Reach(
    bool Shared,
    bool Ask,
    IReadOnlyList<string> Who,
    IReadOnlyList<string> What,
    IReadOnlyList<string> Added,
    bool Public = false,
    bool Waiting = false,
    bool SaidNo = false,
    IReadOnlyList<string>? NamedNow = null)
{
    // SaidNo: the person said no here, so their always-on devices do not
    // name themselves until they say yes again (D75).

    /// <summary>For a person: the always-on devices of this person's named to them now, by name.</summary>
    public IReadOnlyList<string> Named => NamedNow ?? [];

    public static readonly Reach Nothing = new(false, false, [], [], []);

    public static Reach From(JsonNode? r)
    {
        static IReadOnlyList<string> Names(JsonNode? list) =>
            list?.AsArray().Select(n => n!.GetValue<string>()).ToList() ?? [];
        return r == null
            ? Nothing
            : new Reach(
                r["shared"]?.GetValue<bool>() ?? false,
                r["ask"]?.GetValue<bool>() ?? false,
                Names(r["who"]),
                Names(r["what"]),
                Names(r["added"]),
                r["public"]?.GetValue<bool>() ?? false,
                r["waiting"]?.GetValue<bool>() ?? false,
                r["said_no"]?.GetValue<bool>() ?? false,
                Names(r["named"]));
    }

    /// <summary>What a group's people are told, as `groups` and `call` say it, typed; nothing said is <see cref="Nothing"/>.</summary>
    public static Reach From(Records.GroupReach? r) => r == null
        ? Nothing
        : new Reach(r.Shared, r.Ask, r.Who, r.What, r.Added, r.Public, r.Waiting, r.SaidNo, r.Named ?? []);

    /// <summary>What a contact is told, as `conversations` says it, typed: no question is asked of it.</summary>
    public static Reach From(Records.ContactReach r) => new(r.Shared, false, [], [], [], false, r.Waiting, r.SaidNo, r.Named);

    /// <summary>The same if it says the same: the lists by what is in them.</summary>
    public bool Equals(Reach? other) =>
        other is not null && Shared == other.Shared && Ask == other.Ask && Who.SequenceEqual(other.Who)
        && What.SequenceEqual(other.What) && Added.SequenceEqual(other.Added) && Public == other.Public
        && Waiting == other.Waiting && SaidNo == other.SaidNo && Named.SequenceEqual(other.Named);

    public override int GetHashCode() => HashCode.Combine(Shared, Ask, Who.Count, What.Count, Added.Count);
}

/// <summary>
/// One member of a group, by what this person calls them, with what can be
/// done about them here.
/// </summary>
public sealed record Member(
    string Name,
    string? Shown,
    Id Id,
    bool You,
    bool Contact,
    string Role,
    bool Introduce,
    bool Removable = false,
    bool Meetable = false,
    bool Left = false,
    bool TakenOut = false)
{
    /// <summary>Take out of the group…: for the owner, of anyone but themselves and the owner.</summary>
    public bool CanTakeOut { get; init; }

    /// <summary>The roles this person may give them; Change role… where there are any.</summary>
    public IReadOnlyList<string> RolesOffered { get; init; } = [];

    public bool CanChangeRole => RolesOffered.Count > 0;

    /// <summary>Make admin…: for the owner and admins, of a member who is not one yet.</summary>
    public bool CanMakeAdmin { get; init; }

    public string MakeAdminName => $"Make {Name} an admin";

    /// <summary>
    /// How what this person writes gets to them, from this device's own view
    /// (D89): `contact`, `host`, `through` another member (named in
    /// `Through`), or `none`; and whether anything carries what they write
    /// here. Null where the service does not say.
    /// </summary>
    public string? Reach { get; init; }

    public string? Through { get; init; }

    public bool? ReachesYou { get; init; }

    /// <summary>Beneath the name: how they are reached, in words, or nothing.</summary>
    public string ReachLine => Leaving.ReachWords(this);

    /// <summary>Beside the name: Owner, Admin or Reader, as GTK says it; nothing for a member.</summary>
    public string RoleLabel => Role switch
    {
        "owner" => "Owner",
        "admin" => "Admin",
        "reader" => "Reader",
        _ => "",
    };

    public string TakeOutName => $"Take {Name} out of the group";

    public string ChangeRoleName => $"Change the role of {Name}";

    /// <summary>What a screen reader says of them in the list: their name, and their role where it is not a member's.</summary>
    public override string ToString() => RoleLabel.Length > 0 ? $"{Name}, {RoleLabel}" : Name;

    public bool Equals(Member? o) => o is not null && Name == o.Name && Shown == o.Shown && Id == o.Id && You == o.You
        && Contact == o.Contact && Role == o.Role && Introduce == o.Introduce && Removable == o.Removable
        && Meetable == o.Meetable && Left == o.Left && TakenOut == o.TakenOut && CanTakeOut == o.CanTakeOut
        && RolesOffered.SequenceEqual(o.RolesOffered) && CanMakeAdmin == o.CanMakeAdmin && Reach == o.Reach && Through == o.Through
        && ReachesYou == o.ReachesYou;

    public override int GetHashCode() => HashCode.Combine(Name, Id, Role, CanTakeOut, Reach);

    /// <summary>
    /// How the service finds them in the group: a contact by what this person
    /// calls them, anyone else by the name the group shows.
    /// </summary>
    public string Called => Contact ? Name : Shown ?? Name;

    /// <summary>A member, as `group-members` lists them, typed.</summary>
    public static Member From(Records.Member m) => new(m.Name, m.Shown, new Id(m.Id), m.You, m.Contact, m.Role, m.Introduce,
        Left: m.Left, TakenOut: m.TakenOut ?? false)
    {
        Reach = m.Reach is { Length: > 0 } r ? r : null,
        Through = m.Through is { Length: > 0 } t ? t : null,
        ReachesYou = m.ReachesYou,
    };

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

/// <summary>
/// One answer to something that waits: its words, and the requests that say
/// it to the service, typed, in order, each made whole when the answer is
/// (Asked). An answer that changes nothing holds none.
/// </summary>
public sealed record Answer(string Words, IReadOnlyList<WireRecord> Requests, bool Suggested = false)
{
    /// <summary>An answer that sends every one of these requests, in order.</summary>
    public static Answer All(string words, IEnumerable<WireRecord> requests) => new(words, requests.ToList());

    public static Answer Of(string words, WireRecord request) => new(words, [request]);

    /// <summary>The answer suggested: the first of them.</summary>
    public static Answer First(string words, WireRecord request) => Of(words, request) with { Suggested = true };

    /// <summary>What the request asks for, by its name in the tables (`group-join`); nothing for an answer that sends none.</summary>
    public string Cmd => Requests.Count > 0 ? Requests[0].WireName : "";

    /// <summary>The same if it says the same: the requests by what they hold.</summary>
    public bool Equals(Answer? o) => o is not null && Words == o.Words && Suggested == o.Suggested && Requests.SequenceEqual(o.Requests);

    public override int GetHashCode() => HashCode.Combine(Words, Suggested, Requests.Count);
}

/// <summary>
/// Something waiting for the person's answer, shown above everything until
/// they give it: a group someone added them to, someone new in a group who
/// can see where their always-on device is, or an introduction. The first
/// answer is the one suggested, and the last says no.
/// </summary>
public sealed record Asking(
    string Kind,
    Id Id,
    string Text,
    string? Note,
    IReadOnlyList<Answer> Answers,
    string Public = "",
    string Question = "",
    string Group = "",
    IReadOnlyList<string>? Info = null)
{
    public bool IsOffer => Kind == "offer";

    /// <summary>A group invitation's More info: what joining means, in plain lines. Nothing for the rest.</summary>
    public IReadOnlyList<string> MoreInfo => Info ?? [];

    public bool HasMoreInfo => MoreInfo.Count > 0;

    public string MoreTitle => Words.InvitedTo(Group);

    public string MoreName => $"More info about the invitation to {Group}";

    public string Yes => Answers[0].Words;

    /// <summary>
    /// A group offered. Where the service says the person must be asked
    /// first, joining takes their answer: with it or without it.
    /// </summary>
    public static Asking Offer(JsonNode o) => Offer(
        Interface.IdIn(o["group"]!.GetValue<string>()),
        o["name"]?.GetValue<string>() ?? "",
        Reach.From(o["reach"]),
        o["from"]?.GetValue<string>() ?? "",
        o["public"]?.GetValue<bool>() == true,
        o["members"] is JsonValue m && m.TryGetValue<long>(out var n) ? n : null);

    /// <summary>A group offered, as `groups` lists it, typed.</summary>
    public static Asking Offer(Records.Offer o) =>
        Offer(new Id(o.Group), o.Name, Reach.From(o.Reach), o.From, o.Public, o.Members);

    private static Asking Offer(Id id, string name, Reach reach, string from, bool isPublic, long? members)
    {
        var no = Answer.Of(Words.NoThanks, Asked.GroupDecline(id));
        Answer[] answers = reach.Ask
            ?
            [
                Answer.First(Words.JoinSharing, Asked.GroupJoin(id, true)),
                Answer.Of(Words.JoinNotSharing, Asked.GroupJoin(id, false)),
                no,
            ]
            : [Answer.First("Join", Asked.GroupJoin(id, null)), no];
        return new Asking(
            "offer",
            id,
            Words.Offered(from, name),
            null,
            answers,
            isPublic ? Words.PublicGroup(name) : "",
            reach.Ask ? Words.NotConnected(reach.Who, reach.What) : "",
            name,
            Words.GroupInfo(from, name, members, isPublic));
    }

    /// <summary>
    /// What is asked as part of refusing someone who is in groups where this
    /// person's always-on device is shared, from the service's answer to the
    /// refusal: once, then, and not again. Nothing where there is no such
    /// group.
    /// </summary>
    public static Asking? StillSees(string who, Id id, JsonNode reply) => StillSees(who, id,
        reply["reach"]?.AsArray().Select(g => (Interface.IdIn(g!["group"]!.GetValue<string>()), g["name"]?.GetValue<string>() ?? "")).ToList() ?? []);

    /// <summary>The same, of `contact`'s answer to `refuse`, typed.</summary>
    public static Asking? StillSees(string who, Id id, Records.ContactReply reply) =>
        StillSees(who, id, (reply.Reach ?? []).Select(g => (new Id(g.Group), g.Name)).ToList());

    private static Asking? StillSees(string who, Id id, List<(Id Group, string Name)> groups)
    {
        if (groups.Count == 0)
        {
            return null;
        }
        var stop = groups.Select(g => Asked.GroupReach(g.Group, false));
        return new Asking(
            "refused",
            id,
            Words.StillSees(who, groups.Select(g => g.Name)),
            null,
            [
                Answer.All(Words.StopSharingThere, stop) with { Suggested = true },
                new Answer(Words.KeepSharing, []),
            ]);
    }

    /// <summary>
    /// Those added to a group who can see the address and of whom the person
    /// has not been told. Each is said, and one answer covers them: either
    /// is their having been told, and nothing waits for it.
    /// </summary>
    public static Asking Added(Group g) => new(
        "added",
        g.Id,
        string.Join("\n", g.Reach.Added.Select(name => Words.WasAddedAndCanSee(name, g.Name))),
        null,
        [
            Answer.First(Words.KeepSharing, Asked.GroupReach(g.Id, true)),
            Answer.Of(Words.StopSharing, Asked.GroupReach(g.Id, false)),
        ]);

    public static Asking Introduction(JsonNode i) => Introduction(i["from"]?.GetValue<string>() ?? "",
        i["name"]?.GetValue<string>() ?? "", i["note"]?.GetValue<string>(), Interface.IdIn(i["id"]!.GetValue<string>()), i["kind"]?.GetValue<string>());

    /// <summary>An introduction waiting, as `introductions` lists it, typed.</summary>
    public static Asking Introduction(Records.Introduction i) => Introduction(i.From, i.Name, i.Note, new Id(i.Id), i.Kind);

    private static Asking Introduction(string from, string name, string? note, Id id, string? kind)
    {
        var no = Answer.Of(Words.NoThanks, Asked.IntroductionDecline(id));
        return kind == "introduced"
            ? new Asking("introduced", id, Words.IntroducedWhoSaidYes(from, name), note,
                [Answer.First("Connect", Asked.IntroductionAccept(id)), no])
            : new Asking("meet", id, Words.WouldLikeYouToMeet(from, name), note,
                [Answer.First("Meet", Asked.IntroductionAccept(id)), no]);
    }

    /// <summary>The same if it asks the same: the answers by what they say.</summary>
    public bool Equals(Asking? other) =>
        other is not null && Kind == other.Kind && Id == other.Id && Text == other.Text && Note == other.Note
        && Public == other.Public && Question == other.Question && Answers.SequenceEqual(other.Answers);

    public override int GetHashCode() => HashCode.Combine(Kind, Id, Text, Question);
}

/// <summary>
/// A group to tick for an always-on device that is new. A host names itself,
/// unasked, where every other member is a contact (D75), so a group it is
/// already shared with comes ticked, as the service's reach says; once the
/// person ticks or unticks it, their choice holds.
/// </summary>
public sealed class GroupToTick(Id id, string name, Reach? reach = null)
{
    public Id Id { get; } = id;
    public string Name { get; } = name;

    /// <summary>What the group's people are told of the always-on device, as the service said it.</summary>
    public Reach Reach { get; } = reach ?? Reach.Nothing;

    /// <summary>The person's tick, where they gave one.</summary>
    public bool? Choice { get; set; }

    /// <summary>Whether the group is shared with already: shared, or a yes waiting.</summary>
    public bool Shared => Reach.Shared || Reach.Waiting;

    public bool Ticked { get => Choice ?? Shared; set => Choice = value; }

    /// <summary>
    /// What Share changes for it: shares it where it is ticked and not
    /// shared, stops where it is shared and not ticked, and leaves the rest
    /// (null).
    /// </summary>
    public bool? Change => Ticked != Shared ? Ticked : null;
}

/// <summary>
/// An always-on device that is new, as the service lists it
/// (`recovery-sheet`), and the person's groups to share it with, each to
/// tick. The service shares it by itself only with groups where everyone
/// else is the person's contact (D75); those come ticked.
/// </summary>
public sealed record NewDevice(string Name, Id Key, IReadOnlyList<GroupToTick> Groups)
{
    public string Asks => Words.ShareWithYourGroups(Name);

    /// <summary>The always-on devices the service lists: what each is called, and what tells it apart.</summary>
    public static List<(string Name, Id Key)> Listed(Records.RecoverySheetReply sheet) =>
        sheet.Hosts.Select(h => (h.Name, new Id(h.Key))).ToList();

    public static List<(string Name, Id Key)> Listed(JsonNode sheet) =>
        sheet["hosts"]?.AsArray()
            .Select(h => (h!["name"]?.GetValue<string>() ?? "", Interface.IdIn(h["key"]?.GetValue<string>() ?? ""))).ToList() ?? [];

    /// <summary>
    /// Those that are new to this window: there now, and not seen. None
    /// where nothing was ever noted: a window opened for the first time
    /// cannot tell which is new, and asks about none.
    /// </summary>
    public static List<(string Name, Id Key)> New(
        IReadOnlySet<string>? seen, IEnumerable<(string Name, Id Key)> now) =>
        seen == null ? [] : now.Where(d => !seen.Contains(d.Key.Hex)).ToList();

    /// <summary>
    /// The same if it asks the same: the same groups, each shared or not as
    /// before. A group the device names itself in since is drawn ticked.
    /// </summary>
    public bool Equals(NewDevice? other) =>
        other is not null && Name == other.Name && Key == other.Key
        && Groups.Select(g => (g.Id, g.Shared)).SequenceEqual(other.Groups.Select(g => (g.Id, g.Shared)));

    public override int GetHashCode() => HashCode.Combine(Name, Key);
}

/// <summary>
/// What the service's program says of the data it would start on, asked
/// before it is started where the window starts it: whether another version
/// wrote it, and what is there, counted and not read.
/// </summary>
public sealed record Store(
    string Kind,
    string WrittenBy = "",
    string Refusal = "",
    bool Identity = false,
    long Spaces = 0,
    long Bytes = 0,
    long Local = 0)
{
    /// <summary>Another version wrote it, or it cannot be read at all, and this one will not start on it.</summary>
    public bool Refused => Kind is "other" or "unreadable";

    /// <summary>
    /// An earlier version wrote it: the one case where starting again is
    /// offered. A later version's is used by updating, and what cannot be
    /// told is left alone.
    /// </summary>
    public bool Earlier => Kind == "other" && WrittenBy == "earlier";

    /// <summary>
    /// What `--store` wrote: one record, read by the tables. One that cannot
    /// be read is taken as nothing to refuse, as one never written is: the
    /// service says for itself when started.
    /// </summary>
    public static Store Said(byte[] said)
    {
        try
        {
            return From(Wire.Said(Descs.P_STORE, said));
        }
        catch (Exception e) when (e is ServiceError or Malformed or NotAsDeclared)
        {
            return new Store("");
        }
    }

    /// <summary>What `--store` wrote, typed.</summary>
    public static Store From(Records.Program.Store s) => new(s.Store_, s.WrittenBy ?? "", s.Refusal ?? "", s.Holds.Identity,
        s.Holds.Spaces, s.Holds.Bytes + s.Holds.UnsavedBytes, s.Holds.Local);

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

/// <summary>One message, with the line under it worked out.</summary>
public sealed record Message(
    Id Id,
    bool Mine,
    string Text,
    long? Time,
    string? State,
    string Line,
    Id? ReplyTo = null,
    bool Edited = false,
    IReadOnlyList<Reactions>? Reactions = null,
    string? Quote = null,
    IReadOnlyList<Attached>? Attachments = null,
    string? Writer = null)
{
    public IReadOnlyList<Reactions> Shown => Reactions ?? [];

    public IReadOnlyList<Attached> Files => Attachments ?? [];

    public bool HasText => Text.Length > 0 || Files.Count == 0;

    public bool HasReactions => Shown.Count > 0;

    /// <summary>A hosting, as a card among the messages, in place of a message.</summary>
    public HostCard? Card { get; init; }

    public bool IsCard => Card != null;

    /// <summary>A live card, drawn as one; an older or answered one is a quiet line.</summary>
    public bool IsLiveCard => Card is { Live: true };

    public bool IsCardLine => Card is { Live: false };

    /// <summary>Who wrote it, as a screen reader says it: You, the person, or in a group the writer.</summary>
    public string Sender { get; init; } = "";

    /// <summary>"Today", "Yesterday"… above the first message of a day; empty for the rest.</summary>
    public string DayBefore { get; init; } = "";

    /// <summary>The first of a run of messages from one sender: in a group, its writer's name above it.</summary>
    public bool StartsRun { get; init; } = true;

    /// <summary>The last of a run: the time and status inside its bubble, and room after it.</summary>
    public bool EndsRun { get; init; } = true;

    /// <summary>In a group, the writer's name above the first bubble of their run.</summary>
    public string WriterShown => StartsRun && Writer != null ? Writer : "";

    /// <summary>The time inside the bubble: 10:42, with "Edited".</summary>
    public string Clock => Time is { } t ? (Edited ? $"Edited {Words.Clock(t)}" : Words.Clock(t)) : "";

    /// <summary>The status of one of this person's own: a clock, one check, two checks (Segoe Fluent Icons).</summary>
    public string StatusGlyph => !Mine ? "" : State switch
    {
        "waiting" => "\uE823",
        "read" => "\uE73E\uE73E",
        null => "",
        _ => "\uE73E",
    };

    /// <summary>The status in words, for a screen reader, and for one waiting: "Waiting for Sam".</summary>
    public string StatusName => !Mine || State == null ? "" : State switch
    {
        "waiting" => Line.Split(" · ").LastOrDefault() ?? "Waiting",
        "read" => "Read",
        _ => "Sent",
    };

    /// <summary>Shown in words beside the time: only waiting, which a person must notice.</summary>
    public string StatusWords => State == "waiting" ? StatusName : "";

    /// <summary>What a screen reader says of it: "Sam, 10:42: Hello. Read."</summary>
    public override string ToString()
    {
        if (Card != null)
        {
            return Card.IsLine ? $"{Card.Line}, {Line}" : Card.Line;
        }
        var who = Sender.Length > 0 ? Sender : Mine ? "You" : Writer ?? "";
        var what = HasText ? Text : string.Join(", ", Files.Select(f => f.Name));
        var when = Clock.Length > 0 ? $", {Clock}" : "";
        var status = StatusName.Length > 0 ? $" {StatusName}." : "";
        return $"{who}{when}: {what}.{status}";
    }

    /// <summary>
    /// The messages as a conversation draws them: a day separator before the
    /// first of each day, and runs of one sender's messages within five
    /// minutes of each other, the time and status in the last of each run.
    /// A card breaks a run.
    /// </summary>
    public static List<Message> Laid(IReadOnlyList<Message> said, DateTime now)
    {
        var out_ = new List<Message>(said.Count);
        static string WhoOf(Message m) => m.IsCard ? "\0card" : m.Mine ? "\0me" : m.Writer ?? "\0them";
        DateTime? lastDay = null;
        for (var i = 0; i < said.Count; i++)
        {
            var m = said[i];
            var day = m.Time is { } t ? DateTimeOffset.FromUnixTimeMilliseconds(t).LocalDateTime.Date : (DateTime?)null;
            var sep = day != null && day != lastDay ? Words.Day(m.Time!.Value, now) : "";
            if (day != null)
            {
                lastDay = day;
            }
            bool Joins(Message a, Message b) => !a.IsCard && !b.IsCard && WhoOf(a) == WhoOf(b)
                && a.Time is { } ta && b.Time is { } tb && Math.Abs(tb - ta) <= 5 * 60_000
                && DateTimeOffset.FromUnixTimeMilliseconds(ta).LocalDateTime.Date
                    == DateTimeOffset.FromUnixTimeMilliseconds(tb).LocalDateTime.Date;
            var starts = i == 0 || sep.Length > 0 || !Joins(said[i - 1], m);
            var ends = i == said.Count - 1 || !Joins(m, said[i + 1]) || said[i + 1].State != m.State && m.Mine;
            out_.Add(m with { DayBefore = sep, StartsRun = starts, EndsRun = ends });
        }
        return out_;
    }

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

    /// <summary>A message as `messages` lists it, typed.</summary>
    public static Message From(Records.Message m, string name, DateTime now, bool group = false)
    {
        var id = new Id(m.Id);
        var reactions = m.Reactions.Select(r => new Reactions(r.Text, (int)r.Count, r.Mine, id)).ToList();
        var files = m.Attachments.Select((a, i) => new Attached(a.Name, a.Size, i, id, a.Type, InGroup: group)).ToList();
        var writer = m.Mine ? null : m.From;
        return new Message(
            id,
            m.Mine,
            m.Text,
            m.Time,
            m.State,
            Words.MessageLine(m.Time, m.State, name, now, m.Edited),
            Id.Of(m.ReplyTo),
            m.Edited,
            reactions,
            null,
            files,
            writer)
        {
            Sender = m.Mine ? "You" : writer ?? name,
        };
    }

    /// <summary>The same message, drawn the same: reactions by what they say.</summary>
    public bool Equals(Message? other) =>
        other is not null && Id == other.Id && Mine == other.Mine && Text == other.Text
        && Line == other.Line && ReplyTo == other.ReplyTo && Quote == other.Quote && Writer == other.Writer
        && Shown.SequenceEqual(other.Shown) && Files.SequenceEqual(other.Files) && Card == other.Card
        && DayBefore == other.DayBefore && StartsRun == other.StartsRun && EndsRun == other.EndsRun
        && Sender == other.Sender;

    public override int GetHashCode() => HashCode.Combine(Id, Text, Line, Quote);
}

/// <summary>
/// A file that came with a message. One in a group cannot be saved yet: the
/// service saves only those of a conversation with one person.
/// </summary>
public sealed record Attached(string Name, long? Size, int Index, Id MessageId, string Kind = "", string? Picture = null, bool Savable = true, bool InGroup = false)
{
    public string Line => Size is { } n ? $"{Name} · {Words.Size(n)}" : Name;

    /// <summary>A picture, which a conversation shows.</summary>
    public bool IsPicture => Kind.StartsWith("image/", StringComparison.Ordinal);

    /// <summary>
    /// A picture in a conversation with one person, which can be the picture
    /// this person sees for them.
    /// </summary>
    public bool CanBeTheirPicture => IsPicture && !InGroup;
}

/// <summary>One reaction to a message, with how many gave it.</summary>
public sealed record Reactions(string Text, int Count, bool Mine, Id MessageId)
{
    public string Label => Count > 1 ? $"{Text} {Count}" : Text;
}

public sealed record FileEntry(string Name, bool Folder, string Facts, bool Category = false, Id? Who = null,
    Id? Group = null, long? Size = null, long? Time = null, string? Thumb = null)
{
    /// <summary>A small picture of it, once made: a picture or a PDF's first page, in this window's cache.</summary>
    public bool HasThumb => Thumb != null;

    /// <summary>The glyph, where no small picture is shown.</summary>
    public bool ShowsIcon => Thumb == null;

    /// <summary>What it is, at a glance: a Segoe Fluent Icons glyph; a group's folder has the group's.</summary>
    public string Icon => Category || Group != null ? "\uE716" : Who != null ? "\uE77B" : Folder ? "\uE8B7" : "\uE8A5";

    /// <summary>What a screen reader says of its row.</summary>
    public override string ToString()
    {
        var kind = Category ? "folder of people" : Group != null ? "group's folder" : Who != null ? "shared folder"
            : Folder ? "folder" : "file";
        return Facts.Length > 0 ? $"{Name}, {kind}, {Facts}" : $"{Name}, {kind}";
    }

    /// <summary>Something a file can be done with: not a folder of people, nor someone's or a group's.</summary>
    public bool Handled => !Category && Who == null && Group == null;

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

    /// <summary>A name in a folder, as `files` lists it, typed.</summary>
    public static FileEntry From(Records.File f, DateTime now)
    {
        var facts = new List<string>();
        if (!f.Folder && f.Size is { } size)
        {
            facts.Add(Words.Size(size));
        }
        if (!f.Folder && f.Time is { } time)
        {
            facts.Add(Words.When(time, now));
        }
        return new FileEntry(f.Name, f.Folder, string.Join(" · ", facts), f.Category ?? false,
            Id.Of(f.Who), Id.Of(f.Group), f.Size, f.Time);
    }
}

/// <summary>
/// Small pictures of files in Files, as the Android window makes them: of a
/// picture, or of a PDF's first page, made off the window's thread from a copy
/// saved out of Cardinal, and kept in a cache by the file's path, size and
/// time, so a file changed is drawn again. Showing a folder fetches nothing:
/// where this device keeps files on demand, only pictures it keeps as they
/// come (up to 16 MiB) are drawn.
/// </summary>
public static class Thumbs
{
    /// <summary>How big a small picture is made, on its longer side, in pixels: twice as it is shown.</summary>
    public const int Size = 96;

    /// <summary>Larger files are not drawn small.</summary>
    public const long AtMost = 50_000_000;

    /// <summary>What a device on demand keeps of pictures as they come.</summary>
    public const long KeptAsTheyCome = 16L << 20;

    private static readonly string[] Pictures = ["jpg", "jpeg", "png", "gif", "bmp", "tif", "tiff", "webp", "heic"];

    private static string Extension(string name)
    {
        var dot = name.LastIndexOf('.');
        return dot < 0 ? "" : name[(dot + 1)..].ToLowerInvariant();
    }

    public static bool IsPicture(string name) => Pictures.Contains(Extension(name));

    public static bool IsPdf(string name) => Extension(name) == "pdf";

    /// <summary>
    /// Whether a small picture of the file is drawn: a picture or a PDF, not
    /// too big, and, where this device keeps files on demand (`retention`), a
    /// picture it keeps as it comes.
    /// </summary>
    public static bool Drawn(FileEntry f, string retention)
    {
        if (f.Folder || f.Category || f.Who != null || f.Group != null)
        {
            return false;
        }
        var picture = IsPicture(f.Name);
        if (!(picture || IsPdf(f.Name)))
        {
            return false;
        }
        var size = f.Size ?? 0;
        if (size > AtMost)
        {
            return false;
        }
        return retention != "on-demand" || (picture && size <= KeptAsTheyCome);
    }

    /// <summary>The cache's name for the small picture of the file at `path`, as it is now.</summary>
    public static string FileName(string path, FileEntry f)
    {
        var key = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{path}|{f.Size}|{f.Time}"));
        return $"file-{Convert.ToHexString(key, 0, 8).ToLowerInvariant()}.png";
    }
}

/// <summary>What a folder of the Cardinal folder is, as the service says.</summary>
public sealed record Place(string Kind = "", Id? Who = null, string? Name = null, Id? Group = null)
{
    /// <summary>The one folder's category of groups' folders (D88).</summary>
    public const string Groups = "Groups";

    public bool Shared => Kind == "shared";

    /// <summary>Who it goes for too, when something here is deleted: the person, or everyone in the group.</summary>
    public string? With => !Shared ? null : Group != null ? $"everyone in {Name}" : Name;

    public bool Category => Kind == "category";

    public static Place From(JsonNode? p) => new(
        p?["kind"]?.GetValue<string>() ?? "",
        p?["who"]?.GetValue<string>() is { } who ? Interface.IdIn(who) : null,
        p?["name"]?.GetValue<string>(),
        p?["group"]?.GetValue<string>() is { } group ? Interface.IdIn(group) : null);

    /// <summary>What a folder is, as `files` says it, typed.</summary>
    public static Place From(Records.Place p) => new(p.Kind, Id.Of(p.Who), p.Name, Id.Of(p.Group));

    /// <summary>The page's title, and the line under it.</summary>
    public (string Title, string Note) Heading(string path)
    {
        var last = path.Split('/').LastOrDefault(p => p.Length > 0);
        return (Kind, last) switch
        {
            (_, null) => ("Files", "Your Cardinal folder, the same on every device you own"),
            ("category", _) when path == Groups => (last, "A folder for each group you're in"),
            ("category", _) => (last, "A folder for each person you know, shared with them"),
            ("shared", _) when Group != null => (last, $"Shared with everyone in {Name ?? last}"),
            ("shared", _) => (last, $"Shared with {Name ?? last}: you both see what is here"),
            _ => (last, path),
        };
    }
}

public sealed record Device(string Name, string Note, string Seen, Id Key = default, bool This = false,
    string Unreadable = "")
{
    /// <summary>One of the person's devices, as `status` lists it, typed.</summary>
    public static Device From(Records.Device d)
    {
        var note = d.This ? "This device"
            : d.Power is "admin" or "root" ? "Manages your other devices"
            : "One of your devices";
        var online = d.This || d.Online;
        return new Device(d.Name, note, online ? "Online" : "Offline", new Id(d.Key), d.This, Words.UnreadableOf(d.Unreadable?.Says));
    }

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
            Interface.IdIn(d["key"]?.GetValue<string>() ?? ""), self, Words.Unreadable(d["unreadable"]?["says"]));
    }
}

/// <summary>
/// The words a person sees, the same on every client. Nothing here says host,
/// key or session (experience.md).
/// </summary>
public static class Words
{
    /// <summary>
    /// Said in place of everything where the service is older than any this
    /// window can read (before 0.1.27): plainly, what to do.
    /// </summary>
    public const string UpdateTheService =
        "Cardinal's service on this computer is older than this window. Update the service.";

    /// <summary>
    /// That a device speaks a Cardinal this one cannot read, as the service
    /// says it (a device's `unreadable` `says`, a contact's `unreadable`), or
    /// nothing: it clears by itself once they sync.
    /// </summary>
    public static string Unreadable(JsonNode? said) =>
        said is JsonValue v && v.TryGetValue<string>(out var s) ? s.Trim() : "";

    /// <summary>The same, of what a typed record says.</summary>
    public static string UnreadableOf(string? said) => said?.Trim() ?? "";

    /// <summary>Files that two devices changed apart, which are kept both ways.</summary>
    public static string TwoVersions(int n) => n switch
    {
        0 => "",
        1 => "One file has two versions. Both are in the folder, under two names.",
        _ => $"{n} files have two versions. Both are in the folder, under two names.",
    };

    public static string State(string state, string name) => state switch
    {
        "waiting" => $"Waiting for {name}",
        "read" => "Read",
        _ => "Sent",
    };

    public static string QrButton(bool showing) => showing ? "Hide QR code" : "Show QR code";

    /// <summary>A path in a folder.</summary>
    public static string Joined(string folder, string name) => folder.Length == 0 ? name : $"{folder}/{name}";

    /// <summary>What the call page says when this computer's sound goes wrong.</summary>
    public const string NoCamera = "Cardinal cannot use this computer's camera, so they cannot see you.";
    public const string CameraButton = "Camera";
    public const string CameraTip = "Show them your camera";
    public const string NoMicrophone = "Cardinal cannot use this computer's microphone, so they cannot hear you.";
    /// <summary>Speaker, in a call: the output Windows uses for everything, and none at all.</summary>
    public const string DefaultOutput = "Windows' default output";

    /// <summary>Camera, disabled on a call without video: why.</summary>
    public const string VoiceOnlyCamera = "This is a voice call. Call again with video to share your camera.";

    public const string NoOutputs = "No speakers found";

    public const string NoSpeakers = "Cardinal cannot use this computer's speakers, so you cannot hear them.";
    public const string QuietMicrophone = "No sound is coming from your microphone. Check that it is on and not muted.";

    /// <summary>How long an invitation lasts, said under it.</summary>
    public const string InvitationLasts = "It works once, and stops working after 30 days.";

    /// <summary>The reactions a window offers.</summary>
    public static readonly string[] ReactionChoices = ["👍", "❤️", "😂", "😮", "😢", "🙏"];

    /// <summary>What a reply says of the message it answers.</summary>
    public static string ReplyingTo(Message? original, string name)
    {
        if (original == null)
        {
            return "Replying to a message that was deleted";
        }
        var who = original.Mine ? "you" : original.Writer ?? name;
        var text = original.Text.Length > 60 ? original.Text[..60] + "…" : original.Text;
        return $"Replying to {who}: {text}";
    }

    public static string MessageLine(long? time, string? state, string name, DateTime now, bool edited = false)
    {
        var parts = new List<string>();
        if (time != null)
        {
            parts.Add(When(time.Value, now));
        }
        if (edited)
        {
            parts.Add("Edited");
        }
        if (state != null)
        {
            parts.Add(State(state, name));
        }
        return string.Join(" · ", parts);
    }

    public static string When(long ms, DateTime now)
    {
        var then = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
        var culture = CultureInfo.CurrentCulture;
        var clock = then.ToString("t", culture);
        var days = (now.Date - then.Date).Days;
        return days switch
        {
            0 => clock,
            1 => $"Yesterday {clock}",
            >= 2 and <= 6 => $"{then.ToString("dddd", culture)} {clock}",
            _ => $"{then.ToString("MMM d", culture)} {clock}",
        };
    }

    public static string Size(long bytes)
    {
        if (bytes < 1000)
        {
            return $"{bytes} bytes";
        }
        string[] units = ["kB", "MB", "GB", "TB"];
        var v = bytes / 1000.0;
        var unit = 0;
        while (v >= 1000 && unit < units.Length - 1)
        {
            v /= 1000;
            unit += 1;
        }
        return string.Create(CultureInfo.InvariantCulture, $"{v:0.0} {units[unit]}");
    }

    /// <summary>What is said of fetching and saving, as `status` says it, typed.</summary>
    public static string Sync(Records.StatusReply status) => SyncOf(status.Progress.FilesPending, status.PendingChanges);

    public static string Sync(JsonNode status) =>
        SyncOf(status["progress"]?["files_pending"]?.GetValue<long>() ?? 0, status["pending_changes"]?.GetValue<bool>() == true);

    private static string SyncOf(long files, bool pending)
    {
        if (files == 1)
        {
            return "Fetching 1 file";
        }
        if (files > 1)
        {
            return $"Fetching {files} files";
        }
        return pending ? "Saving your changes" : "Up to date";
    }

    /// <summary>What is said of changes in the folder that could not be saved, or nothing where every change was.</summary>
    public static string NotSaved(JsonNode status) =>
        NotSavedOf(status["not_saved"]?.GetValue<long>() ?? 0, status["not_saved_undone"]?.GetValue<long>() ?? 0);

    /// <summary>The same, as `status` says it, typed.</summary>
    public static string NotSaved(Records.StatusReply status) => NotSavedOf(status.NotSaved, status.NotSavedUndone);

    private static string NotSavedOf(long all, long undoneSaid)
    {
        // Of them, deletions and choices between two versions are undone,
        // not kept, and are said apart.
        var undone = Math.Min(undoneSaid, all);
        var kept = (all - undone) switch
        {
            0 => "",
            1 => "1 change in your Cardinal folder could not be saved. It is still on this device.",
            var n => $"{n} changes in your Cardinal folder could not be saved. They are still on this device.",
        };
        var gone = undone switch
        {
            0 => "",
            1 => "1 deletion or choice between two versions could not be saved, and is undone: that file is as it was.",
            var n => $"{n} deletions or choices between two versions could not be saved, and are undone: "
                + "those files are as they were.",
        };
        return string.Join(" ", new[] { kept, gone }.Where(s => s.Length > 0));
    }

    public static string Copies(JsonNode status) =>
        CopiesOf(status["copies"]?["count"]?.GetValue<long>() ?? 0, Holders(status));

    /// <summary>The same, as `status` says it, typed.</summary>
    public static string Copies(Records.StatusReply status) =>
        CopiesOf(status.Copies?.Count ?? 0, HoldersOf(status.Copies?.Holders ?? []));

    private static string CopiesOf(long copies, IEnumerable<string> holders)
    {
        var count = copies switch
        {
            0 => "No copies of your files have been checked yet",
            1 => "Your files older than an hour are on one device",
            var n => $"Your files older than an hour are on {n} devices",
        };
        return string.Join("\n", new[] { count }.Concat(holders));
    }

    /// <summary>
    /// What is said of each device meant to keep a copy of everything that
    /// does not count as one now: one that has never passed a check is still
    /// copying, one that passed and now does not is missing pieces, and one
    /// that did not answer its last checks (`unconfirmed`, `missed` of them)
    /// is not counted for now. Silence is never said to lose a copy: one that
    /// passed lately still counts (`passed`) and is not named here.
    /// </summary>
    public static IEnumerable<string> Holders(JsonNode status) =>
        (status["copies"]?["holders"]?.AsArray() ?? []).Select(h => HolderOf(h?["state"]?.GetValue<string>(),
            h?["missed"]?.GetValue<long>() ?? 0, h?["name"]?.GetValue<string>())).OfType<string>().ToList();

    /// <summary>The same, of the holders `status` says, typed.</summary>
    public static IEnumerable<string> HoldersOf(IReadOnlyList<Records.Holder> holders) =>
        holders.Select(h => HolderOf(h.State, h.Missed, h.Name)).OfType<string>().ToList();

    private static string? HolderOf(string? state, long missed, string? name)
    {
        var what = state switch
        {
            "copying" => "still copying",
            "missing" => "missing pieces",
            "unconfirmed" => missed switch
            {
                0 => "has not answered lately, so it is not counted for now",
                1 => "did not answer its last check, so it is not counted for now",
                var n => $"did not answer its last {n} checks, so it is not counted for now",
            },
            _ => null,
        };
        return what == null ? null : $"{(name is { Length: > 0 } called ? called : "A device")}: {what}";
    }

    /// <summary>
    /// Where a call stands. A ring that offers video says nothing more: a
    /// window that can do video always offers it, so that either side can
    /// turn a camera on later, and offering is not asking.
    /// </summary>
    public static string CallLine(string state, long seconds) => state switch
    {
        "calling" => "Ringing",
        "ringing" => "Is calling you",
        _ => $"{seconds / 60}:{seconds % 60:00}",
    };

    /// <summary>On a call with video: seeing the others' video is the person's choice, each call.</summary>
    public const string ShowVideo = "Show video";

    /// <summary>
    /// What is said of a folder dropped on Files: Add files adds files, so a
    /// folder is left out, and the person can add what is in it.
    /// </summary>
    public static string FolderNotAdded(string name) => $"{name} is a folder: open it and add the files in it";

    public const string HideVideo = "Hide video";

    /// <summary>The short button on the quiet line that says who is sharing video.</summary>
    public const string Show = "Show";

    /// <summary>Where their picture would be, while the person has not said yes to seeing it.</summary>
    public const string VideoNotShown = "Video is not shown";

    /// <summary>
    /// Between two, while the person has not said yes to seeing video: what
    /// they would see, though nothing of it comes, so nothing says whether
    /// the other's camera is on.
    /// </summary>
    public static string VideoHidden(string name) => $"Video from {name} is hidden. Show?";

    /// <summary>A group's call, while the person has not said yes to seeing video and nobody is known to share any.</summary>
    public const string GroupVideoNotShown = "Video on this call is not shown. Show?";

    /// <summary>
    /// The quiet line, while video is not shown: who is sharing theirs, and
    /// the question. Nothing is shown or asked for until yes.
    /// </summary>
    public static string SharingVideo(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "",
        1 => $"{names[0]} is sharing video. Show?",
        2 => $"{names[0]} and {names[1]} are sharing video. Show?",
        _ => $"{names[0]}, {names[1]} and {(names.Count == 3 ? "1 other" : $"{names.Count - 2} others")} are sharing video. Show?",
    };

    /// <summary>On Your devices, beside Add: the power the new device joins at, chosen here.</summary>
    public const string JoinAsAdmin = "Let it manage your other devices";

    public const string JoinAsAdminWhy =
        "Then it can add and remove your devices, as this one can. Leave it off for a device other people use too.";

    /// <summary>Under Advanced, beside Add a device: where it is, for when this one cannot find it.</summary>
    public const string DeviceAtWhy = "Where it is, if it can't be found. The new device shows this under its code.";

    /// <summary>On a device being added, once the other has its code: the power it will join at.</summary>
    public static string JoinsAs(JsonNode? power) => JoinsAsOf(Guardians.StrOrNull(power));

    /// <summary>The same, of `status`' pairing's `power`, typed.</summary>
    public static string JoinsAsOf(string? power) => power switch
    {
        "admin" => "This device will be able to manage your other devices: add and remove them.",
        "device" => "This device will join as one of your devices. It will not manage your others.",
        _ => "",
    };

    /// <summary>In Settings, where this device's Bluetooth cannot find people nearby; it is not offered to turn on.</summary>
    public const string BluetoothTooOld =
        "This computer's Bluetooth is too old for Cardinal to find people nearby. Wi-Fi and the internet still work.";

    public static string CallsOff(string name) =>
        $"You reach {name} through always-on devices only, so calls are off. You can change that in Details, under Connection.";

    /// <summary>How many are in a group.</summary>
    public static string People(int n) => n == 1 ? "1 person" : $"{n} people";

    /// <summary>How many are on a group call: this person, and those their device links with.</summary>
    public static string OnTheCall(int n) => $"{n} on the call";

    public static string CallButton(bool group) => group ? "Call everyone" : "Call";

    /// <summary>In a group, ending a call is leaving it: the others go on.</summary>
    public static string EndButton(bool group) => group ? "Leave call" : "End call";

    public const string NoThanks = "Decline";

    /// <summary>What a group anyone can read says of itself.</summary>
    public static string PublicGroup(string group) =>
        $"Anyone can read what is written in {group}, not only the people in it.";

    /// <summary>
    /// What a person with an always-on device is asked before joining a group
    /// with people in it they have not connected with.
    /// </summary>
    public static string NotConnected(IEnumerable<string> names, IEnumerable<string> addresses) =>
        // A group anyone can read asks even where the person has connected
        // with everyone in it: then there is nobody to name.
        names.Any()
            ? $"You have not connected with {string.Join(", ", names)}. If you share your always-on device with "
                + $"this group, they and anyone added later can see its address, {string.Join(", ", addresses)}."
            : "If you share your always-on device with this group, the people in it and anyone added later "
                + $"can see its address, {string.Join(", ", addresses)}.";

    public const string JoinSharing = "Join and share it";
    public const string JoinNotSharing = "Join without sharing it";

    /// <summary>
    /// What a person is told of someone added to a group who can see the
    /// address, and of whom they have not been told.
    /// </summary>
    public static string WasAddedAndCanSee(string name, string group) =>
        $"{name} was added to {group}, and you are not connected with them. They can see your always-on "
        + "device's address.";

    /// <summary>What is said of a yes that waits for the always-on device.</summary>
    public static string WaitingForDevice(string group) =>
        $"Your always-on device cannot be reached right now. It will be shared with {group} when it can.";

    /// <summary>What is asked as part of refusing someone who is in groups that can see the address.</summary>
    public static string StillSees(string name, IEnumerable<string> groups) =>
        $"{name} is in {string.Join(", ", groups)} and can still see your always-on device's address there.";

    public const string StopSharingThere = "Stop sharing it there";

    /// <summary>What is asked about an always-on device that is new.</summary>
    public static string ShareWithYourGroups(string device) => $"Share {device} with your groups?";

    public const string NewDeviceSeen = "People in a group can see its address.";
    public const string Share = "Share";
    public const string NotNow = "Not now";

    /// <summary>What is said beneath a group's members of those who have left it.</summary>
    public static string LeftTheGroup(IEnumerable<string> names) => $"Left the group: {string.Join(", ", names)}";

    public const string KeepSharing = "Keep sharing it";
    public const string StopSharing = "Stop sharing it";

    /// <summary>The same choice later, in About the group.</summary>
    public const string ShareHere = "Share my always-on device with this group";

    /// <summary>In About a person: whether they are told where this person's always-on devices are (D75).</summary>
    public static string TellWhere(string name) => $"Tell {name} where your always-on devices are";

    /// <summary>Under it.</summary>
    public const string TellWhereWhy = "Then their devices can find yours through them when you are not connected directly.";

    /// <summary>Under it, where the person said no.</summary>
    public const string SaidNo = "You said no. Your always-on devices stay out until you tick this again.";

    /// <summary>
    /// What is said of the person's answer about their always-on devices for
    /// someone, by what the service answers (`named`), or nothing where it
    /// says nothing known.
    /// </summary>
    public static string? NamedLine(string? named, string who, string? device = null)
    {
        var it = device ?? "That always-on device";
        return named switch
        {
            "named" => $"{who} can now find your devices through your always-on devices.",
            "waiting" => $"Your always-on device cannot be reached right now. {who} is told where it is as soon as it can be.",
            "no host" => "You have no always-on device to tell them of.", // glossary:technical (a protocol word)
            "none" => $"{who} is no longer told where your always-on devices are. They stay out until you say yes again.",
            "taken out" => $"{it} is no longer named for {who}, and stays out until you say yes again.",
            "not named" => $"{it} was not named for {who}. It stays out until you say yes again.",
            _ => null,
        };
    }

    /// <summary>The quiet question, and what it is for.</summary>
    public const string NetworkQuestion = "Is this your network?";
    public const string NetworkWhy = "If it is, people you trust can reach your devices more directly here. "
        + "Say no at a café or a friend's.";

    /// <summary>A service's fragment as a sentence: a capital first, a full stop last.</summary>
    public static string AsSentence(string said)
    {
        var t = said.Trim();
        if (t.Length == 0)
        {
            return t;
        }
        t = char.ToUpper(t[0], CultureInfo.CurrentCulture) + t[1..];
        return t[^1] is '.' or '!' or '?' ? t : t + ".";
    }

    /// <summary>Why an invitation did not work, as a sentence that says what to do.</summary>
    public static string InvitationTrouble(string said) =>
        said.Length == 0 || said.Contains("not an invitation", StringComparison.OrdinalIgnoreCase)
            || said.Contains("invalid", StringComparison.OrdinalIgnoreCase) || said.Contains("decode", StringComparison.OrdinalIgnoreCase)
            ? "This isn't a Cardinal invitation. Ask them to send it again."
            : AsSentence(said);

    /// <summary>The answers on the one-time row in Chats.</summary>
    public const string NetworkYes = "Yes, it's mine";
    public const string NetworkNo = "No";

    /// <summary>Presence, under a person's name.</summary>
    public const string Online = "Online";
    public const string NotConnectedNow = "Not connected";
    public const string Connecting = "Connecting…";

    /// <summary>"Last seen 10:42", "Last seen Tue".</summary>
    public static string LastSeen(long ms, DateTime now) => $"Last seen {Short(ms, now)}";

    /// <summary>A time as the list of chats says it: 10:42, Yesterday, Tue, 12 Nov.</summary>
    public static string Short(long ms, DateTime now)
    {
        var then = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
        var culture = CultureInfo.CurrentCulture;
        var days = (now.Date - then.Date).Days;
        return days switch
        {
            <= 0 => then.ToString("t", culture),
            1 => "Yesterday",
            <= 6 => then.ToString("ddd", culture),
            _ when then.Year == now.Year => then.ToString("d MMM", culture),
            _ => then.ToString("d MMM yyyy", culture),
        };
    }

    /// <summary>The clock time alone, inside a bubble: 10:42.</summary>
    public static string Clock(long ms) =>
        DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime.ToString("t", CultureInfo.CurrentCulture);

    /// <summary>A day separator: Today, Yesterday, Tuesday, 12 November, 12 November 2025.</summary>
    public static string Day(long ms, DateTime now)
    {
        var then = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
        var culture = CultureInfo.CurrentCulture;
        var days = (now.Date - then.Date).Days;
        return days switch
        {
            <= 0 => "Today",
            1 => "Yesterday",
            <= 6 => then.ToString("dddd", culture),
            _ when then.Year == now.Year => then.ToString("d MMMM", culture),
            _ => then.ToString("d MMMM yyyy", culture),
        };
    }

    /// <summary>
    /// The avatar colour for an id: its first four bytes, big-endian, mod 8,
    /// into the shared palette (blue, cyan, green, yellow, orange, red,
    /// purple, brown). An id that is not hex is read as UTF-8.
    /// </summary>
    /// <summary>The same of an id's bytes: its first four, where it has as many (as every id the service gives has), else of its hex.</summary>
    public static int HueOf(Id id) => id.Length >= 4 ? (int)(id.First4 % 8) : HueOf(id.Hex);

    public static int HueOf(string id)
    {
        var hex = id.Length >= 8 && id[..8].All(Uri.IsHexDigit);
        byte[] b = hex ? Convert.FromHexString(id[..8]) : System.Text.Encoding.UTF8.GetBytes(id.PadRight(4, '\0'))[..4];
        var n = (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]);
        return (int)(n % 8);
    }

    /// <summary>The shared avatar palette, with dark text (#1e1e1e) on each.</summary>
    public static readonly string[] Palette = ["#83b6ec", "#7ad9f1", "#8de6b1", "#f8e359", "#ffcb62", "#f78773", "#e973ab", "#cb9361"];

    // glossary:technical-begin (Settings › Network)
    /// <summary>The words of network settings.</summary>
    public const string MyNetwork = "This is my network";
    public const string MyNetworkWhy = "Your answer holds on all your devices. A network is known by its router, "
        + "so a network that is not yours stays not yours wherever you take this device.";
    public const string AskRouters = "Ask routers on my networks";
    public const string AskRoutersWhy = "On your own networks only, and on all your devices: your devices ask the "
        + "router to let the people you trust reach them, and tell those people the address it gives.";
    public const string ThisDeviceAsks = "This device asks too";
    public const string ThisDeviceAsksWhy = "Off, this device never asks a router, wherever it is.";

    // glossary:technical-end

    /// <summary>The words of the read-marker setting (profiles.md, "Read markers are the person's to give").</summary>
    public const string ReadMarkers = "Let others see when I've read their messages";
    public const string ReadMarkersOff = "When this is off, others won't see what you've read. You still see "
        + "what they've read, where they let you.";

    /// <summary>What is said of data an earlier version of Cardinal wrote.</summary>
    public const string OldData =
        "Cardinal's data on this device was written by an earlier version, and this version cannot read it. "
        + "Nothing was changed. Keep using the earlier version, or copy out the files you want with it and "
        + "then start again here.";

    /// <summary>And of data a later version wrote.</summary>
    public const string LaterData =
        "Cardinal's data on this device was written by a later version, and this version cannot read it. "
        + "Nothing was changed. Update Cardinal on this device to use it.";

    /// <summary>And where it cannot be told which.</summary>
    public const string OtherData =
        "Cardinal's data on this device was written by another version, and this version cannot read it. "
        + "Nothing was changed.";

    /// <summary>And of data whose marker is there and cannot be read.</summary>
    public const string UnreadableData =
        "Cardinal cannot tell what its data on this device is, so it has not started. Nothing was changed.";

    /// <summary>What is said where a service already holds the data.</summary>
    public const string AlreadyRunning = "Cardinal is already running.";

    /// <summary>
    /// Another account on this computer made Cardinal's channel while this
    /// person's service was not running, so this one cannot start.
    /// </summary>
    public const string ChannelTaken =
        "Another account on this computer is using Cardinal's channel, so nothing is sent to it and Cardinal cannot start here. Cardinal will start once that account stops.";

    /// <summary>
    /// The channel lets this window in no more than another account's
    /// would: a Cardinal started as administrator holds it, or another
    /// account does.
    /// </summary>
    public const string ChannelShut =
        "Cardinal's channel on this computer is held by a Cardinal started as administrator, or by another account, and does not let this window in. Cardinal will start here once that one stops.";

    /// <summary>
    /// Whether what the service's program said is that a service holds its
    /// data. It says so in its own sentence, which is never shown.
    /// </summary>
    public static bool SaysAlreadyRunning(string said) =>
        said.Contains("Cardinal is already running on") || said.Contains("Cardinal is running on this data");

    public const string StartAgain = "Start again on this device";

    /// <summary>
    /// What is said of data this version will not start on, by which version
    /// wrote it. The service's own sentence is never shown: it names
    /// commands this machine does not have.
    /// </summary>
    public static string Refused(Store store) => (store.Kind, store.WrittenBy) switch
    {
        ("unreadable", _) => UnreadableData,
        (_, "earlier") => OldData,
        (_, "later") => LaterData,
        _ => OtherData,
    };

    /// <summary>
    /// What starting again removes, said before it is done, from what the
    /// service's program counted there. Files kept on this device only are
    /// the person's own and exist nowhere else, so they stay.
    /// </summary>
    public static string StartAgainAsks(Store store)
    {
        var gone = new List<string>();
        if (store.Identity)
        {
            gone.Add("who you are on it");
        }
        if (store.Spaces > 0)
        {
            gone.Add("the people you know and your conversations");
        }
        if (store.Bytes > 0)
        {
            gone.Add($"the files Cardinal keeps here ({Size(store.Bytes)})");
        }
        // The last of several is joined with "and".
        if (gone.Count > 1)
        {
            gone[^1] = "and " + gone[^1];
        }
        var what = gone.Count > 0 ? ": " + string.Join(", ", gone) : "";
        var says = $"Start again on this device? This removes Cardinal's data from this device{what}. "
            + "It cannot be undone.";
        return store.Local switch
        {
            0 => says,
            1 => says + " 1 file kept only on this device stays.",
            var n => says + $" {n} files kept only on this device stay.",
        };
    }

    public const string StartAgainYes = "Start again";

    public static string Offered(string from, string group) => $"{from} added you to {group}.";

    /// <summary>More info's title on a group invitation.</summary>
    public static string InvitedTo(string group) => $"The invitation to {group}";

    /// <summary>
    /// More info on a group invitation: who asked, how many are in it, and
    /// what the others see once this person joins.
    /// </summary>
    public static IReadOnlyList<string> GroupInfo(string from, string group, long? members, bool isPublic)
    {
        var lines = new List<string> { Offered(from, group) };
        if (members is { } n and > 0)
        {
            lines.Add(n == 1 ? "1 person is in it." : $"{n} people are in it.");
        }
        lines.Add("If you join, the people in it can see your name and what you send to the group. "
            + "You can leave whenever you like.");
        if (isPublic)
        {
            lines.Add(PublicGroup(group));
        }
        return lines;
    }

    public static string WouldLikeYouToMeet(string from, string name) => $"{from} would like you to meet {name}.";

    public static string IntroducedWhoSaidYes(string from, string name) => $"{from} introduced you to {name}, who said yes.";

    /// <summary>
    /// How two people met, as the service remembers it, or nothing where there
    /// are no words for it.
    /// </summary>
    public static string Met(JsonNode? met) =>
        Met(met?["how"]?.GetValue<string>(), met?["by"]?.GetValue<string>(), met?["group"]?.GetValue<string>());

    /// <summary>The same, as `contacts` says it, typed.</summary>
    public static string MetOf(Records.Met? met) => Met(met?.How, met?.By, met?.Group);

    private static string Met(string? how, string? by, string? group)
    {
        return how switch
        {
            "their invitation" => "You used their invitation",
            "your invitation" => "They used your invitation",
            "introduced" when by != null && group != null => $"{by} introduced you in {group}",
            "introduced" when by != null => $"{by} introduced you",
            _ => "",
        };
    }
}
