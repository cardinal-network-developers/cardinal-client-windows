using System.Text.Json.Nodes;
using Cardinal.Core;
using Cardinal.Core.Typed;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>
/// Hosting a trusted contact (D87) and whether a contact can be reached now
/// (D86), as the service says them: the same words as every other client.
/// </summary>
public class HostingTest
{
    private const string Sees = "The host's devices see who leaves you envelopes, when, and how big, "
        + "and whom you reach through them; never what anything says.";

    private static HostingList ListOf(string json) => HostingListByName.From(JsonNode.Parse(json)!);

    [Fact]
    public void HostingIsReadAndSaidEachWay()
    {
        var said = $$"""
            {"can": ["Saint Joseph"], "devices": [{"name": "Saint Joseph", "outside": true, "sees": "{{Sees}}",
              "services": ["mailbox", "rendezvous", "relay"]}], "hosting": [
              {"accepted": true, "devices": ["Saint Joseph", "Den"], "ended": false, "envelopes": 256, "mine": true,
               "name": "Grandma", "relay_bytes": 50000000, "sees": "{{Sees}}", "waiting": 3, "who": "aa"},
              {"accepted": false, "devices": [], "ended": false, "envelopes": 100, "mine": false,
               "name": "Ben", "relay_bytes": 1500000000, "sees": "{{Sees}}", "who": "bb"},
              {"accepted": true, "devices": [], "ended": true, "mine": false, "name": "Cy", "sees": "", "who": "cc"}]}
            """;
        var list = ListOf(said);
        Assert.Equal("", list.Cannot);
        Assert.Equal("Saint Joseph can keep messages for others.", list.CanLine);
        // One that ended is not listed.
        Assert.Equal(2, list.All.Count);
        var g = list.Hosts(I("aa"))!;
        Assert.Equal("You keep Grandma's messages on Saint Joseph and Den.", g.Line);
        Assert.Equal("Up to 256 waiting messages, and 50 MB passed on a day.", g.QuotaLine);
        Assert.Equal("3 messages wait for Grandma on this device.", g.WaitingLine);
        Assert.Equal("", g.SeesLine);
        Assert.Equal((256L, 50L), g.Quota);
        Assert.True(g.CanChange);
        Assert.Equal("Stop keeping Grandma's messages?", g.EndTitle);
        Assert.Null(list.HostedBy(I("aa")));
        // The list of people names them by the start of their id.
        var whole = g with { Who = I("aa" + new string('0', 62)) };
        // A conversation names them by the first 8 bytes of the 32 `hosting` gives.
        Assert.True(whole.Is(I("aa" + new string('0', 14))));
        Assert.False(whole.Is(I("ab" + new string('0', 14))));
        Assert.False(whole.Is(Id.None));
        Assert.Same(whole, (list with { All = [whole] }).Hosts(I("aa" + new string('0', 14))));
        Assert.True(whole.Is("aa00"));
        Assert.False(whole.Is("ab"));
        Assert.False(whole.Is(""));
        var b = list.HostedBy(I("bb"))!;
        Assert.True(b.IsOffer);
        Assert.Equal("Ben offers to keep your messages while you're offline.", b.Line);
        Assert.Equal("Up to 100 waiting messages, and 1.5 GB passed on a day.", b.QuotaLine);
        Assert.Equal("", b.WaitingLine);
        Assert.Equal(Sees, b.SeesLine);
        Assert.False(b.CanChange);
        Assert.Equal("Stop Ben keeping your messages?", b.EndTitle);
        Assert.Equal(["Ben"], list.Offers.Select(h => h.Name));
        Assert.Equal("Ben keeps your messages while you're offline.", (b with { Accepted = true }).Line);
        Assert.Equal("You offered to keep Grandma's messages on Saint Joseph and Den. They have not answered yet.",
            (g with { Accepted = false }).Line);
        // Read again, the same: the window draws it again only when it changes.
        Assert.Equal(list.All, ListOf(said).All);
    }

    [Fact]
    public void AnOfferIsNeverAskedAboveTheList()
    {
        // The card in the conversation and the notification carry it; nothing else does.
        Assert.DoesNotContain(typeof(Asking).GetMethods(), m => m.Name == "HostOffer");
    }

    [Fact]
    public void NoneCanHostSaysWhyAsTheServiceDoes()
    {
        const string why = "None of your devices can be reached from outside its network now. At home, say this is "
            + "your network, so that your router can open a port, or set up a host.";
        var list = ListOf($$"""{"can": [], "hosting": [], "why_not": "{{why}}"}""");
        Assert.Equal(why, list.Cannot);
        Assert.Equal(why, list.CanLine);
        Assert.StartsWith("None of your devices", ListOf("{}").Cannot);
        Assert.Equal("Offer to keep Grandma's messages…", Hosting.HostButton("Grandma"));
        Assert.Equal("Grandma's trusted contacts will learn where these devices are.", Hosting.Tells("Grandma"));
        Assert.Equal("Den and Hall can keep messages for others.",
            ListOf("""{"can": ["Den", "Hall"], "devices": [{"name": "Den"}, {"name": "Hall"}]}""").CanLine);
        // Greyed only where no device can give anything: `can` alone does not count.
        Assert.Equal("None.", ListOf("""{"can": ["Den"], "devices": [], "why_not": "None."}""").Cannot);
    }

    [Fact]
    public void EachDeviceSaysWhatItCanGive()
    {
        const string noMail = "It keeps no mail for you, and introduces and relays you only among those in touch with it.";
        var list = ListOf($$"""
            {"can": ["Saint Joseph", "Den"], "devices": [
              {"name": "Saint Joseph", "outside": true, "sees": "It keeps a mailbox for you.",
               "services": ["mailbox", "rendezvous", "relay"]},
              {"name": "Den", "outside": false, "sees": "{{noMail}}", "services": ["rendezvous", "relay"]}],
             "hosting": [{"accepted": true, "devices": ["Den"], "mine": true, "name": "Grandma", "who": "aa",
               "serving": [{"name": "Den", "outside": false, "sees": "{{noMail}}", "services": ["rendezvous", "relay"]}]}]}
            """);
        Assert.Equal("", list.Cannot);
        Assert.Equal("Saint Joseph and Den can keep messages for others.", list.CanLine);
        // This device by no name of its own, first.
        Assert.Equal("This device and Saint Joseph can keep messages for others.", list.CanLineFor("Den"));
        var (outside, den) = (list.Devices[0], list.Devices[1]);
        Assert.Equal("Reachable from outside", outside.ReachLine);
        Assert.Equal("Reachable from outside. Gives a mailbox, introductions and relay.", outside.About);
        Assert.Equal("Only through its own sessions", den.ReachLine);
        Assert.Equal("Only through its own sessions. Gives introductions and relay.", den.About);
        Assert.Equal(noMail, den.Sees);
        var g = list.Hosts(I("aa"))!;
        Assert.Equal(["Den: only through its own sessions; gives introductions and relay."], g.Serves.Select(d => d.Line));
        Assert.Equal("Hall: only through its own sessions.", new Hostable("Hall", false, "", []).Line);
        Assert.Equal($"Grandma is told: {noMail}", Hosting.OfferedSees("Grandma", noMail));
        // Read again, the same; a device that gives otherwise is a change.
        Assert.Equal(list.All, ListOf($$"""
            {"hosting": [{"accepted": true, "devices": ["Den"], "mine": true, "name": "Grandma", "who": "aa",
               "serving": [{"name": "Den", "outside": false, "sees": "{{noMail}}", "services": ["rendezvous", "relay"]}]}]}
            """).All);
        Assert.NotEqual(g, g with { Serving = [den with { Outside = true }] });
    }

    [Fact]
    public void QuotasTypedAreWholeNumbersAboveNothing()
    {
        Assert.Equal(300, Hosting.Typed(" 300 "));
        Assert.Null(Hosting.Typed("0"));
        Assert.Null(Hosting.Typed("-4"));
        Assert.Null(Hosting.Typed("2.5"));
        Assert.Null(Hosting.Typed(""));
    }

    [Fact]
    public void HostingRequestsGoByTheTable()
    {
        var who = Interface.Id(new string('a', 64));
        var devices = new JsonArray(JsonValue.Create("Den"));
        foreach (var request in new[]
        {
            Request.Make("host-offer", ("who", who), ("devices", devices), ("envelopes", 300), ("relay_mb", 50)),
            Request.Make("host-accept", ("who", who)),
            Request.Make("host-end", ("who", who)),
            Request.Make("hosting"),
        })
        {
            Assert.NotEmpty(Interface.Encode(request));
        }
    }

    [Fact]
    public void WhetherAContactCanBeReachedNowIsSaidPlainly()
    {
        static JsonNode S(string json) => JsonNode.Parse(json)!;
        var direct = S("""{"devices": [{"online": true, "route": "direct", "neighbour": true}]}""");
        Assert.Equal("Reachable now", ReachNowByName.Line(direct));
        Assert.Equal("This device keeps in touch with Ana's, so that news reaches you both.", ReachNowByName.Neighbour(direct, "Ana"));
        var relayed = S("""{"devices": [{"online": true, "route": "relay"}]}""");
        Assert.Equal("Reachable now, through an always-on device", ReachNowByName.Line(relayed));
        Assert.Equal("", ReachNowByName.Neighbour(relayed, "Ana"));
        Assert.Equal("Looking for them now, last seen 5 minutes ago",
            ReachNowByName.Line(S("""{"looking": true, "devices": [{"online": false, "path": {"confirmed_s_ago": 300, "checking": false}}]}""")));
        Assert.Equal("Last seen just now", ReachNowByName.Line(S("""
            {"devices": [{"online": false, "path": {"confirmed_s_ago": 7200}}, {"online": false, "path": {"confirmed_s_ago": 30}}]}
            """)));
        Assert.Equal("Looking for them now", ReachNowByName.Line(S("""{"devices": [{"online": false, "path": {"checking": true}}]}""")));
        Assert.Equal("Not reachable now", ReachNowByName.Line(S("""{"devices": [{"online": false}]}""")));
        Assert.Equal("Not reached yet", ReachNowByName.Line(S("""{"devices": []}""")));
    }

    private static readonly string Who = new('a', 64);

    private static HostingList One(bool mine, bool accepted, string services = "\"mailbox\", \"relay\"") =>
        ListOf($$"""
            {"hosting": [{"accepted": {{(accepted ? "true" : "false")}}, "mine": {{(mine ? "true" : "false")}},
              "name": "{{(mine ? "Grandma" : "Daniel")}}", "who": "{{Who}}",
              "serving": [{"name": "Den", "services": [{{services}}]}]}]}
            """);

    private static readonly HostingList Nothing = ListOf("""{"hosting": []}""");

    [Fact]
    public void AnOfferToThisPersonIsACardThatFollowsIt()
    {
        var (cards, fresh) = HostCard.Fold([], One(false, false), 1000);
        Assert.Single(fresh);
        Assert.Equal(1000, cards[0].At);
        Assert.Equal(1000, cards[0].PlacedAt);
        var live = HostCard.Of(cards, Who);
        Assert.True(live[0].Live);
        Assert.True(live[0].Asks);
        Assert.Equal("Daniel offers to keep your messages while you're offline.", cards[0].Line);
        Assert.Equal("Daniel offers to keep your messages while you're offline", HostCard.Told("Daniel", true));
        Assert.Equal("Accept Daniel's offer to keep your messages", cards[0].AcceptName);
        // Seen again: no news, and the card keeps its place.
        var (again, none) = HostCard.Fold(cards, One(false, false), 5000);
        Assert.Empty(none);
        Assert.Equal(1000, again[0].At);
        // Accepted, on whichever device: a quiet line, no buttons.
        var (yes, _) = HostCard.Fold(again, One(false, true), 6000);
        Assert.Equal("Daniel keeps your messages", yes[0].Line);
        var accepted = HostCard.Of(yes, Who).Single();
        Assert.False(accepted.Live);
        Assert.False(accepted.Asks);
        Assert.True(accepted.IsLine);
        Assert.True(accepted.Kept);
        Assert.True(yes[0].Stands);
        var (ended, _) = HostCard.Fold(yes, Nothing, 7000);
        Assert.Equal("Daniel stopped keeping your messages", ended[0].Line);
        Assert.False(ended[0].Stands);
        // Offered again: a card of its own, from then; only the newest is live.
        var (twice, news) = HostCard.Fold(ended, One(false, false), 8000);
        Assert.Equal((2, 1), (twice.Count, news.Count));
        var both = HostCard.Of(twice, Who[..16]);
        Assert.Equal([1000L, 8000L], both.Select(c => c.At));
        Assert.Equal([false, true], both.Select(c => c.Live));
        Assert.Equal([false, true], both.Select(c => c.Asks));
    }

    [Fact]
    public void OnlyTheNewestCardIsLive()
    {
        var (first, _) = HostCard.Fold([], One(false, false), 1);
        var (declined, _) = HostCard.Fold([first[0] with { EndedHere = true }], Nothing, 2);
        var (again, _) = HostCard.Fold(declined, One(false, false), 3);
        var of = HostCard.Of(again, Who);
        Assert.Equal([CardState.Declined, CardState.Offered], of.Select(c => c.State));
        Assert.Single(of, c => c.Live);
        Assert.True(of[^1].Live);
        // Kept with no state of being live, which is worked out each time.
        Assert.All(HostCard.Read(HostCard.Write(of)), c => Assert.True(c.Live == of.Single(o => o.At == c.At).Live));
    }

    [Fact]
    public void ADeclinedOfferSaysSoOnEachSide()
    {
        var (cards, _) = HostCard.Fold([], One(false, false), 1);
        var (declined, _) = HostCard.Fold([cards[0] with { EndedHere = true }], Nothing, 2);
        Assert.Equal("You declined Daniel's offer", declined[0].Line);
        // Declined elsewhere, or taken back by the host: it ended.
        Assert.Equal("Daniel stopped keeping your messages", HostCard.Fold(cards, Nothing, 2).Cards[0].Line);
        var (mine, fresh) = HostCard.Fold([], One(true, false), 1);
        Assert.Empty(fresh);
        Assert.Equal("You offered to keep Grandma's messages", mine[0].Line);
        var live = HostCard.Of(mine, Who).Single();
        Assert.True(live.Live);
        Assert.False(live.Asks);
        Assert.Equal("Waiting", live.When(DateTime.Now));
        Assert.Equal("Grandma declined", HostCard.Fold(mine, Nothing, 2).Cards[0].Line);
        Assert.Equal("Grandma accepted", HostCard.Fold(mine, One(true, true), 2).Cards[0].Line);
        Assert.Equal("You stopped keeping Grandma's messages",
            HostCard.Fold([mine[0] with { State = CardState.Accepted, EndedHere = true }], Nothing, 2).Cards[0].Line);
        Assert.Equal("Grandma ended your keeping their messages",
            HostCard.Fold([mine[0] with { State = CardState.Accepted }], Nothing, 2).Cards[0].Line);
    }

    [Fact]
    public void DevicesWithNoMailboxKeepNoMail()
    {
        var (cards, _) = HostCard.Fold([], One(false, false, "\"rendezvous\", \"relay\""), 1);
        Assert.Equal("Daniel offers to pass your messages on while you're offline.", cards[0].Line);
        Assert.Equal("Daniel offers to pass your messages on", HostCard.Told("Daniel", false));
    }

    [Fact]
    public void ACardGoesWhereItCameAndIsKept()
    {
        var now = DateTime.Now;
        var said = new[] { 10L, 20, 30 }.Select(t => new Message(I(t.ToString()), false, "hi", t, null, "")).ToList();
        var (cards, _) = HostCard.Fold([], One(false, false), 25);
        var among = HostCard.Among(said, HostCard.Of(cards, Who), now);
        Assert.Equal([I("10"), I("20"), null, I("30")], among.Select(m => m.IsCard ? null : (Id?)m.Id));
        Assert.Equal(cards[0].Line, among[2].ToString());
        Assert.True(among[2].IsLiveCard);
        Assert.Equal(cards[0], HostCard.Among(said, [cards[0] with { At = 99 }], now)[3].Card! with { At = 25 });
        Assert.True(HostCard.Among(said, [cards[0] with { At = 1 }], now)[0].IsCard);
        // An older one is a line with its time, heard with it.
        var line = HostCard.AsMessage(cards[0] with { State = CardState.Declined }, now);
        Assert.True(line.IsCardLine);
        Assert.StartsWith("You declined Daniel's offer, ", line.ToString());
        // Drawn again when its state changes, though its place does not.
        Assert.NotEqual(HostCard.AsMessage(cards[0], now), HostCard.AsMessage(cards[0] with { State = CardState.Accepted }, now));
        Assert.Equal(cards, HostCard.Read(HostCard.Write(cards)));
        Assert.Empty(HostCard.Read("not json"));
    }

    /// <summary>
    /// An offer whoever made it took back before it was answered ended:
    /// nobody declined it. Only the service's `declined` says so.
    /// </summary>
    [Fact]
    public void AnOfferTakenBackBeforeItsAnswerIsNotSaidDeclined()
    {
        Records.Hosting H(bool mine, bool accepted, bool declined, string by, long? acceptedAt) => new(accepted: accepted, devices: [],
            ended: true, envelopes: null, mine: mine, name: "Daniel", relayBytes: null, sees: "", waiting: null, who: I(Who).Bytes,
            serving: [], offeredAt: 10, after: null, acceptedAt: acceptedAt, endedAt: 20, endedBy: I(by).Bytes, declined: declined);
        var lines = new[]
        {
            H(true, false, false, "bb", null), H(true, false, true, Who, null), H(false, false, false, Who, null),
            H(false, false, true, "bb", null), H(true, true, false, "bb", 15), H(false, true, false, Who, 15),
        }.Select(h => HostCard.FromService(HostingList.From(new Records.HostingReply(can: [], hosting: [h], whyNot: null, devices: [])))[0].Line);
        Assert.Equal(["Your offer to Daniel ended", "Daniel declined", "Daniel's offer ended", "You declined Daniel's offer",
            "You stopped keeping Daniel's messages", "Daniel stopped keeping your messages"], lines);
    }

    [Fact]
    public void TheServiceSaysWhereEachCardGoesAndWhen()
    {
        // Node 0.1.24: ended ones listed too, in offer order, each with its times and the message it follows.
        var list = ListOf($$"""
            {"hosting": [
              {"accepted": true, "ended": true, "mine": false, "name": "Daniel", "who": "{{Who}}", "offered_at": 15,
               "accepted_at": 18, "ended_at": 40, "ended_by": "{{Who}}", "after": "10"},
              {"accepted": false, "ended": true, "declined": true, "mine": false, "name": "Daniel", "who": "{{Who}}",
               "offered_at": 45, "ended_at": 46, "ended_by": "bb", "after": "30"},
              {"accepted": false, "ended": false, "mine": false, "name": "Daniel", "who": "{{Who}}", "offered_at": 50}]}
            """);
        Assert.True(list.Timed);
        Assert.Single(list.All);
        var cards = HostCard.FromService(list);
        Assert.Equal([CardState.Ended, CardState.Declined, CardState.Offered], cards.Select(c => c.State));
        Assert.Equal("Daniel stopped keeping your messages", cards[0].Line);
        Assert.Equal("You declined Daniel's offer", cards[1].Line);
        Assert.Equal([40L, 46L, 50L], cards.Select(c => c.StateAt ?? 0));
        var said = new[] { 10L, 20, 30 }.Select(t => new Message(I(t.ToString()), false, "hi", t, null, "")).ToList();
        var among = HostCard.Among(said, HostCard.Of(cards, Who), DateTime.Now);
        // After "10", after "30", and before every message where it names none; only the newest is live.
        Assert.Equal([null, I("10"), null, I("20"), I("30"), null], among.Select(m => m.IsCard ? null : (Id?)m.Id));
        Assert.True(among[0].IsLiveCard);
        Assert.Equal(["live", "line", "line"], among.Where(m => m.IsCard).Select(m => m.IsLiveCard ? "live" : "line"));
        // An older service says no times: the cards are what this device saw.
        Assert.False(ListOf("""{"hosting": [{"accepted": false, "mine": false, "name": "Daniel", "who": "aa"}]}""").Timed);
    }
}
