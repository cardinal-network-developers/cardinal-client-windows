using Cardinal.Core;
using Microsoft.Toolkit.Uwp.Notifications;

namespace Cardinal.Windows;

/// <summary>
/// Notifications as Windows shows them: toasts, in the notification centre
/// until read. One for each conversation, which a new message replaces; one
/// for a call ringing, as a call, with Windows' own ringing; and one for each
/// call missed. What they say is decided in <see cref="Notices"/>.
/// </summary>
public sealed class Toasts : IToasts
{
    private const string MessagesGroup = "messages";
    private const string MissedGroup = "missed";
    private const string CallsGroup = "calls";
    private const string RingTag = "ring";
    private const string HostGroup = "hosting";

    /// <summary>
    /// A toast's tag is at most 64 characters, and a group's id is 64 alone:
    /// `w` and a person's id, `g` and the start of a group's.
    /// </summary>
    public static string TagOf(string conversation)
    {
        var tag = conversation.StartsWith("group:", StringComparison.Ordinal)
            ? "g" + conversation["group:".Length..]
            : "w" + conversation.Replace("who:", "", StringComparison.Ordinal);
        return tag.Length > 64 ? tag[..64] : tag;
    }

    public void Show(string conversation, Shown shown, bool alert)
    {
        var b = new ToastContentBuilder()
            .AddArgument("open", conversation)
            .AddText(shown.Title)
            .AddText(shown.Body)
            .AddButton(new ToastButton().SetContent("Mark as read").AddArgument("read", conversation)
                .SetBackgroundActivation())
            .AddButton(new ToastButton().SetContent("Open").AddArgument("open", conversation));
        if (!alert)
        {
            b.AddAudio(new ToastAudio { Silent = true });
        }
        b.Show(t =>
        {
            t.Tag = TagOf(conversation);
            t.Group = MessagesGroup;
            // A quiet change, read in part on another device: no banner.
            t.SuppressPopup = !alert;
        });
    }

    /// <summary>An offer to host this person, new here: opens the conversation with the host, where its card is.</summary>
    public void HostOffer(string conversation, string title)
    {
        new ToastContentBuilder()
            .AddArgument("open", conversation)
            .AddText(title)
            .AddButton(new ToastButton().SetContent("Open").AddArgument("open", conversation))
            .Show(t =>
            {
                t.Tag = TagOf(conversation);
                t.Group = HostGroup;
            });
    }

    public void Withdraw(string conversation)
    {
        var tag = TagOf(conversation);
        try
        {
            ToastNotificationManagerCompat.History.Remove(tag, MessagesGroup);
            ToastNotificationManagerCompat.History.Remove(tag, MissedGroup);
        }
        catch (Exception e)
        {
            Log.Write($"withdrawing {tag}: {e.GetType().Name}: {e.Message}");
        }
    }

    public void Clear()
    {
        try
        {
            ToastNotificationManagerCompat.History.Clear();
        }
        catch (Exception e)
        {
            Log.Write($"clearing: {e.GetType().Name}: {e.Message}");
        }
    }

    public void Copied(string title, string body)
    {
        new ToastContentBuilder()
            .AddArgument("clip-here", "1")
            .AddText(title)
            .AddText(body)
            .AddButton(new ToastButton().SetContent("Copy here").AddArgument("clip-here", "1")
                .SetBackgroundActivation())
            .Show(t =>
            {
                t.Tag = "clip";
                t.Group = "clip";
            });
    }

    public void Ringing(Ring ring)
    {
        // In a group: that it is a group call, and who is calling where the service says.
        var (title, body) = CallGroups.RingSays(ring);
        var content = new ToastContentBuilder()
            .SetToastScenario(ToastScenario.IncomingCall)
            .AddArgument("open", ring.Conversation)
            .AddText(title)
            .AddText(body)
            .AddAudio(new Uri("ms-winsoundevent:Notification.Looping.Call"), loop: true)
            .AddButton(new ToastButton().SetContent("Answer").AddArgument("answer", ring.Id))
            .AddButton(new ToastButton().SetContent("Decline").AddArgument("decline", ring.Id)
                .SetBackgroundActivation());
        // Answer emphasised, in green, and Decline in red: the toast's own
        // button styles, which the builder here cannot set.
        var xml = content.GetXml();
        if (xml.DocumentElement is { } toast)
        {
            toast.SetAttribute("useButtonStyle", "true");
            foreach (var action in xml.GetElementsByTagName("action").ToList())
            {
                if (action is global::Windows.Data.Xml.Dom.XmlElement a)
                {
                    a.SetAttribute("hint-buttonStyle", a.GetAttribute("content") == "Answer" ? "Success" : "Critical");
                }
            }
        }
        ToastNotificationManagerCompat.CreateToastNotifier().Show(
            new global::Windows.UI.Notifications.ToastNotification(xml) { Tag = RingTag, Group = CallsGroup });
    }

    public void StopRinging()
    {
        try
        {
            ToastNotificationManagerCompat.History.Remove(RingTag, CallsGroup);
        }
        catch (Exception e)
        {
            Log.Write($"stopping the ring: {e.GetType().Name}: {e.Message}");
        }
    }

    public void Missed(Ring ring)
    {
        new ToastContentBuilder()
            .AddArgument("open", ring.Conversation)
            .AddText(CallGroups.MissedLine(ring))
            .AddButton(new ToastButton().SetContent("Call back").AddArgument("callback", ring.Conversation))
            .Show(t =>
            {
                t.Tag = TagOf(ring.Conversation);
                t.Group = MissedGroup;
            });
    }
}
