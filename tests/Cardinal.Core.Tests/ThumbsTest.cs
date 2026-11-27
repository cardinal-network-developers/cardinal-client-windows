using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>Which files in Files are drawn small, and under what name they are kept.</summary>
public class ThumbsTest
{
    private static FileEntry File(string name, long size = 1000, long time = 1) =>
        new(name, false, "", Size: size, Time: time);

    [Fact]
    public void Pictures_and_PDFs_are_drawn_small_and_nothing_else()
    {
        Assert.True(Thumbs.Drawn(File("photo.JPG"), "full"));
        Assert.True(Thumbs.Drawn(File("map.pdf"), "full"));
        Assert.False(Thumbs.Drawn(File("plan.txt"), "full"));
        Assert.False(Thumbs.Drawn(File("photo.jpg.txt"), "full"));
        Assert.False(Thumbs.Drawn(new FileEntry("Trip.jpg", true, ""), "full"));
        Assert.False(Thumbs.Drawn(new FileEntry("Sam.png", true, "", Who: I("ab")), "full"));
        Assert.False(Thumbs.Drawn(File("huge.png", Thumbs.AtMost + 1), "full"));
    }

    [Fact]
    public void On_demand_only_pictures_kept_as_they_come_are_drawn_so_a_folder_fetches_nothing()
    {
        Assert.True(Thumbs.Drawn(File("photo.png", Thumbs.KeptAsTheyCome), "on-demand"));
        Assert.False(Thumbs.Drawn(File("photo.png", Thumbs.KeptAsTheyCome + 1), "on-demand"));
        Assert.False(Thumbs.Drawn(File("map.pdf"), "on-demand"));
    }

    [Fact]
    public void A_file_changed_is_drawn_again()
    {
        var name = Thumbs.FileName("Trip/photo.png", File("photo.png"));
        Assert.Matches("^file-[0-9a-f]{16}\\.png$", name);
        Assert.Equal(name, Thumbs.FileName("Trip/photo.png", File("photo.png")));
        Assert.NotEqual(name, Thumbs.FileName("Trip/photo.png", File("photo.png", time: 2)));
        Assert.NotEqual(name, Thumbs.FileName("Trip/photo.png", File("photo.png", size: 2000)));
        Assert.NotEqual(name, Thumbs.FileName("photo.png", File("photo.png")));
    }

    [Fact]
    public void The_glyph_shows_until_a_small_picture_is_made()
    {
        var f = File("photo.png");
        Assert.True(f.ShowsIcon);
        Assert.False(f.HasThumb);
        Assert.True((f with { Thumb = "x.png" }).HasThumb);
    }

    [Fact]
    public void A_folder_dropped_is_said_and_left_out()
    {
        Assert.Equal("Trip is a folder: open it and add the files in it", Words.FolderNotAdded("Trip"));
    }
}
