namespace Cardinal.Core;

/// <summary>
/// Where a call's buttons go on a call with video: one compact row on the
/// bottom of the picture, slimmer in a tall window, gone after a few seconds
/// without the mouse, the keyboard or a touch. The row keeps off the
/// self-view where the room allows, and a face's name tag under it is lifted
/// just clear of it, no more.
/// </summary>
public static class CallControls
{
    /// <summary>The row fades out after this long without the mouse, the keyboard or a touch.</summary>
    public static readonly TimeSpan FadeAfter = TimeSpan.FromSeconds(4);

    /// <summary>Space kept between the row and what it stays clear of, and the room's edge.</summary>
    public const double Gap = 8;

    /// <summary>A window taller than it is wide: the same buttons, slimmer.</summary>
    public static bool Portrait(double width, double height) => height > width;

    /// <summary>
    /// The row's left edge in a room <paramref name="room"/> wide: centred,
    /// unless that covers the self-view at <paramref name="selfView"/> on the
    /// bottom, when it moves left of it if there is room, and else stays
    /// centred over it.
    /// </summary>
    public static double RowX(double room, double row, Box? selfView)
    {
        var centred = Math.Max(0, (room - row) / 2);
        if (selfView is not { } s || centred + row + Gap <= s.X)
        {
            return centred;
        }
        var left = s.X - Gap - row;
        return left >= Gap ? left : centred;
    }

    /// <summary>
    /// How far a face's name tag, <paramref name="tagWidth"/> wide on the lower
    /// left of <paramref name="face"/>, <paramref name="margin"/> in, is lifted
    /// so that the row at <paramref name="row"/> does not cover it: just clear
    /// of the row's top, or not at all when they do not meet.
    /// </summary>
    public static double TagLift(Box face, double tagWidth, double tagHeight, double margin, Box? row)
    {
        if (row is not { } r)
        {
            return 0;
        }
        var left = face.X + margin;
        var right = left + tagWidth;
        var bottom = face.Bottom - margin;
        var top = bottom - tagHeight;
        var meets = left < r.Right && right > r.X && top < r.Bottom && bottom > r.Y - Gap / 2;
        return meets ? Math.Max(0, bottom - r.Y + Gap / 2) : 0;
    }
}
