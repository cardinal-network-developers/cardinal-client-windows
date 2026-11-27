using Cardinal.Core;
using Cardinal.Core.Typed;
using Xunit;
using Fake = Cardinal.Core.Tests.TypedTest.Fake;

namespace Cardinal.Core.Tests;

/// <summary>
/// The typed pager (ServiceLink.AskAsync(Args)), against services of the
/// test's own, by the crate's paging rules as the export gives them: pages
/// joined, back from the newest, past what is too large, every item too
/// large, a page that adds nothing, and what asks for one page.
/// </summary>
public class TypedPagesTest
{
    private static Value.Record Page(IEnumerable<string> names, bool more, long? next)
    {
        var r = new Value.Record().With(0, 0).With(2, new Value.List([.. names.Select(TypedTest.Talk)])).With(3, Value.Of(more));
        return next is { } n ? r.With(4, n) : r;
    }

    private static Value.Record TooLarge(long at, string why = "") =>
        new Value.Record().With(0, Interface.TooLarge).With(1, why).With(2, at);

    private static long? After(Value.Record asked) => asked.Uint(1);

    [SkippableFact]
    public async Task PagesAreAskedAfterTheLastOnOneConnectionAndJoined()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        string[] all = ["Ana", "Bo", "Cy", "Di", "Ed"];
        await using var fake = new Fake(asked =>
        {
            var after = (int)(After(asked) ?? 0);
            var page = all.Skip(after).Take(2).ToList();
            var more = after + page.Count < all.Length;
            return Page(page, more, more ? after + page.Count : null);
        });
        var link = ServiceLink.At(fake.Path);
        var got = await link.AskAsync(new Asks.Conversations());
        Assert.Equal(all, got.Conversations.Select(c => c.Name));
        Assert.Equal(["{0: 33}", "{0: 33, 1: 2}", "{0: 33, 1: 4}"], fake.Asked);
        Assert.Equal((false, (long?)null), (got.More, got.Next));
        Assert.Equal(0, link.LeftOut);
    }

    [SkippableFact]
    public async Task ArgumentsThatAskForOnePageGetThatPageAsItCame()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        await using var fake = new Fake(asked => Page(["Ana", "Bo"], true, (After(asked) ?? 0) + 2));
        var link = ServiceLink.At(fake.Path);
        // `after` or `limit` (the export's one_page) ask for one page.
        var after = await link.AskAsync(new Asks.Conversations(after: 0));
        Assert.Equal((true, (long?)2), (after.More, after.Next));
        var limit = await link.AskAsync(new Asks.Conversations(limit: 2));
        Assert.Equal((true, (long?)2), (limit.More, limit.Next));
        Assert.Equal(["{0: 33, 1: 0}", "{0: 33, 2: 2}"], fake.Asked);
    }

    [SkippableFact]
    public async Task AnItemTooLargeIsLeftOutAndTheRestAskedPastIt()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Cy, at 2, is too large for a message on her own.
        string[] all = ["Ana", "Bo", "Cy", "Di", "Ed"];
        await using var fake = new Fake(asked =>
        {
            var after = (int)(After(asked) ?? 0);
            if (after == 2)
            {
                return TooLarge(2, "item 2 is too large");
            }
            var page = all.Skip(after).TakeWhile(n => n != "Cy").Take(2).ToList();
            if (page.Count == 0)
            {
                page = all.Skip(after).Take(2).ToList();
            }
            var more = after + page.Count < all.Length;
            return Page(page, more, more ? after + page.Count : null);
        });
        var link = ServiceLink.At(fake.Path);
        var got = await link.AskAsync(new Asks.Conversations());
        Assert.Equal(["Ana", "Bo", "Di", "Ed"], got.Conversations.Select(c => c.Name));
        Assert.Equal(["{0: 33}", "{0: 33, 1: 2}", "{0: 33, 1: 3}"], fake.Asked);
        Assert.Equal(1, link.LeftOut);
    }

    [SkippableFact]
    public async Task AnItemTooLargeBeforeWhereThePageBeganEndsTheAsking()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // A service that names item 0 whatever was asked: going past it would
        // not move the asking on (`at` less than `after`), so that error is the answer.
        await using var fake = new Fake(asked => After(asked) is null ? Page(["Ana"], true, 1) : TooLarge(0, "item 0 is too large"));
        var link = ServiceLink.At(fake.Path);
        var e = await Assert.ThrowsAsync<ServiceError>(() => link.AskAsync(new Asks.Conversations()));
        Assert.Equal(("item 0 is too large", Interface.TooLarge, (long?)0), (e.Message, e.Status, e.At));
        Assert.Equal(["{0: 33}", "{0: 33, 1: 1}"], fake.Asked);
    }

    [SkippableFact]
    public async Task AListingWhoseEveryItemIsTooLargeIsAnsweredEmpty()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Three items, each too large: each left out, and the page past the
        // last is empty, as any page past the last is.
        await using var fake = new Fake(asked => (After(asked) ?? 0) is var a && a < 3 ? TooLarge(a) : Page([], false, null));
        var link = ServiceLink.At(fake.Path);
        var got = await link.AskAsync(new Asks.Conversations());
        Assert.Empty(got.Conversations);
        Assert.Equal((false, (long?)null), (got.More, got.Next));
        Assert.Equal(3, link.LeftOut);
        Assert.Equal(["{0: 33}", "{0: 33, 1: 1}", "{0: 33, 1: 2}", "{0: 33, 1: 3}"], fake.Asked);
        // Its refusal said with no why is its status's name.
        await using var one = new Fake(_ => TooLarge(0));
        var e = await Assert.ThrowsAsync<ServiceError>(() => ServiceLink.At(one.Path).AskAsync(new Asks.Conversations(after: 0)));
        Assert.Equal("too large", e.Message);
    }

    [SkippableFact]
    public async Task APageThatAddsNothingEndsTheAsking()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // A service that says more comes, after an empty page, for ever.
        await using var fake = new Fake(asked => After(asked) is null ? Page(["Ana"], true, 1) : Page([], true, (After(asked) ?? 0) + 1));
        var link = ServiceLink.At(fake.Path);
        var got = await link.AskAsync(new Asks.Conversations());
        Assert.Equal(["Ana"], got.Conversations.Select(c => c.Name));
        Assert.Equal(["{0: 33}", "{0: 33, 1: 1}"], fake.Asked);
    }

    private static Value.Record Said(byte id) => new Value.Record().With(1, new Value.List([])).With(2, Value.Of(false))
        .With(4, Enumerable.Repeat(id, 16).ToArray()).With(5, Value.Of(false)).With(7, new Value.List([])).With(11, $"m{id}");

    [SkippableFact]
    public async Task AConversationComesBackFromTheNewestPastWhatIsTooLarge()
    {
        Skip.If(OperatingSystem.IsWindows(), "the service listens on a pipe there");
        // Messages 1 to 6, two to a page back from the newest, 4 too large.
        Value.Record Answer(Value.Record asked)
        {
            var before = asked[3] is Value.Bytes b ? b.B[0] : 7;
            if (before == 5)
            {
                return new Value.Record().With(0, Interface.TooLarge).With(1, "").With(2, 3).With(3, Enumerable.Repeat((byte)4, 16).ToArray());
            }
            var ids = Enumerable.Range(1, 6).Select(i => (byte)i).Where(i => i < before).TakeLast(before == 4 ? 3 : 2).ToList();
            var more = ids[0] > 1;
            var r = new Value.Record().With(0, 0).With(3, new Value.List([.. ids.Select(Said)])).With(4, "Ana").With(5, Value.Of(more));
            return more ? r.With(6, Enumerable.Repeat(ids[0], 16).ToArray()) : r;
        }
        await using var fake = new Fake(Answer);
        var link = ServiceLink.At(fake.Path);
        var got = await link.AskAsync(new Asks.Messages(who: Interface.IdOf("0102030405060708")));
        Assert.Equal(["m1", "m2", "m3", "m5", "m6"], got.Messages.Select(m => m.Text));
        Assert.Equal((false, null, "Ana"), (got.More, got.Next, got.Name));
        Assert.Equal(1, link.LeftOut);
        Assert.Equal(3, fake.Asked.Count);
        // Before an id it was asked before already: that error is the answer.
        await using var stuck = new Fake(asked => asked[3] is Value.Bytes
            ? new Value.Record().With(0, Interface.TooLarge).With(1, "").With(2, 0).With(3, ((Value.Bytes)asked[3]!).B)
            : new Value.Record().With(0, 0).With(3, new Value.List([Said(9)])).With(5, Value.Of(true)).With(6, Enumerable.Repeat((byte)9, 16).ToArray()));
        var e = await Assert.ThrowsAsync<ServiceError>(() => ServiceLink.At(stuck.Path).AskAsync(new Asks.Messages(who: Interface.IdOf("01"))));
        Assert.Equal(Interface.TooLarge, e.Status);
        Assert.Equal(2, stuck.Asked.Count);
        // `before` or `limit` ask for one page: the newest, as it came.
        await using var once = new Fake(Answer);
        var newest = await ServiceLink.At(once.Path).AskAsync(new Asks.Messages(who: Interface.IdOf("01"), limit: 2));
        Assert.Equal(["m5", "m6"], newest.Messages.Select(m => m.Text));
        Assert.True(newest.More);
        Assert.Single(once.Asked);
    }
}
