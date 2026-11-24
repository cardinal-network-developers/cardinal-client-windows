using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>
/// The call's buttons, and whether the others' video is shown. On a call with
/// video the buttons are one compact row on the bottom of the picture,
/// slimmer in a tall window, fading out after four seconds without the mouse,
/// the keyboard or a touch, and back with any of those; otherwise they are
/// under the call's name, as before. Seeing the others' video is the
/// person's choice each call: Show video, or Show on the quiet line that
/// says who is sharing; Hide video goes back.
/// </summary>
public partial class MainWindow
{
    private readonly DispatcherTimer barIdle = new() { Interval = CallControls.FadeAfter };
    /// <summary>Whether the buttons are the compact row on the picture, and whether it is out.</summary>
    private bool barCompact, barOut = true;
    private bool? barPortrait;
    private Point? lastPointer;
    /// <summary>Whether the person said yes to seeing the others' video on this call.</summary>
    private bool videoShown;
    /// <summary>Whether the person hid the others' video since last turning their camera on: then it is not shown by itself.</summary>
    private bool hiddenByHand;

    /// <summary>Called once, from the constructor.</summary>
    private void SetUpCallBar()
    {
        barIdle.Tick += (_, _) =>
        {
            // Not while the pointer rests on it or a button of it has the keyboard.
            if (barCompact && !CallBar.IsMouseOver && !CallBar.IsKeyboardFocusWithin)
            {
                FadeBar();
            }
        };
        PreviewMouseMove += (_, e) =>
        {
            // WPF says the mouse moved also when what is under it moved.
            var at = e.GetPosition(this);
            if (lastPointer != at)
            {
                lastPointer = at;
                WakeBar();
            }
        };
        PreviewMouseDown += (_, _) => WakeBar();
        PreviewKeyDown += (_, _) => WakeBar();
        PreviewTouchDown += (_, _) => WakeBar();
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AppModel.CallHasVideo) or nameof(AppModel.CallState))
            {
                PlaceCallBar();
            }
        };
        SizeChanged += (_, _) => PlaceCallBar();
    }

    /// <summary>The buttons where they belong: on the picture of a live call with video, else under the name.</summary>
    private void PlaceCallBar()
    {
        var compact = model.CallHasVideo && model.CallState == "live";
        var portrait = CallControls.Portrait(ActualWidth, ActualHeight);
        if (compact == barCompact && (!compact || portrait == barPortrait))
        {
            return;
        }
        if (compact != barCompact)
        {
            ((Panel)CallBar.Parent).Children.Remove(CallBar);
            if (compact)
            {
                TheirVideoStage.Children.Add(CallBar);
            }
            else
            {
                CallPage.Children.Insert(CallPage.Children.IndexOf(CallBarGap) + 1, CallBar);
            }
            barCompact = compact;
            CallBarGap.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            // The room grows into where the buttons were.
            SizeVideoRoom(((FrameworkElement)CallPage.Parent).RenderSize);
        }
        barPortrait = compact ? portrait : null;
        CallBar.Background = compact ? new SolidColorBrush(Color.FromArgb(0xB8, 0x18, 0x18, 0x18)) : null;
        CallBar.Padding = compact ? new Thickness(portrait ? 4 : 6) : new Thickness(0);
        CallBar.Margin = compact ? new Thickness(0, 0, 0, CallControls.Gap) : new Thickness(0);
        CallBar.HorizontalAlignment = compact ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        var shown = CallButtons.Children.OfType<Control>().ToList();
        foreach (var b in shown)
        {
            if (compact)
            {
                b.MinWidth = 0;
                b.FontSize = portrait ? 11.5 : 12.5;
                b.Padding = portrait ? new Thickness(8, 2, 8, 3) : new Thickness(12, 4, 12, 5);
                b.Margin = new Thickness(0, 0, b == shown[^1] ? 0 : portrait ? 4 : 6, 0);
                b.ClearValue(MinHeightProperty);
            }
            else
            {
                b.MinWidth = 120;
                b.MinHeight = 48;
                b.ClearValue(FontSizeProperty);
                b.ClearValue(PaddingProperty);
                // End call set apart from the rest.
                b.Margin = b == EndCallButton ? new Thickness(12, 0, 0, 0) : new Thickness(0, 0, b == shown[^1] ? 0 : 12, 0);
            }
        }
        if (compact)
        {
            WakeBar();
        }
        else
        {
            barIdle.Stop();
            CallBar.BeginAnimation(OpacityProperty, null);
            CallBar.Opacity = 1;
            CallBar.IsHitTestVisible = true;
            barOut = true;
        }
    }

    /// <summary>The row back, for another four seconds.</summary>
    private void WakeBar()
    {
        if (!barCompact)
        {
            return;
        }
        barIdle.Stop();
        barIdle.Start();
        if (!barOut)
        {
            barOut = true;
            CallBar.IsHitTestVisible = true;
            CallBar.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(150)));
        }
    }

    private void FadeBar()
    {
        barIdle.Stop();
        if (!barOut)
        {
            return;
        }
        barOut = false;
        // Faded, a click on the picture is the picture's, not a hidden button's.
        CallBar.IsHitTestVisible = false;
        CallBar.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(400)));
    }

    /// <summary>
    /// The row on the bottom of the room, kept off the self-view if it can be;
    /// gives where it is, in the room, while it is out.
    /// </summary>
    private Box? PlaceRow(Box room)
    {
        if (!barCompact)
        {
            return null;
        }
        var self = MyVideoShown.Visibility == Visibility.Visible
            ? new Box(MyVideoShown.Margin.Left, MyVideoShown.Margin.Top, MyVideo.Width, MyVideo.Height)
            : (Box?)null;
        // Only a self-view down where the row is is in its way.
        var rowTop = room.H - CallControls.Gap - CallBar.ActualHeight;
        if (self is { } s && s.Bottom < rowTop)
        {
            self = null;
        }
        var x = Math.Round(CallControls.RowX(room.W, CallBar.ActualWidth, self));
        if (CallBar.Margin.Left != x)
        {
            CallBar.Margin = new Thickness(x, 0, 0, CallControls.Gap);
        }
        return barOut ? new Box(x, rowTop, CallBar.ActualWidth, CallBar.ActualHeight) : null;
    }

    /// <summary>
    /// Show video, Show on the quiet line, or Hide video: the others' video,
    /// as the person chose. Between two the window answers again, so that
    /// theirs is sent here or stops; if the service does not take that, it
    /// stays as it was and says why.
    /// </summary>
    private async void OnShowVideo(object sender, RoutedEventArgs e)
    {
        var show = !videoShown || sender == SharingShow;
        if (show == videoShown)
        {
            return;
        }
        if (sound?.Video is { Group: false } && !await model.TakeVideoAsync(show))
        {
            return;
        }
        hiddenByHand = !show;
        await ShownAsync(show);
    }

    /// <summary>The others' video shown here, or not: the buttons, the pictures, and the viewport said.</summary>
    private async Task ShownAsync(bool show)
    {
        videoShown = show;
        VideoButton.Content = videoShown ? Words.HideVideo : Words.ShowVideo;
        VideoButton.ToolTip = videoShown ? "Stop showing the others' video" : "See the others' video on this call";
        if (sound?.Video is { } video)
        {
            video.Showing = videoShown;
        }
        if (!videoShown)
        {
            HideTheirs();
        }
        DrawVideo();
        await SayViewportAsync();
    }

    /// <summary>Their picture gone from the window: between two, the room says so; in a group, each face is their initial again.</summary>
    private void HideTheirs()
    {
        TheirVideo.Source = null;
        TheirVideo.Visibility = Visibility.Collapsed;
        TheirCameraOff.Visibility = Visibility.Visible;
        foreach (var t in faceTiles.Values)
        {
            t.Last = null;
            t.Picture.Source = null;
            t.Waiting.Visibility = Visibility.Visible;
        }
    }

    /// <summary>
    /// The quiet line, while video is not shown: between two, that theirs is
    /// hidden, since nothing of it comes to say whether their camera is on;
    /// in a group, who is sharing theirs, as pictures of theirs come, or with
    /// nobody known to, that video on it is not shown. Gone once shown.
    /// Where the service says whose camera is on (basics/video.md,
    /// "Cameras"), it asks only once someone's comes on, and never while this
    /// person's own camera is on: then the others' video shows by itself.
    /// </summary>
    private void ShowSharing(CallVideo video)
    {
        var known = Cameras.Known(video.Group, model.CallTheirCamera, model.CallVoices);
        if (Cameras.ShowsItself(known, video.Camera, videoShown, hiddenByHand))
        {
            // Between two the service takes their video itself while this
            // person's camera is on: nothing to answer here.
            _ = ShownAsync(true);
        }
        var unseen = video.Group && !video.Showing
            ? video.SharingUnseen().Select(v => CallVoice.NameOf(model.CallVoices, v)).ToList()
            : [];
        var text = Cameras.Line(video.Group, video.Showing, video.Camera, model.CallName, model.CallTheirCamera,
            model.CallVoices, unseen);
        if (SharingText.Text != text)
        {
            SharingText.Text = text;
            SharingLine.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    /// <summary>As a call starts or ends: nothing of theirs shown until the person says yes.</summary>
    private void ResetVideoShown()
    {
        videoShown = false;
        hiddenByHand = false;
        VideoButton.Content = Words.ShowVideo;
        VideoButton.ToolTip = "See the others' video on this call";
        SharingText.Text = "";
        SharingLine.Visibility = Visibility.Collapsed;
    }
}
