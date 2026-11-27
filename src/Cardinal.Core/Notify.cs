using System.Text.Json;
using System.Text.Json.Nodes;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

// What the desktop is told of new messages and calls, decided apart from any
// toolkit so that it can be tested: which conversations to notify of, with
// which words, and which notifications to take away. The rules are the
// Android app's and the GTK window's, so a person's phone and computers tell
// of the same things.

/// <summary>One message, as a notification shows it.</summary>
public sealed record Said(string Id, bool Mine, string Text, long? Time, string? From)
{
    /// <summary>A message as `messages` lists it, typed: with no words it says what came with it instead.</summary>
    public static Said Of(Records.Message m)
    {
        var text = m.Text;
        var files = m.Attachments;
        if (text.Trim().Length == 0 && files.Count > 0)
        {
            var first = files[0];
            text = first.Type.StartsWith("image/", StringComparison.Ordinal) ? "Sent a picture" : first.Name;
            if (files.Count > 1)
            {
                text = $"{text} and {files.Count - 1} more";
            }
        }
        return new Said(Interface.Hex(m.Id), m.Mine, text, m.Time, m.Mine ? null : m.From);
    }

    /// <summary>A message with no words says what came with it instead.</summary>
    public static Said Of(JsonNode m)
    {
        var mine = m["mine"]?.GetValue<bool>() ?? false;
        var text = m["text"]?.GetValue<string>() ?? "";
        var files = m["attachments"]?.AsArray() ?? [];
        if (text.Trim().Length == 0 && files.Count > 0)
        {
            var first = files[0]!;
            text = (first["type"]?.GetValue<string>() ?? "").StartsWith("image/", StringComparison.Ordinal)
                ? "Sent a picture"
                : first["name"]?.GetValue<string>() ?? "A file";
            if (files.Count > 1)
            {
                text = $"{text} and {files.Count - 1} more";
            }
        }
        return new Said(
            m["id"]!.GetValue<string>(),
            mine,
            text,
            m["time"]?.GetValue<long>(),
            mine ? null : m["from"]?.GetValue<string>());
    }
}

/// <summary>
/// One conversation, as the list of people has it: `Seen` changes whenever
/// something in it does, so a conversation the same as last time is not
/// asked for its messages again.
/// </summary>
public sealed record Telling(string Id, string Name, bool Group, int Unread, string Seen)
{
    /// <summary>Its id here: `who:` and the person's, or `group:` and the group's.</summary>
    public static string IdOf(Talk t) => $"{t.Key}:{t.Id}";

    public static Telling Of(Talk t) =>
        new(IdOf(t), t.Name, t.IsGroup, t.Unread, $"{t.Unread}|{t.Time}|{t.Preview}");
}

/// <summary>What a notification says: who, and what; `Key` to tell whether it would change.</summary>
public sealed record Shown(string Title, string Body, string Key);

public enum NoticeKind { Withdraw, Leave, Show }

/// <summary>What to do with a conversation's notification: show `Shown`, with a sound where `Alert`.</summary>
public sealed record Notice(NoticeKind Kind, Shown? Shown = null, bool Alert = false)
{
    public static readonly Notice Withdraw = new(NoticeKind.Withdraw);
    public static readonly Notice Leave = new(NoticeKind.Leave);
}

/// <summary>What to do, and which messages count as told of after.</summary>
public sealed record Decision(Notice Notice, IReadOnlySet<string> Told);

/// <summary>A call, as the service says it, as far as ringing goes.</summary>
public sealed record Ring(string Id, string Conversation, string Name, bool Group = false, string? Caller = null)
{
    /// <summary>From the service's `call`, with its state; nothing where there is no call.</summary>
    public static (Ring Ring, string State)? Of(JsonNode? call)
    {
        var state = call?["state"]?.GetValue<string>();
        if (call == null || state == null)
        {
            return null;
        }
        var group = call["group"]?.GetValue<string>();
        var conversation = group != null ? $"group:{group}" : $"who:{call["who"]?.GetValue<string>()}";
        // In a group, who rang, where the service says (never this person).
        return (new Ring(call["id"]?.GetValue<string>() ?? "", conversation,
            call["name"]?.GetValue<string>() ?? "Someone", group != null, CallGroups.Caller(call)), state);
    }

    /// <summary>
    /// The same, of a typed `call`, by <paramref name="name"/>: the call's own
    /// name, or the group's as it is shown (a group made for a call is named
    /// by its people).
    /// </summary>
    public static (Ring Ring, string State)? Of(Records.Call? call, string? name)
    {
        if (call == null)
        {
            return null;
        }
        var conversation = call.Group is { } g ? $"group:{Interface.Hex(g)}" : $"who:{Interface.Hex(call.Who)}";
        return (new Ring(Interface.Hex(call.Id), conversation, name ?? call.Name, call.Group != null, CallGroups.Caller(call)),
            call.State);
    }
}

public static class Notify
{
    /// <summary>
    /// The messages not yet read, as the service counts them: the last
    /// `unread` from others, since it moves a read marker.
    /// </summary>
    public static List<Said> UnreadOf(IReadOnlyList<Said> messages, int unread)
    {
        var theirs = messages.Where(m => !m.Mine).ToList();
        var n = Math.Min(unread, theirs.Count);
        return theirs.Skip(theirs.Count - n).ToList();
    }

    /// <summary>
    /// A conversation's notification shows the newest message not yet read:
    /// who wrote it (in a group, "Sam in Walk"), and what it says.
    /// </summary>
    public static Shown? ShownOf(Telling talk, IReadOnlyList<Said> waiting)
    {
        if (waiting.Count == 0)
        {
            return null;
        }
        var last = waiting[^1];
        var title = (last.From, talk.Group) switch
        {
            ({ Length: > 0 } from, true) => $"{from} in {talk.Name}",
            (_, true) => $"Someone in {talk.Name}",
            _ => talk.Name,
        };
        var body = waiting.Count > 1 ? $"{last.Text}\n{waiting.Count} new messages" : last.Text;
        return new Shown(title, body, $"{last.Id}|{title}|{body}");
    }

    /// <summary>
    /// Decides for one conversation. A message is told of once: `told` holds
    /// the unread ones already told of, kept across restarts. Never told of:
    /// this person's own, from any of their devices; anything in the
    /// conversation open in the window while it is in front (`open`); and
    /// what was there before the window started telling (`priming`, or older
    /// than `primedAt`: messages that come in as a new device catches up).
    /// `showing` is what its notification shows now, where there is one.
    /// </summary>
    public static Decision Decide(Telling talk, IReadOnlyList<Said> messages, IReadOnlySet<string> told,
        long primedAt, bool open, bool priming, string? showing)
    {
        var waiting = UnreadOf(messages, talk.Unread);
        if (waiting.Count == 0)
        {
            return new Decision(Notice.Withdraw, new HashSet<string>());
        }
        // Whatever happens now, every unread message has been told of, shown
        // in the open conversation, or was there before.
        var nowTold = waiting.Select(m => m.Id).ToHashSet();
        if (open)
        {
            return new Decision(Notice.Withdraw, nowTold);
        }
        var fresh = waiting.Any(m => !told.Contains(m.Id) && (m.Time ?? long.MaxValue) >= primedAt);
        var s = ShownOf(talk, waiting);
        var notice = s switch
        {
            _ when priming => Notice.Leave,
            not null when fresh => new Notice(NoticeKind.Show, s, true),
            // Read on another device in part: what is shown follows, quietly.
            not null when showing != null && showing != s.Key => new Notice(NoticeKind.Show, s, false),
            _ => Notice.Leave,
        };
        return new Decision(notice, nowTold);
    }

    public static string RingingLine(string name) => $"{name} is calling";

    public static string MissedCallLine(string name) => $"Missed call from {name}";

    /// <summary>What a copy from another device is told of as: where, and the start of it.</summary>
    public static (string Title, string Body) ClipTold(string from, string text)
    {
        var lines = text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var first = lines.FirstOrDefault() ?? "";
        var preview = first.Length > 80 ? first[..80] : first;
        if (first.Length > 80 || lines.Count > 1)
        {
            preview += "…";
        }
        return ($"Copied on {from}", preview);
    }

    /// <summary>
    /// Whether a copy is to be told of: one made on another device, as the
    /// service says (`clip`, from 0.1.18), and not told of already.
    /// </summary>
    public static (string From, string Text)? ClipIsNews(JsonNode? clip, (string, string)? told) =>
        ClipIsNews(clip?["text"]?.GetValue<string>(), clip?["from"]?.GetValue<string>(), clip?["here"]?.GetValue<bool>(), told);

    /// <summary>The same, of `clip`'s answer, typed.</summary>
    public static (string From, string Text)? ClipIsNews(Records.ClipReply? clip, (string, string)? told) =>
        ClipIsNews(clip?.Text, clip?.From, clip?.Here, told);

    private static (string From, string Text)? ClipIsNews(string? text, string? from, bool? here, (string, string)? told)
    {
        if (text == null || from == null || here != false)
        {
            return null;
        }
        return told == (from, text) ? null : (from, text);
    }

    /// <summary>
    /// A call that rang here and then ended, or gave way to another, without
    /// being answered here, was missed, unless it was declined here, or the
    /// service says how it ended (`ended`) and that was not missed: answered
    /// or declined on another of the person's devices. (A service before
    /// 0.1.18 does not say.) Given the call that was ringing and the call now:
    /// the call ringing now, and the one missed, if any.
    /// </summary>
    public static (Ring? Ringing, Ring? Missed) MissedOrNot(Ring? rang, (Ring Ring, string State)? now,
        string? declined, JsonNode? ended) =>
        MissedOrNot(rang, now, declined, ended?["id"]?.GetValue<string>(), ended?["how"]?.GetValue<string>());

    /// <summary>The same, with how the call ended, typed.</summary>
    public static (Ring? Ringing, Ring? Missed) MissedOrNotOf(Ring? rang, (Ring Ring, string State)? now,
        string? declined, Records.CallEnded? ended) =>
        MissedOrNot(rang, now, declined, ended is { } e ? Interface.Hex(e.Id) : null, ended?.How);

    private static (Ring? Ringing, Ring? Missed) MissedOrNot(Ring? rang, (Ring Ring, string State)? now,
        string? declined, string? endedId, string? endedHow)
    {
        if (now is { State: "ringing" } r)
        {
            return (r.Ring, null);
        }
        if (rang == null)
        {
            return (null, null);
        }
        var answered = now is { State: "live" } l && l.Ring.Id == rang.Id;
        var how = endedId == rang.Id ? endedHow : null;
        var notMissed = how != null && how != "missed";
        if (answered || notMissed || declined == rang.Id)
        {
            return (null, null);
        }
        return (null, rang);
    }
}

/// <summary>
/// What is kept of telling, across restarts: when each identity started being
/// told of things, and the unread messages already told of in each conversation.
/// </summary>
public sealed class Told
{
    public Dictionary<string, long> Primed { get; set; } = [];
    public Dictionary<string, HashSet<string>> Of { get; set; } = [];

    public static string Key(string identity, string conversation) => $"{identity}:{conversation}";

    public static Told Read(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<Told>(text) ?? new Told();
        }
        catch (JsonException)
        {
            return new Told();
        }
    }

    public string Write() => JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
}

/// <summary>What shows notifications: Windows' toasts, or a test's list.</summary>
public interface IToasts
{
    /// <summary>A conversation's notification, replacing any it had; with a sound where `alert`.</summary>
    void Show(string conversation, Shown shown, bool alert);

    /// <summary>Takes away a conversation's notifications: its messages', and a missed call's.</summary>
    void Withdraw(string conversation);

    /// <summary>A call ringing, until <see cref="StopRinging"/>.</summary>
    void Ringing(Ring ring);

    void StopRinging();

    void Missed(Ring ring);

    /// <summary>A copy made on another of the person's devices, with Copy here.</summary>
    void Copied(string title, string body);

    /// <summary>Takes away every notification of this program's.</summary>
    void Clear();
}

/// <summary>
/// New messages and calls, told of as any messaging app does: one
/// notification for each conversation, which a new message replaces, and one
/// for a call ringing. It asks the service what each conversation holds, and
/// tells `toasts`.
/// </summary>
public sealed class Notices(ServiceLink service, IToasts toasts, string keptAt)
{
    private readonly Dictionary<string, string> seen = [];
    private readonly Dictionary<string, string> showing = [];
    private readonly HashSet<string> missed = [];
    private Told told = File.Exists(keptAt) ? Told.Read(File.ReadAllText(keptAt)) : new Told();
    private string? identity;
    private Ring? rang;
    private string? ringing;

    private (string, string)? clipTold;

    /// <summary>A copy made on another of the person's devices: told of once.</summary>
    public void Clip(Records.ClipReply? clip)
    {
        if (Notify.ClipIsNews(clip, clipTold) is { } news)
        {
            var (title, body) = Notify.ClipTold(news.From, news.Text);
            toasts.Copied(title, body);
            clipTold = news;
        }
    }

    /// <summary>
    /// How a conversation's messages are told of on this device: "on",
    /// "quiet" (shown, with no sound or banner) or "off" (not shown). On
    /// where nothing says otherwise.
    /// </summary>
    public Func<string, string>? Mode { get; set; }

    /// <summary>A call this person declined here, which is then not missed.</summary>
    public string? Declined { get; set; }

    /// <summary>The service went away: what it said may no longer hold.</summary>
    public void Forget()
    {
        identity = null;
        seen.Clear();
    }

    /// <summary>
    /// Takes away what is said of a conversation: it was read, or is on the
    /// screen now. Notifications outlive the window that showed them, so
    /// this goes to the toasts whether or not this one showed any.
    /// </summary>
    public void Withdraw(string conversation)
    {
        showing.Remove(conversation);
        missed.Remove(conversation);
        toasts.Withdraw(conversation);
    }

    /// <summary>
    /// Looks at each conversation, and tells of what is new. A conversation
    /// the same as last time is not asked again. `me` is whose service it is;
    /// `open`, the conversation in front, if any.
    /// </summary>
    public async Task LookAsync(string me, IReadOnlyList<Talk> list, string? open)
    {
        if (identity != me)
        {
            identity = me;
            seen.Clear();
        }
        var priming = !told.Primed.TryGetValue(me, out var primedAt);
        if (priming)
        {
            primedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            // Set up anew, or started again: what was told of before is of
            // conversations this one does not have, and leads nowhere.
            toasts.Clear();
        }
        var changed = priming;
        foreach (var talk in list)
        {
            var t = Telling.Of(talk);
            var here = open == t.Id;
            var now = $"{t.Seen}|{here}";
            if (seen.TryGetValue(t.Id, out var was) && was == now)
            {
                continue;
            }
            List<Said> messages = [];
            if (t.Unread > 0)
            {
                try
                {
                    var reply = await service.AskAsync(talk is Group
                        ? new Asks.Messages(group: Interface.IdOf(talk.Id))
                        : new Asks.Messages(who: Interface.IdOf(talk.Id)));
                    messages = reply.Messages.Select(Said.Of).ToList();
                }
                catch (ServiceError)
                {
                    continue;
                }
            }
            var key = Told.Key(me, t.Id);
            var before = told.Of.GetValueOrDefault(key) ?? [];
            var d = Notify.Decide(t, messages, before, primedAt, here, priming, showing.GetValueOrDefault(t.Id));
            switch (d.Notice.Kind)
            {
                case NoticeKind.Withdraw:
                    Withdraw(t.Id);
                    break;
                case NoticeKind.Show when Mode?.Invoke(t.Id) == "off":
                    break;
                case NoticeKind.Show:
                    toasts.Show(t.Id, d.Notice.Shown!, d.Notice.Alert && Mode?.Invoke(t.Id) != "quiet");
                    showing[t.Id] = d.Notice.Shown!.Key;
                    break;
            }
            if (here)
            {
                Withdraw(t.Id);
            }
            if (!d.Told.SetEquals(before))
            {
                changed = true;
                if (d.Told.Count == 0)
                {
                    told.Of.Remove(key);
                }
                else
                {
                    told.Of[key] = [.. d.Told];
                }
            }
            seen[t.Id] = now;
        }
        // A conversation no longer listed, such as a group left, says nothing more.
        var listed = list.Select(Telling.IdOf).ToHashSet();
        foreach (var gone in showing.Keys.Where(k => !listed.Contains(k)).ToList())
        {
            Withdraw(gone);
        }
        if (priming)
        {
            told.Primed[me] = primedAt;
        }
        if (changed)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(keptAt)!);
            File.WriteAllText(keptAt, told.Write());
        }
    }

    /// <summary>
    /// The call under way, as the service says it (its `call` reply): rings
    /// while it rings, and tells of one missed. `open` is the conversation in front.
    /// </summary>
    public void Call(JsonNode? reply, string? open)
    {
        var now = Ring.Of(reply?["call"]);
        Called(now, Notify.MissedOrNot(rang, now, Declined, reply?["ended"]), open);
    }

    /// <summary>
    /// The same, of a typed `call` reply, with the call's name as the window
    /// shows it (<paramref name="name"/>; the call's own where null).
    /// </summary>
    public void Call(Records.CallReply? reply, string? name, string? open)
    {
        var now = Ring.Of(reply?.Call, name);
        Called(now, Notify.MissedOrNotOf(rang, now, Declined, reply?.Ended), open);
    }

    private void Called((Ring Ring, string State)? now, (Ring? Ringing, Ring? Missed) told, string? open)
    {
        var (ringingNow, missedNow) = told;
        if (ringingNow != null && ringing != ringingNow.Id)
        {
            toasts.Ringing(ringingNow);
            ringing = ringingNow.Id;
        }
        else if (ringingNow == null && ringing != null)
        {
            toasts.StopRinging();
            ringing = null;
            Declined = null;
        }
        rang = ringingNow;
        if (missedNow != null && missedNow.Conversation != open)
        {
            toasts.Missed(missedNow);
            missed.Add(missedNow.Conversation);
        }
    }
}
