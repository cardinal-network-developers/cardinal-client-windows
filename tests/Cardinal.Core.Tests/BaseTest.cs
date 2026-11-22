using System.Text.Json;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>
/// The base encoding against the node's vectors (vectors/encoding.json, from
/// the node's own; CARDINAL_VECTORS names another directory of them).
/// </summary>
public class BaseTest
{
    private static JsonElement Vectors()
    {
        var dir = Environment.GetEnvironmentVariable("CARDINAL_VECTORS") is { Length: > 0 } d
            ? d
            : Path.Combine(AppContext.BaseDirectory, "vectors");
        return JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "encoding.json"))).RootElement;
    }

    [Fact]
    public void EveryValidVectorDecodesEncodesAgainAndRendersAsGiven()
    {
        var valid = Vectors().GetProperty("valid").EnumerateArray().ToList();
        Assert.NotEmpty(valid);
        foreach (var v in valid)
        {
            var name = v.GetProperty("name").GetString();
            var hex = v.GetProperty("hex").GetString()!;
            var value = Value.Decode(Convert.FromHexString(hex));
            Assert.True(hex == Convert.ToHexStringLower(value.Encode()), $"{name}: encoded again");
            Assert.True(v.GetProperty("text").GetString() == value.Render(), $"{name}: {value.Render()}");
        }
    }

    [Fact]
    public void EveryInvalidVectorIsRefusedForTheRuleItBreaks()
    {
        var invalid = Vectors().GetProperty("invalid").EnumerateArray().ToList();
        Assert.NotEmpty(invalid);
        foreach (var v in invalid)
        {
            var name = v.GetProperty("name").GetString();
            var e = Assert.Throws<Malformed>(() => Value.Decode(Convert.FromHexString(v.GetProperty("hex").GetString()!)));
            Assert.True(v.GetProperty("error").GetString() == e.Rule, $"{name}: {e.Rule}");
        }
    }

    [Fact]
    public void TheSpecsExampleIsWrittenAsTheSpecWritesIt()
    {
        var r = new Value.Record().With(3, "Ana").With(0, 6).With(1, new byte[] { 0x0a, 0x0b });
        Assert.Equal("1d003001120a0b031b416e61", Convert.ToHexStringLower(r.Encode()));
        Assert.Equal("{0: 6, 1: h'0a0b', 3: \"Ana\"}", r.Render());
        Assert.Equal("f9ffffffffffffff7f", Convert.ToHexStringLower(Value.Of(Value.Min).Encode()));
        Assert.Throws<ArgumentOutOfRangeException>(() => Value.Of(Value.Max + 1));
    }
}
