using System.Globalization;
using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>One person this person talks to.</summary>
public sealed record Person(
    string Name,
    string Id,
    bool Trusted,
    bool Introductions,
    int Unread,
    string Preview,
    bool Connected = false,
    bool Relayed = false)
{
    public string Initial => Name.Length > 0 ? Name[..1].ToUpperInvariant() : "?";
    public string Standing => Trusted ? "Trusted" : "Through always-on devices only";

    /// <summary>How this device is in touch with them right now.</summary>
    public string Connection => (Connected, Relayed) switch
    {
        (false, _) => "Not connected right now",
        (true, true) => "Connected through an always-on device",
        (true, false) => "Connected directly",
    };

    public string Header => $"{Standing} · {Connection}";
    public bool HasUnread => Unread > 0;

    public static Person From(JsonNode c)
    {
        var last = c["last"];
        var preview = last == null
            ? "No messages yet"
            : (last["mine"]?.GetValue<bool>() == true ? "You: " : "") + last["text"]?.GetValue<string>();
        return new Person(
            c["name"]!.GetValue<string>(),
            c["id"]!.GetValue<string>(),
            c["trusted"]?.GetValue<bool>() ?? false,
            c["introductions"]?.GetValue<bool>() ?? true,
            c["unread"]?.GetValue<int>() ?? 0,
            preview,
            c["connected"]?.GetValue<bool>() ?? false,
            c["relayed"]?.GetValue<bool>() ?? false);
    }
}

/// <summary>One message, with the line under it worked out.</summary>
public sealed record Message(
    string Id,
    bool Mine,
    string Text,
    long? Time,
    string? State,
    string Line,
    string? ReplyTo = null,
    bool Edited = false,
    IReadOnlyList<Reactions>? Reactions = null,
    string? Quote = null,
    IReadOnlyList<Attached>? Attachments = null)
{
    public IReadOnlyList<Reactions> Shown => Reactions ?? [];

    public IReadOnlyList<Attached> Files => Attachments ?? [];

    public bool HasText => Text.Length > 0 || Files.Count == 0;

    public bool HasReactions => Shown.Count > 0;

    public static Message From(JsonNode m, string name, DateTime now)
    {
        var id = m["id"]!.GetValue<string>();
        var time = m["time"]?.GetValue<long>();
        var state = m["state"]?.GetValue<string>();
        var edited = m["edited"]?.GetValue<bool>() ?? false;
        var reactions = m["reactions"]?.AsArray().Select(r => new Reactions(
            r!["text"]!.GetValue<string>(),
            r["count"]?.GetValue<int>() ?? 1,
            r["mine"]?.GetValue<bool>() ?? false,
            id)).ToList() ?? [];
        var files = m["attachments"]?.AsArray().Select((a, i) => new Attached(
            a!["name"]!.GetValue<string>(),
            a["size"]?.GetValue<long>(),
            i,
            id,
            a["type"]?.GetValue<string>() ?? "")).ToList() ?? [];
        return new Message(
            id,
            m["mine"]?.GetValue<bool>() ?? false,
            m["text"]?.GetValue<string>() ?? "",
            time,
            state,
            Words.MessageLine(time, state, name, now, edited),
            m["reply_to"]?.GetValue<string>(),
            edited,
            reactions,
            null,
            files);
    }

    /// <summary>The same message, drawn the same: reactions by what they say.</summary>
    public bool Equals(Message? other) =>
        other is not null && Id == other.Id && Mine == other.Mine && Text == other.Text
        && Line == other.Line && ReplyTo == other.ReplyTo && Quote == other.Quote
        && Shown.SequenceEqual(other.Shown) && Files.SequenceEqual(other.Files);

    public override int GetHashCode() => HashCode.Combine(Id, Text, Line, Quote);
}

/// <summary>A file that came with a message.</summary>
public sealed record Attached(string Name, long? Size, int Index, string MessageId, string Kind = "", string? Picture = null)
{
    public string Line => Size is { } n ? $"{Name} · {Words.Size(n)}" : Name;

    /// <summary>A picture, which a conversation shows.</summary>
    public bool IsPicture => Kind.StartsWith("image/", StringComparison.Ordinal);
}

/// <summary>One reaction to a message, with how many gave it.</summary>
public sealed record Reactions(string Text, int Count, bool Mine, string MessageId)
{
    public string Label => Count > 1 ? $"{Text} {Count}" : Text;
}

public sealed record FileEntry(string Name, bool Folder, string Facts, bool Category = false, string? Who = null)
{
    /// <summary>What it is, at a glance.</summary>
    public string Icon => Category ? "👥" : Who != null ? "👤" : Folder ? "📁" : "📄";

    /// <summary>Something a file can be done with: not a folder of people, nor someone's.</summary>
    public bool Handled => !Category && Who == null;

    public static FileEntry From(JsonNode f, DateTime now)
    {
        var folder = f["folder"]?.GetValue<bool>() ?? false;
        var facts = new List<string>();
        if (!folder && f["size"] != null)
        {
            facts.Add(Words.Size(f["size"]!.GetValue<long>()));
        }
        if (!folder && f["time"] != null)
        {
            facts.Add(Words.When(f["time"]!.GetValue<long>(), now));
        }
        return new FileEntry(
            f["name"]!.GetValue<string>(),
            folder,
            string.Join(" · ", facts),
            f["category"]?.GetValue<bool>() ?? false,
            f["who"]?.GetValue<string>());
    }
}

/// <summary>What a folder of the Cardinal folder is, as the service says.</summary>
public sealed record Place(string Kind = "", string? Who = null, string? Name = null)
{
    public bool Shared => Kind == "shared";

    public bool Category => Kind == "category";

    public static Place From(JsonNode? p) => new(
        p?["kind"]?.GetValue<string>() ?? "",
        p?["who"]?.GetValue<string>(),
        p?["name"]?.GetValue<string>());

    /// <summary>The page's title, and the line under it.</summary>
    public (string Title, string Note) Heading(string path)
    {
        var last = path.Split('/').LastOrDefault(p => p.Length > 0);
        return (Kind, last) switch
        {
            (_, null) => ("Files", "Your Cardinal folder, the same on every device you own"),
            ("category", _) => (last, "A folder for each person you know, shared with them"),
            ("shared", _) => (last, $"Shared with {Name ?? last}: you both see what is here"),
            _ => (last, path),
        };
    }
}

public sealed record Device(string Name, string Note, string Seen)
{
    public static Device From(JsonNode d)
    {
        var self = d["this"]?.GetValue<bool>() ?? false;
        var power = d["power"]?.GetValue<string>();
        var note = self ? "This device"
            : power is "admin" or "root" ? "Manages your other devices"
            : "One of your devices";
        var online = self || (d["online"]?.GetValue<bool>() ?? false);
        return new Device(d["name"]?.GetValue<string>() ?? "?", note, online ? "Online" : "Offline");
    }
}

/// <summary>
/// The words a person sees, the same on every client. Nothing here says host,
/// key or session (experience.md).
/// </summary>
public static class Words
{
    public static string State(string state, string name) => state switch
    {
        "waiting" => $"Waiting for {name}",
        "read" => "Read",
        _ => "Sent",
    };

    public static string QrButton(bool showing) => showing ? "Hide QR code" : "Show QR code";

    /// <summary>A path in a folder.</summary>
    public static string Joined(string folder, string name) => folder.Length == 0 ? name : $"{folder}/{name}";

    /// <summary>What the call page says when this computer's sound goes wrong.</summary>
    public const string NoMicrophone = "Cardinal cannot use this computer's microphone, so they cannot hear you.";
    public const string NoSpeakers = "Cardinal cannot use this computer's speakers, so you cannot hear them.";
    public const string QuietMicrophone = "No sound is coming from your microphone. Check that it is on and not muted.";

    /// <summary>How long an invitation lasts, said under it.</summary>
    public const string InvitationLasts = "It works once, and stops working after 30 days.";

    /// <summary>The reactions a window offers.</summary>
    public static readonly string[] ReactionChoices = ["👍", "❤️", "😂", "😮", "😢", "🙏"];

    /// <summary>What a reply says of the message it answers.</summary>
    public static string ReplyingTo(Message? original, string name)
    {
        if (original == null)
        {
            return "Replying to a message that was deleted";
        }
        var who = original.Mine ? "you" : name;
        var text = original.Text.Length > 60 ? original.Text[..60] + "…" : original.Text;
        return $"Replying to {who}: {text}";
    }

    public static string MessageLine(long? time, string? state, string name, DateTime now, bool edited = false)
    {
        var parts = new List<string>();
        if (time != null)
        {
            parts.Add(When(time.Value, now));
        }
        if (edited)
        {
            parts.Add("Edited");
        }
        if (state != null)
        {
            parts.Add(State(state, name));
        }
        return string.Join(" · ", parts);
    }

    public static string When(long ms, DateTime now)
    {
        var then = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
        var culture = CultureInfo.CurrentCulture;
        var clock = then.ToString("t", culture);
        var days = (now.Date - then.Date).Days;
        return days switch
        {
            0 => clock,
            1 => $"Yesterday {clock}",
            >= 2 and <= 6 => $"{then.ToString("dddd", culture)} {clock}",
            _ => $"{then.ToString("MMM d", culture)} {clock}",
        };
    }

    public static string Size(long bytes)
    {
        if (bytes < 1000)
        {
            return $"{bytes} bytes";
        }
        string[] units = ["kB", "MB", "GB", "TB"];
        var v = bytes / 1000.0;
        var unit = 0;
        while (v >= 1000 && unit < units.Length - 1)
        {
            v /= 1000;
            unit += 1;
        }
        return string.Create(CultureInfo.InvariantCulture, $"{v:0.0} {units[unit]}");
    }

    public static string Sync(JsonNode status)
    {
        var files = status["progress"]?["files_pending"]?.GetValue<long>() ?? 0;
        if (files == 1)
        {
            return "Fetching 1 file";
        }
        if (files > 1)
        {
            return $"Fetching {files} files";
        }
        return status["pending_changes"]?.GetValue<bool>() == true ? "Saving your changes" : "Up to date";
    }

    public static string Copies(JsonNode status)
    {
        return (status["copies"]?["count"]?.GetValue<long>() ?? 0) switch
        {
            0 => "No copies of your files have been checked yet",
            1 => "Your files older than an hour are on one device",
            var n => $"Your files older than an hour are on {n} devices",
        };
    }

    public static string CallLine(string state, long seconds) => state switch
    {
        "calling" => "Ringing",
        "ringing" => "Is calling you",
        _ => $"{seconds / 60}:{seconds % 60:00}",
    };

    public static string CallsOff(string name) =>
        $"You reach {name} through always-on devices only, so calls are off. You can change that in About {name}.";
}
