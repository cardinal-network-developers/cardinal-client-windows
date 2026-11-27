using System.Text.Json.Nodes;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>One earlier or current version of a file, as `history` lists it.</summary>
public sealed record FileVersion(long Version, bool Current = false, string Device = "", long? Size = null,
    long? Time = null, bool Here = true, string? By = null)
{
    /// <summary>A version, as `history` lists it, typed.</summary>
    public static FileVersion From(Records.Version v) =>
        new(v.Version_ ?? 0, v.Current ?? false, v.Device, v.Size, v.Time, v.Here ?? true, v.By);

    public static FileVersion From(JsonNode v) => new(
        v["version"]?.GetValue<long>() ?? 0,
        v["current"]?.GetValue<bool>() ?? false,
        v["device"]?.GetValue<string>() ?? "",
        v["size"]?.GetValue<long>(),
        v["time"]?.GetValue<long>(),
        v["here"]?.GetValue<bool>() ?? true,
        v["by"]?.GetValue<string>());
}

/// <summary>Something deleted from a folder, as `deleted` lists it.</summary>
public sealed record DeletedFile(Id Id, string Name, bool Folder = false, long? Time = null, string? By = null,
    bool Mine = false, long? Size = null)
{
    /// <summary>Something deleted, as `deleted` lists it, typed.</summary>
    public static DeletedFile From(Records.DeletedFile d) =>
        new(new Id(d.Id), d.Name, d.Folder, d.Time, d.By, d.Mine ?? false, d.Size);

    public static DeletedFile From(JsonNode d) => new(
        Interface.IdIn(d["id"]?.GetValue<string>() ?? ""),
        d["name"]?.GetValue<string>() ?? "",
        d["folder"]?.GetValue<bool>() ?? false,
        d["time"]?.GetValue<long>(),
        d["by"]?.GetValue<string>(),
        d["mine"]?.GetValue<bool>() ?? false,
        d["size"]?.GetValue<long>());
}

/// <summary>
/// The words of a file's versions and of what was deleted from a folder, the
/// same as the GTK window's: Versions… on every file, in the person's own
/// files and in People and Groups; Recently deleted in a folder's More menu.
/// Someone, or a device, known only by an id is never shown by it.
/// </summary>
public static class FileHistory
{
    /// <summary>A device's or a person's name, unless it is only the start of an id.</summary>
    public static string? Named(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }
        var idLike = name.Length >= 8 && name.All(Uri.IsHexDigit);
        return idLike ? null : name;
    }

    /// <summary>A version's title: when, and "Now" on the one there now.</summary>
    public static string VersionTitle(FileVersion v, DateTime now)
    {
        var when = v.Time is { } t ? Words.When(t, now) : "";
        return (v.Current, when.Length == 0) switch
        {
            (true, true) => "Now",
            (true, false) => $"{when} · Now",
            (false, true) => $"Version {v.Version}",
            (false, false) => when,
        };
    }

    /// <summary>
    /// Under it: who wrote it, where that was someone else, or else on which
    /// of the person's devices, and how large.
    /// </summary>
    public static string VersionLine(FileVersion v)
    {
        var by = v.By != null
            ? Named(v.By) is { } who ? $"By {who}" : "By someone else"
            : Named(v.Device) is { } device ? $"From {device}" : "From one of your devices";
        return v.Size is { } n ? $"{by} · {Words.Size(n)}" : by;
    }

    /// <summary>The versions as shown: the newest first.</summary>
    public static List<FileVersion> Shown(IEnumerable<FileVersion> versions) =>
        versions.OrderByDescending(v => v.Version).ToList();

    /// <summary>Whether Versions… is offered: a file, in the person's own files or in a folder shared with someone or a group.</summary>
    public static bool OffersVersions(FileEntry e, Place place) => !e.Folder && !e.Category && !place.Category;

    /// <summary>Whether Recently deleted is offered: in any folder but People and Groups themselves.</summary>
    public static bool OffersDeleted(Place place) => !place.Category;

    /// <summary>Under its name in Recently deleted: when, by whom, and how large.</summary>
    public static string DeletedLine(DeletedFile d, DateTime now)
    {
        var when = d.Time is { } t ? Words.When(t, now) : "";
        var by = (d.Mine, Named(d.By)) switch
        {
            (true, { } device) => $"by you, on {device}",
            (true, null) => "by you",
            (false, { } who) => $"by {who}",
            (false, null) => "by someone else",
        };
        var first = when.Length > 0 ? $"Deleted {when} {by}" : $"Deleted {by}";
        return d.Folder ? $"{first} · Folder" : d.Size is { } n ? $"{first} · {Words.Size(n)}" : first;
    }

    /// <summary>
    /// Whether `undelete` must be told which of `name` to bring back: more
    /// than one of that name was deleted from the folder.
    /// </summary>
    public static bool NeedsId(IEnumerable<DeletedFile> listed, string name) => listed.Count(d => d.Name == name) > 1;

    /// <summary>
    /// What a restore of something deleted says: where it is now, where that
    /// is not the name it had, because another of its name is there (D90).
    /// </summary>
    public static string UndeletedNote(string name, string? nowAt)
    {
        var shown = (nowAt ?? "").Split('/').Last();
        return shown.Length == 0 || shown == name ? $"Restored {name}" : $"Restored as {shown}";
    }

    /// <summary>The heading's line in Recently deleted: which folder.</summary>
    public static string DeletedFrom(string path) =>
        path.Split('/').LastOrDefault(p => p.Length > 0) is { } f ? $"What was deleted from {f}" : "What was deleted from your files";

    /// <summary>
    /// Where an earlier version of a file is kept to be opened, without
    /// bringing it back: under its own name, in a folder of its own for
    /// each version of each file, so that it is never another file, nor
    /// another version of this one.
    /// </summary>
    public static string VersionFile(string kept, string path, long version, string name)
    {
        // The path's hash names its folder: a path can be longer than a name may be.
        var h = 0xcbf29ce484222325UL;
        foreach (var b in System.Text.Encoding.UTF8.GetBytes(path))
        {
            h = (h ^ b) * 0x100000001b3UL;
        }
        var own = System.IO.Path.GetFileName(name.Replace('\\', '/').Split('/').Last());
        return System.IO.Path.Combine(kept, $"version-{h:x16}-{version}", own.Length > 0 ? own : "file");
    }
}
