using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>Kept group changes after a recovery (D84), and what history costs (D85).</summary>
public class KeptAndHistoryTest
{
    private static readonly string Old = new('a', 64);
    private static readonly string New = new('b', 64);

    [Fact]
    public void A_change_kept_after_a_recovery_is_listed_with_what_undo_does()
    {
        var v = JsonNode.Parse($$"""
            {"under_way": false, "kept_changes": [
              {"group": "{{Old}}", "to": "{{New}}", "name": "Garden club", "by": "You", "device": "phone",
               "at": 1762156800000, "taken_out": ["Cy"], "roles": [], "handed_to": null, "can_undo": true,
               "undo": "Undo moves Garden club on again: it adds back Cy.", "undone": null},
              {"group": "{{Old}}", "to": "{{New}}", "name": "Choir", "by": "You", "device": null,
               "taken_out": [], "roles": [{"name": "Bo", "from": "admin", "to": "member"}], "handed_to": "Bo",
               "can_undo": false,
               "undo": "Undo cannot take Choir back: it was handed on to Bo, who holds it now. Only they can hand it back."},
              {"name": "No id"}]}
            """);
        var kept = RecoveryByName.Kept(v);
        Assert.Equal(2, kept.Count);
        var club = kept[0];
        Assert.StartsWith("Your phone moved Garden club on: Cy was taken out, on ", club.What);
        Assert.Equal("Undo moves Garden club on again: it adds back Cy.", club.Undo);
        Assert.True(club.Undoable);
        Assert.Equal("", club.UndoneLine);
        // A group handed on: said plainly, and no Undo.
        var choir = kept[1];
        Assert.Equal("Another of your old devices moved Choir on: Bo is now a member.", choir.What);
        Assert.False(choir.Undoable);
        Assert.Contains("Only they can hand it back.", choir.Undo);
        // Undone: listed until dismissed, with no Undo again.
        var undone = RecoveryByName.Kept(JsonNode.Parse($$"""
            {"kept_changes": [{"to": "{{New}}", "name": "Garden club", "can_undo": true, "undo": "u", "undone": "cc"}]}
            """)).Single();
        Assert.False(undone.Undoable);
        Assert.Equal("Undone: Garden club moved on again.", undone.UndoneLine);
        // A service with no recovery, or one before D84: nothing.
        Assert.Empty(RecoveryByName.Kept((JsonNode?)null));
        Assert.Empty(RecoveryByName.Kept(JsonNode.Parse("""{"under_way": false}""")));
    }

    [Fact]
    public void Undo_and_dismiss_name_the_changes_by_the_group_each_moved_to()
    {
        var k = RecoveryByName.Kept(JsonNode.Parse($$"""{"kept_changes": [{"to": "{{New}}", "name": "G", "can_undo": true}]}""")).Single();
        Assert.Equal($"{{0: 173, 1: h'{New}'}}", Value.Decode(Interface.Encode(RecoveryByName.UndoKept(k))).Render());
        Assert.Equal($"{{0: 174, 1: [h'{New}']}}", Value.Decode(Interface.Encode(RecoveryByName.KeptSeen([k]))).Render());
        // `recover` gives them as field 20.
        var recover = Interface.Request("recover")!;
        var reply = Interface.Decode(recover, new Value.Record().With(0, 0).With(20, new Value.List([
            new Value.Record().With(3, Value.Of(true)).With(7, "G").With(10, Convert.FromHexString(New)).With(11, "u"),
        ])).Encode());
        Assert.Equal(I(New), RecoveryByName.Kept(reply).Single().To);
        // Confirming a move names where it went too (`to`, field 3).
        var confirm = Request.Make("group-confirm-move", ("group", Interface.Id(New)), ("moves", new JsonArray(Old)),
            ("to", new JsonArray(New)));
        Assert.Equal($"{{0: 85, 1: h'{New}', 2: [h'{Old}'], 3: [h'{New}']}}",
            Value.Decode(Interface.Encode(confirm)).Render());
    }

    [Fact]
    public void Each_space_says_what_it_costs_here()
    {
        var page = JsonNode.Parse($$"""
            {"spaces": [
              {"space": "{{Old}}", "name": "Files", "live_bytes": 12000000, "history_bytes": 3000000, "log_bytes": 40000,
               "full": true, "retention": "history-days", "history_days": 30},
              {"space": "{{New}}", "name": "", "live_bytes": 0, "history_bytes": 0, "log_bytes": 900,
               "full": false, "retention": "on-demand"}],
             "more": false}
            """);
        var all = HistoryCostByName.All([page]);
        Assert.Equal(2, all.Count);
        Assert.Equal("Files 12.0 MB, history 3.0 MB, log 40.0 kB", all[0].Line);
        Assert.Equal("History kept for 30 days", all[0].Keeps);
        Assert.Equal("", all[0].Holds);
        Assert.Equal("A space", all[1].Name);
        Assert.Equal("Counted for what this device holds of it.", all[1].Holds);
        Assert.Equal("All history kept", SpaceUsageByName.From(JsonNode.Parse("""{"retention": "history"}""")).Keeps);
        Assert.Equal("No history kept", SpaceUsageByName.From(JsonNode.Parse("""{"retention": "full"}""")).Keeps);
        // Paged as the tables say, and decoded by name.
        Assert.Equal(Paging.After, Interface.Request("space-usage")!.Paging);
        var reply = Interface.Decode(Interface.Request("space-usage")!, new Value.Record().With(0, 0).With(2, new Value.List([
            new Value.Record().With(4, 5).With(2, 6).With(5, 7).With(6, "Files").With(7, "full").With(8, Convert.FromHexString(Old)),
        ])).Encode());
        Assert.Equal("Files 5 bytes, history 6 bytes, log 7 bytes", HistoryCostByName.All([reply]).Single().Line);
    }

    [Fact]
    public void History_is_kept_for_days_or_forever_and_emptied_here()
    {
        Assert.Equal("30", HistoryCost.Keep(" 30 "));
        Assert.Equal("0", HistoryCost.Keep("0"));
        Assert.Equal("forever", HistoryCost.Keep("Forever"));
        Assert.Null(HistoryCost.Keep("a month"));
        Assert.Null(HistoryCost.Keep("-3"));
        Assert.Equal("{0: 138, 1: \"30\"}", Value.Decode(Interface.Encode(Request.Make("keep-old", ("keep", "30")))).Render());
        // For one space, in place of this device's period (D85).
        Assert.Equal($"{{0: 138, 1: \"forever\", 2: h'{Old}'}}",
            Value.Decode(Interface.Encode(Request.Make("keep-old", ("keep", "forever"), ("space", Interface.Id(Old))))).Render());
        Assert.Equal("History is kept for 30 days on this device.", HistoryCost.Kept("30 days", null));
        Assert.Equal("All history is kept on this device.", HistoryCost.Kept(null, null));
        Assert.Equal("All history of Conversations is kept on this device.", HistoryCost.Kept(null, "Conversations"));
        Assert.Equal("History of Files is kept for 7 days on this device.", HistoryCost.Kept("7 days", "Files"));
        // Empty now: one space, or every space where none is given.
        Assert.Equal($"{{0: 141, 1: h'{Old}'}}",
            Value.Decode(Interface.Encode(Request.Make("history-empty", ("space", Interface.Id(Old))))).Render());
        Assert.Equal("{0: 141}", Value.Decode(Interface.Encode(Request.Make("history-empty"))).Render());
        Assert.Equal("Dropped 2.0 MB of history from Files on this device.",
            HistoryCostByName.Emptied(JsonNode.Parse("""{"objects": 4, "bytes": 2000000, "left": 0}"""), "Files"));
        Assert.Equal("Nothing to drop on this device.", HistoryCostByName.Emptied(JsonNode.Parse("""{"objects": 0}"""), null));
        // It cannot be undone, so it is asked first.
        Assert.Equal("Empty all history on this device now? It cannot be undone.", HistoryCost.Asked(null));
        Assert.Equal("Empty the history of Files on this device now? It cannot be undone.", HistoryCost.Asked("Files"));
        // The window reaches only its own service: it says so.
        Assert.Equal("Empty now, on this device", HistoryCost.EmptyAll);
    }
}
