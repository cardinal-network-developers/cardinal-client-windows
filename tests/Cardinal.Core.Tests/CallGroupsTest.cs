using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>Calls with several people (D92 to D94): the words and choices the window makes, as the GTK window's tests have them.</summary>
public class CallGroupsTest
{
    private static Member M(string id, string name, string role, bool you = false, bool left = false, bool contact = true) =>
        new(name, name, I(id), you, contact, role, false, Left: left);

    private static Member Me(string role = "owner") => M("00", "You", role, you: true);

    private static Group G(string id, bool forCall = true, long? at = null, string how = "over", string? ended = null) =>
        new Group(id, I(id), 3, true, false, 0, "") { ForCall = forCall, LastCall = at == null ? null : new CallEnded(how, at), Ended = ended };

    private static JsonNode J(string json) => JsonNode.Parse(json)!;

    [Fact]
    public void A_call_group_is_named_by_what_its_people_suggest_the_persons_own_first()
    {
        Assert.Equal("Ana, Bo, Cy", CallGroups.Name(["Ana", "Bo", "Cy"]));
        Assert.Equal("Ana, Bo, Cy, Dee", CallGroups.Name(["Ana", "Bo", "Cy", "Dee"]));
        Assert.Equal("Ana, Bo, Cy and 2 others", CallGroups.Name(["Ana", "Bo", "Cy", "Dee", "Eve"]));
    }

    [Fact]
    public void A_call_group_is_named_by_what_people_suggest_never_by_a_petname()
    {
        var p = new Person("Mum", I("01"), true, true, 0, "", Own: true, Suggested: "Ana");
        Assert.Equal("Ana", CallGroups.SuggestedName(p));
        Assert.Equal("Someone", CallGroups.SuggestedName(p with { Suggested = null }));
        Assert.Equal("Someone", CallGroups.SuggestedName(p with { Suggested = "  " }));
        Assert.Equal("Ana B", CallGroups.SuggestedName(p with { Suggested = null, Own = false, Name = "Ana B" }));
    }

    [Fact]
    public void A_call_group_is_shown_by_its_other_people_as_this_person_names_them()
    {
        Assert.Equal("Bo, Cy", CallGroups.Shown(["Bo", "Cy"]));
        Assert.Equal("Bo, Cy, Dee", CallGroups.Shown(["Bo", "Cy", "Dee"]));
        Assert.Equal("Bo, Cy and 2 others", CallGroups.Shown(["Bo", "Cy", "Dee", "Eve"]));
        Assert.Null(CallGroups.Shown([]));
        var ms = new[] { Me(), M("01", "Bo", "admin"), M("02", "Cy", "member"), M("03", "Dee", "member", left: true) };
        Assert.Equal(["Bo", "Cy"], CallGroups.OthersIn(ms));
    }

    [Fact]
    public void The_call_group_of_exactly_these_people_is_found()
    {
        List<Member> ms = [Me(), M("01", "Bo", "member"), M("02", "Cy", "member")];
        List<Member> left = [Me() with { Left = true }, .. ms.Skip(1)];
        List<Member> bigger = [.. ms, M("03", "Dee", "member")];
        List<Member> goneDee = [.. ms, M("03", "Dee", "member", left: true)];
        var groups = new List<(Group, IReadOnlyList<Member>)>
        {
            (G("aa", forCall: false), ms),
            (G("ee", ended: "gone"), ms),
            (G("bb"), left),
            (G("cc"), bigger),
            (G("dd"), goneDee),
        };
        // A kept group, one ended, one this person left and one with Dee
        // still in it are not it; the one Dee left is.
        Assert.Equal(I("dd"), CallGroups.Find(groups, [I("02"), I("01")]));
        Assert.Null(CallGroups.Find(groups, [I("01")]));
        Assert.Equal(I("cc"), CallGroups.Find(groups, [I("01"), I("02"), I("03")]));
    }

    [Fact]
    public void Calls_are_listed_the_most_recent_first_and_those_with_none_last()
    {
        var now = DateTime.Now;
        var offer = J("""{"group":"oo","name":"Dee, You","from":"Dee","for_call":true,"last_call":{"how":"missed","at":6}}""");
        var rows = new[]
        {
            CallGroups.RowOf(G("aa"), now),
            CallGroups.RowOf(G("bb", at: 5), now),
            CallGroups.RowOf(G("cc", at: 7), now),
            CallGroupsByName.RowOf(offer, "Dee"),
            CallGroups.RowOf(G("zz"), now),
        };
        Assert.Equal([I("cc"), I("oo"), I("bb"), I("aa"), I("zz")], CallGroups.Listed(rows).Select(r => r.Id));
        var o = CallGroups.Listed(rows)[1];
        Assert.True(o.IsOffer);
        Assert.True(o.Missed);
        Assert.Equal("Missed group call from Dee", o.Line);
        Assert.Equal(["Join", Words.NoThanks], o.Offer!.Answers.Select(a => a.Words));
    }

    [Fact]
    public void A_group_made_for_a_call_is_read_from_the_service()
    {
        var g = GroupByName.From(J("""{"group":"aa","name":"Ana, Bo, Cy","members":3,"for_call":true,"last_call":{"how":"declined","at":1700000000000}}"""));
        Assert.True(g.ForCall);
        Assert.Equal(new CallEnded("declined", 1700000000000), g.LastCall);
        Assert.False(g.Said);
        var plain = GroupByName.From(J("""{"group":"aa","name":"Walk","members":3,"last":{"text":"hi","from":"Bo","time":5}}"""));
        Assert.False(plain.ForCall);
        Assert.Null(plain.LastCall);
        Assert.True(plain.Said);
    }

    [Fact]
    public void A_call_row_says_how_its_last_call_ended()
    {
        var now = DateTime.Now;
        Assert.Equal("Missed", CallGroups.RowLine(new CallEnded("missed", null), now));
        Assert.Equal("They declined", CallGroups.RowLine(new CallEnded("they_declined", null), now));
        Assert.Equal("Ended", CallGroups.RowLine(new CallEnded("over", null), now));
        Assert.Equal("No calls on this device", CallGroups.RowLine(null, now));
        var at = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        Assert.StartsWith("Declined · ", CallGroups.RowLine(new CallEnded("declined", at), now));
        Assert.Equal("Ana added you to Bo, Cy.", CallGroups.OfferedLine("Ana", null, "Bo, Cy"));
        Assert.Equal("Missed group call from Ana", CallGroups.OfferedLine("Ana", new CallEnded("missed", 1), "Bo, Cy"));
        var row = CallGroups.RowOf(G("aa") with { Name = "Bo, Cy" }, now);
        Assert.Equal("Call Bo, Cy", row.CallName);
        Assert.Equal("More about Bo, Cy", row.MoreName);
        Assert.Equal("Bo, Cy: No calls on this device", row.ToString());
        Assert.True(row.CanCall);
        Assert.False(CallGroups.RowOf(G("aa", ended: "gone"), now).CanCall);
    }

    [Fact]
    public void A_ring_in_a_group_says_who_calls_who_else_is_in_it_and_who_looks_after_it()
    {
        var ms = new[] { Me("member"), M("01", "Ana", "owner"), M("02", "Bo", "admin"), M("03", "Cy", "member") };
        var call = J("""
            {"state":"ringing","group":"ff","name":"Ana, Bo, Cy, You","caller":{"id":"01","name":"Ana"},
             "admins":[{"id":"01","name":"Ana"},{"id":"02","name":"Bo"}],"for_call":true}
            """);
        Assert.Equal("Ana", CallGroupsByName.Caller(call));
        var r = CallGroupsByName.RingOf(call, ms);
        Assert.Equal("Group call with Bo and Cy", r.With);
        // Who looks after it is said even where that is the caller.
        Assert.Equal("Looked after by Ana and Bo", r.Admins);
        Assert.Null(r.Joins);
        Assert.Null(r.Ask);
        Assert.False(CallGroupsByName.RingAsks(call));
        // No caller given: the heading is the group, and everyone else is in the line.
        var passedOn = J("""{"state":"ringing","group":"ff","admins":[{"id":"01","name":"Ana"}]}""");
        Assert.Null(CallGroupsByName.Caller(passedOn));
        Assert.Equal("Group call with Ana, Bo and Cy", CallGroupsByName.RingOf(passedOn, ms).With);
        // A caller who is this person is no caller to show.
        Assert.Null(CallGroupsByName.Caller(J("""{"caller":{"id":"00","name":"You","you":true}}""")));
        // Nobody but the caller and this person: just "Group call".
        Assert.Equal("Group call", CallGroupsByName.RingOf(call, [Me(), M("01", "Ana", "owner")]).With);
        // Only offered: answering joins, and the question is asked there.
        var offered = J("""
            {"state":"ringing","group":"ff","caller":{"id":"01","name":"Ana"},
             "admins":[{"id":"01","name":"Ana"},{"id":"00","name":"You","you":true}],"joins":true,
             "reach":{"ask":true,"who":["Cy"],"what":["203.0.113.5:7000"]}}
            """);
        r = CallGroupsByName.RingOf(offered, ms);
        Assert.Equal("Answering adds you to this group.", r.Joins);
        Assert.Equal("Looked after by Ana and you", r.Admins);
        Assert.StartsWith("You have not connected with Cy.", r.Ask);
        Assert.True(CallGroupsByName.RingAsks(offered));
        Assert.Equal(4, r.Lines.Count);
        // Joins without the question: no question, and no answers about it.
        var joins = J("""{"state":"ringing","group":"ff","joins":true,"reach":{"ask":false}}""");
        Assert.Null(CallGroupsByName.RingOf(joins, ms).Ask);
        Assert.False(CallGroupsByName.RingAsks(joins));
    }

    [Fact]
    public void Only_the_owner_and_admins_add_people_or_make_admins()
    {
        Assert.True(CallGroups.MayAddPeople("owner"));
        Assert.True(CallGroups.MayAddPeople("admin"));
        Assert.False(CallGroups.MayAddPeople("member"));
        Assert.False(CallGroups.MayAddPeople("reader"));
        Assert.False(CallGroups.MayAddPeople(""));
        Assert.Equal("Only Ana and Bo can add people.", CallGroups.WhoAddsLine(["Ana", "Bo"]));
        Assert.Equal("Only Ana can add people.", CallGroups.WhoAddsLine(["Ana"]));
        Assert.True(CallGroups.MayMakeAdmin("owner", "member", false));
        Assert.True(CallGroups.MayMakeAdmin("admin", "reader", false));
        Assert.False(CallGroups.MayMakeAdmin("admin", "admin", false));
        Assert.False(CallGroups.MayMakeAdmin("owner", "owner", false));
        Assert.False(CallGroups.MayMakeAdmin("member", "member", false));
        Assert.False(CallGroups.MayMakeAdmin("owner", "member", true));
        Assert.Equal("Owner", M("01", "Ana", "owner").RoleLabel);
        Assert.Equal("Admin", M("01", "Ana", "admin").RoleLabel);
        Assert.Equal("", M("01", "Ana", "member").RoleLabel);
        Assert.Equal("Ana, Owner", M("01", "Ana", "owner").ToString());
    }

    [Fact]
    public void Who_is_on_a_group_call_and_whom_Ring_is_beside()
    {
        var ms = new[] { Me(), M("01", "Bo", "admin"), M("02", "Cy", "member"), M("03", "Dee", "member", contact: false),
            M("04", "Eve", "member", left: true) };
        var call = J("""{"state":"live","group":"ff","voices":[{"identity":"01","name":"Bo"}]}""");
        var people = CallGroupsByName.People(ms, call);
        Assert.Equal(["Bo", "Cy", "Dee"], people.Select(p => p.Name));
        Assert.Equal("On the call", people[0].Standing);
        Assert.Equal("Bo · Admin", people[0].Label);
        Assert.Equal("Bo · Admin, On the call", people[0].ToString());
        Assert.False(people[0].CanRing);
        Assert.True(people[1].CanRing);
        Assert.Equal("Ring Cy", people[1].RingName);
        Assert.Equal("", people[1].Standing);
        // Only a contact can be rung this way (D94).
        Assert.False(people[2].CanRing);
        Assert.Equal("", people[2].Standing);
    }

    [Fact]
    public void What_is_said_before_a_call_widens_or_people_are_added()
    {
        Assert.Equal("Start a group call?", CallGroups.WidenTitle);
        Assert.Equal("A group call with Bo, Cy and Dee is started, and this call ends. Everyone, Bo included, is rung and " +
                     "joins by answering.", CallGroups.WidenSays("Bo", ["Cy", "Dee"]));
        Assert.Equal("Dee can read what Bo, Cy already holds, its messages and files. They are rung into this call.",
            CallGroups.AddToCallSays(["Dee"], "Bo, Cy"));
        Assert.Equal("Add people to Bo, Cy?", CallGroups.AddToCallTitle("Bo, Cy"));
        Assert.Equal("Its messages go with it, on all your devices.", CallGroups.LeavingLine(true, false));
        Assert.Equal("Its messages and files go with it, on all your devices.", CallGroups.LeavingLine(true, true));
        Assert.Null(CallGroups.LeavingLine(false, false));
        Assert.Equal("Make Cy an admin?", CallGroups.MakeAdminTitle("Cy"));
        Assert.StartsWith("An admin can add people to Bo, Cy, and so to its calls.", CallGroups.MakeAdminSays("Cy", "Bo, Cy"));
        Assert.Contains("cannot be undone", CallGroups.KeepSays);
        Assert.Equal("This replaces Choir for everyone, and a call under way in it ends.", CallGroups.ReplacesLine("Choir"));
    }

    [Fact]
    public void A_group_ring_says_it_is_a_group_call_and_who_is_calling()
    {
        var (r, _) = RingByName.Of(J("""{"id":"c","who":"abc","name":"Bo, Cy","state":"ringing","group":"ff","caller":{"id":"01","name":"Ana"}}"""))!.Value;
        Assert.Equal(("Ana is calling", "Group call · Bo, Cy"), CallGroups.RingSays(r));
        Assert.Equal("Missed group call from Ana", CallGroups.MissedLine(r));
        (r, _) = RingByName.Of(J("""{"id":"c","who":"abc","name":"Walk","state":"ringing","group":"ff"}"""))!.Value;
        Assert.Equal(("Walk", "Group call"), CallGroups.RingSays(r));
        Assert.Equal("Missed group call in Walk", CallGroups.MissedLine(r));
        (r, _) = RingByName.Of(J("""{"id":"c","who":"abc","name":"Ana","state":"ringing"}"""))!.Value;
        Assert.Equal(("Ana is calling", "Cardinal call"), CallGroups.RingSays(r));
        Assert.Equal("Missed call from Ana", CallGroups.MissedLine(r));
    }

    [Fact]
    public void The_interface_carries_what_call_groups_send()
    {
        // join, reach and ring go as the spec numbers them (api 3).
        Assert.Contains(Interface.Request("call-answer")!.Args, f => f.Name == "join" && f.N == 4);
        Assert.Contains(Interface.Request("call-answer")!.Args, f => f.Name == "reach" && f.N == 3);
        Assert.Contains(Interface.Request("call-start")!.Args, f => f.Name == "ring" && f.N == 5);
        Assert.Contains(Interface.Request("group-create")!.Args, f => f.Name == "for_call" && f.N == 3);
        Assert.Contains(Interface.Request("group-set")!.Args, f => f.Name == "for_call" && f.N == 4);
        Assert.Contains(Interface.Record("call")!, f => f.Name == "joins" && f.N == 18);
        Assert.Contains(Interface.Record("offer")!, f => f.Name == "last_call" && f.N == 8);
        Assert.Contains(Interface.Record("call ended")!, f => f.Name == "at" && f.N == 6);
        var sent = Interface.Encode(Request.Make("call-start", ("group", Interface.Id("ff")),
            ("ring", new JsonArray(JsonValue.Create(Interface.Id("01"))))));
        Assert.NotEmpty(sent);
    }
}
