using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>
/// Nearby, what a person is told of the always-on devices (D75), the network
/// and its routers (D76), and read markers: as the service says them, the
/// same words as every other client.
/// </summary>
public class NetworkTest
{
    private static Person PersonOf(string json) => PersonByName.From(JsonNode.Parse(json)!);

    [Fact]
    public void NearbyIsSaidWhereTheyAreReached()
    {
        var near = PersonOf("""{"name": "Sam", "id": "ab", "connected": true, "nearby": true}""");
        Assert.Equal("Connected nearby, on this network", near.Connection);
        Assert.Equal("Connected through an always-on device", (near with { Relayed = true }).Connection);
        Assert.Equal("Not connected right now", (near with { Connected = false }).Connection);
        Assert.Equal("Connected directly", (near with { Nearby = false }).Connection);
        // How they are reached is said in Details › Connection; the header says presence alone.
        Assert.Equal("Connected nearby, on this network", near.Connection);
        Assert.Equal("Online", near.Header);
    }

    [Fact]
    public void APersonsReachIsShownOnlyWhereTheServiceSaysIt()
    {
        var old = PersonOf("""{"name": "Sam", "id": "ab"}""");
        Assert.False(old.Nearby);
        Assert.False(old.ReachSaid);
        // A service that says nothing is not taken to say "nothing".
        Assert.False(old.ShowsHosts(haveAlwaysOn: true));

        var told = PersonOf("""
            {"name": "Sam", "id": "ab", "connected": true,
             "reach": {"shared": true, "waiting": false, "said_no": false, "named": ["Attic", "Saint Joseph"]}}
            """);
        Assert.True(told.ReachSaid);
        Assert.Equal(["Attic", "Saint Joseph"], told.Reach.Named);
        Assert.True(told.ShowsHosts(haveAlwaysOn: false));
        Assert.True(told.TellsWhere);
        Assert.Equal("", told.SaidNoLine);

        var nothing = PersonOf("""{"name": "Sam", "id": "ab", "reach": {"shared": false, "named": []}}""");
        Assert.False(nothing.ShowsHosts(haveAlwaysOn: false));
        Assert.True(nothing.ShowsHosts(haveAlwaysOn: true));
        Assert.False(nothing.TellsWhere);

        var no = PersonOf("""{"name": "Sam", "id": "ab", "reach": {"shared": false, "said_no": true, "named": []}}""");
        Assert.True(no.ShowsHosts(haveAlwaysOn: false));
        Assert.False(no.TellsWhere);
        Assert.Equal(Words.SaidNo, no.SaidNoLine);

        // A change in what they are told is a change, so it is drawn again.
        Assert.NotEqual(told, told with { Told = told.Reach with { NamedNow = ["Attic"] } });
        Assert.NotEqual(nothing, no);
        Assert.Equal(told, PersonOf("""
            {"name": "Sam", "id": "ab", "connected": true,
             "reach": {"shared": true, "named": ["Attic", "Saint Joseph"]}}
            """));
    }

    [Fact]
    public void WhatIsSaidOfAlwaysOnDevicesForAPerson()
    {
        foreach (var named in new[] { "named", "waiting", "no host", "none", "taken out", "not named" })
        {
            var said = Words.NamedLine(named, "Sam", "Attic")!;
            foreach (var word in new[] { "host", "key", "session", "token", "identity", "router" })
            {
                Assert.DoesNotContain(word, said, StringComparison.OrdinalIgnoreCase);
            }
        }
        Assert.Equal("Attic is no longer named for Sam, and stays out until you say yes again.",
            Words.NamedLine("taken out", "Sam", "Attic"));
        Assert.Equal("That always-on device was not named for Sam. It stays out until you say yes again.",
            Words.NamedLine("not named", "Sam"));
        Assert.Null(Words.NamedLine("something new", "Sam"));
        Assert.Null(Words.NamedLine(null, "Sam"));
        Assert.Equal("Tell Sam where your always-on devices are", Words.TellWhere("Sam"));
        Assert.DoesNotContain("host", Words.SaidNo);
        Assert.DoesNotContain("host", Words.TellWhereWhy);
    }

    [Fact]
    public void TheNetworkIsSaidAsTheServiceSaysIt()
    {
        var n = NetworkByName.From(JsonNode.Parse("""
            {"known": true, "router": "aa:bb:cc:dd:ee:ff", "name": null, "answered": false,
             "mine": false, "ask": true, "routers": true}
            """));
        Assert.True(n.Ask);
        Assert.Equal("The network this computer is on: you have not said whether it is yours.", n.Line);
        Assert.Equal("Its router: aa:bb:cc:dd:ee:ff", n.RouterLine);
        Assert.Equal("Home is yours.", (n with { Answered = true, Mine = true, Name = "Home" }).Line);
        Assert.Equal("The network this computer is on is not yours.", (n with { Answered = true }).Line);
        Assert.Equal("The network this computer is on is not yours.", (n with { Answered = true, Name = "  " }).Line);

        var none = NetworkByName.From(JsonNode.Parse("""{"known": false, "mine": false, "ask": false, "routers": true}"""));
        Assert.False(none.Ask);
        Assert.False(none.Known);
        Assert.StartsWith("This computer cannot tell", none.Line);
        Assert.Equal("", none.RouterLine);
        // A service before D76 says nothing: nothing is asked.
        Assert.Equal(new Network(), NetworkByName.From((JsonNode?)null));

        var r = RoutersByName.From(JsonNode.Parse("""{"on": false, "this_device": false, "everywhere": true, "named": []}"""));
        Assert.Equal(new Routers(false, false, true), r);
        Assert.Equal(new Routers(), RoutersByName.From((JsonNode?)null));

        foreach (var said in new[] { Words.NetworkWhy, Words.ReadMarkersOff, Words.AskRoutersWhy, Words.MyNetworkWhy })
        {
            foreach (var word in new[] { "host", "key", "session", "token", "identity", "marker" })
            {
                Assert.DoesNotContain(word, said, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void ReadMarkersAreShownOnlyWhereTheServiceCanSay()
    {
        Assert.True(ReadMarkersByName.From(JsonNode.Parse("""{"on": true}""")!["on"]));
        Assert.False(ReadMarkersByName.From(JsonNode.Parse("""{"on": false}""")!["on"]));
        Assert.Null(ReadMarkersByName.From(JsonNode.Parse("""{}""")!["on"]));
        Assert.Null(ReadMarkersByName.From(JsonNode.Parse("""{"on": null}""")!["on"]));
        Assert.Equal("Let others see when I've read their messages", Words.ReadMarkers);
    }

    [Fact]
    public void ANewAlwaysOnDeviceComesTickedWhereItNamedItself()
    {
        var shared = Reach.Nothing with { Shared = true };
        var waiting = Reach.Nothing with { Waiting = true };
        Assert.True(new GroupToTick(I("1"), "Family", shared).Ticked);
        Assert.True(new GroupToTick(I("1"), "Family", waiting).Ticked);
        Assert.False(new GroupToTick(I("1"), "Club").Ticked);
        // The person's choice wins after that.
        Assert.False(new GroupToTick(I("1"), "Family", shared) { Ticked = false }.Ticked);
        Assert.True(new GroupToTick(I("1"), "Club") { Ticked = true }.Ticked);
        // Share changes only what differs: stops where unticked, shares where ticked.
        Assert.Null(new GroupToTick(I("1"), "Family", shared).Change);
        Assert.Equal(false, new GroupToTick(I("1"), "Family", shared) { Ticked = false }.Change);
        Assert.Equal(true, new GroupToTick(I("1"), "Club") { Ticked = true }.Change);
        Assert.Null(new GroupToTick(I("1"), "Club").Change);
    }

    [Fact]
    public void AWindowSaysItIsOpenOnItsWatch()
    {
        // {0: 3, 1: 1}: watch, with `window`.
        Assert.Equal("1500180108", Convert.ToHexStringLower(Cardinal.Core.Typed.Wire.Encode(WindowOpen.Watch)));
        Assert.Equal("1500180108", Convert.ToHexStringLower(Interface.Encode(Request.Make("watch", ("window", true)))));
    }
}
