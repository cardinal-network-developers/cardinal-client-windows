using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// The requests the window makes, typed, from what it holds: each in one
/// place, so that what it sends is said once, and the tests hold it to the
/// bytes the way by name sent (TypedWritesTest, against ByName). An id the
/// window was given goes as its bytes (<see cref="Id.Ref"/>); a name a person
/// typed, or a member's name, as text, as by name.
/// </summary>
public static class Asked
{
    // ---- a conversation: by `who` for a person, `group` for a group ----

    private static Typed.Ref? Who(Talk talk) => talk is Group ? null : talk.Id.Ref;

    /// <summary>
    /// Someone as the service finds them by name (a member by the name the
    /// group shows, a guardian or someone guarded by the name they are known
    /// by), as text. One marked as an id (a NUL, then its hex: a name the
    /// service once stored so) goes as that id's bytes, as by name it went,
    /// and one marked but not hex is refused when sent, in the words by name
    /// refused it then (<paramref name="at"/>, the request and field).
    /// </summary>
    private static Typed.Ref Named(string held, string at)
    {
        if (held.Length == 0 || held[0] != '\0')
        {
            return new Typed.Ref.Typed(held);
        }
        try
        {
            return new Typed.Ref.Id(Convert.FromHexString(held.AsSpan(1)));
        }
        catch (FormatException)
        {
            return new Typed.Ref.NotHex(held, at);
        }
    }

    private static Typed.Ref? Group(Talk talk) => talk is Group ? talk.Id.Ref : null;

    /// <summary>A file that came with a message, saved at <paramref name="to"/>.</summary>
    public static Asks.SaveAttachment SaveAttachment(Talk talk, Id message, long index, string to) => new(
        who: Who(talk), id: message.Ref, index: index, to: to,
        group: Group(talk));

    /// <summary>One of this person's messages, said again.</summary>
    public static Asks.EditMessage EditMessage(Talk talk, Id message, string text) => new(
        who: Who(talk), id: message.Ref, text: text,
        group: Group(talk));

    /// <summary>This person's reaction to a message; nothing takes it away.</summary>
    public static Asks.React React(Talk talk, Id message, string text) => new(
        who: Who(talk), id: message.Ref, text: text, group: Group(talk));

    /// <summary>One of this person's messages, taken back.</summary>
    public static Asks.DeleteMessage DeleteMessage(Talk talk, Id message) => new(
        who: Who(talk), id: message.Ref, group: Group(talk));

    // ---- Files ----

    /// <summary>A copy of a file (of one version, where given) saved out of Cardinal at <paramref name="to"/>.</summary>
    public static Asks.Save Save(string path, string to, long? version = null) => new(path: path, to: to, version: version);

    /// <summary>A file of someone's or a group's folder copied into the person's own files.</summary>
    public static Asks.Copy CopyToMine(string path) => new(from: path, to: "");

    /// <summary>A file put in the folder shared with someone, with what is written.</summary>
    public static Asks.Share Share(Id who, string path, string text) =>
        new(who: who.Ref, paths: [path], text: text);

    public static Asks.Move Move(string from, string to) => new(from: from, to: to);

    public static Asks.Remove Remove(string path) => new(path: path);

    /// <summary>An earlier version of a file brought back.</summary>
    public static Asks.Restore Restore(string path, long version) => new(path: path, version: version);

    /// <summary>Something deleted brought back: by its id too, where more than one of its name was deleted there.</summary>
    public static Asks.Undelete Undelete(string path, Id? id) =>
        new(path: path, id: id?.Ref);

    public static Asks.Mkdir Mkdir(string path) => new(path: path);

    /// <summary>A file of this computer's copied into Cardinal, into the folder <paramref name="to"/>.</summary>
    public static Asks.Put Put(string from, string to) => new(from: from, to: to);

    // ---- people ----

    /// <summary>What this person calls someone; nothing goes back to the name they gave themselves.</summary>
    public static Asks.Contact ContactName(Id who, string name) => new(who: who.Ref, name: name);

    /// <summary>The picture this person sees for someone, a file here; nothing clears it.</summary>
    public static Asks.Contact ContactPicture(Id who, string path) =>
        new(who: who.Ref, picture: path);

    /// <summary>A setting of someone's (`trust`, `refuse`, …).</summary>
    public static Asks.Contact ContactSetting(Id who, string setting) =>
        new(who: who.Ref, setting: setting);

    /// <summary>Someone introduced to another contact, with a note where one is written.</summary>
    public static Asks.Introduce Introduce(Id who, Id to, string? note) => new(
        who: who.Ref, to: to.Ref, note: note);

    // ---- the person and their devices ----

    /// <summary>The person's own name, on every one of their devices.</summary>
    public static Asks.Me MyName(string name) => new(name: name);

    public static Asks.DeviceRename DeviceRename(Id key, string name) =>
        new(device: key.Ref, name: name);

    /// <summary>The answer to "Is this your network?".</summary>
    public static Asks.Network Network(bool mine) => new(mine: mine);

    /// <summary>Whether others see what this person has read.</summary>
    public static Asks.ReadMarkers ReadMarkers(bool on) => new(on: on);

    /// <summary>Setup's last step: the person's name, and the two words they were asked for.</summary>
    public static Asks.SetupFinish SetupFinish(string name, string first, string second) => new(name: name, answers: [first, second]);

    // ---- groups ----

    private static IReadOnlyList<Typed.Ref> People(IReadOnlyList<Id> people) => people.Select(p => p.Ref).ToArray();

    /// <summary>A group of this person and the contacts with these ids.</summary>
    public static Asks.GroupCreate GroupCreate(string name, IReadOnlyList<Id> people) =>
        new(name: name, people: People(people));

    public static Asks.GroupAdd GroupAdd(Id group, IReadOnlyList<Id> people) =>
        new(group: group.Ref, people: People(people));

    /// <summary>A member taken out, named as the service finds them (<see cref="Member.Called"/>).</summary>
    public static Asks.GroupRemove GroupRemove(Id group, string who) =>
        new(group: group.Ref, who: Named(who, "group-remove.who"));

    public static Asks.GroupRole GroupRole(Id group, string who, string role) =>
        new(group: group.Ref, who: Named(who, "group-role.who"), role: role);

    /// <summary>A group made for a call kept for good, under this name: an ordinary group for everyone (D92).</summary>
    public static Asks.GroupSet KeepForGood(Id group, string name) =>
        new(group: group.Ref, name: name, forCall: false);

    /// <summary>Send again what a successor did not carry (D106).</summary>
    public static Asks.GroupPostAgain PostAgain(Id group) => new(group: group.Ref);

    /// <summary>OK to the note that the group moved on.</summary>
    public static Asks.GroupMovedSeen MovedSeen(Id group) => new(group: group.Ref);

    /// <summary>
    /// The person's OK to the moves another of their devices made, those they
    /// were shown, and where each went where every one says.
    /// </summary>
    public static Asks.GroupConfirmMove ConfirmMove(Id group, IReadOnlyList<Id> moves, IReadOnlyList<Id> movesTo) => new(
        group: group.Ref,
        moves: moves.Select(m => m.Bytes).ToArray(),
        to: movesTo.Count == moves.Count && movesTo.Count > 0 ? movesTo.Select(m => m.Bytes).ToArray() : null);

    /// <summary>An admin asked to introduce this person to a member, by the name the group shows.</summary>
    public static Asks.GroupConnect GroupConnect(Id group, string shown) =>
        new(group: group.Ref, who: Named(shown, "group-connect.who"));

    // ---- this device ----

    /// <summary>Whether this machine is plugged in, which the service cannot read for itself here; never metered.</summary>
    public static Asks.Conditions Conditions(bool pluggedIn) => new(pluggedIn: pluggedIn, metered: false);

    /// <summary>Text copied to the person's other devices, with Windows' line ends as one.</summary>
    public static Asks.ClipCopy ClipCopy(string text) => new(text: text.Replace("\r\n", "\n"));

    /// <summary>Asking routers: on every device of the person's, or with <paramref name="thisDevice"/>, on this one too.</summary>
    public static Asks.Router Router(bool on, bool thisDevice) => new(on: on, thisDevice: thisDevice ? true : null);

    /// <summary>This device's pairing code shown, with what to call the device joining where it is given.</summary>
    public static Asks.PairShow PairShow(string device) => new(device: device.Length > 0 ? device : null);

    /// <summary>A device joining by the code it shows, and where it is where that is given; to manage the others where asked.</summary>
    public static Asks.PairType PairType(string code, string at, bool admin) =>
        new(code: code, at: at.Length > 0 ? at : null, admin: admin ? true : null);

    // ---- answers to what waits (Answer) ----

    /// <summary>A group offered, joined: with the answer about the always-on device where it was asked.</summary>
    public static Asks.GroupJoin GroupJoin(Id group, bool? reach) => new(group: group.Ref, reach: reach);

    public static Asks.GroupDecline GroupDecline(Id group) => new(group: group.Ref);

    public static Asks.IntroductionAccept IntroductionAccept(Id id) => new(id: id.Ref);

    public static Asks.IntroductionDecline IntroductionDecline(Id id) => new(id: id.Ref);

    // ---- the lists, and what writes and answers with them ----

    /// <summary>A group's members.</summary>
    public static Asks.GroupMembers GroupMembers(Id group) => new(group: group.Ref);

    /// <summary>Whether someone can be reached now, and how.</summary>
    public static Asks.ContactStatus ContactStatus(Id who) => new(who: who.Ref);

    /// <summary>One always-on device taken out, for someone.</summary>
    public static Asks.Contact ContactHostOut(Id who, string device) =>
        new(who: who.Ref, setting: "no-host", host: device);

    /// <summary>Sharing where this person's always-on device is with a group, or stopping.</summary>
    public static Asks.GroupReach GroupReach(Id group, bool share) =>
        new(group: group.Ref, share: share);

    /// <summary>What leaving a group would leave behind.</summary>
    public static Asks.GroupLeaving GroupLeaving(Id group) => new(group: group.Ref);

    /// <summary>A group left, with those chosen to look after it, and after the warning, anyway.</summary>
    public static Asks.GroupLeave GroupLeave(Id group, IReadOnlyList<Id>? admins, bool anyway) => new(
        group: group.Ref,
        admins: admins?.Select(a => a.Ref).ToArray(),
        anyway: anyway ? true : null);

    /// <summary>
    /// Back in a group left: by its id as text, as by name, since node d89's
    /// group-rejoin finds a group by the text it is given.
    /// </summary>
    public static Asks.GroupRejoin GroupRejoin(Id group) => new(group: Ref.Of(group.Hex));

    /// <summary>A group made for a call with these contacts (D92), named by their names.</summary>
    public static Asks.GroupCreate GroupForCall(string name, IReadOnlyList<Id> people) =>
        new(name: name, people: People(people), forCall: true);

    /// <summary>An invitation, for always-on devices only where asked, saying where this device is where given, and whom it is meant for (D110).</summary>
    public static Asks.Invite Invite(bool hostsOnly, string address, string? meantFor = null) =>
        new(address: string.IsNullOrWhiteSpace(address) ? null : address.Trim(), hostsOnly: hostsOnly,
            meantFor: string.IsNullOrWhiteSpace(meantFor) ? null : meantFor.Trim());

    /// <summary>An invitation used, and how it came.</summary>
    public static Asks.Accept Accept(string code, string via) => new(code: code, via: via);

    public static Asks.History History(string path) => new(path: path);

    public static Asks.Deleted Deleted(string folder) => new(path: folder);

    /// <summary>How long history is kept: for one space where given, else this device's for every space.</summary>
    public static Asks.KeepOld KeepOld(string keep, Id? space) => new(keep: keep, space: space?.Ref);

    /// <summary>History emptied now: of one space where given, else of every space.</summary>
    public static Asks.HistoryEmpty HistoryEmpty(Id? space) => new(space: space?.Ref);

    /// <summary>An offer to keep someone's messages, on these devices, with these quotas.</summary>
    public static Asks.HostOffer HostOffer(Id who, IReadOnlyList<string> devices, long envelopes, long relayMb) =>
        new(who: who.Ref, devices: devices.ToArray(), envelopes: envelopes, relayMb: relayMb);

    public static Asks.HostAccept HostAccept(Id who) => new(who: who.Ref);

    public static Asks.HostEnd HostEnd(Id who) => new(who: who.Ref);

    // ---- guardians, and recovery ----

    /// <summary>A contact asked to be a guardian, by the name they are known by here.</summary>
    public static Asks.GuardiansAsk GuardiansAsk(string who) => new(who: Named(who, "guardians-ask.who"));

    public static Asks.GuardingAccept GuardingAccept(string who) => new(who: Named(who, "guarding-accept.who"));

    /// <summary>
    /// Guardians chosen. The first take the recovery words; a change asks
    /// none (`words` null) and waits for the guardians in office.
    /// </summary>
    public static Asks.GuardiansSet GuardiansSet(IEnumerable<string> who, int threshold, int days, string? words) => new(
        who: who.Select((n, i) => Named(n, $"guardians-set.who[{i}]")).ToArray(),
        threshold: threshold, delay: (long)days * 86_400, words: words?.Trim());

    /// <summary>A recovery, or a change of guardians, of this person's that is not them.</summary>
    public static Asks.GuardiansObject GuardiansObject(string fingerprint) => new(fingerprint: fingerprint);

    public static Asks.GuardingInvite GuardingInvite(string who) => new(who: Named(who, "guarding-invite.who"));

    public static Asks.GuardingCaution GuardingCaution(string who) => new(who: Named(who, "guarding-caution.who"));

    /// <summary>What a guardian sends after the warning: a change confirmed, or a recovery agreed to or confirmed with the five words typed.</summary>
    public static WireRecord Heeded(Heed act, string who, bool understood, string typed, string? change) => act switch
    {
        Heed.Change => new Asks.GuardingConfirmChange(who: Named(who, "guarding-confirm-change.who"), fingerprint: change,
            understood: understood),
        Heed.Endorse => new Asks.GuardingEndorse(who: Named(who, "guarding-endorse.who"), fingerprint: typed.Trim(),
            understood: understood),
        _ => new Asks.GuardingConfirm(who: Named(who, "guarding-confirm.who"), fingerprint: typed.Trim(), understood: understood),
    };

    public static Asks.GuardingNever GuardingNever(string who, string fingerprint) =>
        new(who: Named(who, "guarding-never.who"), fingerprint: fingerprint);

    /// <summary>A new device's recovery invitation taken up for someone this person guards.</summary>
    public static Asks.Accept AcceptFor(string code, string who) => new(code: code, @for: Named(who, "accept.for"));

    /// <summary>A recovery started by a guardian's invitation, or, with none, one started here for a guardian beside the person.</summary>
    public static Asks.RecoverStart RecoverStart(string? code) => new(code: code);

    /// <summary>A recovery in effect finished: when the devices were lost, where asked, and whether without the account.</summary>
    public static Asks.RecoverFinish RecoverFinish(long? lostAt, bool withoutAccount) =>
        new(withoutAccount: withoutAccount ? true : null, lostAt: lostAt);

    /// <summary>Undo of one kept change, by the group it moved to.</summary>
    public static Asks.RecoverUndo RecoverUndo(Id to) => new(to: to.Bytes);

    /// <summary>The kept changes shown dismissed, and only those.</summary>
    public static Asks.RecoverKeptSeen RecoverKeptSeen(IEnumerable<Id> shown) => new(to: shown.Select(t => t.Bytes).ToArray());
}
