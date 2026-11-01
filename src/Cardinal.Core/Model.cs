using System.Globalization;
using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>One person this person talks to.</summary>
public sealed record Person(string Name, string Id, bool Trusted, bool Introductions, int Unread, string Preview)
{
    public string Initial => Name.Length > 0 ? Name[..1].ToUpperInvariant() : "?";
    public string Standing => Trusted ? "Trusted" : "Through always-on devices only";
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
            preview);
    }
}

/// <summary>One message, with the line under it worked out.</summary>
public sealed record Message(string Id, bool Mine, string Text, long? Time, string? State, string Line)
{
    public static Message From(JsonNode m, string name, DateTime now)
    {
        var time = m["time"]?.GetValue<long>();
        var state = m["state"]?.GetValue<string>();
        return new Message(
            m["id"]!.GetValue<string>(),
            m["mine"]?.GetValue<bool>() ?? false,
            m["text"]?.GetValue<string>() ?? "",
            time,
            state,
            Words.MessageLine(time, state, name, now));
    }
}

public sealed record FileEntry(string Name, bool Folder, string Facts)
{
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
        return new FileEntry(f["name"]!.GetValue<string>(), folder, string.Join(" · ", facts));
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

    public static string MessageLine(long? time, string? state, string name, DateTime now)
    {
        var parts = new List<string>();
        if (time != null)
        {
            parts.Add(When(time.Value, now));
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
