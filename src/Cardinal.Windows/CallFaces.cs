using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>
/// The faces of a group's call (basics/video.md, "Groups"), laid out by
/// <see cref="Faces"/> over the room for the call's video: each the newest
/// picture of theirs, cut to fill it, or until one comes their picture as a
/// contact, or their initial; their name beneath, as the service names their
/// voice (`call`'s `voices`). Clicked, a face is pinned, always large, or let go.
/// </summary>
public partial class MainWindow
{
    private readonly Dictionary<string, FaceTile> faceTiles = [];

    /// <summary>How many faces this window shows at once: a desktop's six, or for tests `CARDINAL_UI_FACES`.</summary>
    private static int FacesMost =>
        int.TryParse(Environment.GetEnvironmentVariable("CARDINAL_UI_FACES"), out var n) && n >= 0 ? n : Faces.Desktop;

    private sealed class FaceTile
    {
        public required string Voice;
        public required Border Root;
        public required Image Picture;
        public required Grid Waiting;
        public required Image WaitingPicture;
        public required TextBlock Initial;
        public required TextBlock Name;
        public required Border NameBar;
        public required Border Pinned;
        public Box? At;
        public Picture? Last;
        public WriteableBitmap? Bitmap;
        public string? NameShown, PictureShown, Said;
    }

    private FaceTile MakeTile(string voice)
    {
        // Shown from the start, empty, so that a screen reader finds the face before its picture comes.
        var picture = new Image { Stretch = Stretch.Fill };
        var initial = new TextBlock
        {
            FontSize = 30,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var waitingPicture = new Image { Stretch = Stretch.UniformToFill, Visibility = Visibility.Collapsed };
        var circle = new Border
        {
            Width = 72,
            Height = 72,
            CornerRadius = new CornerRadius(36),
            Background = new SolidColorBrush(Color.FromRgb(0x5A, 0x6B, 0x86)),
            ClipToBounds = true,
            Child = new Grid { Children = { initial, waitingPicture } },
        };
        waitingPicture.Clip = new EllipseGeometry(new Point(36, 36), 36, 36);
        var waiting = new Grid { Children = { circle } };
        var name = new TextBlock
        {
            Foreground = Brushes.White,
            Margin = new Thickness(8, 3, 8, 4),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        var nameBar = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0)),
            CornerRadius = new CornerRadius(6),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(8),
            Child = name,
            IsHitTestVisible = false,
        };
        var pinned = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xCC, 0x20, 0x20, 0x20)),
            CornerRadius = new CornerRadius(6),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(8),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
            Child = new TextBlock { Text = "Pinned", Foreground = Brushes.White, Margin = new Thickness(8, 2, 8, 3) },
        };
        var root = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Color.FromArgb(0x30, 0x80, 0x80, 0x80)),
            ClipToBounds = true,
            Cursor = Cursors.Hand,
            ToolTip = "Click to keep them large",
            Child = new Grid { Children = { waiting, picture, nameBar, pinned } },
        };
        root.MouseLeftButtonUp += (_, e) =>
        {
            // The face's own click: the room under it does not show anything whole.
            e.Handled = true;
            sound?.Video?.Pin(voice);
            DrawVideo();
        };
        FacesRoom.Children.Add(root);
        return new FaceTile
        {
            Voice = voice,
            Root = root,
            Picture = picture,
            Waiting = waiting,
            WaitingPicture = waitingPicture,
            Initial = initial,
            Name = name,
            NameBar = nameBar,
            Pinned = pinned,
        };
    }

    /// <summary>
    /// Lays out the faces in the room, shows the newest picture of each, sets
    /// the level asked of everyone and the viewport said (the largest face's
    /// shape). Gives the face whose corner the self-view sits on.
    /// </summary>
    private Box? DrawFaces(CallVideo video)
    {
        var (vw, vh) = (TheirVideoRoom.ActualWidth, TheirVideoRoom.ActualHeight);
        if (vw < 2 || vh < 2)
        {
            return null;
        }
        // The faces keep clear of the call's row along the bottom (its circles
        // and words), so that a click on a face is the face's, row out or not.
        var row = barCompact && CallBar.ActualHeight > 0 ? CallBar.ActualHeight + CallControls.Gap : 0;
        var layout = video.Lay(vw, Math.Max(2, vh - row), FacesMost, model.Metered);
        // Said once the person shows video: a window not showing any keeps nothing of anyone's.
        if (video.Showing && layout.Largest() is { } big)
        {
            _ = video.SayViewportAsync(big.Box.W, big.Box.H);
        }
        var fresh = video.TakePictures();
        foreach (var gone in faceTiles.Keys.Where(v => !layout.Tiles.Any(t => t.Voice == v)).ToList())
        {
            FacesRoom.Children.Remove(faceTiles[gone].Root);
            faceTiles.Remove(gone);
        }
        foreach (var tile in layout.Tiles)
        {
            if (!faceTiles.TryGetValue(tile.Voice, out var t))
            {
                t = MakeTile(tile.Voice);
                faceTiles[tile.Voice] = t;
            }
            var box = new Box(Math.Round(tile.Box.X), Math.Round(tile.Box.Y), Math.Max(1, Math.Round(tile.Box.W)),
                Math.Max(1, Math.Round(tile.Box.H)));
            var moved = t.At != box;
            if (moved)
            {
                Canvas.SetLeft(t.Root, box.X);
                Canvas.SetTop(t.Root, box.Y);
                t.Root.Width = box.W;
                t.Root.Height = box.H;
                t.Picture.Width = box.W;
                t.Picture.Height = box.H;
                t.At = box;
            }
            var came = fresh.Remove(tile.Voice, out var p);
            // Not shown until the person says yes: their initial, or their picture as a contact.
            if (!video.Showing)
            {
                came = false;
                t.Last = null;
            }
            // Their camera off, as the service says: their picture goes, their face waits in its place.
            if (Cameras.Off(model.CallVoices.GetValueOrDefault(tile.Voice)?.Camera))
            {
                came = false;
                if (t.Last != null || t.Picture.Source != null)
                {
                    t.Last = null;
                    t.Picture.Source = null;
                    t.Waiting.Visibility = Visibility.Visible;
                }
            }
            if (came)
            {
                t.Last = p;
            }
            if ((came || moved) && t.Last is { } last)
            {
                // Their picture fills the face, the middle kept.
                var cut = Pictures.Cut(last, Crop.For(last.Width, last.Height, (int)box.W, (int)box.H).In(last.Width, last.Height));
                Draw(ref t.Bitmap, cut);
                t.Picture.Source = t.Bitmap;
                t.Waiting.Visibility = Visibility.Collapsed;
            }
            ShowWhose(t, tile, video.Showing);
        }
        TheirCameraOff.Text = video.Showing ? "Nobody's camera is on" : Words.VideoNotShown;
        TheirCameraOff.Visibility = layout.Tiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        return layout.Corner() is { } on && faceTiles.TryGetValue(on.Voice, out var c) ? c.At : null;
    }

    /// <summary>A face's name, as the service names the voice; their picture as a contact until theirs comes; pinned or not.</summary>
    private void ShowWhose(FaceTile t, Tile tile, bool showing)
    {
        var whose = model.CallVoices.GetValueOrDefault(t.Voice);
        var name = CallVoice.NameOf(model.CallVoices, t.Voice);
        if (t.NameShown != name)
        {
            t.NameShown = name;
            t.Name.Text = name;
            t.Initial.Text = whose is { Name.Length: > 0 } ? whose.Name[..1].ToUpperInvariant() : "?";
        }
        var picture = whose?.Picture ?? "";
        if (t.PictureShown != picture)
        {
            t.PictureShown = picture;
            t.WaitingPicture.Source = null;
            t.WaitingPicture.Visibility = Visibility.Collapsed;
            if (picture.Length > 0 && File.Exists(picture))
            {
                try
                {
                    var b = new BitmapImage();
                    b.BeginInit();
                    b.CacheOption = BitmapCacheOption.OnLoad;
                    b.DecodePixelWidth = 144;
                    b.UriSource = new Uri(picture);
                    b.EndInit();
                    t.WaitingPicture.Source = b;
                    t.WaitingPicture.Visibility = Visibility.Visible;
                }
                catch (Exception e) when (e is IOException or NotSupportedException or UriFormatException)
                {
                }
            }
        }
        // What a screen reader hears of the face: whose, how large it is asked for, and pinned.
        var level = showing ? tile.Level : Faces.None;
        var said = (Cameras.Off(whose?.Camera) ? $"{name}: camera off"
                : $"{name}: camera, {(level == Faces.Large ? "large" : level == Faces.Small ? "small" : "not shown")}")
            + (tile.Pinned ? ", pinned" : "");
        if (t.Said != said)
        {
            t.Said = said;
            AutomationProperties.SetName(t.Picture, said);
            t.Pinned.Visibility = tile.Pinned ? Visibility.Visible : Visibility.Collapsed;
            t.Root.ToolTip = tile.Pinned ? "Click to let them go" : "Click to keep them large";
        }
    }

    /// <summary>
    /// Each face's name tag lifted just clear of the call's buttons where they
    /// would cover it, and back down when they fade.
    /// </summary>
    private void LiftNameTags(Box? row)
    {
        const double margin = 8;
        foreach (var t in faceTiles.Values)
        {
            if (t.At is not { } at)
            {
                continue;
            }
            var lift = Math.Round(CallControls.TagLift(at, t.NameBar.ActualWidth, t.NameBar.ActualHeight, margin, row));
            var m = new Thickness(margin, margin, margin, margin + lift);
            if (t.NameBar.Margin != m)
            {
                t.NameBar.Margin = m;
            }
        }
    }

    /// <summary>The faces gone, as the call ends.</summary>
    private void ClearFaces()
    {
        FacesRoom.Children.Clear();
        faceTiles.Clear();
        FacesRoom.Visibility = Visibility.Collapsed;
    }
}
