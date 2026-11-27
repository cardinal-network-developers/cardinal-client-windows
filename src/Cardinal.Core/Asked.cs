using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>
/// The requests the window makes, typed, from what it holds: each in one
/// place, so that what it sends is said once, and the tests hold it to the
/// bytes the way by name sent (TypedWritesTest, against ByName). An id the
/// window was given goes as its bytes; a name a person typed, or a member's
/// name, as text, as by name; a bad one is refused in the words the way by
/// name refused it.
/// </summary>
public static class Asked
{
    // ---- a conversation: by `who` for a person, `group` for a group ----

    private static Typed.Ref? Who(Talk talk, string request) => talk is Group ? null : Interface.IdOf(talk.Id, $"{request}.who");

    private static Typed.Ref? Group(Talk talk, string request) => talk is Group ? Interface.IdOf(talk.Id, $"{request}.group") : null;

    /// <summary>A file that came with a message, saved at <paramref name="to"/>.</summary>
    public static Asks.SaveAttachment SaveAttachment(Talk talk, string message, long index, string to) => new(
        who: Who(talk, "save-attachment"), id: Interface.IdOf(message, "save-attachment.id"), index: index, to: to,
        group: Group(talk, "save-attachment"));

    /// <summary>One of this person's messages, said again.</summary>
    public static Asks.EditMessage EditMessage(Talk talk, string message, string text) => new(
        who: Who(talk, "edit-message"), id: Interface.IdOf(message, "edit-message.id"), text: text,
        group: Group(talk, "edit-message"));

    /// <summary>This person's reaction to a message; nothing takes it away.</summary>
    public static Asks.React React(Talk talk, string message, string text) => new(
        who: Who(talk, "react"), id: Interface.IdOf(message, "react.id"), text: text, group: Group(talk, "react"));

    /// <summary>One of this person's messages, taken back.</summary>
    public static Asks.DeleteMessage DeleteMessage(Talk talk, string message) => new(
        who: Who(talk, "delete-message"), id: Interface.IdOf(message, "delete-message.id"), group: Group(talk, "delete-message"));

    // ---- Files ----

    /// <summary>A copy of a file (of one version, where given) saved out of Cardinal at <paramref name="to"/>.</summary>
    public static Asks.Save Save(string path, string to, long? version = null) => new(path: path, to: to, version: version);

    /// <summary>A file of someone's or a group's folder copied into the person's own files.</summary>
    public static Asks.Copy CopyToMine(string path) => new(from: path, to: "");

    /// <summary>A file put in the folder shared with someone, with what is written.</summary>
    public static Asks.Share Share(string who, string path, string text) =>
        new(who: Interface.IdOf(who, "share.who"), paths: [path], text: text);

    public static Asks.Move Move(string from, string to) => new(from: from, to: to);

    public static Asks.Remove Remove(string path) => new(path: path);

    /// <summary>An earlier version of a file brought back.</summary>
    public static Asks.Restore Restore(string path, long version) => new(path: path, version: version);

    /// <summary>Something deleted brought back: by its id too, where more than one of its name was deleted there.</summary>
    public static Asks.Undelete Undelete(string path, string? id) =>
        new(path: path, id: id == null ? null : Interface.IdOf(id, "undelete.id"));

    public static Asks.Mkdir Mkdir(string path) => new(path: path);

    /// <summary>A file of this computer's copied into Cardinal, into the folder <paramref name="to"/>.</summary>
    public static Asks.Put Put(string from, string to) => new(from: from, to: to);

    // ---- people ----

    /// <summary>What this person calls someone; nothing goes back to the name they gave themselves.</summary>
    public static Asks.Contact ContactName(string who, string name) => new(who: Interface.IdOf(who, "contact.who"), name: name);

    /// <summary>The picture this person sees for someone, a file here; nothing clears it.</summary>
    public static Asks.Contact ContactPicture(string who, string path) =>
        new(who: Interface.IdOf(who, "contact.who"), picture: path);

    /// <summary>A setting of someone's (`trust`, `refuse`, …).</summary>
    public static Asks.Contact ContactSetting(string who, string setting) =>
        new(who: Interface.IdOf(who, "contact.who"), setting: setting);

    /// <summary>Someone introduced to another contact, with a note where one is written.</summary>
    public static Asks.Introduce Introduce(string who, string to, string? note) => new(
        who: Interface.IdOf(who, "introduce.who"), to: Interface.IdOf(to, "introduce.to"), note: note);

    // ---- the person and their devices ----

    /// <summary>The person's own name, on every one of their devices.</summary>
    public static Asks.Me MyName(string name) => new(name: name);

    public static Asks.DeviceRename DeviceRename(string key, string name) =>
        new(device: Interface.IdOf(key, "device-rename.device"), name: name);

    /// <summary>The answer to "Is this your network?".</summary>
    public static Asks.Network Network(bool mine) => new(mine: mine);

    /// <summary>Whether others see what this person has read.</summary>
    public static Asks.ReadMarkers ReadMarkers(bool on) => new(on: on);

    /// <summary>Setup's last step: the person's name, and the two words they were asked for.</summary>
    public static Asks.SetupFinish SetupFinish(string name, string first, string second) => new(name: name, answers: [first, second]);

    // ---- groups ----

    private static IReadOnlyList<Typed.Ref> People(IReadOnlyList<string> people, string at) =>
        people.Select((p, i) => Interface.IdOf(p, $"{at}[{i}]")).ToArray();

    /// <summary>A group of this person and the contacts with these ids.</summary>
    public static Asks.GroupCreate GroupCreate(string name, IReadOnlyList<string> people) =>
        new(name: name, people: People(people, "group-create.people"));

    public static Asks.GroupAdd GroupAdd(string group, IReadOnlyList<string> people) =>
        new(group: Interface.IdOf(group, "group-add.group"), people: People(people, "group-add.people"));

    /// <summary>A member taken out, named as the service finds them (<see cref="Member.Called"/>).</summary>
    public static Asks.GroupRemove GroupRemove(string group, string who) =>
        new(group: Interface.IdOf(group, "group-remove.group"), who: Interface.AsRef(who, "group-remove.who"));

    public static Asks.GroupRole GroupRole(string group, string who, string role) =>
        new(group: Interface.IdOf(group, "group-role.group"), who: Interface.AsRef(who, "group-role.who"), role: role);

    /// <summary>A group made for a call kept for good, under this name: an ordinary group for everyone (D92).</summary>
    public static Asks.GroupSet KeepForGood(string group, string name) =>
        new(group: Interface.IdOf(group, "group-set.group"), name: name, forCall: false);

    /// <summary>Post again what was held back.</summary>
    public static Asks.GroupPostAgain PostAgain(string group) => new(group: Interface.IdOf(group, "group-post-again.group"));

    /// <summary>OK to the note that the group moved on.</summary>
    public static Asks.GroupMovedSeen MovedSeen(string group) => new(group: Interface.IdOf(group, "group-moved-seen.group"));

    /// <summary>
    /// The person's OK to the moves another of their devices made, those they
    /// were shown, and where each went where every one says.
    /// </summary>
    public static Asks.GroupConfirmMove ConfirmMove(string group, IReadOnlyList<string> moves, IReadOnlyList<string> movesTo)
    {
        // Its moves are bytes, refused as they are made: so is the group
        // before them, as by name it was refused first.
        var g = Interface.IdOf(group, "group-confirm-move.group");
        if (g is Typed.Ref.NotHex bad)
        {
            throw new ServiceError($"{bad.At} should be the hex of bytes.");
        }
        return new(
            group: g,
            moves: moves.Select((m, i) => Interface.BytesOf(m, $"group-confirm-move.moves[{i}]")).ToArray(),
            to: movesTo.Count == moves.Count && movesTo.Count > 0
                ? movesTo.Select((m, i) => Interface.BytesOf(m, $"group-confirm-move.to[{i}]")).ToArray()
                : null);
    }

    /// <summary>An admin asked to introduce this person to a member, by the name the group shows.</summary>
    public static Asks.GroupConnect GroupConnect(string group, string shown) =>
        new(group: Interface.IdOf(group, "group-connect.group"), who: Interface.AsRef(shown, "group-connect.who"));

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
    public static Asks.GroupJoin GroupJoin(string group, bool? reach) => new(group: Interface.IdOf(group, "group-join.group"), reach: reach);

    public static Asks.GroupDecline GroupDecline(string group) => new(group: Interface.IdOf(group, "group-decline.group"));

    public static Asks.IntroductionAccept IntroductionAccept(string id) => new(id: Interface.IdOf(id, "introduction-accept.id"));

    public static Asks.IntroductionDecline IntroductionDecline(string id) => new(id: Interface.IdOf(id, "introduction-decline.id"));

    // ---- the lists, and what writes and answers with them ----

    /// <summary>A group's members.</summary>
    public static Asks.GroupMembers GroupMembers(string group) => new(group: Interface.IdOf(group, "group-members.group"));

    /// <summary>Whether someone can be reached now, and how.</summary>
    public static Asks.ContactStatus ContactStatus(string who) => new(who: Interface.IdOf(who, "contact-status.who"));

    /// <summary>One always-on device taken out, for someone.</summary>
    public static Asks.Contact ContactHostOut(string who, string device) =>
        new(who: Interface.IdOf(who, "contact.who"), setting: "no-host", host: device);

    /// <summary>Sharing where this person's always-on device is with a group, or stopping.</summary>
    public static Asks.GroupReach GroupReach(string group, bool share) =>
        new(group: Interface.IdOf(group, "group-reach.group"), share: share);

    /// <summary>What leaving a group would leave behind.</summary>
    public static Asks.GroupLeaving GroupLeaving(string group) => new(group: Interface.IdOf(group, "group-leaving.group"));

    /// <summary>A group left, with those chosen to look after it, and after the warning, anyway.</summary>
    public static Asks.GroupLeave GroupLeave(string group, IReadOnlyList<string>? admins, bool anyway) => new(
        group: Interface.IdOf(group, "group-leave.group"),
        admins: admins?.Select((a, i) => Interface.IdOf(a, $"group-leave.admins[{i}]")).ToArray(),
        anyway: anyway ? true : null);

    /// <summary>
    /// Back in a group left: by its id as text, as by name, since node d89's
    /// group-rejoin finds a group by the text it is given.
    /// </summary>
    public static Asks.GroupRejoin GroupRejoin(string group) => new(group: Interface.AsRef(group, "group-rejoin.group"));

    /// <summary>A group made for a call with these contacts (D92), named by their names.</summary>
    public static Asks.GroupCreate GroupForCall(string name, IReadOnlyList<string> people) =>
        new(name: name, people: People(people, "group-create.people"), forCall: true);

    /// <summary>An invitation, for always-on devices only where asked, saying where this device is where given.</summary>
    public static Asks.Invite Invite(bool hostsOnly, string address) =>
        new(address: string.IsNullOrWhiteSpace(address) ? null : address.Trim(), hostsOnly: hostsOnly);

    /// <summary>An invitation used, and how it came.</summary>
    public static Asks.Accept Accept(string code, string via) => new(code: code, via: via);

    public static Asks.History History(string path) => new(path: path);

    public static Asks.Deleted Deleted(string folder) => new(path: folder);

    /// <summary>How long history is kept: for one space where given, else this device's for every space.</summary>
    public static Asks.KeepOld KeepOld(string keep, string? space) =>
        new(keep: keep, space: space == null ? null : Interface.IdOf(space, "keep-old.space"));

    /// <summary>History emptied now: of one space where given, else of every space.</summary>
    public static Asks.HistoryEmpty HistoryEmpty(string? space) =>
        new(space: space == null ? null : Interface.IdOf(space, "history-empty.space"));

    /// <summary>An offer to keep someone's messages, on these devices, with these quotas.</summary>
    public static Asks.HostOffer HostOffer(string who, IReadOnlyList<string> devices, long envelopes, long relayMb) =>
        new(who: Interface.IdOf(who, "host-offer.who"), devices: devices.ToArray(), envelopes: envelopes, relayMb: relayMb);

    public static Asks.HostAccept HostAccept(string who) => new(who: Interface.IdOf(who, "host-accept.who"));

    public static Asks.HostEnd HostEnd(string who) => new(who: Interface.IdOf(who, "host-end.who"));

    // ---- guardians, and recovery ----

    /// <summary>A contact asked to be a guardian, by the name they are known by here.</summary>
    public static Asks.GuardiansAsk GuardiansAsk(string who) => new(who: Interface.AsRef(who, "guardians-ask.who"));

    public static Asks.GuardingAccept GuardingAccept(string who) => new(who: Interface.AsRef(who, "guarding-accept.who"));

    /// <summary>
    /// Guardians chosen. The first take the recovery words; a change asks
    /// none (`words` null) and waits for the guardians in office.
    /// </summary>
    public static Asks.GuardiansSet GuardiansSet(IEnumerable<string> who, int threshold, int days, string? words) => new(
        who: who.Select((n, i) => Interface.AsRef(n, $"guardians-set.who[{i}]")).ToArray(),
        threshold: threshold, delay: (long)days * 86_400, words: words?.Trim());

    /// <summary>A recovery, or a change of guardians, of this person's that is not them.</summary>
    public static Asks.GuardiansObject GuardiansObject(string fingerprint) => new(fingerprint: fingerprint);

    public static Asks.GuardingInvite GuardingInvite(string who) => new(who: Interface.AsRef(who, "guarding-invite.who"));

    public static Asks.GuardingCaution GuardingCaution(string who) => new(who: Interface.AsRef(who, "guarding-caution.who"));

    /// <summary>What a guardian sends after the warning: a change confirmed, or a recovery agreed to or confirmed with the five words typed.</summary>
    public static WireRecord Heeded(Heed act, string who, bool understood, string typed, string? change) => act switch
    {
        Heed.Change => new Asks.GuardingConfirmChange(who: Interface.AsRef(who, "guarding-confirm-change.who"), fingerprint: change,
            understood: understood),
        Heed.Endorse => new Asks.GuardingEndorse(who: Interface.AsRef(who, "guarding-endorse.who"), fingerprint: typed.Trim(),
            understood: understood),
        _ => new Asks.GuardingConfirm(who: Interface.AsRef(who, "guarding-confirm.who"), fingerprint: typed.Trim(), understood: understood),
    };

    public static Asks.GuardingNever GuardingNever(string who, string fingerprint) =>
        new(who: Interface.AsRef(who, "guarding-never.who"), fingerprint: fingerprint);

    /// <summary>A new device's recovery invitation taken up for someone this person guards.</summary>
    public static Asks.Accept AcceptFor(string code, string who) => new(code: code, @for: Interface.AsRef(who, "accept.for"));

    /// <summary>A recovery started by a guardian's invitation, or, with none, one started here for a guardian beside the person.</summary>
    public static Asks.RecoverStart RecoverStart(string? code) => new(code: code);

    /// <summary>A recovery in effect finished: when the devices were lost, where asked, and whether without the account.</summary>
    public static Asks.RecoverFinish RecoverFinish(long? lostAt, bool withoutAccount) =>
        new(withoutAccount: withoutAccount ? true : null, lostAt: lostAt);

    /// <summary>Undo of one kept change, by the group it moved to.</summary>
    public static Asks.RecoverUndo RecoverUndo(string to) => new(to: Interface.BytesOf(to, "recover-undo.to"));

    /// <summary>The kept changes shown dismissed, and only those.</summary>
    public static Asks.RecoverKeptSeen RecoverKeptSeen(IEnumerable<string> shown) =>
        new(to: shown.Select((t, i) => Interface.BytesOf(t, $"recover-kept-seen.to[{i}]")).ToArray());
}
