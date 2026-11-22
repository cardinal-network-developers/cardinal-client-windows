using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Cardinal.Core;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;

namespace Cardinal.Windows;

/// <summary>
/// This computer's camera, through Windows' MediaCapture: the newest picture
/// as it comes, for a call's video. With CARDINAL_UI_CAMERA=test no camera is
/// opened, and a moving test picture stands in (as in the GTK client).
/// </summary>
public sealed class Camera : ICamera
{
    private readonly MediaCapture capture;
    private readonly MediaFrameReader reader;
    private Picture? latest;

    private Camera(MediaCapture capture, MediaFrameReader reader)
    {
        this.capture = capture;
        this.reader = reader;
        reader.FrameArrived += OnFrame;
    }

    public static bool Test => Environment.GetEnvironmentVariable("CARDINAL_UI_CAMERA") == "test";

    /// <summary>
    /// Opens the camera; throws if there is none, or Windows' privacy settings
    /// keep it. The test picture is made at the size given: a group's call
    /// takes its camera larger, to cut two sizes from.
    /// </summary>
    public static ICamera Open(int width = CallVideo.Width, int height = CallVideo.Height)
    {
        if (Test)
        {
            return new TestCamera(width, height);
        }
        // On the call's sending thread, which waits for it.
        return OpenAsync().GetAwaiter().GetResult();
    }

    private static async Task<Camera> OpenAsync()
    {
        MediaFrameSourceGroup? group = null;
        MediaFrameSourceInfo? info = null;
        foreach (var g in await MediaFrameSourceGroup.FindAllAsync())
        {
            info = g.SourceInfos.FirstOrDefault(i => i.SourceKind == MediaFrameSourceKind.Color
                && i.MediaStreamType is global::Windows.Media.Capture.MediaStreamType.VideoPreview
                    or global::Windows.Media.Capture.MediaStreamType.VideoRecord);
            if (info != null)
            {
                group = g;
                break;
            }
        }
        if (group == null || info == null)
        {
            throw new InvalidOperationException("no camera");
        }
        var capture = new MediaCapture();
        try
        {
            await capture.InitializeAsync(new MediaCaptureInitializationSettings
            {
                SourceGroup = group,
                SharingMode = MediaCaptureSharingMode.SharedReadOnly,
                StreamingCaptureMode = StreamingCaptureMode.Video,
                MemoryPreference = MediaCaptureMemoryPreference.Cpu,
            });
            var source = capture.FrameSources[info.Id];
            // The format nearest what a call sends, no smaller where there is one.
            var format = source.SupportedFormats
                .Where(f => f.VideoFormat != null)
                .OrderBy(f => f.VideoFormat.Width < CallVideo.Width ? 1 : 0)
                .ThenBy(f => Math.Abs((int)f.VideoFormat.Width - CallVideo.Width) + Math.Abs((int)f.VideoFormat.Height - CallVideo.Height))
                .FirstOrDefault();
            if (format != null && source.Info.SourceGroup != null)
            {
                try
                {
                    await source.SetFormatAsync(format);
                }
                catch (Exception)
                {
                    // Shared with another app, the camera keeps its own format.
                }
            }
            var reader = await capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8);
            reader.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
            var camera = new Camera(capture, reader);
            if (await reader.StartAsync() != MediaFrameReaderStartStatus.Success)
            {
                camera.Dispose();
                throw new InvalidOperationException("the camera would not start");
            }
            return camera;
        }
        catch
        {
            capture.Dispose();
            throw;
        }
    }

    private void OnFrame(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
    {
        try
        {
            using var frame = sender.TryAcquireLatestFrame();
            var bitmap = frame?.VideoMediaFrame?.SoftwareBitmap;
            if (bitmap == null)
            {
                return;
            }
            using var bgra = bitmap.BitmapPixelFormat == BitmapPixelFormat.Bgra8
                ? SoftwareBitmap.Copy(bitmap)
                : SoftwareBitmap.Convert(bitmap, BitmapPixelFormat.Bgra8);
            int w = bgra.PixelWidth, h = bgra.PixelHeight;
            var bytes = new byte[w * h * 4];
            bgra.CopyToBuffer(bytes.AsBuffer());
            Volatile.Write(ref latest, new Picture(w, h, bytes));
        }
        catch (Exception e) when (e is COMException or ObjectDisposedException or ArgumentException)
        {
            // A picture missed: the next comes in a moment.
        }
    }

    public Picture? Latest() => Volatile.Read(ref latest);

    public void Dispose()
    {
        reader.FrameArrived -= OnFrame;
        try
        {
            reader.StopAsync().AsTask().Wait(TimeSpan.FromSeconds(2));
        }
        catch (Exception)
        {
            // Stopping a camera that went is no trouble.
        }
        reader.Dispose();
        capture.Dispose();
    }
}
