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
                // On a voice call Camera stays, disabled, saying why.
                var why = model.CallHasVideo ? "" : Words.VoiceOnlyCamera;
                CameraButton.ToolTip = why.Length > 0 ? why : "Show them your camera (Ctrl+Shift+O)";
                System.Windows.Automation.AutomationProperties.SetHelpText(CameraButton, why);
                PlaceCallBar();
            }
        };
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AppModel.AddPeopleShown) or nameof(AppModel.CallInGroup))
            {
                ShowAdd();
            }
        };
        SizeChanged += (_, _) => PlaceCallBar();
        ShowAdd();
    }

    /// <summary>
    /// The call's people button: between two, Add people ("Add" in the
    /// compact row over video); on a group call, Who is in it, which opens
    /// who is in the group over the call, with Ring and Add people there, so
    /// that nothing is stacked below the picture.
    /// </summary>
    private void ShowAdd()
    {
        var group = model.CallGroupId != null;
        var name = group ? CallGroups.WhoIsInIt : CallGroups.AddPeople;
        AddPeopleButton.Content = group ? CallGroups.WhoIsInIt : barCompact ? CallGroups.AddShort : CallGroups.AddPeople;
        AddPeopleButton.Tag = group ? "\uE716" : "\uE8FA";
        AddPeopleButton.ToolTip = name;
        System.Windows.Automation.AutomationProperties.SetName(AddPeopleButton, name);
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
        ShowAdd();
        CallBar.Background = compact ? new SolidColorBrush(Color.FromArgb(0xB8, 0x18, 0x18, 0x18)) : null;
        CallBar.Padding = compact ? new Thickness(portrait ? 4 : 6, 3, portrait ? 4 : 6, 3) : new Thickness(0);
        CallBar.Margin = compact ? new Thickness(0, 0, 0, CallControls.Gap) : new Thickness(0);
        CallBar.HorizontalAlignment = compact ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        // On the picture the row is dark whatever the theme: its words white, its circles light on it.
        var r = CallButtons.Resources;
        foreach (var (key, light) in OnVideo)
        {
            if (compact)
            {
                r[key] = new SolidColorBrush(light);
            }
            else
            {
                r.Remove(key);
            }
        }
        var shown = CallButtons.Children.OfType<Control>().ToList();
        foreach (var b in shown)
        {
            if (compact)
            {
                // Smaller circles, the same words under them; slimmer still in a tall window.
                // Low enough that a click on the middle of a small face along the bottom is the face's.
                CallLook.SetSize(b, portrait ? 32 : 34);
                b.MinWidth = portrait ? 56 : 64;
                b.FontSize = portrait ? 10.5 : 11;
                b.Padding = new Thickness(2, 0, 2, 0);
                b.Margin = new Thickness(0);
            }
            else
            {
                b.ClearValue(CallLook.SizeProperty);
                b.ClearValue(MinWidthProperty);
                b.ClearValue(FontSizeProperty);
                b.ClearValue(PaddingProperty);
                // End call set apart from the rest.
                b.Margin = b == EndCallButton ? new Thickness(20, 0, 0, 0) : new Thickness(0, 0, b == shown[^1] ? 0 : 8, 0);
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

    /// <summary>The theme's colours the row gives itself on the picture, and theirs there.</summary>
    private static readonly (string Key, Color Color)[] OnVideo =
    [
        ("TextFillColorPrimaryBrush", Colors.White),
        ("ControlFillColorDefaultBrush", Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF)),
        ("ControlStrokeColorDefaultBrush", Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)),
        ("SolidBackgroundFillColorBaseBrush", Color.FromRgb(0x20, 0x20, 0x20)),
    ];

    /// <summary>
    /// Speaker: where the call is heard. A computer has no earpiece and
    /// loudspeaker to switch between, so it lists Windows' sound outputs,
    /// the one chosen ticked; the choice holds for the next calls too.
    /// </summary>
    private void OnSpeaker(object sender, RoutedEventArgs e)
    {
        var outputs = Sound.Outputs();
        var items = new List<ActionMenu.Item?>
        {
            new(Words.DefaultOutput, () => HearOn(-1), "Hear the call on " + Words.DefaultOutput,
                Glyph: Sound.Output == -1 ? "\uE73E" : ""),
        };
        if (outputs.Count == 0)
        {
            items.Add(new(Words.NoOutputs, () => { }, Glyph: ""));
        }
        for (var i = 0; i < outputs.Count; i++)
        {
            var n = i;
            items.Add(new(outputs[i], () => HearOn(n), "Hear the call on " + outputs[i], Glyph: Sound.Output == n ? "\uE73E" : ""));
        }
        ActionMenu.Show(SpeakerButton, PlacementMode.Top, items, "Where you hear the call");
    }

    private void HearOn(int output)
    {
        if (sound != null)
        {
            sound.HearOn(output);
        }
        else
        {
            Sound.ChooseOutput(output);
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

/// <summary>The size of a call button's circle, in pixels.</summary>
public static class CallLook
{
    public static readonly DependencyProperty SizeProperty = DependencyProperty.RegisterAttached(
        "Size", typeof(double), typeof(CallLook), new FrameworkPropertyMetadata(56.0));

    public static double GetSize(DependencyObject o) => (double)o.GetValue(SizeProperty);

    public static void SetSize(DependencyObject o, double size) => o.SetValue(SizeProperty, size);
}
