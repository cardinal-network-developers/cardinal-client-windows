using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

public class SuccessionTest
{
    private static Group G(string json) => GroupByName.From(JsonNode.Parse(json)!);

    private const string Choir = """
            {"group":"bb","name":"Choir","members":2,"was":"aa","ended":null,"held_back":2,"not_posted":1,
             "did_not_stand":["cc"],"did_not_stand_changes":[{"group":"cc","taken_out":["Dee"],"roles":[]}],
             "moved":{"by":"Ana","at":null,"taken_out":["Bo"],"roles":[{"name":"Cy","from":"member","to":"reader"}]}}
            """;

    [Fact]
    public void A_move_another_of_the_persons_devices_made_asks_for_their_OK()
    {
        var club = G("""
            {"group":"bb","name":"Garden club","members":3,"was":"aa","confirm":["aa"],
             "moved":{"by":"You","device":"phone","at":null,"taken_out":["Cy"],"roles":[]},
             "to_confirm":[{"group":"aa","to":"bb","by":"You","device":"phone","taken_out":["Cy"],"roles":[]}]}
            """);
        var note = Assert.Single(Succession.Notes(club, "owner"));
        Assert.Equal("Your phone removed Cy from Garden club. OK?", note.Words);
        Assert.Equal(NoteAct.Confirm, note.Act);
        Assert.Equal("OK", note.Button);
        // OK names the move shown, by the group it left.
        Assert.Equal([I("aa")], note.Moves);
        // And where it went, beside it (`to`).
        Assert.Equal([I("bb")], note.MovesTo);
        Assert.Equal(I("bb"), club.ToConfirm[0].To);
        // Every move awaiting the OK is shown, each with its device and what it changed.
        var two = G("""
            {"group":"bb","name":"Garden club","members":3,"confirm":["a1","a0"],
             "moved":{"by":"You","device":"tablet","taken_out":[],"roles":[]},
             "to_confirm":[
              {"group":"a1","to":"bb","by":"You","device":"tablet","taken_out":[],
               "roles":[{"name":"Bo","from":"member","to":"reader"},{"name":"Cy","from":"member","to":"admin"}]},
              {"group":"a0","to":"a1","by":"You","device":"phone","taken_out":["Di"],"roles":[]}]}
            """);
        var both = Assert.Single(Succession.Notes(two, "owner"));
        Assert.Equal("Your tablet made Bo a reader in Garden club and made Cy an admin. "
            + "Your phone removed Di from Garden club. OK?", both.Words);
        Assert.Equal([I("a1"), I("a0")], both.Moves);
        Assert.Equal([I("bb"), I("a1")], both.MovesTo);
        // A move that came after is another note: the one drawn names only its own.
        var later = G("""
            {"group":"bb","name":"Garden club","members":3,"confirm":["a1","a0"],
             "to_confirm":[
              {"group":"a1","to":"bb","by":"You","device":"tablet","taken_out":[],
               "roles":[{"name":"Bo","from":"member","to":"reader"},{"name":"Cy","from":"member","to":"admin"}]}]}
            """);
        Assert.NotEqual(both, Assert.Single(Succession.Notes(later, "owner")));
        // No device named: another of theirs.
        Assert.StartsWith("Another of your devices removed Cy from Garden club",
            Succession.ConfirmLine(G("""{"group":"bb","name":"Garden club","to_confirm":[{"group":"aa","taken_out":["Cy"]}]}""")));
        // Once confirmed, nothing to confirm: OK is seen, as before.
        var seen = G("""
            {"group":"bb","name":"Garden club","members":3,"confirm":[],"to_confirm":[],
             "moved":{"by":"You","device":"phone","taken_out":["Cy"],"roles":[]}}
            """);
        Assert.Equal(NoteAct.Seen, Assert.Single(Succession.Notes(seen, "owner")).Act);
        Assert.NotEqual(club, seen);
    }

    [Fact]
    public void A_group_says_how_it_moved_on_ended_or_holds_back()
    {
        var choir = G(Choir);
        Assert.True(choir.Open);
        Assert.Equal("2 people", choir.Header);
        var notes = Succession.Notes(choir, "member");
        Assert.Equal(
        [
            "Ana moved Choir on: Bo was taken out and Cy is now a reader. It carries on here with what it had.",
            "A change you made to who is in Choir did not take (Dee was taken out): another change was made at the same " +
            "time, and that one stands. Look at who is in it now, and make it again if you still want to.",
            "1 thing you wrote was not carried into Choir, and your role there no longer lets you send it again.",
            "2 things you wrote were not carried into Choir. Send them again, and everyone in it will see them.",
        ], notes.Select(n => n.Words));
        Assert.Equal([NoteAct.Seen, NoteAct.None, NoteAct.None, NoteAct.PostAgain], notes.Select(n => n.Act));
        Assert.Equal("Send again", notes[3].Button);
        Assert.Equal("OK, seen that it moved on", notes[0].ButtonName);
        // The same look twice is the same group.
        Assert.Equal(choir, G(Choir));

        var club = G("""
            {"group":"dd","name":"Club","members":3,"was":null,"ended":"you were left out of what took its place",
             "held_back":1,"not_posted":1,"moved":null,"did_not_stand":[]}
            """);
        Assert.False(club.Open);
        Assert.Equal("Ended", club.Header);
        Assert.Equal(["Club has ended: you were left out of what took its place. What was written here until then " +
                      "stays, to read. Nothing new can be written here."], Succession.Notes(club, "").Select(n => n.Words));

        // A successor this version cannot follow (D112): the service's
        // sentence, said once, and not as an ending; closed until updated.
        var newer = G("""{"group":"dd","name":"Family","members":3,"ended":"Update to follow Family","held_back":1}""");
        Assert.False(newer.Open);
        Assert.Equal("Update Cardinal to follow it", newer.Header);
        Assert.Equal(["Update to follow Family. Until then, what was written here stays, to read, and nothing new can " +
                      "be written here."], Succession.Notes(newer, "").Select(n => n.Words));
        var one = G("""{"group":"ee","name":"Band","members":3,"held_back":1,"not_posted":2}""");
        Assert.Equal(["2 things you wrote were not carried into Band, and your role there no longer lets you send them again.",
                      "1 thing you wrote was not carried into Band. Send it again, and everyone in it will see it."],
            Succession.Notes(one, "").Select(n => n.Words));

        // A service that says none of it says nothing; one with `was` and no
        // `moved` at all says only that it moved on, to anyone but its owner.
        Assert.Empty(Succession.Notes(G("""{"group":"ee","name":"Band","members":3}"""), "member"));
        var older = G("""{"group":"ff","name":"Band","members":3,"was":"ee"}""");
        Assert.Equal("Band moved on: its owner took someone out of it, or changed what someone may do there. It carries " +
                     "on here with what it had.", Assert.Single(Succession.Notes(older, "member")).Words);
        Assert.Empty(Succession.Notes(older, "owner"));
        // Seen, or a week on, the service says null: nothing.
        Assert.Empty(Succession.Notes(G("""{"group":"ff","name":"Band","members":3,"was":"ee","moved":null}"""), "member"));
        var mine = G("""{"group":"ff","name":"Band","members":3,"was":"ee","moved":{"by":"You","at":1795219200000,"taken_out":[],"roles":[{"name":"You","from":"member","to":"admin"}]}}""");
        Assert.Matches(@"^On \d+ \w+, you moved Band on: you are now an admin\. It carries on here with what it had\.$",
            Succession.MovedLine(mine));
        var two = G("""{"group":"ff","name":"Band","members":3,"did_not_stand":["a","b"]}""");
        Assert.StartsWith("2 changes you made to who is in Band did not take", Assert.Single(Succession.Notes(two, "")).Words);
        foreach (var n in notes.Concat(Succession.Notes(club, "")))
        {
            foreach (var word in new[] { "space", "succe", "key", "epoch", "identity" })
            {
                Assert.DoesNotContain(word, n.Words.ToLowerInvariant());
            }
        }
    }

    [Fact]
    public void A_group_open_under_its_old_id_is_found_under_its_new_one()
    {
        var list = new[] { G("""{"group":"bb","name":"C","was":"aa"}"""), G("""{"group":"cc","name":"D"}""") };
        Assert.Equal(I("bb"), Succession.MovedTo(list, I("aa")));
        Assert.Null(Succession.MovedTo(list, I("bb")));
        Assert.Null(Succession.MovedTo(list, I("zz")));
    }

    [Fact]
    public void Roles_offered_are_the_ones_this_person_may_give()
    {
        Assert.Equal(["reader", "member", "admin"], Succession.RolesOffered("owner", "member"));
        Assert.Equal(["reader", "member", "admin"], Succession.RolesOffered("owner", "admin"));
        Assert.Empty(Succession.RolesOffered("owner", "owner"));
        Assert.Empty(Succession.RolesOffered("owner", "taken out"));
        Assert.Equal(["member", "admin"], Succession.RolesOffered("admin", "reader"));
        Assert.Equal(["admin"], Succession.RolesOffered("admin", "member"));
        Assert.Empty(Succession.RolesOffered("admin", "admin"));
        Assert.Empty(Succession.RolesOffered("member", "reader"));
        Assert.Empty(Succession.RolesOffered("", "member"));
        Assert.True(Succession.MayTakeOut("owner", "admin", false));
        Assert.False(Succession.MayTakeOut("owner", "owner", true));
        Assert.False(Succession.MayTakeOut("owner", "member", true));
        Assert.False(Succession.MayTakeOut("admin", "member", false));
        Assert.Equal("You can read Choir, and not write in it.", Succession.ReaderLine("Choir"));
        Assert.Equal("Bo is now a reader in Choir.", Succession.RoleChangedLine("Bo", "reader", "Choir"));
        Assert.Equal("Bo is now an admin in Choir.", Succession.RoleChangedLine("Bo", "admin", "Choir"));
        Assert.Equal("Take Bo out of Choir?", Succession.TakeOutTitle("Bo", "Choir"));
        Assert.Equal("Choir carries on without Bo, for everyone else. Bo keeps what they already have from it, and will " +
                     "not see anything new. They are told the group ended for them. This replaces Choir for everyone, and a call " +
                     "under way in it ends.", Succession.TakeOutSays("Bo", "Choir"));
        Assert.Equal("Taken out: Bo, Cy", Succession.TakenOutOf(["Bo", "Cy"]));
    }

    [Fact]
    public void Members_taken_out_are_marked_and_offered_nothing()
    {
        var m = MemberByName.From(JsonNode.Parse("""{"name":"Bo","shown":"Bo","id":"01","you":false,"contact":true,"role":"taken out","taken_out":true,"left":false}""")!);
        Assert.True(m.TakenOut);
        Assert.False(m.Left);
        Assert.Equal("reader", G("""{"group":"a","name":"A","role":"reader"}""").Role);
        Assert.Equal("", m.RoleLabel);
        Assert.Equal("Reader", (m with { Role = "reader" }).RoleLabel);
        Assert.Equal("Take Bo out of the group", m.TakeOutName);
        Assert.Equal("Change the role of Bo", m.ChangeRoleName);
        Assert.Equal("Bo", m.ToString());
        Assert.Equal("Bo, Reader", (m with { Role = "reader" }).ToString());
    }
}
