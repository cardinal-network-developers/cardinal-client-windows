using Cardinal.Core.Typed;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>
/// The simplified specification at interface 4, held to the interface's
/// own records: what programs ask (D105), reaching a contact again (D109),
/// whom an invitation is meant for (D110), and a device on older software
/// (D113); and that nothing public is said (D102).
/// </summary>
public class SimplifiedTest
{
    private static readonly byte[] Garden = Enumerable.Repeat((byte)0x0a, 32).ToArray();
    private static readonly byte[] Choir = Enumerable.Repeat((byte)0x0b, 32).ToArray();
    private static readonly byte[] Ana = Enumerable.Repeat((byte)0xa1, 32).ToArray();

    [Fact]
    public void The_window_speaks_interface_4()
    {
        Assert.Equal(4, Simplified.Api);
        Assert.Equal(4, Descs.Version);
        // The one a window made for 3 sent is gone: group-create sends no history (D111).
        Assert.Null(typeof(Asks.GroupCreate).GetField("History"));
    }

    [Fact]
    public void Watch_tells_what_an_invitation_did_and_says_it_once()
    {
        var changed = News.Of(new Value.Record().With(0, 1).With(1, 7).Encode());
        Assert.IsType<News.Changed>(changed);
        Assert.Null(changed!.Said);

        var reached = Assert.IsType<News.Reached>(News.Of(new Value.Record().With(0, 2).With(1, Ana).With(2, "Ana").Encode()));
        Assert.Equal(new Id(Ana), reached.Who);
        Assert.Equal("Reached Ana again.", reached.Said);

        var made = Assert.IsType<News.NewContact>(News.Of(new Value.Record().With(0, 3).With(1, Ana).With(2, "Bob")
            .With(3, "Thunder").With(4, "Bob").Encode()));
        Assert.Equal("You meant this for Bob. They call themselves Thunder.", made.Said);
        // The same name, or none said, is nothing to say: the contact is in the list.
        Assert.Null(News.Of(new Value.Record().With(0, 3).With(1, Ana).With(2, "Bob").With(3, "bob").With(4, "Bob").Encode())!.Said);
        Assert.Null(News.Of(new Value.Record().With(0, 3).With(1, Ana).With(2, "Bob").With(3, "Bob").Encode())!.Said);
        Assert.Null(Simplified.NewContactLine(null, "Thunder"));
        Assert.Null(Simplified.NewContactLine("  ", "Thunder"));
        // An event this window does not know says nothing; a broken one neither.
        Assert.Null(News.Of(new Value.Record().With(0, 99).With(1, 1).Encode()));
        Assert.Null(News.Of([0xff]));
    }

    [Fact]
    public void An_invitation_says_whom_it_is_for_and_reaching_someone_again_says_so()
    {
        var made = Asked.Invite(false, "", "  Bob ");
        Assert.Equal("Bob", made.MeantFor);
        Assert.Null(Asked.Invite(false, "", "").MeantFor);
        Assert.Null(Asked.Invite(true, "10.0.0.2:7171").MeantFor);
        Assert.Equal("Your invitation for Bob is ready. Send it the way you would send a house key: whoever uses it "
            + "becomes your contact.", Simplified.InvitationReady("Bob"));
        Assert.Equal("Send it the way you would send a house key: whoever uses it becomes your contact.",
            Simplified.InvitationReady(" "));
        Assert.Equal("Who is it for? (optional)", Simplified.MeantFor);
        Assert.Equal("Reached Ana again.", Simplified.ReachedAgain("Ana"));
        var again = new Records.AcceptReply("Ana", null, true);
        Assert.True(again.Again);
    }

    [Fact]
    public void A_device_on_older_software_says_to_update_it()
    {
        var old = Device.From(new Records.Device(null, null, null, new byte[8], "Olga's phone", false, "device", false,
            null, null, null, null, true));
        Assert.Equal("Runs an older version, which cannot sync with this one: update it.", old.OldSoftware);
        var now = Device.From(new Records.Device(null, null, null, new byte[8], "Olga's laptop", true, "device", false,
            null, null, null, null, null));
        Assert.Equal("", now.OldSoftware);
        Assert.NotEqual(old with { Name = "x" }, now with { Name = "x" });
    }

    private static Records.AppQuestion Q(string asks, string? role = null, params (string Name, byte[] Space)[] spaces) =>
        new(asks, 7, "Calendar", "/usr/bin/cardinal-calendar", role, "Calendar asks to see one of your calendars.",
            spaces.Length == 0 && asks != "space" ? null : spaces.Select(s => new Records.AppSpace(s.Name, s.Space)).ToList());

    [Fact]
    public void A_program_asking_for_a_space_is_given_the_one_picked()
    {
        var q = AppQuestion.From(Q("space", null, ("Ana's calendar", Garden), ("Choir dates", Choir)));
        Assert.Equal("Calendar asks to use one of your things", q.Title);
        Assert.Equal("Asked by /usr/bin/cardinal-calendar", q.AskedBy);
        Assert.Equal(["Ana's calendar", "Choir dates"], q.Spaces.Select(s => s.Name));
        Assert.Equal("Allow", q.Yes);
        // Nothing picked of two: no yes yet. One picked: that one, and no other.
        Assert.Null(q.Picked(null));
        Assert.False(q.CanSayYes(null, 0));
        Assert.True(q.CanSayYes(new Id(Choir), 0));
        Assert.False(q.CanSayYes(new Id(Ana), 0));
        var yes = q.Answer(true, new Id(Choir));
        Assert.Equal(7, yes.Id);
        Assert.True(yes.Yes);
        Assert.Equal(new Ref.Id(Choir), yes.Space);
        Assert.Null(yes.People);
        Assert.Null(yes.Role);
        // A no names nothing.
        var no = q.Answer(false, new Id(Choir));
        Assert.False(no.Yes);
        Assert.Null(no.Space);
        // The only one listed is the one picked, as the service takes a yes without space.
        var one = AppQuestion.From(Q("space", null, ("Ana's calendar", Garden)));
        Assert.Equal(new Id(Garden), one.Picked(null));
        Assert.True(one.CanSayYes(null, 0));
        Assert.Equal(new Ref.Id(Garden), one.Answer(true).Space);
        // None listed: none can be picked.
        Assert.False(AppQuestion.From(Q("space")).CanSayYes(null, 0));
        // A space with no name is still listed, and said so.
        Assert.Equal(Simplified.Unnamed, AppQuestion.From(Q("space", null, ("", Garden))).Spaces[0].Name);
        // The same question asked again is the same, so that its dialog stays.
        Assert.Equal(q, AppQuestion.From(Q("space", null, ("Ana's calendar", Garden), ("Choir dates", Choir))));
    }

    [Fact]
    public void A_program_asking_to_start_something_or_share_is_answered_as_it_asks()
    {
        var start = AppQuestion.From(Q("new-space"));
        Assert.Equal("Calendar asks to start something new", start.Title);
        Assert.True(start.CanSayYes(null, 0));
        var yes = start.Answer(true, new Id(Garden), [new Id(Ana)], "writer");
        Assert.Null(yes.Space);
        Assert.Null(yes.People);
        Assert.Null(yes.Role);

        var share = AppQuestion.From(Q("share", "writer"));
        Assert.Equal("Calendar asks to share", share.Title);
        Assert.Equal("Share", share.Yes);
        Assert.False(share.CanSayYes(null, 0));
        Assert.True(share.CanSayYes(null, 1));
        Assert.Equal(1, share.RoleAt);
        Assert.Equal(0, AppQuestion.From(Q("share")).RoleAt);
        var shared = share.Answer(true, null, [new Id(Ana)], "reader");
        Assert.Equal([new Ref.Id(Ana)], shared.People!);
        Assert.Equal("reader", shared.Role);
        Assert.Equal(["They can see it", "They can see and change it"], Simplified.Roles.Select(r => r.Words));
    }

    private static Records.Approval A(string name, string covers, byte[]? space, bool change = false, bool revoked = false,
        bool here = false, string? device = "laptop") =>
        new(change, covers, device, new byte[32], Enumerable.Repeat((byte)name.Length, 16).ToArray(), name,
            "/usr/bin/" + name.ToLowerInvariant(), revoked, here, space);

    [Fact]
    public void Approvals_are_listed_by_the_space_each_covers_old_ones_last()
    {
        var all = new[]
        {
            A("Calendar", "Ana's calendar", Garden, change: true, here: true),
            A("Old thing", "nothing now", null),
            A("Planner", "Choir dates", Choir, revoked: true, device: null),
            A("Viewer", "Ana's calendar", Garden),
        }.Select(Approval.From).ToList();
        var by = ApprovedSpace.By(all);
        Assert.Equal(["Ana's calendar", "Choir dates", Simplified.OldApprovals], by.Select(b => b.Heading));
        Assert.Equal(["Calendar", "Viewer"], by[0].Approvals.Select(a => a.Name));
        Assert.Equal("May see and change it, on this device", by[0].Approvals[0].Line);
        Assert.Equal("May see it, on laptop", by[0].Approvals[1].Line);
        Assert.Equal("Revoked: may see it, on another of your devices", by[1].Approvals[0].Line);
        Assert.False(by[1].Approvals[0].CanRevoke);
        Assert.Equal("Covers nothing, on laptop", by[2].Approvals[0].Line);
        Assert.True(by[2].Approvals[0].CanRevoke);
        Assert.Equal("Revoke Viewer", by[0].Approvals[1].RevokeName);
        Assert.Empty(ApprovedSpace.By([]));
        Assert.Equal(by, ApprovedSpace.By(all));
    }

    [Fact]
    public void Nothing_is_public()
    {
        // A service that still says a group is public is not heard (D102).
        var g = Group.From(new Records.Group(false, [], [], null, Garden, 0, false, null, 3, null, "Club", 0, true,
            new Records.GroupReach([], false, true, false, false, false, false, [], []), null, 0, null, null, null,
            null, null));
        Assert.Equal("3 people", g.Header);
        Assert.DoesNotContain(typeof(Talk).GetProperties(), p => p.Name.Contains("Public"));
        Assert.DoesNotContain(typeof(Asking).GetProperties(), p => p.Name.Contains("Public"));
    }
}
