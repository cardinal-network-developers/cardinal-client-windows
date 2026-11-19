using System.IO;

namespace Cardinal.Windows;

/// <summary>
/// Files handed to Cardinal by a second start (Send to), for the one already
/// running: each handing a file of paths in %LOCALAPPDATA%\Cardinal
/// window\share, written whole before it is named so that it is never read
/// half written.
/// </summary>
public static class Inbox
{
    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cardinal window", "share");

    public static void Leave(IReadOnlyList<string> files)
    {
        Directory.CreateDirectory(Dir);
        var name = $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}";
        var part = Path.Combine(Dir, name + ".part");
        File.WriteAllLines(part, files);
        File.Move(part, Path.Combine(Dir, name + ".txt"));
    }

    /// <summary>What was handed over, oldest first, each taken once.</summary>
    public static List<List<string>> Take()
    {
        var all = new List<List<string>>();
        if (!Directory.Exists(Dir))
        {
            return all;
        }
        foreach (var f in Directory.GetFiles(Dir, "*.txt").Order(StringComparer.Ordinal))
        {
            try
            {
                var files = File.ReadAllLines(f).Where(l => l.Length > 0).ToList();
                File.Delete(f);
                if (files.Count > 0)
                {
                    all.Add(files);
                }
            }
            catch (IOException)
            {
                // Another window took it first.
            }
        }
        return all;
    }
}
