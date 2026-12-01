namespace Cardinal.Core;

/// <summary>The formats a call can hold, by their draft names (core proposals/video.md).</summary>
public static class Formats
{
    public const string Voice = "voice 1";
    public const string Video = "video vp8 1";

    /// <summary>A draft format's name until its document is published: BLAKE3("cardinal draft format: " + short name).</summary>
    public static byte[] DraftName(string shortName) =>
        Blake3.Hash(System.Text.Encoding.UTF8.GetBytes("cardinal draft format: " + shortName));

    /// <summary>A draft format's name as this client holds bytes: their hex.</summary>
    public static string Draft(string shortName) => Convert.ToHexStringLower(DraftName(shortName));

    /// <summary>The video format's 32-byte name, as frames carry it.</summary>
    public static readonly byte[] VideoName = DraftName(Video);

    public static readonly string VideoHex = Draft(Video);
}

/// <summary>A whole VP8 frame, as it came out of the encoder or out of the packets.</summary>
public sealed record Vp8Frame(uint Timestamp, bool Key, byte[] Data);

/// <summary>
/// VP8 in RTP (RFC 3550, RFC 7741), as every client sends video: payload
/// type 96, a 90 kHz clock, packets of at most 1000 bytes. Each packet
/// carries a 15-bit picture ID, so a receiver can tell pictures apart.
/// </summary>
public sealed class Vp8Packetizer(uint ssrc)
{
    public const int PayloadType = 96;
    public const int ClockRate = 90000;
    public const int MostBytes = 1000;
    private const int Header = 12;
    private const int Descriptor = 4;
    private ushort seq = (ushort)Random.Shared.Next(0x10000);
    private ushort picture = (ushort)Random.Shared.Next(0x8000);

    public uint Ssrc => ssrc;

    /// <summary>One picture's packets, the last marked.</summary>
    public List<byte[]> Packets(byte[] frame, uint timestamp)
    {
        var room = MostBytes - Header - Descriptor;
        var packets = new List<byte[]>();
        var at = 0;
        do
        {
            var n = Math.Min(room, frame.Length - at);
            var last = at + n == frame.Length;
            var p = new byte[Header + Descriptor + n];
            p[0] = 0x80;
            p[1] = (byte)((last ? 0x80 : 0) | PayloadType);
            p[2] = (byte)(seq >> 8);
            p[3] = (byte)seq;
            p[4] = (byte)(timestamp >> 24);
            p[5] = (byte)(timestamp >> 16);
            p[6] = (byte)(timestamp >> 8);
            p[7] = (byte)timestamp;
            p[8] = (byte)(ssrc >> 24);
            p[9] = (byte)(ssrc >> 16);
            p[10] = (byte)(ssrc >> 8);
            p[11] = (byte)ssrc;
            // X, and S on the first packet of the picture; partition 0 throughout.
            p[12] = (byte)(0x80 | (at == 0 ? 0x10 : 0));
            // I: a picture ID, 15 bits (M).
            p[13] = 0x80;
            p[14] = (byte)(0x80 | (picture >> 8));
            p[15] = (byte)picture;
            Array.Copy(frame, at, p, Header + Descriptor, n);
            packets.Add(p);
            seq += 1;
            at += n;
        }
        while (at < frame.Length);
        picture = (ushort)((picture + 1) & 0x7fff);
        return packets;
    }
}

/// <summary>
/// Puts VP8 pictures back together from their RTP packets, whatever sent
/// them (RFC 7741's descriptor in any of its forms). A picture is whole when
/// every packet from its start to its marked last is here. Packets may come
/// out of order; a picture after one lost waits a little for it, and after a
/// loss nothing is given until a key picture, since what follows a lost
/// picture cannot be decoded right.
/// </summary>
public sealed class Vp8Reassembler
{
    /// <summary>How many packets past a gap are waited for before it is given up for lost.</summary>
    public const int Reorder = 24;
    /// <summary>A jump this far, either way, is a sender that started again.</summary>
    private const int Far = 3000;

    private sealed record Part(uint Timestamp, bool Start, bool Marker, byte[] Data);

    private readonly SortedDictionary<long, Part> held = new();
    private long? highest;
    /// <summary>The last packet of the last picture given.</summary>
    private long? givenTo;
    private uint? ssrc;
    private bool needKey = true;

    public int Lost { get; private set; }

    /// <summary>Takes a packet; gives the pictures now whole, in order.</summary>
    public List<Vp8Frame> Push(ReadOnlySpan<byte> packet)
    {
        var made = new List<Vp8Frame>();
        if (!Parse(packet, out var seq, out var ssrcHere, out var part))
        {
            return made;
        }
        if (ssrc != ssrcHere)
        {
            Reset();
            ssrc = ssrcHere;
        }
        long at;
        if (highest is not { } top)
        {
            at = seq;
        }
        else
        {
            var delta = (short)(ushort)(seq - (ushort)top);
            at = top + delta;
            if (Math.Abs((int)delta) > Far)
            {
                Reset();
                ssrc = ssrcHere;
                at = seq;
            }
        }
        if (givenTo is { } g && at <= g)
        {
            return made;
        }
        held[at] = part;
        if (highest is not { } h || at > h)
        {
            highest = at;
        }
        while (Next() is { } frame)
        {
            made.Add(frame);
        }
        // Nothing grows without end, whatever comes.
        while (held.Count > 1024)
        {
            held.Remove(held.Keys.First());
        }
        return made;
    }

    private void Reset()
    {
        held.Clear();
        highest = null;
        givenTo = null;
        needKey = true;
    }

    /// <summary>The next picture to give, if one is ready; drops what cannot be used.</summary>
    private Vp8Frame? Next()
    {
        while (true)
        {
            var whole = FirstWhole();
            if (whole == null)
            {
                return null;
            }
            var (from, to, frame) = whole.Value;
            var gap = givenTo is not { } g || from != g + 1;
            // Part of a picture before it is here, still in pieces.
            var earlier = held.Keys.First() < from;
            var since = givenTo ?? held.Keys.First() - 1;
            if (gap && (earlier || !frame.Key) && highest - since < Reorder)
            {
                // What is missing before it may yet come.
                return null;
            }
            if (gap && givenTo != null && !needKey)
            {
                Lost += 1;
                needKey = true;
            }
            foreach (var k in held.Keys.Where(k => k <= to).ToList())
            {
                held.Remove(k);
            }
            givenTo = to;
            if (needKey && !frame.Key)
            {
                continue;
            }
            needKey = false;
            return frame;
        }
    }

    /// <summary>The earliest picture whose packets are all here: its first and last packets, and it.</summary>
    private (long From, long To, Vp8Frame Frame)? FirstWhole()
    {
        long? start = null;
        long expect = 0;
        foreach (var (k, p) in held)
        {
            if (p.Start)
            {
                start = k;
                expect = k;
            }
            if (start == null || k != expect || p.Timestamp != held[start.Value].Timestamp)
            {
                start = null;
                continue;
            }
            expect = k + 1;
            if (p.Marker)
            {
                var parts = new List<byte[]>();
                for (var i = start.Value; i <= k; i++)
                {
                    parts.Add(held[i].Data);
                }
                var data = parts.SelectMany(x => x).ToArray();
                // RFC 6386: the frame tag's lowest bit is 0 for a key picture.
                var key = data.Length > 0 && (data[0] & 1) == 0;
                return (start.Value, k, new Vp8Frame(p.Timestamp, key, data));
            }
        }
        return null;
    }

    private static bool Parse(ReadOnlySpan<byte> p, out ushort seq, out uint ssrc, out Part part)
    {
        seq = 0;
        ssrc = 0;
        part = null!;
        if (p.Length < 13 || p[0] >> 6 != 2 || (p[1] & 0x7f) != Vp8Packetizer.PayloadType)
        {
            return false;
        }
        var end = p.Length;
        if ((p[0] & 0x20) != 0)
        {
            end -= p[^1];
        }
        var at = 12 + 4 * (p[0] & 0x0f);
        if ((p[0] & 0x10) != 0)
        {
            if (at + 4 > end)
            {
                return false;
            }
            at += 4 + 4 * ((p[at + 2] << 8) | p[at + 3]);
        }
        if (at >= end)
        {
            return false;
        }
        var d = p[at];
        var start = (d & 0x10) != 0 && (d & 0x07) == 0;
        at += 1;
        if ((d & 0x80) != 0)
        {
            if (at >= end)
            {
                return false;
            }
            var x = p[at];
            at += 1;
            if ((x & 0x80) != 0)
            {
                if (at >= end)
                {
                    return false;
                }
                at += (p[at] & 0x80) != 0 ? 2 : 1;
            }
            if ((x & 0x40) != 0)
            {
                at += 1;
            }
            if ((x & 0x30) != 0)
            {
                at += 1;
            }
        }
        if (at > end)
        {
            return false;
        }
        seq = (ushort)((p[2] << 8) | p[3]);
        var ts = (uint)((p[4] << 24) | (p[5] << 16) | (p[6] << 8) | p[7]);
        ssrc = (uint)((p[8] << 24) | (p[9] << 16) | (p[10] << 8) | p[11]);
        part = new Part(ts, start, (p[1] & 0x80) != 0, p[at..end].ToArray());
        return true;
    }
}
