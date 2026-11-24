using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>
/// Whose camera is on (basics/video.md, "Cameras"): nobody is asked to take
/// video until someone's camera is on. The service says it in `call`, between
/// two as the other side's `camera`, in a group as each voice's; one from
/// before this says neither, and the window asks as it always did.
/// </summary>
public static class Cameras
{
    /// <summary>A `camera` field: on, off, or not said.</summary>
    public static bool? Of(JsonNode? camera) =>
        camera is JsonValue v && v.TryGetValue<bool>(out var on) ? on : null;

    /// <summary>
    /// Whether the service says whose camera is on: between two, the call's
    /// `camera`; in a group, each voice's, and with no voice heard yet there
    /// is nobody to ask about.
    /// </summary>
    public static bool Known(bool group, bool? theirs, IReadOnlyDictionary<string, CallVoice> voices) =>
        group ? voices.Count == 0 || voices.Values.Any(v => v.Camera != null) : theirs != null;

    /// <summary>Whose camera is on, of the others: between two <paramref name="name"/>, in a group each voice's name.</summary>
    public static List<string> On(bool group, string name, bool? theirs, IReadOnlyDictionary<string, CallVoice> voices) =>
        group
            ? voices.Values.Where(v => v.Camera == true && !v.You).Select(v => v.Shown).Order().ToList()
            : theirs == true ? [name] : [];

    /// <summary>
    /// The quiet line, while the others' video is not shown. Where the
    /// service says whose camera is on: "Ana is sharing video. Show?" once
    /// someone's comes on, nothing at the start of a call, and nothing while
    /// this person's own camera is on, since having it on is taking theirs.
    /// From an older service, as before: between two that theirs is hidden,
    /// in a group who is sending pictures that are not shown.
    /// </summary>
    public static string Line(bool group, bool showing, bool ownCamera, string name, bool? theirs,
        IReadOnlyDictionary<string, CallVoice> voices, IReadOnlyList<string> unseen)
    {
        if (showing)
        {
            return "";
        }
        if (!Known(group, theirs, voices))
        {
            return !group ? Words.VideoHidden(name)
                : unseen.Count > 0 ? Words.SharingVideo(unseen) : Words.GroupVideoNotShown;
        }
        return ownCamera ? "" : Words.SharingVideo(On(group, name, theirs, voices));
    }

    /// <summary>
    /// Whether the others' video is shown without asking: where the service
    /// says whose camera is on, while this person's own camera is on, unless
    /// they hid it themselves since turning their camera on. Between two the
    /// service then takes their video itself; in a group the window asks each
    /// sender for what it shows.
    /// </summary>
    public static bool ShowsItself(bool known, bool ownCamera, bool showing, bool hiddenByHand) =>
        known && ownCamera && !showing && !hiddenByHand;

    /// <summary>A sender whose camera the service says is off: their picture goes, and nothing asks.</summary>
    public static bool Off(bool? camera) => camera == false;
}
