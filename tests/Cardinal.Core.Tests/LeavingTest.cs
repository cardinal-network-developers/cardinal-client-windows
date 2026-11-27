using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>Leaving a group and coming back (D89): the requests, the steps and the words.</summary>
public class LeavingTest
{
    private static string Wire(JsonObject req) => Value.Decode(Interface.Encode(req)).Render();

    [Fact]
    public void TheRequestsAreTheSpecsNumbers()
    {
        var leave = Request.Make("group-leave", ("group", Interface.Id("aa")),
            ("admins", new JsonArray(Interface.Id("0b"), Interface.Id("0c"))), ("anyway", true));
        Assert.Equal("{0: 74, 1: h'aa', 2: [h'0b', h'0c'], 3: 1}", Wire(leave));
        // Nothing chosen and no warning: only the group goes.
        Assert.Equal("{0: 74, 1: h'aa'}", Wire(Request.Make("group-leave", ("group", Interface.Id("aa")), ("admins", null), ("anyway", null))));
        Assert.Equal("{0: 86, 1: h'aa'}", Wire(Request.Make("group-leaving", ("group", Interface.Id("aa")))));
        // Rejoin names the group by its id in text, which node d89 finds it by.
        Assert.Equal("{0: 87, 1: \"aabbccdd\"}", Wire(Request.Make("group-rejoin", ("group", "aabbccdd"))));
    }

    [Fact]
    public void TheRepliesAreRead()
    {
        static Value.Record R() => new Value.Record().With(0, 0);
        // group-leaving's reply, as the service sends it.
        var leaving = Interface.Decode(Interface.Request("group-leaving")!, R()
            .With(2, new Value.List([new Value.Text("Lea")])).With(3, 1).With(4, new byte[] { 0xaa }).With(5, "Test Group")
            .With(6, new Value.List([new Value.Record().With(1, "Sam").With(2, new byte[] { 1 }).With(3, "Lea").With(4, new byte[] { 2 })]))
            .Encode());
        var ask = LeaveAskByName.From(leaving, I("x"), "y");
        Assert.Equal(new LeaveAsk(I("aa"), "Test Group", ["Lea"], true, [new RelayedFor("Sam", I("01"), "Lea", I("02"))]), ask);
        var groups = Interface.Decode(Interface.Request("groups")!, R().With(2, new Value.List([])).With(3, new Value.List([]))
            .With(6, new Value.List([new Value.Record().With(1, new byte[] { 0xbb }).With(2, 3).With(3, "Choir")])).Encode());
        Assert.Equal(new Rejoin(I("bb"), "Choir", 3), RejoinByName.From(groups["rejoin"]![0]));
        var members = Interface.Decode(Interface.Request("group-members")!, R().With(3, new Value.List([
            new Value.Record().With(2, new byte[] { 1 }).With(5, "Ivy").With(8, "member").With(13, "none").With(14, 0),
            new Value.Record().With(2, new byte[] { 2 }).With(5, "Ann").With(8, "member").With(13, "through").With(14, 1).With(15, "Lea"),
        ])).Encode());
        var ivy = MemberByName.From(members["members"]![0]!);
        var ann = MemberByName.From(members["members"]![1]!);
        Assert.Equal(("none", (bool?)false, (string?)null), (ivy.Reach, ivy.ReachesYou, ivy.Through));
        Assert.Equal(("through", (bool?)true, (string?)"Lea"), (ann.Reach, ann.ReachesYou, ann.Through));
    }

    [Fact]
    public void AnOwnerIsAskedWhoLooksAfterItFirst()
    {
        var both = new LeaveAsk(I("aa"), "Test Group", [], true, [new RelayedFor("Sam", I("01"), "Lea", I("02"))]);
        Assert.Equal(LeaveStep.Choose, Leaving.First(both));
        Assert.Equal(LeaveStep.Warn, Leaving.AfterChoosing(both));
        var choose = both with { RelayedFor = [] };
        Assert.Equal(LeaveStep.None, Leaving.AfterChoosing(choose));
        Assert.Equal(LeaveStep.Warn, Leaving.First(both with { ChooseAdmin = false }));
        Assert.Equal(LeaveStep.Confirm, Leaving.First(LeaveAsk.Plain(I("aa"), "Test Group")));
        Assert.Equal("Who looks after Test Group?", Leaving.WhoLooksAfter("Test Group"));
        var members = new[]
        {
            new Member("You", null, I("00"), true, true, "owner", false),
            new Member("Lea", null, I("02"), false, true, "member", false),
            new Member("Bo", null, I("03"), false, true, "member", false, Left: true),
        };
        Assert.Equal(["Lea"], Leaving.MayLookAfter(members).Select(m => m.Name));
        Assert.Equal("Lea looks after it now", Leaving.LookAfterItNow(["Lea"]));
        Assert.Equal("Lea and Sam look after it now", Leaving.LookAfterItNow(["Lea", "Sam"]));
    }

    [Fact]
    public void TheWarningNamesThePairsAndSaysMay()
    {
        Assert.Equal("", Leaving.Warning([], "Test Group"));
        Assert.Equal("Your devices have been passing messages between Sam and Lea, and neither has shared an always-on device " +
            "with Test Group. They may not reach each other once you leave.",
            Leaving.Warning([new RelayedFor("Sam", I("01"), "Lea", I("02"))], "Test Group"));
        var two = Leaving.Warning([new RelayedFor("Sam", I("01"), "Lea", I("02")), new RelayedFor("Sam", I("01"), "Ivy", I("03"))], "Test Group");
        Assert.StartsWith("Your devices have been passing messages between Sam and Lea, and between Sam and Ivy, and none of them has", two);
        Assert.EndsWith("Some may not reach each other once you leave.", two);
    }

    [Fact]
    public void EachMemberSaysHowTheyAreReached()
    {
        Member M(string name, string? reach, bool? back = true, string? through = null) =>
            new Member(name, null, I(name), false, false, "member", false) { Reach = reach, ReachesYou = back, Through = through };
        Assert.Equal("Reached directly", M("Sam", "contact").ReachLine);
        Assert.Equal("Reached through their always-on device", M("Sam", "host").ReachLine);
        Assert.Equal("Reached through Lea", M("Sam", "through", through: "Lea").ReachLine);
        Assert.Equal("Can't be reached: nobody in the group connects you", M("Ivy", "none", false).ReachLine);
        Assert.Equal("Reached directly; they can't reach you", M("Sam", "contact", false).ReachLine);
        Assert.Equal("", M("Sam", null).ReachLine);
        Assert.Equal("", (M("Me", "contact") with { You = true }).ReachLine);
    }

    [Fact]
    public void TheConversationSaysWhomNothingConnects()
    {
        var members = new[]
        {
            new Member("Sam", null, I("01"), false, true, "member", false) { Reach = "contact", ReachesYou = true },
            new Member("Kids", null, I("02"), false, false, "member", false) { Reach = "none", ReachesYou = false },
            new Member("Ann", null, I("03"), false, false, "member", false) { Reach = "through", ReachesYou = false, Through = "Sam" },
            new Member("Bo", null, I("04"), false, false, "member", false, Left: true) { Reach = "none" },
        };
        Assert.Equal(
            ["You can't reach Kids right now: nobody in Test Group connects you.",
             "Ann can't reach you right now: nobody in Test Group connects you."],
            Leaving.NoRoute(members, "Test Group"));
        Assert.Empty(Leaving.NoRoute(members.Take(1), "Test Group"));
    }

    [Fact]
    public void NoNeverWordInTheWords()
    {
        var said = new[]
        {
            Leaving.WhoLooksAfterWhy("Garden"), Leaving.Warning([new RelayedFor("A", I("1"), "B", I("2"))], "Garden"),
            Leaving.GroupsYouLeft, Leaving.RejoinButton, Leaving.LeaveAnyway,
            Leaving.ReachWords(new Member("A", null, I("1"), false, false, "member", false) { Reach = "host" }),
        };
        foreach (var s in said)
        {
            Assert.DoesNotMatch(@"(?i)\b(host|hosts|relay|relayed|node)\b", s);
        }
    }
}
