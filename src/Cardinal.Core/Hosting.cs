using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>
/// One hosting, as `hosting` lists it (D87): whom this person hosts
/// (<see cref="Mine"/>), or who hosts them, offered or accepted; the same
/// words as every other client.
/// </summary>
public sealed record Hosting(
    string Who,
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

    /// <summary>What a host gives, unless it says otherwise (the service's own).</summary>
    public const long DefaultEnvelopes = 256;
    public const long DefaultRelayMb = 50;

    public static Hosting From(JsonNode h) => new(
        Str(h["who"]),
        Str(h["name"]),
        True(h["mine"]),
        True(h["accepted"]),
        h["devices"]?.AsArray().Select(d => Str(d)).Where(d => d.Length > 0).ToList() ?? [],
        Num(h["envelopes"]),
        Num(h["relay_bytes"]),
        Num(h["waiting"]),
        Str(h["sees"]),
        Hostable.All(h["serving"]));

    // The same hosting, said the same, is equal: the window draws it again only when it changes.
    public bool Equals(Hosting? o) => o is not null && Who == o.Who && Name == o.Name && Mine == o.Mine
        && Accepted == o.Accepted && Devices.SequenceEqual(o.Devices) && Envelopes == o.Envelopes
        && RelayBytes == o.RelayBytes && Waiting == o.Waiting && Sees == o.Sees && Serves.SequenceEqual(o.Serves);

    public override int GetHashCode() => HashCode.Combine(Who, Mine, Accepted, Envelopes, RelayBytes, Waiting);

    /// <summary>Whether it is with <paramref name="who"/>: their whole id, or its start, as the list of people gives it.</summary>
    public bool Is(string who) => who.Length > 0 && Who.Length > 0
        && (Who.StartsWith(who, StringComparison.OrdinalIgnoreCase) || who.StartsWith(Who, StringComparison.OrdinalIgnoreCase));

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
                (true, true) => $"You host {Name}{on}.",
                (true, false) => $"You offered to host {Name}{on}. They have not answered yet.",
                (false, true) => $"{Name} hosts you.",
                (false, false) => $"{Name} offers to host you.",
            };
        }
    }

    /// <summary>"Up to 256 envelopes waiting, and 50 MB relayed a day."</summary>
    public string QuotaLine
    {
        get
        {
            var envelopes = Envelopes is { } n ? $"{n} envelope{(n == 1 ? "" : "s")} waiting" : null;
            var relay = RelayBytes is { } b ? $"{Megabytes(b)} relayed a day" : null;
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
        1 => $"1 envelope waits for {Name} on this device.",
        { } n => $"{n} envelopes wait for {Name} on this device.",
    };

    /// <summary>What is shown to the person offered: what the host's devices see.</summary>
    public string SeesLine => IsOffer ? Sees : "";

    public bool CanChange => Mine;

    /// <summary>What each button is called to a screen reader, and to a drive.</summary>
    public string AcceptName => $"Accept {Name}'s offer to host you";
    public string DeclineName => $"Decline {Name}'s offer to host you";
    public string ChangeName => $"Change hosting {Name}";
    public string EndName => $"End hosting with {Name}";

    /// <summary>The quota to offer again with: what stands, or the service's own.</summary>
    public (long Envelopes, long RelayMb) Quota =>
        (Envelopes ?? DefaultEnvelopes, RelayBytes is { } b ? (b + 999_999) / 1_000_000 : DefaultRelayMb);

    public string EndTitle => Mine ? $"Stop hosting {Name}?" : $"Stop being hosted by {Name}?";

    public string EndSays => Mine
        ? $"Your devices stop keeping messages for {Name} and passing them on. What waits for {Name} stays a week. "
          + $"To host {Name} again, you offer again."
        : $"{Name}'s devices stop keeping messages for you and passing them on. To be hosted by {Name} again, "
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

    public const string HostingWhy = "A trusted contact you host can be reached through your devices that can always be "
        + "reached, while theirs cannot: messages wait there for them.";
    public const string NoneHosted = "You host nobody, and nobody hosts you.";
    public const string Accept = "Accept";
    public const string Decline = "Decline";
    public const string Change = "Change…";
    public const string End = "End";
    public const string Offer = "Offer";
    public const string Save = "Save";
    public const string EnvelopesField = "Envelopes waiting, at most";
    public const string RelayField = "MB relayed a day, at most";
    public const string Numbers = "Give both as whole numbers above 0.";
    public const string PickOne = "Choose at least one device.";

    public static string HostButton(string name) => $"Host {name}…";

    public static string Tells(string name) => $"{name}'s trusted contacts will learn where these devices are.";

    public static string OfferLine(string name) => $"{name} offers to host you, on their devices that can always be reached.";

    public static string On(string name) => $"Which of your devices host {name}:";

    /// <summary>Said once an offer is made: what the person offered is told the devices see, in the service's words.</summary>
    public static string OfferedSees(string name, string sees) => $"{name} is told: {sees}";

    public static string Offered(string name, IReadOnlyList<string> on, bool changing)
    {
        var where = on.Count == 0 ? "" : $" on {Guardians.AndList(on)}";
        return changing ? $"Hosting {name}{where}, as changed." : $"Offered to host {name}{where}.";
    }

    public static string AcceptedLine(string name) => $"{name} hosts you now.";

    public static string Declined(string name) => $"Declined {name}'s offer.";

    public static string Ended(string name) => $"Hosting with {name} ended.";
}

/// <summary>
/// A device that can host someone, or hosts them, as `hosting` and
/// `host-offer` give it (D87): whether it can be reached from outside its
/// network, the services it gives, and what it sees.
/// </summary>
public sealed record Hostable(string Name, bool Outside, string Sees, IReadOnlyList<string> Services)
{
    public const string FromOutside = "Reachable from outside";
    public const string SessionsOnly = "Only through its own sessions";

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
public sealed record HostingList(IReadOnlyList<string> Can, IReadOnlyList<Hosting> All, string WhyNot,
    IReadOnlyList<Hostable>? Able = null)
{
    /// <summary>The devices that can host someone now, each with what it can give.</summary>
    public IReadOnlyList<Hostable> Devices => Able ?? [];

    public static HostingList From(JsonNode reply) => new(
        reply["can"]?.AsArray().Select(d => Hosting.Str(d)).Where(d => d.Length > 0).ToList() ?? [],
        reply["hosting"]?.AsArray().Where(h => h != null && !Hosting.True(h["ended"])).Select(h => Hosting.From(h!)).ToList() ?? [],
        Hosting.Str(reply["why_not"]).Trim(),
        Hostable.All(reply["devices"]));

    /// <summary>This person hosts them, or offered to.</summary>
    public Hosting? Hosts(string who) => All.FirstOrDefault(h => h.Mine && h.Is(who));

    /// <summary>They host this person, or offered to.</summary>
    public Hosting? HostedBy(string who) => All.FirstOrDefault(h => !h.Mine && h.Is(who));

    public IEnumerable<Hosting> Offers => All.Where(h => h.IsOffer);

    /// <summary>Why this person cannot host anyone now, where none of their devices can give anything.</summary>
    public string Cannot => Devices.Count > 0 ? ""
        : WhyNot.Length > 0 ? WhyNot : "None of your devices can host anyone now.";

    /// <summary>Under the list in Settings: which devices can host now, or why none can.</summary>
    public string CanLine => Devices.Count > 0
        ? $"{Guardians.AndList(Devices.Select(d => d.Name).ToList())} can host someone now." : Cannot;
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
    public static string Line(JsonNode? status)
    {
        var devices = status?["devices"]?.AsArray().Where(d => d != null).Select(d => d!).ToList() ?? [];
        var online = devices.Where(d => Hosting.True(d["online"])).ToList();
        if (online.Count > 0)
        {
            return online.Any(d => Hosting.Str(d["route"]) != "relay") ? Reachable : $"{Reachable}, through an always-on device";
        }
        var paths = devices.Select(d => d["path"]).OfType<JsonObject>().ToList();
        var seen = paths.Select(p => Hosting.Num(p["confirmed_s_ago"])).Where(s => s != null).Min();
        var looking = Hosting.True(status?["looking"]) || paths.Any(p => Hosting.True(p["checking"]));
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

    /// <summary>Where one of their devices is one this device keeps in touch with, so that news travels.</summary>
    public static string Neighbour(JsonNode? status, string name) =>
        status?["devices"]?.AsArray().Any(d => Hosting.True(d?["neighbour"])) == true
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
/// An offer to host, or to be hosted, as a card in the conversation with
/// the other person, where it came: in time order, when this device first
/// saw it. The service lists only what stands, and says nothing of when an
/// offer came or how one ended, so the window keeps what it saw. The same
/// words as every other client.
/// </summary>
public sealed record HostCard(string Who, string Name, bool Mine, long At, CardState State, bool Mail, bool EndedHere = false)
{
    /// <summary>Whether it is with <paramref name="who"/>, as the list of people names them.</summary>
    public bool Is(string who) => who.Length > 0 && Who.Length > 0
        && (Who.StartsWith(who, StringComparison.OrdinalIgnoreCase) || who.StartsWith(Who, StringComparison.OrdinalIgnoreCase));

    public bool Stands => State is CardState.Offered or CardState.Accepted;

    /// <summary>Accept and Decline are on it.</summary>
    public bool Asks => !Mine && State == CardState.Offered;

    /// <summary>What the card says, short and plain.</summary>
    public string Line => (Mine, State, Mail) switch
    {
        (false, CardState.Offered, true) => $"{Name} offers to keep your mail on their always-on devices.",
        (false, CardState.Offered, false) => $"{Name} offers to pass your messages on through their always-on devices.",
        (false, CardState.Accepted, true) => $"{Name} keeps your mail",
        (false, CardState.Accepted, false) => $"{Name} passes your messages on",
        (false, CardState.Declined, _) => $"You declined {Name}'s offer",
        (true, CardState.Offered, true) => $"You offered to keep {Name}'s mail",
        (true, CardState.Offered, false) => $"You offered to pass {Name}'s messages on",
        (true, CardState.Accepted, _) => $"{Name} accepted",
        (true, CardState.Declined, _) => $"{Name} declined",
        _ => "Hosting ended",
    };

    /// <summary>What each of its buttons is called to a screen reader, and to a drive.</summary>
    public string AcceptName => $"Accept {Name}'s offer to keep your mail";
    public string DeclineName => $"Decline {Name}'s offer to keep your mail";
    public string MoreName => $"More info about hosting with {Name}";

    public const string More = "More info";

    /// <summary>The notification of an offer new here.</summary>
    public static string Told(string name, bool mail) =>
        mail ? $"{name} offers to keep your mail" : $"{name} offers to pass your messages on";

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
        var cards = known.ToList();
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
            var card = new HostCard(h.Who, h.Name, h.Mine, now, state, KeepsMail(h));
            if (card.Asks)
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

    /// <summary>The cards of the conversation with <paramref name="who"/>, oldest first.</summary>
    public static List<HostCard> Of(IEnumerable<HostCard> cards, string who) =>
        cards.Where(c => c.Is(who)).OrderBy(c => c.At).ToList();

    /// <summary>The messages with the cards among them, each before the first message that came after it.</summary>
    public static List<Message> Among(IReadOnlyList<Message> said, IReadOnlyList<HostCard> cards)
    {
        var out_ = new List<Message>();
        var left = cards.OrderBy(c => c.At).ToList();
        var n = 0;
        foreach (var m in said)
        {
            while (n < left.Count && m.Time is { } t && t > left[n].At)
            {
                out_.Add(AsMessage(left[n++]));
            }
            out_.Add(m);
        }
        out_.AddRange(left.Skip(n).Select(AsMessage));
        return out_;
    }

    /// <summary>A card, as an item among the messages.</summary>
    public static Message AsMessage(HostCard c) =>
        new($"host-card:{c.Who}:{c.Mine}:{c.At}", false, "", c.At, null, "") { Card = c };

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
