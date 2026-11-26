using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>Where a face is drawn, in pixels of the room for the call's video.</summary>
public readonly record struct Box(double X, double Y, double W, double H)
{
    public double Right => X + W;
    public double Bottom => Y + H;
}

/// <summary>A face shown: whose (the voice, as hex), where, the level asked of them, and whether pinned.</summary>
public sealed record Tile(string Voice, Box Box, int Level, bool Pinned);

public enum FacesMode
{
    /// <summary>One large, the others small.</summary>
    Speaker,
    /// <summary>Everyone alike.</summary>
    Grid,
}

/// <summary>How the faces are laid out, and those on the call not shown, who are asked for none.</summary>
public sealed record FacesLayout(FacesMode Mode, IReadOnlyList<Tile> Tiles, IReadOnlyList<string> Hidden)
{
    /// <summary>The level asked of each voice on the call.</summary>
    public List<(string Voice, int Level)> Levels() =>
        Tiles.Select(t => (t.Voice, t.Level)).Concat(Hidden.Select(v => (v, Faces.None))).ToList();

    /// <summary>The largest face: whose shape the window says as its viewport (basics/video.md, "Viewports").</summary>
    public Tile? Largest() => Tiles.OrderByDescending(t => t.Box.W * t.Box.H).FirstOrDefault();

    /// <summary>
    /// The face the self-view sits on, in its lower right corner: the large
    /// one, or in a grid the one lowest and furthest right.
    /// </summary>
    public Tile? Corner() => Mode == FacesMode.Speaker
        ? Tiles.FirstOrDefault()
        : Tiles.OrderByDescending(t => t.Box.Bottom).ThenByDescending(t => t.Box.Right).FirstOrDefault();
}

/// <summary>
/// The faces of a group call (basics/video.md, "Groups"): which of those on
/// it this window shows, where, and the level it asks of each.
///
/// The one speaking most of late is shown large, asked for large, with those
/// who spoke before them small along the bottom, asked for small; when nobody
/// has the floor, everyone shows alike in a grid, each asked for the size its
/// square is drawn at. A person pinned is always large. A desktop window shows
/// up to six faces; those past that are asked for nothing, as are those not
/// heard from for a while. Heard on the call's connection and laid out as the
/// window draws, so it is locked.
/// </summary>
public sealed class Faces
{
    /// <summary>The levels a window asks of a sender: none, small, large.</summary>
    public const int None = 0, Small = 1, Large = 2;

    /// <summary>How many faces a desktop window shows at once.</summary>
    public const int Desktop = 6;

    /// <summary>In a grid, a face drawn at least this wide is asked for large; small is about 320 pixels wide, large about 960.</summary>
    public const double LargeFrom = 480;

    /// <summary>A voice not heard from for this long, in sound, viewport or picture, has left the call.</summary>
    public static readonly TimeSpan GoneAfter = TimeSpan.FromSeconds(15);

    /// <summary>Space between faces, in pixels.</summary>
    public const double Gap = 8;

    /// <summary>How quickly speaking is forgotten: half of it every three seconds.</summary>
    private const double HalfLife = 3;

    /// <summary>
    /// One has the floor with at least this share of what was said of late,
    /// and keeps it down to the lower share, so that it does not flicker.
    /// </summary>
    private const double Floor = 0.6, KeepFloor = 0.45;

    /// <summary>At least this much speaking, in seconds as remembered, to have the floor at all.</summary>
    private const double Enough = 0.5;

    private sealed class Seen(string voice, TimeSpan now)
    {
        public readonly string Voice = voice;
        public TimeSpan Heard = now;
        public TimeSpan? Spoke;
        /// <summary>Seconds of speaking, fading by <see cref="HalfLife"/>, as of <see cref="At"/>.</summary>
        public double TalkAt;
        public TimeSpan At = now;

        public double Talk(TimeSpan now) => TalkAt * Math.Pow(0.5, Math.Max(0, (now - At).TotalSeconds) / HalfLife);
    }

    private readonly List<Seen> seen = [];
    private string? floor, pinned;
    private readonly object guard = new();

    private Seen Entry(string voice, TimeSpan now)
    {
        var s = seen.Find(x => x.Voice == voice);
        if (s == null)
        {
            s = new Seen(voice, now);
            seen.Add(s);
        }
        if (now > s.Heard)
        {
            s.Heard = now;
        }
        return s;
    }

    /// <summary>Something came from <paramref name="voice"/>: a viewport or a picture.</summary>
    public void Heard(string voice, TimeSpan now)
    {
        lock (guard)
        {
            Entry(voice, now);
        }
    }

    /// <summary><paramref name="voice"/> spoke for <paramref name="seconds"/>: in a group, sound is sent only while someone speaks.</summary>
    public void Spoke(string voice, double seconds, TimeSpan now)
    {
        lock (guard)
        {
            var s = Entry(voice, now);
            s.TalkAt = s.Talk(now) + seconds;
            s.At = now;
            s.Spoke = now;
        }
    }

    /// <summary>Pins <paramref name="voice"/>, or lets it go if it is pinned: a pinned face is large.</summary>
    public void Pin(string voice)
    {
        lock (guard)
        {
            pinned = pinned == voice ? null : voice;
        }
    }

    public string? Pinned
    {
        get
        {
            lock (guard)
            {
                return pinned;
            }
        }
    }

    /// <summary>Those on the call now; any not heard from for <see cref="GoneAfter"/> are forgotten, and a pin on them goes too.</summary>
    public List<string> Present(TimeSpan now)
    {
        lock (guard)
        {
            return PresentLocked(now);
        }
    }

    private List<string> PresentLocked(TimeSpan now)
    {
        seen.RemoveAll(s => now - s.Heard >= GoneAfter);
        if (pinned != null && !seen.Exists(s => s.Voice == pinned))
        {
            pinned = null;
        }
        if (floor != null && !seen.Exists(s => s.Voice == floor))
        {
            floor = null;
        }
        return seen.Select(s => s.Voice).ToList();
    }

    /// <summary>Who has the floor: the one with most of what was said of late, if they said enough of it.</summary>
    private string? TheFloor(TimeSpan now)
    {
        var total = seen.Sum(s => s.Talk(now));
        double Share(Seen s) => total > 0 ? s.Talk(now) / total : 0;
        var keeps = seen.Find(s => s.Voice == floor && s.Talk(now) >= Enough && Share(s) >= KeepFloor);
        floor = keeps?.Voice ?? seen.Where(s => s.Talk(now) >= Enough && Share(s) >= Floor)
            .OrderByDescending(s => s.Talk(now)).FirstOrDefault()?.Voice;
        return floor;
    }

    /// <summary>The faces in a room <paramref name="w"/> by <paramref name="h"/>, at most <paramref name="most"/> of them, each asked for no more than <paramref name="ceiling"/>.</summary>
    public FacesLayout Layout(double w, double h, int most, int ceiling, TimeSpan now)
    {
        lock (guard)
        {
            PresentLocked(now);
            var large = pinned ?? TheFloor(now);
            // Who is shown first: the large one, then the most recent speakers,
            // then the others as they came (a stable order).
            var order = seen.Select((s, i) => (s, i))
                .OrderBy(x => x.s.Voice == large ? 0 : 1)
                .ThenByDescending(x => x.s.Spoke ?? TimeSpan.MinValue)
                .ThenBy(x => x.i)
                .Select(x => x.s.Voice).ToList();
            var shown = Math.Clamp(most, 0, order.Count);
            var mode = large != null && shown > 0 && order[0] == large ? FacesMode.Speaker : FacesMode.Grid;
            var boxes = mode == FacesMode.Speaker ? SpeakerBoxes(w, h, shown) : GridBoxes(w, h, shown);
            var tiles = new List<Tile>();
            for (var i = 0; i < shown; i++)
            {
                var level = mode switch
                {
                    FacesMode.Speaker => i == 0 ? Large : Small,
                    _ => boxes[i].W >= LargeFrom ? Large : Small,
                };
                tiles.Add(new Tile(order[i], boxes[i], Math.Min(level, ceiling), order[i] == pinned));
            }
            return new FacesLayout(mode, tiles, order.Skip(shown).ToList());
        }
    }

    /// <summary>One large face above, the others small in a row along the bottom.</summary>
    public static List<Box> SpeakerBoxes(double w, double h, int n)
    {
        if (n <= 0)
        {
            return [];
        }
        if (n == 1)
        {
            return [new Box(0, 0, w, h)];
        }
        double k = n - 1;
        var strip = Math.Clamp(h * 0.24, 60, 200);
        var smallW = strip * 16 / 9;
        if (k * smallW + (k - 1) * Gap > w)
        {
            smallW = Math.Max(1, (w - (k - 1) * Gap) / k);
            strip = smallW * 9 / 16;
        }
        var boxes = new List<Box> { new(0, 0, w, Math.Max(1, h - strip - Gap)) };
        var row = k * smallW + (k - 1) * Gap;
        var left = (w - row) / 2;
        for (var i = 0; i < n - 1; i++)
        {
            boxes.Add(new Box(left + i * (smallW + Gap), h - strip, smallW, strip));
        }
        return boxes;
    }

    /// <summary>Everyone alike: the columns and rows that give each face the most room of the camera's shape, the last row centred.</summary>
    public static List<Box> GridBoxes(double w, double h, int n)
    {
        if (n <= 0)
        {
            return [];
        }
        (int Rows, double W, double H) Cell(int cols)
        {
            var rows = (n + cols - 1) / cols;
            return (rows, (w - (cols - 1) * Gap) / cols, (h - (rows - 1) * Gap) / rows);
        }
        // The room in each cell for a 16:9 picture; of two alike, the fewer columns.
        double Room(int cols)
        {
            var (_, cw, ch) = Cell(cols);
            var fit = Math.Min(cw, ch * 16 / 9);
            return fit * fit;
        }
        var best = 1;
        for (var cols = 2; cols <= n; cols++)
        {
            if (Room(cols) > Room(best))
            {
                best = cols;
            }
        }
        var (rowsN, cellW, cellH) = Cell(best);
        var boxes = new List<Box>(n);
        for (var r = 0; r < rowsN; r++)
        {
            var inRow = Math.Min(n - r * best, best);
            var used = inRow * cellW + (inRow - 1) * Gap;
            var left = (w - used) / 2;
            for (var c = 0; c < inRow; c++)
            {
                boxes.Add(new Box(left + c * (cellW + Gap), r * (cellH + Gap), cellW, cellH));
            }
        }
        return boxes;
    }

    /// <summary>
    /// What changed of the levels asked: those to say, given what was said.
    /// A voice newly asked for none is not said, since none is where every
    /// sender starts; one asked before is told none when it is no longer shown.
    /// </summary>
    public static List<(string Voice, int Level)> ToSay(Dictionary<string, int> said, IReadOnlyList<(string Voice, int Level)> now)
    {
        var say = new List<(string, int)>();
        foreach (var (v, level) in now)
        {
            if (said.GetValueOrDefault(v, None) != level)
            {
                say.Add((v, level));
            }
        }
        // Those gone from the call altogether, asked for something before.
        foreach (var (v, level) in said)
        {
            if (level != None && !now.Any(n => n.Voice == v))
            {
                say.Add((v, None));
            }
        }
        said.Clear();
        foreach (var (v, level) in now.Where(n => n.Level != None))
        {
            said[v] = level;
        }
        return say;
    }

    /// <summary>
    /// The size a picture is encoded at for a crop <paramref name="cw"/> by
    /// <paramref name="ch"/> of the camera: about 320 pixels wide for small and
    /// 960 for large at the camera's shape, the same number of pixels at
    /// another shape, never more than the crop has, and even each way, as the
    /// encoder wants.
    /// </summary>
    public static (int W, int H) EncodedSize(int size, int cw, int ch)
    {
        var pixels = size == Large ? 960.0 * 540 : 320.0 * 180;
        double fw = Math.Max(cw, 2), fh = Math.Max(ch, 2);
        var aspect = fw / fh;
        var w = Math.Sqrt(pixels * aspect);
        var h = w / aspect;
        if (w > fw || h > fh)
        {
            var s = Math.Min(fw / w, fh / h);
            w *= s;
            h *= s;
        }
        static int Even(double x) => Math.Max(2, (int)Math.Floor(x / 2) * 2);
        return (Even(w), Even(h));
    }

    /// <summary>
    /// Whether an RTP packet numbered <paramref name="seq"/>, after
    /// <paramref name="last"/>, says one between was lost: it comes later than
    /// the next, and not so much later that it is an old one arriving late.
    /// </summary>
    public static bool LostBetween(ushort last, ushort seq)
    {
        var ahead = (ushort)(seq - last);
        return ahead > 1 && ahead < 0x8000;
    }

    /// <summary>Where a picture <paramref name="w"/> by <paramref name="h"/> is drawn whole in a room: as large as fits, centred.</summary>
    public static Box Contained(double w, double h, double roomW, double roomH)
    {
        var s = Math.Min(roomW / Math.Max(1, w), roomH / Math.Max(1, h));
        var (dw, dh) = (w * s, h * s);
        return new Box((roomW - dw) / 2, (roomH - dh) / 2, dw, dh);
    }

    /// <summary>The self-view, <paramref name="w"/> by <paramref name="h"/>, on the lower right corner of the picture drawn at <paramref name="on"/>, a little in from its edges.</summary>
    public static (double X, double Y) SelfViewAt(Box on, double w, double h, double inset = 14) =>
        (Math.Max(0, on.Right - w - inset), Math.Max(0, on.Bottom - h - inset));
}

/// <summary>
/// Whose a voice heard on a group call is, as the service names it (`call`'s
/// `voices`): the person's name as group-members gives it (this person's own
/// for a contact, or else the group's), a contact's picture, and whether it is
/// another device of this person's own.
/// </summary>
public sealed record CallVoice(string Voice, string Name, string Picture, bool You, bool Contact, bool? Camera = null)
{
    /// <summary>A face whose voice the service has not named: none is, until its device is found in a member's log.</summary>
    public const string Unnamed = "Someone on the call";

    /// <summary>The name under a face.</summary>
    public string Shown => You ? "You, on another device" : Name.Length > 0 ? Name : Unnamed;

    /// <summary>The name under the face of <paramref name="voice"/>, as <paramref name="voices"/> names it.</summary>
    public static string NameOf(IReadOnlyDictionary<string, CallVoice> voices, string voice) =>
        voices.TryGetValue(voice, out var v) ? v.Shown : Unnamed;

    /// <summary>The voices of a typed `call` reply's call, by voice.</summary>
    public static Dictionary<string, CallVoice> OfVoices(IReadOnlyList<Records.Voice>? voices)
    {
        var all = new Dictionary<string, CallVoice>();
        foreach (var v in voices ?? [])
        {
            var voice = Interface.Hex(v.Voice_);
            if (voice.Length > 0)
            {
                all[voice] = new CallVoice(voice, v.Name, v.Picture ?? "", v.You, v.Contact, v.Camera);
            }
        }
        return all;
    }

    /// <summary>The voices of a `call` reply's call, by voice.</summary>
    public static Dictionary<string, CallVoice> Of(System.Text.Json.Nodes.JsonNode? voices)
    {
        var all = new Dictionary<string, CallVoice>();
        if (voices is not System.Text.Json.Nodes.JsonArray list)
        {
            return all;
        }
        foreach (var v in list)
        {
            var voice = Guardians.Str(v?["voice"]);
            if (voice.Length > 0)
            {
                all[voice] = new CallVoice(voice, Guardians.Str(v?["name"]), Guardians.Str(v?["picture"]),
                    Guardians.True(v?["you"]), Guardians.True(v?["contact"]), Cameras.Of(v?["camera"]));
            }
        }
        return all;
    }
}
