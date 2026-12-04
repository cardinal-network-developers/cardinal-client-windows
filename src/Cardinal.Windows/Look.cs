using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>
/// A round picture for a person or a group: their picture where this person
/// chose one, else their initial on the colour every client gives that id,
/// with dark text; a small group glyph on a group. Heard as nothing: the
/// name beside it says who.
/// </summary>
public sealed class Avatar : Grid
{
    public static readonly DependencyProperty TalkProperty = DependencyProperty.Register(
        nameof(Talk), typeof(Talk), typeof(Avatar), new PropertyMetadata(null, (d, _) => ((Avatar)d).Draw()));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(Avatar), new PropertyMetadata(40.0, (d, _) => ((Avatar)d).Draw()));

    public Talk? Talk { get => (Talk?)GetValue(TalkProperty); set => SetValue(TalkProperty, value); }

    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    private static readonly PictureBrush Pictures = new();

    public Avatar()
    {
        System.Windows.Automation.AutomationProperties.SetName(this, "");
        Focusable = false;
        Draw();
    }

    private void Draw()
    {
        Children.Clear();
        Width = Height = Size;
        var t = Talk;
        var colour = (Color)ColorConverter.ConvertFromString(Words.Palette[t?.Hue ?? 0]);
        Children.Add(new Ellipse { Fill = new SolidColorBrush(colour) });
        Children.Add(new TextBlock
        {
            Text = t?.Initial ?? "",
            // In pixels, not text size: the circle does not grow with the text.
            FontSize = Math.Max(8, Math.Round(Size * 0.42)),
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x1e, 0x1e, 0x1e)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        });
        if (t?.PictureFile is { Length: > 0 } file && Pictures.Convert(file, typeof(Brush), null, System.Globalization.CultureInfo.CurrentCulture) is Brush b)
        {
            Children.Add(new Ellipse { Fill = b });
        }
        if (t is Group)
        {
            var badge = Math.Max(14, Math.Round(Size * 0.38));
            Children.Add(new Border
            {
                Width = badge,
                Height = badge,
                CornerRadius = new CornerRadius(badge / 2),
                Background = (Brush)Application.Current.FindResource("BadgeBackground"),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Child = new TextBlock
                {
                    Text = "",
                    FontFamily = (FontFamily)Application.Current.FindResource("Icons"),
                    FontSize = Math.Round(badge * 0.6),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            });
        }
    }

    private sealed class Ellipse : Border
    {
        public Ellipse() => CornerRadius = new CornerRadius(1000);

        public Brush Fill { set => Background = value; }
    }
}

/// <summary>One place on the rail, or one category of Settings: an icon and its words.</summary>
public sealed record RailEntry(string Key, string Label, string Glyph)
{
    public static readonly RailEntry Chats = new("Chats", "Chats", "");
    public static readonly RailEntry Files = new("Files", "Files", "");
    public static readonly RailEntry Settings = new("Settings", "Settings", "");

    /// <summary>Settings' categories, in the order every client lists them.</summary>
    public static readonly RailEntry[] SettingsParts =
    [
        new("Profile", "Profile", ""),
        new("Devices", "Devices", ""),
        new("Conversations", "Conversations", ""),
        new("Recovery", "Recovery", ""),
        new("Storage", "Storage", ""),
        new("Helping", "Helping others", ""),
        new("Network", "Network", ""),
        new("Programs", "Programs", ""),
        new("General", "General", ""),
        new("AboutCardinal", "About Cardinal", ""),
    ];

    /// <summary>What a screen reader says of it.</summary>
    public override string ToString() => Label;
}

/// <summary>
/// Text size: Windows' own Text size (UISettings.TextScaleFactor), which WPF
/// does not follow by itself, for the whole window; and the conversation's
/// own size on top of it, for messages, cards and the composer only. The
/// conversation's is this device's alone, at fixed stops.
/// </summary>
public static class TextScale
{
    public static readonly double[] Stops = [0.85, 1.0, 1.15, 1.3, 1.6, 2.0];

    /// <summary>The largest a conversation's text gets: 48 pt.</summary>
    public const double Cap = 64;

    private static global::Windows.UI.ViewManagement.UISettings? settings;
    private static string? keptIn;

    /// <summary>Windows' Text size, 1 to 2.25.</summary>
    public static double System { get; private set; } = 1;

    /// <summary>Which stop the conversation's size is at.</summary>
    public static int Stop { get; private set; } = 1;

    public static double Chat => Stops[Stop];

    public static event Action? Changed;

    /// <summary>Reads both, follows Windows' as it changes, and sets every size.</summary>
    public static void Start(string folder)
    {
        keptIn = Path.Combine(folder, "text-size.txt");
        try
        {
            if (File.Exists(keptIn) && int.TryParse(File.ReadAllText(keptIn).Trim(), out var kept) && kept >= 0 && kept < Stops.Length)
            {
                Stop = kept;
            }
        }
        catch (IOException)
        {
        }
        try
        {
            settings = new global::Windows.UI.ViewManagement.UISettings();
            System = settings.TextScaleFactor;
            settings.TextScaleFactorChanged += (s, _) =>
            {
                var f = s.TextScaleFactor;
                Application.Current?.Dispatcher.BeginInvoke(() =>
                {
                    System = f;
                    Apply();
                });
            };
        }
        catch (Exception e)
        {
            Log.Write($"text size: {e.Message}");
        }
        Apply();
    }

    /// <summary>The conversation's size moved to another stop: -1, +1, or back to 100% with null.</summary>
    public static void Step(int? by)
    {
        Stop = by is { } n ? Math.Clamp(Stop + n, 0, Stops.Length - 1) : 1;
        try
        {
            if (keptIn != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(keptIn)!);
                File.WriteAllText(keptIn, Stop.ToString(global::System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        catch (IOException)
        {
        }
        Apply();
    }

    public static void Set(int stop)
    {
        if (stop != Stop)
        {
            Step(stop - Stop);
        }
    }

    private static void Apply()
    {
        var r = Application.Current.Resources;
        var f = System;
        void Size(string key, double px) => r[key] = Math.Round(px * f, 1);
        Size("BodySize", 14);
        Size("CaptionSize", 12);
        Size("SubtitleSize", 20);
        Size("TitleSize", 28);
        Size("IconSize", 16);
        // The theme's own keys, so that its controls follow too.
        foreach (var key in new[] { "ControlContentThemeFontSize", "ContentControlFontSize", "BodyTextBlockFontSize", "TreeViewItemFontSize" })
        {
            Size(key, 14);
        }
        Size("CaptionTextBlockFontSize", 12);
        Size("SubtitleTextBlockFontSize", 20);
        Size("TitleTextBlockFontSize", 28);
        Size("TitleLargeTextBlockFontSize", 40);
        r["ChatSize"] = Math.Min(Cap, Math.Round(14 * f * Chat, 1));
        r["ChatCaptionSize"] = Math.Min(Cap, Math.Round(12 * f * Chat, 1));
        Changed?.Invoke();
    }
}

/// <summary>
/// The colours this window adds to the theme's, each measured: their bubble
/// at 1.3:1 or more against the window (#D4D4D4 on #F3F3F3 is 1.34:1;
/// #3A3A3A on #202020 is 1.43:1); Answer green and End call red, both with
/// white text at 4.5:1 or more in either theme.
/// </summary>
public static class Tones
{
    public static void Apply(bool dark)
    {
        var r = Application.Current.Resources;
        r["BubbleTheirsBrush"] = new SolidColorBrush(dark ? Color.FromRgb(0x3a, 0x3a, 0x3a) : Color.FromRgb(0xd4, 0xd4, 0xd4));
        r["CallAnswerBrush"] = new SolidColorBrush(Color.FromRgb(0x0f, 0x7b, 0x0f));
        r["CallEndBrush"] = new SolidColorBrush(Color.FromRgb(0xc4, 0x2b, 0x1c));
        r["BadgeBackground"] = new SolidColorBrush(dark ? Color.FromRgb(0x2c, 0x2c, 0x2c) : Color.FromRgb(0xff, 0xff, 0xff));
    }

    /// <summary>Whether the theme drawn now is dark, by the window's own base colour.</summary>
    public static bool Dark()
    {
        if (Application.Current.TryFindResource("SolidBackgroundFillColorBaseBrush") is SolidColorBrush { Color: var c })
        {
            return (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) < 128;
        }
        return false;
    }
}
