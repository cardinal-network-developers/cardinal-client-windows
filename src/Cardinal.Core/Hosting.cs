using System.Text.Json.Nodes;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// One hosting, as `hosting` lists it (D87): whom this person hosts
/// (<see cref="Mine"/>), or who hosts them, offered or accepted; the same
/// words as every other client.
/// </summary>
public sealed record Hosting(
    Id Who,
    string Name,
    bool Mine,
    bool Accepted,
    IReadOnlyList<string> Devices,
    long? Envelopes,
    long? RelayBytes,
    long? Waiting,
    string Sees,
    IReadOnlyList<Hostable>? Serving = null)
{
    /// <summary>Each device that hosts them, with what it gives.</summary>
    public IReadOnlyList<Hostable> Serves => Serving ?? [];

    // What `hosting` says of when (node 0.1.24, request 191): each time the
    // author's clock, as a message's; `After`, the message the offer comes
    // just after (null: before every one). A service before says none.
    public long? OfferedAt { get; init; }
    public long? AcceptedAt { get; init; }
    public long? EndedAt { get; init; }
    public Id? After { get; init; }
    public Id EndedBy { get; init; }
    public bool IsEnded { get; init; }
    public bool WasDeclined { get; init; }

    /// <summary>What a host gives, unless it says otherwise (the service's own).</summary>
    public const long DefaultEnvelopes = 256;
    public const long DefaultRelayMb = 50;

    /// <summary>A hosting, as `hosting` lists it, typed.</summary>
    public static Hosting From(Records.Hosting h) => new(
        new Id(h.Who),
        h.Name,
        h.Mine,
        h.Accepted,
        h.Devices.Where(d => d.Length > 0).ToList(),
        h.Envelopes,
        h.RelayBytes,
        h.Waiting,
        h.Sees,
        Hostable.All(h.Serving))
    {
        OfferedAt = h.OfferedAt,
        AcceptedAt = h.AcceptedAt,
        EndedAt = h.EndedAt,
        After = h.After is { Length: > 0 } a ? new Id(a) : null,
        EndedBy = h.EndedBy is { } by ? new Id(by) : Id.None,
        IsEnded = h.Ended,
        WasDeclined = h.Declined,
    };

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
        Hostable.All(h["serving"]))
    {
        OfferedAt = Num(h["offered_at"]),
        AcceptedAt = Num(h["accepted_at"]),
        EndedAt = Num(h["ended_at"]),
        After = Str(h["after"]) is { Length: > 0 } a ? Interface.IdIn(a) : null,
        EndedBy = Interface.IdIn(Str(h["ended_by"])),
        IsEnded = True(h["ended"]),
        WasDeclined = True(h["declined"]),
    };

    // The same hosting, said the same, is equal: the window draws it again only when it changes.
    public bool Equals(Hosting? o) => o is not null && Who == o.Who && Name == o.Name && Mine == o.Mine
        && Accepted == o.Accepted && Devices.SequenceEqual(o.Devices) && Envelopes == o.Envelopes
        && RelayBytes == o.RelayBytes && Waiting == o.Waiting && Sees == o.Sees && Serves.SequenceEqual(o.Serves);

    public override int GetHashCode() => HashCode.Combine(Who, Mine, Accepted, Envelopes, RelayBytes, Waiting);

    /// <summary>Whether it is with <paramref name="who"/>, as the list of people gives them.</summary>
    public bool Is(Id who) => !who.IsNone && who == Who;

    /// <summary>Whether it is with the one a card names, in hex: their whole id, or its start.</summary>
    public bool Is(string who) => HostCard.SameWho(Who.Hex, who);

    /// <summary>An offer to this person not yet answered.</summary>
    public bool IsOffer => !Mine && !Accepted;

    /// <summary>"You host Grandma on Saint Joseph."</summary>
    public string Line
    {
        get
        {
            var on = Devices.Count == 0 ? "" : $" on {Guardians.AndList(Devices)}";
            return (Mine, Accepted) switch
            {
                (true, true) => $"You keep {Name}'s messages{on}.",
                (true, false) => $"You offered to keep {Name}'s messages{on}. They have not answered yet.",
                (false, true) => $"{Name} keeps your messages while you're offline.",
                (false, false) => $"{Name} offers to keep your messages while you're offline.",
            };
        }
    }

    /// <summary>"Up to 256 waiting messages, and 50 MB passed on a day."</summary>
    public string QuotaLine
    {
        get
        {
            var envelopes = Envelopes is { } n ? $"{n} waiting message{(n == 1 ? "" : "s")}" : null;
            var relay = RelayBytes is { } b ? $"{Megabytes(b)} passed on a day" : null;
            return (envelopes, relay) switch
            {
                ({ } e, { } r) => $"Up to {e}, and {r}.",
                ({ } e, null) => $"Up to {e}.",
                (null, { } r) => $"Up to {r}.",
                _ => "",
            };
        }
    }

    /// <summary>What waits for them on this device, where it hosts them.</summary>
    public string WaitingLine => Waiting switch
    {
        null => "",
        0 => $"Nothing waits for {Name} on this device.",
        1 => $"1 message waits for {Name} on this device.",
        { } n => $"{n} messages wait for {Name} on this device.",
    };

    /// <summary>What is shown to the person offered: what the host's devices see.</summary>
    public string SeesLine => IsOffer ? Sees : "";

    public bool CanChange => Mine;

    /// <summary>What each button is called to a screen reader, and to a drive.</summary>
    public string AcceptName => $"Accept {Name}'s offer to keep your messages";
    public string DeclineName => $"Decline {Name}'s offer to keep your messages";
    public string ChangeName => $"Change keeping {Name}'s messages";
    public string EndName => $"End hosting with {Name}"; // glossary:technical (Details › Connection)

    /// <summary>The quota to offer again with: what stands, or the service's own.</summary>
    public (long Envelopes, long RelayMb) Quota =>
        (Envelopes ?? DefaultEnvelopes, RelayBytes is { } b ? (b + 999_999) / 1_000_000 : DefaultRelayMb);

    public string EndTitle => Mine ? $"Stop keeping {Name}'s messages?" : $"Stop {Name} keeping your messages?";

    public string EndSays => Mine
        ? $"Your devices stop keeping messages for {Name} and passing them on. What waits for {Name} stays a week. "
          + $"To keep {Name}'s messages again, you offer again."
        : $"{Name}'s devices stop keeping messages for you and passing them on. To have them kept by {Name} again, "
          + "they offer again.";

    /// <summary>"50 MB", "1.5 GB".</summary>
    public static string Megabytes(long bytes)
    {
        var mb = bytes / 1_000_000.0;
        return mb >= 1000
            ? $"{Math.Round(mb / 1000, 1).ToString(System.Globalization.CultureInfo.InvariantCulture)} GB"
            : $"{Math.Round(mb)} MB";
    }

    /// <summary>A number the person typed for a quota, if it is a whole one above nothing.</summary>
    public static long? Typed(string text) =>
        long.TryParse(text.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n)
        && n > 0 ? n : null;

    internal static string Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    internal static bool True(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    internal static long? Num(JsonNode? n) => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : null;

    public const string HostingWhy = "Your always-on devices can keep messages for people you trust while their own "
        + "devices are offline.";
    public const string NoneHosted = "You keep nobody's messages, and nobody keeps yours.";
    public const string Accept = "Accept";
    public const string Decline = "Decline";
    public const string Change = "Change…";
    public const string End = "End hosting"; // glossary:technical
    public const string Offer = "Offer";
    public const string Save = "Save";
    public const string EnvelopesField = "Waiting messages, at most";
    public const string RelayField = "MB passed on a day, at most";
    public const string Numbers = "Give both as whole numbers above 0.";
    public const string PickOne = "Choose at least one device.";

    public static string HostButton(string name) => $"Offer to keep {name}'s messages…";

    public static string Tells(string name) => $"{name}'s trusted contacts will learn where these devices are.";

    /// <summary>More info's title: what it is about, for whom.</summary>
    public static string InfoTitle(Hosting h) => h.Mine ? $"Keeping {h.Name}'s messages" : $"{h.Name} keeping your messages";

    /// <summary>The expander in More info.</summary>
    public static string CanSee(Hosting h) => h.Mine ? $"What your devices can see" : $"What {h.Name} can see";

    /// <summary>The devices, by name.</summary>
    public static string OnDevices(IReadOnlyList<string> devices) => $"On {Guardians.AndList(devices)}";

    public static string On(string name) => $"Which of your always-on devices keep {name}'s messages:";

    /// <summary>Said once an offer is made: what the person offered is told the devices see, in the service's words.</summary>
    public static string OfferedSees(string name, string sees) => $"{name} is told: {sees}";

    public static string Offered(string name, IReadOnlyList<string> on, bool changing)
    {
        var where = on.Count == 0 ? "" : $" on {Guardians.AndList(on)}";
        return changing ? $"Keeping {name}'s messages{where}, as changed." : $"Offered to keep {name}'s messages{where}.";
    }

    public static string AcceptedLine(string name) => $"{name} keeps your messages now.";

    public static string Declined(string name) => $"Declined {name}'s offer.";

    public static string Ended(string name) => $"{name} no longer keeps messages with you.";
}

/// <summary>
/// A device that can host someone, or hosts them, as `hosting` and
/// `host-offer` give it (D87): whether it can be reached from outside its
/// network, the services it gives, and what it sees.
/// </summary>
// glossary:technical-begin (what a device gives: Technical details and Details › Connection)
public sealed record Hostable(string Name, bool Outside, string Sees, IReadOnlyList<string> Services)
{
    public const string FromOutside = "Reachable from outside";
    public const string SessionsOnly = "Only through its own sessions";

    /// <summary>A device that can host, as `hosting` and `host-offer` give it, typed.</summary>
    public static Hostable From(Records.Hostable d) => new(d.Name, d.Outside, d.Sees, d.Services.Where(s => s.Length > 0).ToList());

    public static List<Hostable> All(IReadOnlyList<Records.Hostable> list) => list.Select(From).ToList();

    public static Hostable From(JsonNode d) => new(
        Hosting.Str(d["name"]),
        Hosting.True(d["outside"]),
        Hosting.Str(d["sees"]),
        d["services"]?.AsArray().Select(s => Hosting.Str(s)).Where(s => s.Length > 0).ToList() ?? []);

    public static List<Hostable> All(JsonNode? list) =>
        list?.AsArray().Where(d => d != null).Select(d => From(d!)).ToList() ?? [];

    public bool Equals(Hostable? o) => o is not null && Name == o.Name && Outside == o.Outside && Sees == o.Sees
        && Services.SequenceEqual(o.Services);

    public override int GetHashCode() => HashCode.Combine(Name, Outside, Sees);

    /// <summary>"Reachable from outside", or "Only through its own sessions".</summary>
    public string ReachLine => Outside ? FromOutside : SessionsOnly;

    /// <summary>"Gives a mailbox, introductions and relay."</summary>
    public string ServicesLine
    {
        get
        {
            var named = Services.Select(s => s switch
            {
                "mailbox" => "a mailbox",
                "rendezvous" => "introductions",
                _ => s,
            }).ToList();
            return named.Count == 0 ? "" : $"Gives {Guardians.AndList(named)}.";
        }
    }

    /// <summary>In the offer, under its name: "Only through its own sessions. Gives introductions and relay."</summary>
    public string About => ServicesLine.Length == 0 ? ReachLine : $"{ReachLine}. {ServicesLine}";

    /// <summary>In the Hosting list: "Den: only through its own sessions; gives introductions and relay."</summary>
    public string Line
    {
        get
        {
            var reach = ReachLine.ToLowerInvariant();
            var gives = ServicesLine;
            return gives.Length == 0 ? $"{Name}: {reach}." : $"{Name}: {reach}; {char.ToLowerInvariant(gives[0])}{gives[1..]}";
        }
    }
}

/// <summary>
/// What `hosting` says: this person's devices that can host someone now,
/// each with what it can give, or why none can, and every hosting that
/// stands with its offer.
/// </summary>
// glossary:technical-end

public sealed record HostingList(IReadOnlyList<string> Can, IReadOnlyList<Hosting> All, string WhyNot,
    IReadOnlyList<Hostable>? Able = null)
{
    /// <summary>The devices that can host someone now, each with what it can give.</summary>
    public IReadOnlyList<Hostable> Devices => Able ?? [];

    /// <summary>What `hosting` says, typed.</summary>
    public static HostingList From(Records.HostingReply reply)
    {
        var every = reply.Hosting.Select(Hosting.From).ToList();
        return new(reply.Can.Where(d => d.Length > 0).ToList(), every.Where(h => !h.IsEnded).ToList(), (reply.WhyNot ?? "").Trim(),
            Hostable.All(reply.Devices))
        {
            History = every,
        };
    }

    public static HostingList From(JsonNode reply)
    {
        var every = reply["hosting"]?.AsArray().Where(h => h != null).Select(h => Hosting.From(h!)).ToList() ?? [];
        return new(
            reply["can"]?.AsArray().Select(d => Hosting.Str(d)).Where(d => d.Length > 0).ToList() ?? [],
            every.Where(h => !h.IsEnded).ToList(),
            Hosting.Str(reply["why_not"]).Trim(),
            Hostable.All(reply["devices"]))
        {
            History = every,
        };
    }

    /// <summary>Every hosting the service lists, ended and declined ones too, in offer order.</summary>
    public IReadOnlyList<Hosting> History { get; init; } = [];

    /// <summary>The service says when each was offered (and where it goes among the messages).</summary>
    public bool Timed => History.Count > 0 && History.All(h => h.OfferedAt != null);

    /// <summary>This person hosts them, or offered to.</summary>
    public Hosting? Hosts(Id who) => All.FirstOrDefault(h => h.Mine && h.Is(who));

    /// <summary>They host this person, or offered to.</summary>
    public Hosting? HostedBy(Id who) => All.FirstOrDefault(h => !h.Mine && h.Is(who));

    public IEnumerable<Hosting> Offers => All.Where(h => h.IsOffer);

    /// <summary>Why this person cannot host anyone now, where none of their devices can give anything.</summary>
    public string Cannot => Devices.Count > 0 ? ""
        : WhyNot.Length > 0 ? WhyNot : "None of your devices can keep messages for anyone now.";

    /// <summary>Under the list in Settings: which devices can host now, or why none can.</summary>
    public string CanLine => CanLineFor(null);

    /// <summary>
    /// The same, with this device said as "This device", first, and the
    /// others by their names: "This device and Den can keep messages for others."
    /// </summary>
    public string CanLineFor(string? here)
    {
        if (Devices.Count == 0)
        {
            return Cannot;
        }
        var names = Devices.Select(d => d.Name).ToList();
        if (here != null && names.Remove(here))
        {
            names.Insert(0, ThisDevice);
        }
        return $"{Guardians.AndList(names)} can keep messages for others.";
    }

    public const string ThisDevice = "This device";
}

/// <summary>Whether a contact can be reached now, as `contact-status` says (D86), the same words as every other client.</summary>
public static class ReachNow
{
    public const string Reachable = "Reachable now";

    /// <summary>
    /// Reachable now where a session is open; otherwise whether this device
    /// is looking for them, and when a path to them last worked
    /// (`hosts.md#known-paths`).
    /// </summary>
    /// <summary>What of a contact's device these words are made of: online and by which route, and the path known to it.</summary>
    private sealed record Seen(bool Online, string Route, bool HasPath, long? ConfirmedSAgo, bool Checking, bool Neighbour);

    private static (List<Seen> Devices, bool Looking) Of(JsonNode? status) => (
        status?["devices"]?.AsArray().Where(d => d != null).Select(d => d!).Select(d => d["path"] is JsonObject p
            ? new Seen(Hosting.True(d["online"]), Hosting.Str(d["route"]), true, Hosting.Num(p["confirmed_s_ago"]),
                Hosting.True(p["checking"]), Hosting.True(d["neighbour"]))
            : new Seen(Hosting.True(d["online"]), Hosting.Str(d["route"]), false, null, false, Hosting.True(d["neighbour"]))).ToList() ?? [],
        Hosting.True(status?["looking"]));

    private static (List<Seen> Devices, bool Looking) Of(Records.ContactStatusReply? status) => (
        status?.Devices.Select(d => new Seen(d.Online, d.Route ?? "", d.Path != null, d.Path?.ConfirmedSAgo, d.Path?.Checking == true,
            d.Neighbour)).ToList() ?? [],
        status?.Looking == true);

    public static string Line(JsonNode? status) => Line(Of(status));

    /// <summary>The same, of `contact-status`, typed.</summary>
    public static string Line(Records.ContactStatusReply? status) => Line(Of(status));

    private static string Line((List<Seen> Devices, bool Looking) status)
    {
        var devices = status.Devices;
        var online = devices.Where(d => d.Online).ToList();
        if (online.Count > 0)
        {
            return online.Any(d => d.Route != "relay") ? Reachable : $"{Reachable}, through an always-on device";
        }
        var paths = devices.Where(d => d.HasPath).ToList();
        var seen = paths.Select(p => p.ConfirmedSAgo).Where(s => s != null).Min();
        var looking = status.Looking || paths.Any(p => p.Checking);
        var last = seen is { } s ? $"last seen {Ago(s)}" : null;
        return (looking, last) switch
        {
            (true, { } l) => $"Looking for them now, {l}",
            (true, null) => "Looking for them now",
            (false, { } l) => char.ToUpperInvariant(l[0]) + l[1..],
            _ when devices.Count == 0 => "Not reached yet",
            _ => "Not reachable now",
        };
    }

    /// <summary>
    /// Presence, under their name: Online where this device is connected
    /// with them; Connecting… while it looks for them; Last seen and when a
    /// path to them last worked; else Not connected.
    /// </summary>
    public static string Presence(JsonNode? status, bool connected, DateTime now) => Presence(Of(status), connected, now);

    /// <summary>The same, of `contact-status`, typed.</summary>
    public static string Presence(Records.ContactStatusReply? status, bool connected, DateTime now) => Presence(Of(status), connected, now);

    private static string Presence((List<Seen> Devices, bool Looking) status, bool connected, DateTime now)
    {
        var devices = status.Devices;
        if (connected || devices.Any(d => d.Online))
        {
            return Words.Online;
        }
        var paths = devices.Where(d => d.HasPath).ToList();
        var seen = paths.Select(p => p.ConfirmedSAgo).Where(s => s != null).Min();
        if (seen is { } s)
        {
            var at = new DateTimeOffset(now).ToUnixTimeMilliseconds() - s * 1000;
            return Words.LastSeen(at, now);
        }
        var looking = status.Looking || paths.Any(p => p.Checking);
        return looking ? Words.Connecting : Words.NotConnectedNow;
    }

    /// <summary>Where one of their devices is one this device keeps in touch with, so that news travels.</summary>
    public static string Neighbour(JsonNode? status, string name) => Neighbour(Of(status).Devices, name);

    /// <summary>The same, of `contact-status`, typed.</summary>
    public static string Neighbour(Records.ContactStatusReply? status, string name) => Neighbour(Of(status).Devices, name);

    private static string Neighbour(List<Seen> devices, string name) => devices.Any(d => d.Neighbour)
        ? $"This device keeps in touch with {name}'s, so that news reaches you both."
        : "";

    /// <summary>"just now", "5 minutes ago".</summary>
    public static string Ago(long secs)
    {
        var (n, unit) = secs switch
        {
            < 60 => (0L, ""),
            < 3600 => (secs / 60, "minute"),
            < 86_400 => (secs / 3600, "hour"),
            _ => (secs / 86_400, "day"),
        };
        return n == 0 ? "just now" : $"{n} {unit}{(n == 1 ? "" : "s")} ago";
    }
}

/// <summary>Where a hosting a card shows stands, as this device last saw it.</summary>
public enum CardState { Offered, Accepted, Declined, Ended }

/// <summary>
/// An offer to keep someone's messages, or to have them kept, as a card in
/// the conversation with the other person, where it came. Only the newest
/// card of the relationship is live (the offer, with Accept, Decline and
/// More info); every older one, and every answered one, is a quiet line
/// with its time. The service lists only what stands, and says nothing of
/// when an offer came or how one ended, so the window keeps what it saw.
/// The same words as every other client (ui-review glossary).
/// </summary>
public sealed record HostCard(string Who, string Name, bool Mine, long At, CardState State, bool Mail, bool EndedHere = false)
{
    // A card is kept in the window's own file, and names whom it is with,
    // and the message it comes after, by the hex of their ids.

    /// <summary>Whether it is with <paramref name="who"/>, as the list of people names them.</summary>
    public bool Is(Id who) => Is(who.Hex);

    /// <summary>The same, of an id in hex: the whole of it, or its start.</summary>
    public bool Is(string who) => SameWho(Who, who);

    /// <summary>Whether two ids in hex are the same one: the whole of either, or its start.</summary>
    public static bool SameWho(string a, string b) => a.Length > 0 && b.Length > 0
        && (a.StartsWith(b, StringComparison.OrdinalIgnoreCase) || b.StartsWith(a, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Where the card is placed among the messages. Today the time this
    /// device first saw it; once the service gives each hosting's own time
    /// (node 0.1.24, `hosting`), that time goes here, and only here.
    /// </summary>
    public long PlacedAt => At;

    /// <summary>The service said where it goes: just after <see cref="After"/>, or before every message where that is null.</summary>
    public bool Placed { get; init; }

    /// <summary>The message the offer comes just after, as the service says.</summary>
    public string? After { get; init; }

    /// <summary>When its state came about (accepted, ended), where the service says; else when it was placed.</summary>
    public long? StateAt { get; init; }

    /// <summary>
    /// The cards as the service gives them (node 0.1.24): every hosting with
    /// this person, ended and declined ones too, each where it came among
    /// the messages and with the time of what it says.
    /// </summary>
    public static List<HostCard> FromService(HostingList list) => list.History.Select(h =>
    {
        var state = !h.IsEnded ? (h.Accepted ? CardState.Accepted : CardState.Offered)
            : h.WasDeclined ? CardState.Declined
            : h.AcceptedAt == null && h.Mine ? CardState.Declined
            : CardState.Ended;
        // Who ended it: the other person, or this one (on any of their devices).
        var endedHere = h.IsEnded && h.EndedBy.Length > 0 && !h.Is(h.EndedBy);
        return new HostCard(h.Who.Hex, h.Name, h.Mine, h.OfferedAt ?? 0, state, KeepsMail(h), endedHere)
        {
            Placed = true,
            After = h.After?.Hex,
            StateAt = state switch
            {
                CardState.Accepted => h.AcceptedAt,
                CardState.Ended or CardState.Declined => h.EndedAt,
                _ => h.OfferedAt,
            },
        };
    }).ToList();

    public bool Stands => State is CardState.Offered or CardState.Accepted;

    /// <summary>
    /// The newest card of its relationship, still an offer: drawn as a card,
    /// the others as quiet lines. Set where the cards are placed.
    /// </summary>
    public bool Live { get; init; }

    /// <summary>Accept and Decline are on it: a live offer to this person.</summary>
    public bool Asks => Live && !Mine && State == CardState.Offered;

    /// <summary>A quiet one-line entry, centred, with its time, in place of a card.</summary>
    public bool IsLine => !Live;

    /// <summary>An accepted hosting's line starts with a check mark.</summary>
    public bool Kept => State == CardState.Accepted;

    /// <summary>What the card says, short and plain, with no time.</summary>
    public string Line => (Mine, State, Mail) switch
    {
        (false, CardState.Offered, true) => $"{Name} offers to keep your messages while you're offline.",
        (false, CardState.Offered, false) => $"{Name} offers to pass your messages on while you're offline.",
        (false, CardState.Accepted, true) => $"{Name} keeps your messages",
        (false, CardState.Accepted, false) => $"{Name} passes your messages on",
        (false, CardState.Declined, _) => $"You declined {Name}'s offer",
        (false, CardState.Ended, _) when EndedHere => $"You ended {Name}'s keeping your messages",
        (false, CardState.Ended, _) => $"{Name} stopped keeping your messages",
        (true, CardState.Offered, true) => $"You offered to keep {Name}'s messages",
        (true, CardState.Offered, false) => $"You offered to pass {Name}'s messages on",
        (true, CardState.Accepted, _) => $"{Name} accepted",
        (true, CardState.Declined, _) => $"{Name} declined",
        (true, CardState.Ended, _) when EndedHere => $"You stopped keeping {Name}'s messages",
        _ => $"{Name} ended your keeping their messages",
    };

    /// <summary>The words after the line: "Waiting" on the host's live offer, else when it happened.</summary>
    public string When(DateTime now) => Live && Mine && State == CardState.Offered
        ? "Waiting" : Words.Short(StateAt ?? PlacedAt, now);

    /// <summary>What each of its buttons is called to a screen reader, and to a drive.</summary>
    public string AcceptName => $"Accept {Name}'s offer to keep your messages";
    public string DeclineName => $"Decline {Name}'s offer to keep your messages";
    public string MoreName => $"More info about {Name} keeping messages";

    public const string More = "More info";

    /// <summary>The notification of an offer new here.</summary>
    public static string Told(string name, bool mail) =>
        mail ? $"{name} offers to keep your messages while you're offline" : $"{name} offers to pass your messages on";

    /// <summary>Whether the host's devices keep mail: one of them gives a mailbox, or the service does not say.</summary>
    public static bool KeepsMail(Hosting h) => h.Serves.Count == 0 || h.Serves.Any(d => d.Services.Contains("mailbox"));

    /// <summary>
    /// The cards, with what `hosting` lists now folded in: a hosting new to
    /// this device is a card from <paramref name="now"/>; one that stands
    /// takes its state; one gone ended (declined, where it was never
    /// accepted: by this person here when it was offered to them, by the
    /// other when this person offered it). Also gives the offers to this
    /// person new here, to be told of.
    /// </summary>
    public static (List<HostCard> Cards, List<HostCard> NewOffers) Fold(IReadOnlyList<HostCard> known, HostingList list, long now)
    {
        var cards = known.Select(c => c with { Live = false }).ToList();
        var matched = new bool[cards.Count].ToList();
        var fresh = new List<HostCard>();
        foreach (var h in list.All)
        {
            var state = h.Accepted ? CardState.Accepted : CardState.Offered;
            var i = cards.FindIndex(c => c.Stands && c.Mine == h.Mine && c.Is(h.Who));
            if (i >= 0)
            {
                cards[i] = cards[i] with { State = state, Name = h.Name, Mail = KeepsMail(h) };
                matched[i] = true;
                continue;
            }
            var card = new HostCard(h.Who.Hex, h.Name, h.Mine, now, state, KeepsMail(h));
            if (!card.Mine && card.State == CardState.Offered)
            {
                fresh.Add(card);
            }
            cards.Add(card);
            matched.Add(true);
        }
        for (var i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            if (matched[i] || !c.Stands)
            {
                continue;
            }
            var declined = c.State == CardState.Offered && c.Mine != c.EndedHere;
            cards[i] = c with { State = declined ? CardState.Declined : CardState.Ended };
        }
        return (cards, fresh);
    }

    /// <summary>
    /// The cards of the conversation with <paramref name="who"/>, oldest
    /// first; the newest is live while it is an offer.
    /// </summary>
    public static List<HostCard> Of(IEnumerable<HostCard> cards, Id who) => Of(cards, who.Hex);

    public static List<HostCard> Of(IEnumerable<HostCard> cards, string who)
    {
        var mine = cards.Where(c => c.Is(who)).OrderBy(c => c.PlacedAt).Select(c => c with { Live = false }).ToList();
        if (mine.Count > 0 && mine[^1].State == CardState.Offered)
        {
            mine[^1] = mine[^1] with { Live = true };
        }
        return mine;
    }

    /// <summary>The messages with the cards among them, each before the first message that came after it.</summary>
    public static List<Message> Among(IReadOnlyList<Message> said, IReadOnlyList<HostCard> cards, DateTime? now = null)
    {
        var at = now ?? DateTime.Now;
        var out_ = ByTime(said, cards.Where(c => !c.Placed).ToList(), at);
        // Where the service says: just after its message, in offer order; before
        // every message where it names none; by time where that message is not here.
        foreach (var c in cards.Where(c => c.Placed).OrderBy(c => c.PlacedAt))
        {
            int i;
            if (c.After == null)
            {
                i = 0;
            }
            else
            {
                // Its message by its id, which the card keeps as hex; none is one that is not.
                var after = Id.TryHex(c.After, out var a) ? a : (Id?)null;
                var m = after == null ? -1 : out_.FindIndex(x => !x.IsCard && x.Id == after);
                i = m >= 0 ? m + 1 : out_.FindIndex(x => !x.IsCard && x.Time > c.PlacedAt) is var t and >= 0 ? t : out_.Count;
            }
            while (i < out_.Count && out_[i].Card is { Placed: true } before && before.PlacedAt <= c.PlacedAt)
            {
                i++;
            }
            out_.Insert(i, AsMessage(c, at));
        }
        return out_;
    }

    /// <summary>The messages with the cards among them by time, each before the first message that came after it.</summary>
    private static List<Message> ByTime(IReadOnlyList<Message> said, IReadOnlyList<HostCard> cards, DateTime at)
    {
        var out_ = new List<Message>();
        var left = cards.OrderBy(c => c.PlacedAt).ToList();
        var n = 0;
        foreach (var m in said)
        {
            while (n < left.Count && m.Time is { } t && t > left[n].PlacedAt)
            {
                out_.Add(AsMessage(left[n++], at));
            }
            out_.Add(m);
        }
        out_.AddRange(left.Skip(n).Select(c => AsMessage(c, at)));
        return out_;
    }

    /// <summary>A card, as an item among the messages: its id the bytes of what tells it apart, no message's.</summary>
    public static Message AsMessage(HostCard c, DateTime now) =>
        new(new Id(System.Text.Encoding.UTF8.GetBytes($"host-card:{c.Who}:{c.Mine}:{c.At}")), false, "", c.PlacedAt, null,
            c.When(now)) { Card = c };

    public static List<HostCard> Read(string text)
    {
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<List<HostCard>>(text) ?? [];
        }
        catch (System.Text.Json.JsonException)
        {
            return [];
        }
    }

    public static string Write(IEnumerable<HostCard> cards) =>
        System.Text.Json.JsonSerializer.Serialize(cards.ToList(), new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
}
