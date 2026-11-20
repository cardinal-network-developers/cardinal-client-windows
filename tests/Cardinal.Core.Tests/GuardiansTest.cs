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
    public void Your_guardians_are_said()
    {
        Assert.Equal(Guardians.None, Guardians.Line(JsonNode.Parse("""{"guardians":0}""")));
        Assert.False(Guardians.Chosen(JsonNode.Parse("""{"guardians":0}""")));
        Assert.Equal("Bo, Cy and Di: any 2 of them can give you back who you are, after 7 days.",
            Guardians.Line(JsonNode.Parse("""{"guardians":3,"threshold":2,"delay":604800,"names":["Bo","Cy","Di"]}""")));
        Assert.Equal("Bo and Cy, all of them, can give you back who you are, after 3 days.",
            Guardians.Line(JsonNode.Parse("""{"guardians":2,"threshold":2,"delay":259200,"names":["Bo","Cy"]}""")));
        Assert.Equal("1 guardians can give you back who you are, after 1 day.",
            Guardians.Line(JsonNode.Parse("""{"guardians":1,"threshold":1,"delay":86400,"names":[]}""")));
    }

    [Fact]
    public void A_recovery_of_yours_can_be_objected_to_once()
    {
        var mine = Guardians.Mine(JsonNode.Parse("""
            {"guardians":3,"recoveries":[
              {"fingerprint":"ABCDE-FGHIJ","endorsed":1,"in_effect":false,"objected":false},
              {"fingerprint":"KLMNO-PQRST","endorsed":2,"in_effect":false,"objected":true},
              {"fingerprint":"UVWXY-Z2345","endorsed":3,"in_effect":true,"objected":false}]}
            """));
        Assert.Equal(2, mine.Count);
        Assert.Equal("ABCDE-FGHIJ", mine[0].Fingerprint);
        Assert.True(mine[0].CanObject);
        Assert.False(mine[1].CanObject);
        Assert.StartsWith("Someone is recovering who you are (ABCDE-FGHIJ): 1 of your guardians", mine[0].Line);
    }

    [Fact]
    public void People_you_guard_and_what_you_can_do()
    {
        var reply = JsonNode.Parse("""
            {"now_ms": 1000000, "guarding": [{"name":"Ana","guardians":3,"threshold":2,"delay":86400,"recoveries":[
              {"fingerprint":"A","endorsed":0,"endorsed_by_me":false,"confirmed_by_me":false,"pending":false,"in_effect":false},
              {"fingerprint":"B","endorsed":2,"endorsed_by_me":true,"confirmed_by_me":false,"pending":true,"confirm_from_ms":1060000,"in_effect":false},
              {"fingerprint":"C","endorsed":2,"endorsed_by_me":true,"confirmed_by_me":false,"pending":true,"confirm_from_ms":900000,"in_effect":false},
              {"fingerprint":"D","endorsed":1,"endorsed_by_me":true,"confirmed_by_me":false,"pending":false,"in_effect":false},
              {"fingerprint":"E","endorsed":2,"endorsed_by_me":true,"confirmed_by_me":true,"pending":true,"in_effect":false},
              {"fingerprint":"F","endorsed":2,"endorsed_by_me":true,"confirmed_by_me":true,"pending":false,"in_effect":true}]}]}
            """);
        var g = Assert.Single(Guardians.Guarding(reply));
        Assert.Equal("Ana: one of 3 guardians, any 2 after 1 day", g.Line);
        Assert.Equal(5, g.Recoveries.Count);
        Assert.Equal(("Agree", "guarding-endorse"), (g.Recoveries[0].Action, g.Recoveries[0].Command));
        Assert.EndsWith("Agree only if they told you this code themselves, face to face or by voice.", g.Recoveries[0].Line);
        Assert.Null(g.Recoveries[1].Action);
        Assert.EndsWith("You agreed. You can confirm it in 1 minute.", g.Recoveries[1].Line);
        Assert.Equal(("Confirm", "guarding-confirm"), (g.Recoveries[2].Action, g.Recoveries[2].Command));
        Assert.Null(g.Recoveries[3].Action);
        Assert.EndsWith("waiting for more of their guardians.", g.Recoveries[3].Line);
        Assert.Null(g.Recoveries[4].Action);
        Assert.StartsWith("Ana is recovering on a new device (2 of 2 guardians agreed). You have confirmed it.", g.Recoveries[4].Line);
        // The same look twice is the same page.
        Assert.Equal(g, Assert.Single(Guardians.Guarding(reply)));
        Assert.Empty(Guardians.Guarding(JsonNode.Parse("{}")));
    }

    [Fact]
    public void Choosing_asks_for_more_than_half()
    {
        Assert.Equal(1, Guardians.Least(1));
        Assert.Equal(2, Guardians.Least(2));
        Assert.Equal(2, Guardians.Least(3));
        Assert.Equal(3, Guardians.Least(4));
        var r = Guardians.Set(["Bo", "Cy"], 2, 7, "  one two  ");
        Assert.Equal("""{"cmd":"guardians-set","who":["Bo","Cy"],"threshold":2,"delay":604800,"words":"one two"}""",
            r.ToJsonString());
        Assert.Equal("ABCDE-FGHIJ", Guardians.Code(" abcde-fghij "));
    }
}

public class GuardiansSaidTest
{
    [Fact]
    public void A_screen_reader_hears_the_line()
    {
        var g = new Guarded("Ana", "Ana: one of 2 guardians", []);
        Assert.Equal("Ana: one of 2 guardians", g.ToString());
        Assert.Equal("x", new MyRecovery("F", "x", true).ToString());
        Assert.Equal("y", new GuardedRecovery("Ana", "y", null, null).ToString());
    }
}
