using System.Text.Json.Nodes;
using Cardinal.Core;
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

    private static HostingList ListOf(string json) => HostingList.From(JsonNode.Parse(json)!);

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
        Assert.Equal("Saint Joseph can host someone now.", list.CanLine);
        // One that ended is not listed.
        Assert.Equal(2, list.All.Count);
        var g = list.Hosts("aa")!;
        Assert.Equal("You host Grandma on Saint Joseph and Den.", g.Line);
        Assert.Equal("Up to 256 envelopes waiting, and 50 MB relayed a day.", g.QuotaLine);
        Assert.Equal("3 envelopes wait for Grandma on this device.", g.WaitingLine);
        Assert.Equal("", g.SeesLine);
        Assert.Equal((256L, 50L), g.Quota);
        Assert.True(g.CanChange);
        Assert.Equal("Stop hosting Grandma?", g.EndTitle);
        Assert.Null(list.HostedBy("aa"));
        // The list of people names them by the start of their id.
        var whole = g with { Who = "aa" + new string('0', 62) };
        Assert.True(whole.Is("aa00"));
        Assert.False(whole.Is("ab"));
        Assert.False(whole.Is(""));
        var b = list.HostedBy("bb")!;
        Assert.True(b.IsOffer);
        Assert.Equal("Ben offers to host you.", b.Line);
        Assert.Equal("Up to 100 envelopes waiting, and 1.5 GB relayed a day.", b.QuotaLine);
        Assert.Equal("", b.WaitingLine);
        Assert.Equal(Sees, b.SeesLine);
        Assert.False(b.CanChange);
        Assert.Equal("Stop being hosted by Ben?", b.EndTitle);
        Assert.Equal(["Ben"], list.Offers.Select(h => h.Name));
        Assert.Equal("Ben hosts you.", (b with { Accepted = true }).Line);
        Assert.Equal("You offered to host Grandma on Saint Joseph and Den. They have not answered yet.",
            (g with { Accepted = false }).Line);
        // Read again, the same: the window draws it again only when it changes.
        Assert.Equal(list.All, ListOf(said).All);
    }

    [Fact]
    public void AnOfferWaitsWithWhatTheHostSees()
    {
        var b = ListOf($$"""{"can": [], "hosting": [{"accepted": false, "mine": false, "name": "Ben", "sees": "{{Sees}}", "who": "bb"}]}""")
            .Offers.Single();
        var asked = Asking.HostOffer(b);
        Assert.Equal("Ben offers to host you, on their devices that can always be reached.", asked.Text);
        Assert.Equal(Sees, asked.Question);
        Assert.Equal(["Accept", "Decline"], asked.Answers.Select(a => a.Words));
        Assert.Equal("host-accept", asked.Answers[0].Cmd);
        Assert.Equal("host-end", asked.Answers[1].Cmd);
        Assert.True(asked.Answers[0].Suggested);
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
        Assert.Equal("Host Grandma…", Hosting.HostButton("Grandma"));
        Assert.Equal("Grandma's trusted contacts will learn where these devices are.", Hosting.Tells("Grandma"));
        Assert.Equal("Den and Hall can host someone now.",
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
        Assert.Equal("Saint Joseph and Den can host someone now.", list.CanLine);
        var (outside, den) = (list.Devices[0], list.Devices[1]);
        Assert.Equal("Reachable from outside", outside.ReachLine);
        Assert.Equal("Reachable from outside. Gives a mailbox, introductions and relay.", outside.About);
        Assert.Equal("Only through its own sessions", den.ReachLine);
        Assert.Equal("Only through its own sessions. Gives introductions and relay.", den.About);
        Assert.Equal(noMail, den.Sees);
        var g = list.Hosts("aa")!;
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
        Assert.Equal("Reachable now", ReachNow.Line(direct));
        Assert.Equal("This device keeps in touch with Ana's, so that news reaches you both.", ReachNow.Neighbour(direct, "Ana"));
        var relayed = S("""{"devices": [{"online": true, "route": "relay"}]}""");
        Assert.Equal("Reachable now, through an always-on device", ReachNow.Line(relayed));
        Assert.Equal("", ReachNow.Neighbour(relayed, "Ana"));
        Assert.Equal("Looking for them now, last seen 5 minutes ago",
            ReachNow.Line(S("""{"looking": true, "devices": [{"online": false, "path": {"confirmed_s_ago": 300, "checking": false}}]}""")));
        Assert.Equal("Last seen just now", ReachNow.Line(S("""
            {"devices": [{"online": false, "path": {"confirmed_s_ago": 7200}}, {"online": false, "path": {"confirmed_s_ago": 30}}]}
            """)));
        Assert.Equal("Looking for them now", ReachNow.Line(S("""{"devices": [{"online": false, "path": {"checking": true}}]}""")));
        Assert.Equal("Not reachable now", ReachNow.Line(S("""{"devices": [{"online": false}]}""")));
        Assert.Equal("Not reached yet", ReachNow.Line(S("""{"devices": []}""")));
    }
}
