using System.Text.RegularExpressions;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>
/// The glossary check: no word from glossary.md's "Never on everyday
/// screens" in a string a person can see, outside the places marked
/// technical (Details › Connection, Settings › Network, Technical details).
/// </summary>
public class GlossaryTest
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "glossary.md")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new InvalidOperationException("no glossary.md above the tests");
    }

    private static List<string> Section(string glossary, string heading)
    {
        var lines = glossary.Split('\n');
        var at = Array.FindIndex(lines, l => l.TrimEnd() == "## " + heading);
        Assert.True(at >= 0, $"glossary.md has no section {heading}");
        return lines.Skip(at + 1).TakeWhile(l => !l.StartsWith("## ", StringComparison.Ordinal))
            .Where(l => l.StartsWith("- ", StringComparison.Ordinal)).Select(l => l[2..].Trim()).ToList();
    }

    /// <summary>The strings a person can see in a file, by line, outside the technical places.</summary>
    internal static IEnumerable<(int Line, string Text)> Visible(string path)
    {
        var xaml = path.EndsWith(".xaml", StringComparison.Ordinal);
        var technical = false;
        var lines = File.ReadAllLines(path);
        for (var i = 0; i < lines.Length; i++)
        {
            var l = lines[i];
            if (l.Contains("glossary:technical-begin"))
            {
                technical = true;
            }
            if (l.Contains("glossary:technical-end"))
            {
                technical = false;
                continue;
            }
            if (technical || l.Contains("glossary:technical"))
            {
                continue;
            }
            var t = l.TrimStart();
            if (t.StartsWith("//", StringComparison.Ordinal) || t.StartsWith("<!--", StringComparison.Ordinal)
                || l.Contains("Log.Write(") || l.Contains("throw new") || t.StartsWith("[", StringComparison.Ordinal))
            {
                continue;
            }
            if (xaml)
            {
                foreach (Match m in Regex.Matches(l, @"\b(?:Text|Content|Header|ToolTip|Title|AutomationProperties\.Name|AutomationProperties\.HelpText)=""([^""]*)"""))
                {
                    var v = m.Groups[1].Value;
                    var format = Regex.Match(v, @"StringFormat='?((?:\{\d\}|[^,'}])*)");
                    if (format.Success)
                    {
                        yield return (i + 1, format.Groups[1].Value);
                    }
                    else if (!v.StartsWith('{'))
                    {
                        yield return (i + 1, v);
                    }
                }
            }
            else
            {
                foreach (Match m in Regex.Matches(l, @"(\$?)""((?:[^""\\]|\\.)*)"""))
                {
                    // What an interpolated string puts in is code, not words.
                    var v = m.Groups[1].Value == "$" ? Regex.Replace(m.Groups[2].Value, @"\{[^}]*\}", "{}") : m.Groups[2].Value;
                    // Protocol words (`host-offer`, `mailbox`) are one lowercase word.
                    if (v.Contains(' ') || v.Length > 0 && char.IsUpper(v[0]))
                    {
                        yield return (i + 1, v);
                    }
                }
            }
        }
    }

    [Fact]
    public void NoNeverWordOnEverydayScreens()
    {
        var root = Root();
        var glossary = File.ReadAllText(Path.Combine(root, "glossary.md"));
        var never = Section(glossary, "Never on everyday screens");
        var allowed = Section(glossary, "Allowed");
        Assert.NotEmpty(never);
        var files = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".xaml", StringComparison.Ordinal))
                && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();
        Assert.NotEmpty(files);
        var found = new List<string>();
        foreach (var file in files)
        {
            foreach (var (line, text) in Visible(file))
            {
                var plain = allowed.Aggregate(text, (t, a) => Regex.Replace(t, Regex.Escape(a), "", RegexOptions.IgnoreCase));
                foreach (var word in never)
                {
                    var options = char.IsUpper(word[0]) ? RegexOptions.None : RegexOptions.IgnoreCase;
                    if (Regex.IsMatch(plain, $@"(?<![\w-]){Regex.Escape(word)}(?![\w-])", options))
                    {
                        found.Add($"{Path.GetRelativePath(root, file)}:{line}: \"{word}\" in \"{text}\"");
                    }
                }
            }
        }
        Assert.True(found.Count == 0, "never-words on everyday screens:\n" + string.Join("\n", found));
    }

    [Fact]
    public void TheCheckFindsWhatItShould()
    {
        var path = Path.Combine(Path.GetTempPath(), $"glossary-{Guid.NewGuid():N}.xaml");
        File.WriteAllText(path, """
            <TextBlock Text="Sam hosts you" />
            <!-- glossary:technical-begin -->
            <TextBlock Text="Its router" />
            <!-- glossary:technical-end -->
            <Button Content="{Binding Name, StringFormat=About {0}}" />
            """);
        try
        {
            var seen = Visible(path).Select(v => v.Text).ToList();
            Assert.Equal(["Sam hosts you", "About {0}"], seen);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
