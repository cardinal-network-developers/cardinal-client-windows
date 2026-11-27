using System.Text.Json.Nodes;
using static Cardinal.Core.Guardians;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// What one space costs on this device (`space-usage`, D85): the bytes of
/// what is current, of what only history keeps, and of its log, as the
/// service counts what this device holds.
/// </summary>
public sealed record SpaceUsage(Id Space, string Name, long Live, long History, long Log, bool Full, string Retention, long? Days)
{
    /// <summary>One space's figures, as `space-usage` gives them, typed.</summary>
    public static SpaceUsage From(Records.SpaceUsage u) => new(new Id(u.Space), Friendly(u.Name), u.LiveBytes, u.HistoryBytes,
        u.LogBytes, u.Full, u.Retention, u.HistoryDays);

    public static SpaceUsage From(JsonNode? u) => new(
        Interface.IdIn(Str(u?["space"])),
        Friendly(StrOrNull(u?["name"])),
        Long(u?["live_bytes"]), Long(u?["history_bytes"]), Long(u?["log_bytes"]),
        True(u?["full"]), Str(u?["retention"]), Maybe(u?["history_days"]));

    /// <summary>
    /// The service's name of a space, as a person reads it: a chat's is the
    /// name they see; the service's own words for this person's account and
    /// files ("account", "files") are said plainly.
    /// </summary>
    public static string Friendly(string? name) => name switch
    {
        null or "" => "A space",
        "account" => "Your contacts and settings",
        "files" => "Your files",
        _ => name,
    };

    /// <summary>"Files 12 MB, history 3 MB, log 40 KB".</summary>
    public string Line => $"Files {Words.Size(Live)}, history {Words.Size(History)}, log {Words.Size(Log)}";

    /// <summary>How long this device keeps the space's history, as the service says.</summary>
    public string Keeps => Retention switch
    {
        "history-days" when Days is { } d => $"History kept for {HistoryCost.Days(d)}",
        "history" => "All history kept",
        "full" => "No history kept",
        "on-demand" => "Kept on demand: history is not kept",
        _ => "",
    };

    /// <summary>Only what this device holds is counted unless it keeps the space in full.</summary>
    public string Holds => Full ? "" : "Counted for what this device holds of it.";

    public override string ToString() => $"{Name}: {Line}";
}

/// <summary>
/// History and what it costs, on the Settings page: each space's figures,
/// how long history is kept, and Empty now, for this device.
/// </summary>
public static class HistoryCost
{
    /// <summary>
    /// What this app offers to keep history for, the first suggested: a
    /// convention of this app's, not the service's.
    /// </summary>
    public const long Suggested = 30;

    public const string Why =
        "Old versions of files, and what was deleted, stay for a while so that they can be restored. After that " +
        "they are dropped from this device. A chat can keep its own period; everything else keeps this device's.";

    /// <summary>What the period is set for: this device's, for everything not set otherwise.</summary>
    public const string EverySpace = "Everything";

    /// <summary>Storage, where no chat keeps anything here yet.</summary>
    public const string NoChats = "No chat keeps anything on this device yet.";

    /// <summary>
    /// What each chat costs, by the name this person sees, and the rest
    /// (their contacts and settings, files, and anything not a chat) for
    /// Technical details.
    /// </summary>
    public static (List<SpaceUsage> Chats, List<SpaceUsage> Others) ByChat(IEnumerable<SpaceUsage> all, IEnumerable<string> chats)
    {
        var names = chats.ToHashSet();
        var list = all.ToList();
        return (list.Where(u => names.Contains(u.Name)).ToList(), list.Where(u => !names.Contains(u.Name)).ToList());
    }

    public const string EmptyHow =
        "Empty now drops every old version this device keeps, at once. It cannot be undone. Your other devices and " +
        "the people you share with keep their own copies.";

    /// <summary>The window reaches only this device's service, so Empty now says where it reaches.</summary>
    public const string EmptyAll = "Empty now, on this device";

    public const string EmptyOne = "Empty now";

    /// <summary>Asked before Empty now: "Empty all history on this device now? It cannot be undone."</summary>
    public static string Asked(string? space) => space == null
        ? "Empty all history on this device now? It cannot be undone."
        : $"Empty the history of {space} on this device now? It cannot be undone.";

    public const string YesEmpty = "Yes, empty it";

    public static string Days(long n) => n == 1 ? "1 day" : $"{n} days";

    /// <summary>What `keep-old` takes for the person's choice: a number of days, or forever.</summary>
    public static string? Keep(string typed)
    {
        var t = typed.Trim().ToLowerInvariant();
        if (t is "forever" or "always" or "all")
        {
            return "forever";
        }
        return long.TryParse(t, out var n) && n >= 0 ? $"{n}" : null;
    }

    /// <summary>"History is kept for 30 days on this device.", or of one space, "All history of Files is kept on this device."</summary>
    public static string Kept(string? period, string? space)
    {
        var of = space == null ? "" : $" of {space}";
        return period == null ? $"All history{of} is kept on this device." : $"History{of} is kept for {period} on this device.";
    }

    /// <summary>"Dropped 3 old versions (12 MB) on this device."</summary>
    public static string Emptied(JsonNode? r, string? space) => Emptied(Long(r?["objects"]), Long(r?["bytes"]), space);

    /// <summary>The same, of `history-empty`'s answer, typed.</summary>
    public static string Emptied(Records.HistoryEmptyReply r, string? space) => Emptied(r.Objects, r.Bytes, space);

    private static string Emptied(long n, long bytes, string? space)
    {
        var where = space == null ? "on this device" : $"from {space} on this device";
        return n == 0
            ? $"Nothing to drop {where}."
            : $"Dropped {Words.Size(bytes)} of history {where}.";
    }

    /// <summary>The figures for every space, following the pages the service gives them in.</summary>
    /// <summary>The same, of `space-usage`'s pages, typed.</summary>
    public static List<SpaceUsage> All(IEnumerable<Records.SpaceUsageReply> pages) =>
        pages.SelectMany(p => p.Spaces).Select(SpaceUsage.From).Where(u => u.Space.Length > 0).ToList();

    public static List<SpaceUsage> All(IEnumerable<JsonNode?> pages) =>
        pages.SelectMany(p => Each(p?["spaces"])).Select(SpaceUsage.From).Where(u => u.Space.Length > 0).ToList();
}
