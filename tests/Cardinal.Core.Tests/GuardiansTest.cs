using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

public class GuardiansTest
{
    [Theory]
    [InlineData(0, "1 second")]
    [InlineData(45, "45 seconds")]
    [InlineData(60, "1 minute")]
    [InlineData(61, "2 minutes")]
    [InlineData(3600, "1 hour")]
    [InlineData(86_400, "1 day")]
    [InlineData(90_000, "25 hours")]
    [InlineData(7 * 86_400, "7 days")]
    [InlineData(200_000, "3 days")]
    public void Waits_are_said_in_words(long secs, string words) => Assert.Equal(words, Guardians.Wait(secs));

    [Fact]
    public void Names_are_listed()
    {
        Assert.Equal("", Guardians.AndList([]));
        Assert.Equal("Bo", Guardians.AndList(["Bo"]));
        Assert.Equal("Bo and Cy", Guardians.AndList(["Bo", "Cy"]));
        Assert.Equal("Bo, Cy and Di", Guardians.AndList(["Bo", "Cy", "Di"]));
    }

    [Fact]
    public void Your_guardians_are_said_with_the_services_wait()
    {
        var none = JsonNode.Parse("""{"guardians":0}""");
        Assert.Equal(Guardians.None, GuardiansByName.Line(none));
        Assert.Equal("Choose guardians…", GuardiansByName.ChooseButton(none));
        var three = JsonNode.Parse("""{"guardians":3,"threshold":2,"delay":604800,"delay_text":"7 days","names":["Bo","Cy","Di"]}""");
        Assert.Equal("Bo, Cy and Di: any 2 of them can give you back who you are, after 7 days.", GuardiansByName.Line(three));
        Assert.Equal("Change guardians…", GuardiansByName.ChooseButton(three));
        Assert.Equal("Bo and Cy, all of them, can give you back who you are, after 4 seconds.",
            GuardiansByName.Line(JsonNode.Parse("""{"guardians":2,"threshold":2,"delay_text":"4 seconds","names":["Bo","Cy"]}""")));
        Assert.Equal("1 guardians can give you back who you are, after 1 day.",
            GuardiansByName.Line(JsonNode.Parse("""{"guardians":1,"threshold":1,"delay_text":"1 day","names":[]}""")));
    }

    [Fact]
    public void Who_was_asked_and_who_is_ready_is_said()
    {
        Assert.Equal("", GuardiansByName.Ready(JsonNode.Parse("{}")));
        var mine = JsonNode.Parse("""{"guardians":1,"names":["Ed"],"asked":["Di"],"ready":["Bo","Cy"]}""");
        Assert.Equal("Accepted, and can be chosen: Bo and Cy. Asked, with no answer yet: Di.", GuardiansByName.Ready(mine));
        Assert.Equal("accepted", GuardiansByName.ChooseNote("Bo", mine));
        Assert.Equal("asked, no answer yet", GuardiansByName.ChooseNote("Di", mine));
        Assert.Equal("your guardian now: kept, they accept again", GuardiansByName.ChooseNote("Ed", mine));
        Assert.Equal("not asked yet", GuardiansByName.ChooseNote("Flo", mine));
        Assert.Equal("Accepted", GuardiansByName.AskState("Bo", mine));
        Assert.Equal("Asked", GuardiansByName.AskState("Di", mine));
        Assert.Equal("Ask", GuardiansByName.AskState("Flo", mine));
    }

    [Fact]
    public void Choosing_the_first_asks_the_words_and_a_change_does_not()
    {
        var first = GuardiansByName.ChoosingAs(JsonNode.Parse("""{"guardians":0}"""));
        Assert.Equal(("Choose guardians", true, "Choose them"), (first.Heading, first.AsksWords, first.Button));
        var change = GuardiansByName.ChoosingAs(JsonNode.Parse("""{"guardians":2,"delay_text":"3 days"}"""));
        Assert.Equal(("Change guardians", false, "Ask them to confirm"), (change.Heading, change.AsksWords, change.Button));
        Assert.Contains("Your guardians now confirm the change, after 3 days;", change.Why);
        Assert.Equal("""{"cmd":"guardians-set","who":["Bo","Di"],"threshold":2,"delay":259200}""",
            GuardiansByName.Set(["Bo", "Di"], 2, 3, null).ToJsonString());
        Assert.Equal("Your guardians are asked to confirm the change.", GuardiansByName.SetSaid(JsonNode.Parse("""{"pending":true}""")));
        Assert.Equal("Your guardians are chosen.", GuardiansByName.SetSaid(JsonNode.Parse("""{"pending":false}""")));
    }

    [Fact]
    public void A_change_of_yours_is_shown_from_the_service_with_It_is_not_me()
    {
        var mine = JsonNode.Parse("""
            {"guardians":2,"changes":[
              {"fingerprint":"wealth above drive initial couple","names":["Bo","Di"],"threshold":2,"confirmed":1,"needed":2,
               "waits_until_ms":1090000,"objected":false},
              {"fingerprint":"able baby cable dad each","names":["Cy"],"threshold":1,"confirmed":0,"needed":2,
               "waits_until_ms":900000,"objected":true}]}
            """);
        var changes = GuardiansByName.Changes(mine, 1_000_000);
        Assert.Equal(2, changes.Count);
        Assert.Equal("A change of your guardians to Bo and Di, any 2 of them, waits for your guardians: 1 of the 2 needed " +
                     "confirmed. They can confirm it in about 2 minutes. Until then your guardians stay as they are.",
            changes[0].Line);
        Assert.True(changes[0].CanObject);
        Assert.Equal("wealth above drive initial couple", changes[0].Fingerprint);
        Assert.Contains("They can confirm it now.", changes[1].Line);
        Assert.False(changes[1].CanObject);
        Assert.Equal(Guardians.YouObjected, changes[1].Objected);
    }

    [Fact]
    public void A_recovery_of_yours_can_be_objected_to_once()
    {
        var mine = GuardiansByName.Mine(JsonNode.Parse("""
            {"guardians":3,"frozen":false,"recoveries":[
              {"fingerprint":"one two three four five","endorsed":1,"confirmed":0,"in_effect":false,"objected":false},
              {"fingerprint":"six seven eight nine ten","endorsed":2,"confirmed":1,"in_effect":false,"objected":true},
              {"fingerprint":"able baby cable dad each","endorsed":3,"in_effect":true,"objected":false}]}
            """));
        Assert.Equal(3, mine.Count);
        Assert.True(mine[0].CanObject);
        Assert.True(mine[0].Warning);
        Assert.Equal("Someone asked your guardians to recover who you are, on a new device that shows “one two three four " +
                     "five”: 1 of them agreed, 0 confirmed. If it is not you, say so here, and tell your guardians.",
            mine[0].Line);
        Assert.False(mine[1].CanObject);
        Assert.Equal(Guardians.YouObjected, mine[1].Objected);
        Assert.False(mine[2].CanObject);
        Assert.False(mine[2].Warning);
        Assert.Equal("Your guardians gave you back who you are, on the new device that showed “able baby cable dad each”.",
            mine[2].Line);
        Assert.True(GuardiansByName.IsFrozen(JsonNode.Parse("""{"frozen":true}""")));
    }

    [Fact]
    public void Requests_and_those_accepted_are_shown_to_the_guardian()
    {
        var theirs = JsonNode.Parse("""{"asked":["Ana"],"accepted":["Bo"],"named_in_change":["Cy"],"guarding":[]}""");
        var asked = Assert.Single(GuardiansByName.Asked(theirs));
        Assert.Equal("Accept guarding Ana", asked.AcceptName);
        Assert.StartsWith("Ana asked you to be their guardian.", asked.Line);
        Assert.Equal(asked.Line, asked.ToString());
        Assert.Equal(
        [
            "You accepted guarding Bo. They have not chosen you yet.",
            "You accepted guarding Cy, and they named you in a change of their guardians, which waits for their " +
            "guardians now to confirm it.",
        ], GuardiansByName.Accepted(theirs));
        // Listed in both, by a service that does, it is said once.
        Assert.Single(GuardiansByName.Accepted(JsonNode.Parse("""{"accepted":["Cy"],"named_in_change":["Cy"]}""")));
    }

    [Fact]
    public void Who_no_longer_needs_the_guardian_is_said_in_the_services_words()
    {
        var theirs = JsonNode.Parse("""
            {"guarding": [], "no_longer_needed": [
              {"at_ms": 5, "id": "0a", "name": "Ana", "text": "Ana no longer needs you as a guardian"},
              {"at_ms": 6, "id": "0b", "name": "Bo"}, {"at_ms": 7, "id": "0c"}]}
            """);
        Assert.Equal([
            "Ana no longer needs you as a guardian",
            "Bo no longer needs you as a guardian",
            "Someone no longer needs you as a guardian",
        ], GuardiansByName.NoLongerNeeded(theirs));
        Assert.Empty(GuardiansByName.NoLongerNeeded(JsonNode.Parse("""{"guarding": []}""")));
    }

    private static readonly JsonNode Reply = JsonNode.Parse("""
        {"now_ms": 1000000, "guarding": [{"name":"Ana","guardians":3,"threshold":2,"delay_text":"1 day",
          "account_copy":true,"warning":"Another recovery of Ana's waits.","never":["old old old old old"],
          "recoveries":[
            {"fingerprint":"a a a a a","endorsed":0,"endorsed_by_me":false,"confirmed_by_me":false,"pending":false,
             "in_effect":false,"caution":"Be sure."}],
          "changes":[
            {"guardians":2,"threshold":2,"delay_text":"3 days","confirmed":0,"confirmed_by_me":false,"in_effect":false,
             "confirm_from_ms":1030000,"fingerprint":"c c c c c","caution":"Ask them."},
            {"guardians":2,"threshold":2,"delay_text":"3 days","confirmed":1,"confirmed_by_me":false,"in_effect":false,
             "confirm_from_ms":900000,"objected":true,"fingerprint":"d d d d d"},
            {"guardians":2,"threshold":2,"delay_text":"3 days","confirmed":2,"confirmed_by_me":true,"in_effect":true}]}]}
        """)!;

    [Fact]
    public void Someone_you_guard_is_shown_with_their_copy_warning_never_and_changes()
    {
        var g = Assert.Single(GuardiansByName.Guarding(Reply));
        Assert.Equal("Ana: one of 3 guardians, any 2 of them after 1 day.", g.Line);
        Assert.Equal("A recovery invitation for Ana", g.InviteName);
        Assert.Equal("You hold a sealed copy of Ana's account, which you cannot read, to give back if they recover.", g.Copy);
        Assert.Equal("Another recovery of Ana's waits.", g.Warning);
        Assert.Equal(["You said never to confirm the recovery “old old old old old”."], g.Never);
        var r = Assert.Single(g.Recoveries);
        Assert.Equal("The new device shows “a a a a a”.", r.Shows);
        Assert.Equal(Heed.Endorse, r.Action);
        Assert.Equal("Agree…", r.Button);
        Assert.Equal("Be sure.", r.Caution);
        Assert.True(r.CanNever);
        Assert.EndsWith("Agree only once Ana has read you, themselves, the five words their new device shows.", r.State);
        // The change in effect is not shown; one waits, one can be confirmed.
        Assert.Equal(2, g.Changes.Count);
        Assert.Equal("Ana asked to change their guardians: 2 guardians, any 2 of them after 3 days. You can confirm it in " +
                     "30 seconds, after checking with Ana that they asked.", g.Changes[0].Line);
        Assert.False(g.Changes[0].CanConfirm);
        Assert.Equal("c c c c c", g.Changes[0].Fingerprint);
        Assert.True(g.Changes[1].CanConfirm);
        Assert.EndsWith("Confirm it once Ana tells you they asked for it.", g.Changes[1].Line);
        Assert.Equal("One of Ana's own devices objected, so the wait is twice as long.", g.Changes[1].Objected);
        Assert.Equal("Confirm the change…", g.Changes[1].Button);
        // The next wait to end, from the service's own clock.
        Assert.Equal(30_000, GuardiansByName.NextWait(Reply));
        // The same look twice is the same page.
        Assert.Equal(g, Assert.Single(GuardiansByName.Guarding(Reply)));
        Assert.Empty(GuardiansByName.Guarding(JsonNode.Parse("{}")));
    }

    [Fact]
    public void A_recovery_of_someone_you_guard_offers_what_you_may_do_now()
    {
        var reply = JsonNode.Parse("""
            {"now_ms": 1000000, "guarding": [{"name":"Ana","guardians":3,"threshold":2,"delay_text":"1 day","recoveries":[
              {"fingerprint":"b","endorsed":2,"endorsed_by_me":true,"pending":true,"confirm_from_ms":1060000},
              {"fingerprint":"c","endorsed":2,"endorsed_by_me":true,"pending":true,"confirm_from_ms":900000,"objected":true},
              {"fingerprint":"d","endorsed":1,"endorsed_by_me":true,"pending":false},
              {"fingerprint":"e","endorsed":2,"confirmed":1,"endorsed_by_me":true,"confirmed_by_me":true,"pending":true},
              {"fingerprint":"f","in_effect":true},
              {"fingerprint":"g","keeps_keys":true}]}]}
            """);
        var r = Assert.Single(GuardiansByName.Guarding(reply)).Recoveries;
        Assert.Null(r[0].Action);
        Assert.Equal("Ana is recovering on a new device, and enough of their guardians agreed. You can confirm in 1 minute, " +
                     "after checking with Ana again.", r[0].State);
        Assert.Equal(Heed.Confirm, r[1].Action);
        Assert.Equal("Confirm…", r[1].Button);
        Assert.Equal("One of Ana's own devices said it is not them, so the wait is twice as long.", r[1].Objected);
        Assert.Null(r[2].Action);
        Assert.Equal("Ana is recovering on a new device. You agreed; 1 of the 2 needed have.", r[2].State);
        Assert.Null(r[3].Action);
        Assert.Equal("Ana is recovering on a new device. You confirmed; 1 of the 2 needed have.", r[3].State);
        Assert.Equal("Ana is back, on their new device.", r[4].State);
        Assert.False(r[4].CanNever);
        Assert.Equal("Ana is back, on their new device.", r[4].ToString());
        Assert.Null(r[5].Action);
        Assert.True(r[5].CanNever);
        Assert.StartsWith("Someone asked to recover Ana keeping some of their old devices.", r[5].State);
    }

    [Fact]
    public void The_warning_goes_on_only_once_understood_and_with_five_words()
    {
        Assert.Equal(5, Guardians.TypedWords("wealth above drive initial couple"));
        Assert.Equal(5, Guardians.TypedWords("WEALTH-above_drive, initial.couple "));
        Assert.Equal(4, Guardians.TypedWords("wealth above drive initial"));
        Assert.False(Guardians.CanGo(Heed.Endorse, false, "a b c d e"));
        Assert.False(Guardians.CanGo(Heed.Endorse, true, "a b c d"));
        Assert.True(Guardians.CanGo(Heed.Confirm, true, "a b c d e"));
        Assert.True(Guardians.CanGo(Heed.Change, true, ""));
        Assert.False(Guardians.CanGo(Heed.Change, false, ""));
        Assert.Equal("Agree", Heed.Endorse.Go());
        Assert.Equal("Confirm the change", Heed.Change.Go());
        Assert.Equal("Agree to Ana's recovery", Heed.Endorse.Title("Ana"));
        Assert.Equal("Confirm Ana's recovery", Heed.Confirm.Title("Ana"));
        Assert.Equal("Confirm Ana's change of guardians", Heed.Change.Title("Ana"));
        Assert.Equal("You confirmed Ana's change of guardians.", Heed.Change.Done("Ana"));
        Assert.Equal("""{"cmd":"guarding-endorse","who":"Ana","fingerprint":"a b c d e","understood":true}""",
            GuardiansByName.Heeded(Heed.Endorse, "Ana", true, " a b c d e ", null).ToJsonString());
        Assert.Equal("""{"cmd":"guarding-confirm","who":"Ana","fingerprint":"a b c d e","understood":true}""",
            GuardiansByName.Heeded(Heed.Confirm, "Ana", true, "a b c d e", null).ToJsonString());
        Assert.Equal("""{"cmd":"guarding-confirm-change","who":"Ana","understood":true,"fingerprint":"c c c c c"}""",
            GuardiansByName.Heeded(Heed.Change, "Ana", true, "", "c c c c c").ToJsonString());
        Assert.Equal("""{"cmd":"guarding-confirm-change","who":"Ana","understood":false}""",
            GuardiansByName.Heeded(Heed.Change, "Ana", false, "", null).ToJsonString());
    }

    [Fact]
    public void Choosing_asks_for_more_than_half()
    {
        Assert.Equal(1, Guardians.Least(1));
        Assert.Equal(2, Guardians.Least(2));
        Assert.Equal(2, Guardians.Least(3));
        Assert.Equal(3, Guardians.Least(4));
        var r = GuardiansByName.Set(["Bo", "Cy"], 2, 7, "  one two  ");
        Assert.Equal("""{"cmd":"guardians-set","who":["Bo","Cy"],"threshold":2,"delay":604800,"words":"one two"}""",
            r.ToJsonString());
    }

    [Fact]
    public void Someone_recovered_is_said_under_their_name_in_the_services_words()
    {
        var said = "was recovered by guardians they chose on 2026-11-21, after 7 days. If in doubt, check with them in person.";
        Assert.Equal($"Ana {said}", GuardiansByName.Recovered("Ana", JsonNode.Parse($$"""{"recovered":"{{said}}"}""")));
        Assert.Equal("", GuardiansByName.Recovered("Ana", JsonNode.Parse("""{"recovered":null}""")));
        Assert.Equal("", GuardiansByName.Recovered("Ana", null));
    }

    [Fact]
    public void A_recovery_gives_the_day_its_guardians_were_chosen_by_or_warns_they_were_new()
    {
        // 14 March 2026, midday UTC: the same day wherever the test runs.
        var seen = new DateTimeOffset(2026, 3, 14, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        var chosen = JsonNode.Parse($$"""
            {"recovered":"was recovered by guardians they had chosen by 2026-03-14, after 7 days. If in doubt, check with them in person.",
             "recovered_seen":{{seen}},"recovered_new_guardians":false,"recovered_delay":604800}
            """);
        Assert.Equal("Ana was recovered by guardians they had chosen by 14 March 2026, after 7 days. "
            + "If in doubt, check with them in person.", GuardiansByName.Recovered("Ana", chosen));
        var fresh = JsonNode.Parse("""
            {"recovered":"was recovered by guardians, after 5 days. These guardians were new to this device when the recovery came. Check with Ana another way.",
             "recovered_seen":null,"recovered_new_guardians":true,"recovered_delay":172800}
            """);
        Assert.Equal("Ana was recovered by guardians, after 2 days. These guardians were new to this device when the "
            + "recovery came. Check with Ana another way.", GuardiansByName.Recovered("Ana", fresh));
        // The wait is its own field, not the text's: without it, none is given.
        Assert.Equal("Ana was recovered by guardians. These guardians were new to this device when the recovery came. "
            + "Check with Ana another way.", GuardiansByName.Recovered("Ana", JsonNode.Parse(
                """{"recovered":"was recovered by guardians, after 2 days.","recovered_new_guardians":true}""")));
    }
}

public class RecoveryTest
{
    [Fact]
    public void How_far_a_recovery_has_come_is_a_line_a_step()
    {
        var none = RecoveryByName.Steps(JsonNode.Parse("""{"under_way":true,"guardians":0,"threshold":0}"""));
        Assert.Equal(6, none.Count);
        Assert.All(none, s => Assert.False(s.Done));
        Assert.Equal("No guardian is in touch yet. Their device may be away; it can take a moment.", none[0].Words);
        Assert.Equal("Waiting for a guardian's device to propose your recovery.", none[1].Words);
        Assert.Equal("Agreed: 0.", none[2].Words);
        Assert.Equal("In effect once enough of them confirm.", none[4].Words);
        Assert.Equal("○", none[0].Mark);

        var v = JsonNode.Parse("""
            {"under_way":true,"fingerprint":"a b c d e","guardians":2,"asked":true,"endorsed":2,"confirmed":2,
             "threshold":2,"in_effect":true,"held":1,"lost_devices":[{"key":"0123456789abcdef","name":null}]}
            """);
        var steps = RecoveryByName.Steps(v);
        Assert.All(steps, s => Assert.True(s.Done));
        Assert.Equal(
        [
            "2 guardians are in touch.",
            "Asked: a guardian's device proposed your recovery.",
            "Agreed: 2 of the 2 needed.",
            "Confirmed, after the wait: 2 of the 2 needed.",
            "In effect: you are you again, once you finish.",
            "Your guardians gave back what they hold of yours, your account among it.",
        ], steps.Select(s => s.Words));
        Assert.Equal("Done: 2 guardians are in touch.", steps[0].ToString());
        Assert.Equal("✓", steps[0].Mark);
        Assert.True(RecoveryByName.Finishing(v));
        Assert.True(RecoveryByName.AsksWhenLost(v));
        Assert.True(RecoveryByName.Held(v));
        var bare = JsonNode.Parse("""{"in_effect":true,"held":0,"lost_devices":[]}""");
        Assert.False(RecoveryByName.AsksWhenLost(bare));
        Assert.False(RecoveryByName.Held(bare));
        Assert.Equal("1 guardian is in touch.", RecoveryByName.Steps(JsonNode.Parse("""{"guardians":1}"""))[0].Words);
    }

    [Fact]
    public void When_the_devices_were_lost_is_the_start_of_the_hour_or_day()
    {
        var now = new DateTimeOffset(2026, 11, 21, 15, 30, 0, TimeSpan.FromHours(-6));
        Assert.Null(Recovery.LostAt(0, now));
        Assert.Equal(now.AddHours(-1).ToUnixTimeMilliseconds(), Recovery.LostAt(1, now));
        Assert.Equal(new DateTimeOffset(2026, 11, 21, 0, 0, 0, now.Offset).ToUnixTimeMilliseconds(), Recovery.LostAt(2, now));
        Assert.Equal(new DateTimeOffset(2026, 11, 20, 0, 0, 0, now.Offset).ToUnixTimeMilliseconds(), Recovery.LostAt(3, now));
        Assert.Equal(new DateTimeOffset(2026, 11, 14, 0, 0, 0, now.Offset).ToUnixTimeMilliseconds(), Recovery.LostAt(4, now));
        Assert.Equal(5, Recovery.LostWhen.Length);
        Assert.Equal("""{"cmd":"recover-finish","lost_at":1000}""", RecoveryByName.Finish(1000, false).ToJsonString());
        Assert.Equal("""{"cmd":"recover-finish","without_account":true}""", RecoveryByName.Finish(null, true).ToJsonString());
    }

    [Fact]
    public void The_new_words_and_the_devices_to_pair_again()
    {
        var v = JsonNode.Parse("""
            {"words":"one two three","pair_again":[{"key":"0123456789abcdef","name":"Ana's laptop"},{"key":"fedcba9876543210","name":null}],
             "lost_devices":[{"key":"0123456789abcdef","name":"Ana's laptop","set_aside":3},{"key":"fedcba9876543210","name":null,"set_aside":0},
                             {"key":"1111222233334444","name":null,"set_aside":1}]}
            """);
        Assert.Equal(["1. one", "2. two", "3. three"], RecoveryByName.NewWords(v));
        var pair = RecoveryByName.ToPairAgain(v);
        Assert.Equal(new PairAgain("Ana's laptop", "0123456789abcdef"), pair[0]);
        Assert.Equal("A device whose name is not remembered", pair[1].Name);
        Assert.Equal(
        [
            "3 things written with Ana's laptop are set aside, not kept, since they may not be yours.",
            "1 things written with the device 1111222233334444 are set aside, not kept, since they may not be yours.",
        ], RecoveryByName.SetAside(v));
    }
}

public class GuardiansSaidTest
{
    [Fact]
    public void A_screen_reader_hears_the_line()
    {
        var g = new Guarded("Ana", "Ana: one of 2 guardians", null, [], null, [], []);
        Assert.Equal("Ana: one of 2 guardians", g.ToString());
        Assert.Equal("x", new MyRecovery("F", "x", true, null, true).ToString());
        Assert.Equal("Shows. State.", new GuardedRecovery("Ana", "f", "Shows.", "State.", null, null, null, true).ToString());
        Assert.Equal("c", new GuardedChange("Ana", null, "c", null, false, null).ToString());
        Assert.Equal("Ana's laptop, 0123", new PairAgain("Ana's laptop", "0123").ToString());
    }
}
