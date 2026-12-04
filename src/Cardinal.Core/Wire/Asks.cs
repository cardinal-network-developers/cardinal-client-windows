// Generated from interface/interface.bin (node ab7295d (simplify), crates/interface/interface.bin; sha-256 563d02a8d21fe62d07671f04cda4f4dafeb7802c424fc2c807e0f8190865a433)
// by generator/ (dotnet run --project generator -- write .). Do not change it by hand:
// every build of Cardinal.Core checks it is what interface.bin gives (CheckGenerated).
// Its strings are the interface's own names, never shown to a person:
// glossary:technical-begin

#nullable enable

namespace Cardinal.Core.Typed;

/// <summary>
/// Every request answered (`apps.md`, and the node's own), by number: each its
/// arguments, any of them left out (null) until set.
/// </summary>
public static class Asks
{

    /// <summary>`hello` (1)</summary>
    public sealed class Hello : Args<Records.HelloReply>
    {
        public Hello() : base(Descs.Q_HELLO)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`status` (2); pages after through devices, left_behind, peers, spaces, always_on</summary>
    public sealed class Status : Args<Records.StatusReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Status(long? after = null, long? limit = null) : base(Descs.Q_STATUS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`watch` (3); a stream follows</summary>
    public sealed class Watch : Args<Done>
    {
        /// <summary>1 `window` bool, optional</summary>
        public readonly bool? Window;

        public Watch(bool? window = null) : base(Descs.Q_WATCH)
        {
            Window = window;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Window);
        }
    }

    /// <summary>`stop` (4); the node's own</summary>
    public sealed class Stop : Args<Done>
    {
        public Stop() : base(Descs.Q_STOP)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`reload` (5); the node's own</summary>
    public sealed class Reload : Args<Done>
    {
        public Reload() : base(Descs.Q_RELOAD)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`conditions` (6)</summary>
    public sealed class Conditions : Args<Records.ConditionsReply>
    {
        /// <summary>1 `plugged_in` bool, optional</summary>
        public readonly bool? PluggedIn;
        /// <summary>2 `metered` bool, optional</summary>
        public readonly bool? Metered;

        public Conditions(bool? pluggedIn = null, bool? metered = null) : base(Descs.Q_CONDITIONS)
        {
            PluggedIn = pluggedIn;
            Metered = metered;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(PluggedIn);
            v[1] = Slot.Of(Metered);
        }
    }

    /// <summary>`network-changed` (7)</summary>
    public sealed class NetworkChanged : Args<Records.NetworkChangedReply>
    {
        /// <summary>1 `why` text, optional</summary>
        public readonly string? Why;

        public NetworkChanged(string? why = null) : base(Descs.Q_NETWORK_CHANGED)
        {
            Why = why;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Why);
        }
    }

    /// <summary>`setup-begin` (8)</summary>
    public sealed class SetupBegin : Args<Records.SetupBeginReply>
    {
        public SetupBegin() : base(Descs.Q_SETUP_BEGIN)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`setup-finish` (9)</summary>
    public sealed class SetupFinish : Args<Records.SetupFinishReply>
    {
        /// <summary>1 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>2 `answers` [text], optional</summary>
        public readonly IReadOnlyList<string>? Answers;
        /// <summary>3 `device` text, optional</summary>
        public readonly string? Device;

        public SetupFinish(string? name = null, IReadOnlyList<string>? answers = null, string? device = null) : base(Descs.Q_SETUP_FINISH)
        {
            Name = name;
            Answers = answers;
            Device = device;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(Answers);
            v[2] = Slot.Of(Device);
        }
    }

    /// <summary>`me` (10)</summary>
    public sealed class Me : Args<Records.MeReply>
    {
        /// <summary>1 `name` text, optional</summary>
        public readonly string? Name;

        public Me(string? name = null) : base(Descs.Q_ME)
        {
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
        }
    }

    /// <summary>`devices` (11); pages after through devices</summary>
    public sealed class Devices : Args<Records.DevicesReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Devices(long? after = null, long? limit = null) : base(Descs.Q_DEVICES)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`device-rename` (12)</summary>
    public sealed class DeviceRename : Args<Records.DeviceRenameReply>
    {
        /// <summary>1 `device` ref, optional</summary>
        public readonly Ref? Device;
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;

        public DeviceRename(Ref? device = null, string? name = null) : base(Descs.Q_DEVICE_RENAME)
        {
            Device = device;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Device);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>`remove-device` (13); the node's own</summary>
    public sealed class RemoveDevice : Args<Records.RemoveDeviceReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `lost` bool, optional</summary>
        public readonly bool? Lost;
        /// <summary>3 `words` text, optional</summary>
        public readonly string? Words;

        public RemoveDevice(Ref? who = null, bool? lost = null, string? words = null) : base(Descs.Q_REMOVE_DEVICE)
        {
            Who = who;
            Lost = lost;
            Words = words;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Lost);
            v[2] = Slot.Of(Words);
        }
    }

    /// <summary>`pair-show` (14)</summary>
    public sealed class PairShow : Args<Records.PairShowReply>
    {
        // 1 `admin` bool: no longer used, never sent, passed over when read
        /// <summary>2 `device` text, optional</summary>
        public readonly string? Device;

        public PairShow(string? device = null) : base(Descs.Q_PAIR_SHOW)
        {
            Device = device;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Device);
        }
    }

    /// <summary>`pair-status` (15)</summary>
    public sealed class PairStatus : Args<Records.PairStatusReply>
    {
        public PairStatus() : base(Descs.Q_PAIR_STATUS)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`pair-type` (16)</summary>
    public sealed class PairType : Args<Records.PairTypeReply>
    {
        /// <summary>1 `code` text, optional</summary>
        public readonly string? Code;
        /// <summary>2 `at` text, optional</summary>
        public readonly string? At;
        /// <summary>3 `admin` bool, optional</summary>
        public readonly bool? Admin;
        /// <summary>4 `words` text, optional</summary>
        public readonly string? Words;
        /// <summary>5 `device` text, optional</summary>
        public readonly string? Device;

        public PairType(string? code = null, string? at = null, bool? admin = null, string? words = null, string? device = null) : base(Descs.Q_PAIR_TYPE)
        {
            Code = code;
            At = at;
            Admin = admin;
            Words = words;
            Device = device;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Code);
            v[1] = Slot.Of(At);
            v[2] = Slot.Of(Admin);
            v[3] = Slot.Of(Words);
            v[4] = Slot.Of(Device);
        }
    }

    /// <summary>`contacts` (30); the node's own; pages after through contacts</summary>
    public sealed class Contacts : Args<Records.ContactsReply>
    {
        /// <summary>1 `all` bool, optional</summary>
        public readonly bool? All;
        /// <summary>2 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Contacts(bool? all = null, long? after = null, long? limit = null) : base(Descs.Q_CONTACTS)
        {
            All = all;
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(All);
            v[1] = Slot.Of(After);
            v[2] = Slot.Of(Limit);
        }
    }

    /// <summary>`contact` (31)</summary>
    public sealed class Contact : Args<Records.ContactReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `setting` text, optional</summary>
        public readonly string? Setting;
        /// <summary>3 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>4 `picture` text, optional</summary>
        public readonly string? Picture;
        /// <summary>5 `category` text, optional</summary>
        public readonly string? Category;
        /// <summary>6 `host` text, optional</summary>
        public readonly string? Host;

        public Contact(Ref? who = null, string? setting = null, string? name = null, string? picture = null, string? category = null, string? host = null) : base(Descs.Q_CONTACT)
        {
            Who = who;
            Setting = setting;
            Name = name;
            Picture = picture;
            Category = category;
            Host = host;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Setting);
            v[2] = Slot.Of(Name);
            v[3] = Slot.Of(Picture);
            v[4] = Slot.Of(Category);
            v[5] = Slot.Of(Host);
        }
    }

    /// <summary>`contact-status` (32); pages after through devices, last_look, nearby_tries, sessions, their_reach, your_reach</summary>
    public sealed class ContactStatus : Args<Records.ContactStatusReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `look` bool, optional</summary>
        public readonly bool? Look;
        /// <summary>3 `at` text, optional</summary>
        public readonly string? At;
        /// <summary>4 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>5 `limit` uint, optional</summary>
        public readonly long? Limit;

        public ContactStatus(Ref? who = null, bool? look = null, string? at = null, long? after = null, long? limit = null) : base(Descs.Q_CONTACT_STATUS)
        {
            Who = who;
            Look = look;
            At = at;
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Look);
            v[2] = Slot.Of(At);
            v[3] = Slot.Of(After);
            v[4] = Slot.Of(Limit);
        }
    }

    /// <summary>`conversations` (33); pages after through conversations</summary>
    public sealed class Conversations : Args<Records.ConversationsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Conversations(long? after = null, long? limit = null) : base(Descs.Q_CONVERSATIONS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`messages` (34); pages before through messages</summary>
    public sealed class Messages : Args<Records.MessagesReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>3 `before` ref, optional</summary>
        public readonly Ref? Before;
        /// <summary>4 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Messages(Ref? who = null, Ref? group = null, Ref? before = null, long? limit = null) : base(Descs.Q_MESSAGES)
        {
            Who = who;
            Group = group;
            Before = before;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Group);
            v[2] = Slot.Of(Before);
            v[3] = Slot.Of(Limit);
        }
    }

    /// <summary>`say` (35)</summary>
    public sealed class Say : Args<Records.SayReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `text` text, optional</summary>
        public readonly string? Text;
        /// <summary>3 `reply_to` ref, optional</summary>
        public readonly Ref? ReplyTo;
        /// <summary>4 `attach` [text], optional</summary>
        public readonly IReadOnlyList<string>? Attach;
        /// <summary>5 `group` ref, optional</summary>
        public readonly Ref? Group;

        public Say(Ref? who = null, string? text = null, Ref? replyTo = null, IReadOnlyList<string>? attach = null, Ref? group = null) : base(Descs.Q_SAY)
        {
            Who = who;
            Text = text;
            ReplyTo = replyTo;
            Attach = attach;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Text);
            v[2] = Slot.Of(ReplyTo);
            v[3] = Slot.Of(Attach);
            v[4] = Slot.Of(Group);
        }
    }

    /// <summary>`save-attachment` (36)</summary>
    public sealed class SaveAttachment : Args<Records.SaveAttachmentReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `id` ref, optional</summary>
        public readonly Ref? Id;
        /// <summary>3 `index` uint, optional</summary>
        public readonly long? Index;
        /// <summary>4 `to` text, optional</summary>
        public readonly string? To;
        /// <summary>5 `group` ref, optional</summary>
        public readonly Ref? Group;

        public SaveAttachment(Ref? who = null, Ref? id = null, long? index = null, string? to = null, Ref? group = null) : base(Descs.Q_SAVE_ATTACHMENT)
        {
            Who = who;
            Id = id;
            Index = index;
            To = to;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Index);
            v[3] = Slot.Of(To);
            v[4] = Slot.Of(Group);
        }
    }

    /// <summary>`edit-message` (37)</summary>
    public sealed class EditMessage : Args<Done>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `id` ref, optional</summary>
        public readonly Ref? Id;
        /// <summary>3 `text` text, optional</summary>
        public readonly string? Text;
        /// <summary>4 `group` ref, optional</summary>
        public readonly Ref? Group;

        public EditMessage(Ref? who = null, Ref? id = null, string? text = null, Ref? group = null) : base(Descs.Q_EDIT_MESSAGE)
        {
            Who = who;
            Id = id;
            Text = text;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Text);
            v[3] = Slot.Of(Group);
        }
    }

    /// <summary>`delete-message` (38)</summary>
    public sealed class DeleteMessage : Args<Done>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `id` ref, optional</summary>
        public readonly Ref? Id;
        /// <summary>3 `group` ref, optional</summary>
        public readonly Ref? Group;

        public DeleteMessage(Ref? who = null, Ref? id = null, Ref? group = null) : base(Descs.Q_DELETE_MESSAGE)
        {
            Who = who;
            Id = id;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Group);
        }
    }

    /// <summary>`react` (39)</summary>
    public sealed class React : Args<Done>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `id` ref, optional</summary>
        public readonly Ref? Id;
        /// <summary>3 `text` text, optional</summary>
        public readonly string? Text;
        /// <summary>4 `group` ref, optional</summary>
        public readonly Ref? Group;

        public React(Ref? who = null, Ref? id = null, string? text = null, Ref? group = null) : base(Descs.Q_REACT)
        {
            Who = who;
            Id = id;
            Text = text;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Text);
            v[3] = Slot.Of(Group);
        }
    }

    /// <summary>`mark-read` (40)</summary>
    public sealed class MarkRead : Args<Records.MarkReadReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `group` ref, optional</summary>
        public readonly Ref? Group;

        public MarkRead(Ref? who = null, Ref? group = null) : base(Descs.Q_MARK_READ)
        {
            Who = who;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Group);
        }
    }

    /// <summary>`read-markers` (41); the node's own</summary>
    public sealed class ReadMarkers : Args<Records.ReadMarkersReply>
    {
        /// <summary>1 `on` bool, optional</summary>
        public readonly bool? On;

        public ReadMarkers(bool? on = null) : base(Descs.Q_READ_MARKERS)
        {
            On = on;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(On);
        }
    }

    /// <summary>`invite` (42)</summary>
    public sealed class Invite : Args<Records.InviteReply>
    {
        /// <summary>1 `address` text, optional</summary>
        public readonly string? Address;
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>3 `hosts_only` bool, optional</summary>
        public readonly bool? HostsOnly;
        /// <summary>4 `no_introductions` bool, optional</summary>
        public readonly bool? NoIntroductions;
        /// <summary>5 `meant_for` text, optional</summary>
        public readonly string? MeantFor;

        public Invite(string? address = null, string? name = null, bool? hostsOnly = null, bool? noIntroductions = null, string? meantFor = null) : base(Descs.Q_INVITE)
        {
            Address = address;
            Name = name;
            HostsOnly = hostsOnly;
            NoIntroductions = noIntroductions;
            MeantFor = meantFor;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Address);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(HostsOnly);
            v[3] = Slot.Of(NoIntroductions);
            v[4] = Slot.Of(MeantFor);
        }
    }

    /// <summary>`accept` (43)</summary>
    public sealed class Accept : Args<Records.AcceptReply>
    {
        /// <summary>1 `code` text, optional</summary>
        public readonly string? Code;
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>3 `via` text, optional</summary>
        public readonly string? Via;
        /// <summary>4 `hosts_only` bool, optional</summary>
        public readonly bool? HostsOnly;
        /// <summary>5 `no_introductions` bool, optional</summary>
        public readonly bool? NoIntroductions;
        /// <summary>6 `for` ref, optional</summary>
        public readonly Ref? For;

        public Accept(string? code = null, string? name = null, string? via = null, bool? hostsOnly = null, bool? noIntroductions = null, Ref? @for = null) : base(Descs.Q_ACCEPT)
        {
            Code = code;
            Name = name;
            Via = via;
            HostsOnly = hostsOnly;
            NoIntroductions = noIntroductions;
            For = @for;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Code);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(Via);
            v[3] = Slot.Of(HostsOnly);
            v[4] = Slot.Of(NoIntroductions);
            v[5] = Slot.Of(For);
        }
    }

    /// <summary>`invitations` (44); pages after through invitations</summary>
    public sealed class Invitations : Args<Records.InvitationsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Invitations(long? after = null, long? limit = null) : base(Descs.Q_INVITATIONS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`cancel-invitation` (45)</summary>
    public sealed class CancelInvitation : Args<Done>
    {
        /// <summary>1 `id` ref, optional</summary>
        public readonly Ref? Id;

        public CancelInvitation(Ref? id = null) : base(Descs.Q_CANCEL_INVITATION)
        {
            Id = id;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Id);
        }
    }

    /// <summary>`introductions` (46); pages after through introductions</summary>
    public sealed class Introductions : Args<Records.IntroductionsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Introductions(long? after = null, long? limit = null) : base(Descs.Q_INTRODUCTIONS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`introduce` (47)</summary>
    public sealed class Introduce : Args<Done>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `to` ref, optional</summary>
        public readonly Ref? To;
        /// <summary>3 `note` text, optional</summary>
        public readonly string? Note;

        public Introduce(Ref? who = null, Ref? to = null, string? note = null) : base(Descs.Q_INTRODUCE)
        {
            Who = who;
            To = to;
            Note = note;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(To);
            v[2] = Slot.Of(Note);
        }
    }

    /// <summary>`introduction-accept` (48)</summary>
    public sealed class IntroductionAccept : Args<Records.IntroductionAcceptReply>
    {
        /// <summary>1 `id` ref, optional</summary>
        public readonly Ref? Id;

        public IntroductionAccept(Ref? id = null) : base(Descs.Q_INTRODUCTION_ACCEPT)
        {
            Id = id;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Id);
        }
    }

    /// <summary>`introduction-decline` (49)</summary>
    public sealed class IntroductionDecline : Args<Done>
    {
        /// <summary>1 `id` ref, optional</summary>
        public readonly Ref? Id;

        public IntroductionDecline(Ref? id = null) : base(Descs.Q_INTRODUCTION_DECLINE)
        {
            Id = id;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Id);
        }
    }

    /// <summary>`groups` (70); pages after through groups, offers, rejoin</summary>
    public sealed class Groups : Args<Records.GroupsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Groups(long? after = null, long? limit = null) : base(Descs.Q_GROUPS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`group-create` (71)</summary>
    public sealed class GroupCreate : Args<Records.GroupCreateReply>
    {
        // 4 `history` bool: no longer used, never sent, passed over when read
        /// <summary>1 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>2 `people` [ref], optional</summary>
        public readonly IReadOnlyList<Ref>? People;
        /// <summary>3 `for_call` bool, optional</summary>
        public readonly bool? ForCall;

        public GroupCreate(string? name = null, IReadOnlyList<Ref>? people = null, bool? forCall = null) : base(Descs.Q_GROUP_CREATE)
        {
            Name = name;
            People = people;
            ForCall = forCall;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(People);
            v[2] = Slot.Of(ForCall);
        }
    }

    /// <summary>`group-join` (72)</summary>
    public sealed class GroupJoin : Args<Records.GroupJoinReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `reach` bool, optional</summary>
        public readonly bool? Reach;

        public GroupJoin(Ref? group = null, bool? reach = null) : base(Descs.Q_GROUP_JOIN)
        {
            Group = group;
            Reach = reach;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Reach);
        }
    }

    /// <summary>`group-decline` (73)</summary>
    public sealed class GroupDecline : Args<Done>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;

        public GroupDecline(Ref? group = null) : base(Descs.Q_GROUP_DECLINE)
        {
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
        }
    }

    /// <summary>`group-leave` (74)</summary>
    public sealed class GroupLeave : Args<Records.GroupLeaveReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `admins` [ref], optional</summary>
        public readonly IReadOnlyList<Ref>? Admins;
        /// <summary>3 `anyway` bool, optional</summary>
        public readonly bool? Anyway;

        public GroupLeave(Ref? group = null, IReadOnlyList<Ref>? admins = null, bool? anyway = null) : base(Descs.Q_GROUP_LEAVE)
        {
            Group = group;
            Admins = admins;
            Anyway = anyway;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Admins);
            v[2] = Slot.Of(Anyway);
        }
    }

    /// <summary>`group-reach` (75)</summary>
    public sealed class GroupReach : Args<Records.GroupReachReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `share` bool, optional</summary>
        public readonly bool? Share;
        /// <summary>3 `host` text, optional</summary>
        public readonly string? Host;

        public GroupReach(Ref? group = null, bool? share = null, string? host = null) : base(Descs.Q_GROUP_REACH)
        {
            Group = group;
            Share = share;
            Host = host;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Share);
            v[2] = Slot.Of(Host);
        }
    }

    /// <summary>`group-add` (76)</summary>
    public sealed class GroupAdd : Args<Done>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `people` [ref], optional</summary>
        public readonly IReadOnlyList<Ref>? People;
        /// <summary>3 `shown` text, optional</summary>
        public readonly string? Shown;

        public GroupAdd(Ref? group = null, IReadOnlyList<Ref>? people = null, string? shown = null) : base(Descs.Q_GROUP_ADD)
        {
            Group = group;
            People = people;
            Shown = shown;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(People);
            v[2] = Slot.Of(Shown);
        }
    }

    /// <summary>`group-remove` (77)</summary>
    public sealed class GroupRemove : Args<Records.GroupRemoveReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `who` ref, optional</summary>
        public readonly Ref? Who;

        public GroupRemove(Ref? group = null, Ref? who = null) : base(Descs.Q_GROUP_REMOVE)
        {
            Group = group;
            Who = who;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Who);
        }
    }

    /// <summary>`group-members` (78); pages after through members</summary>
    public sealed class GroupMembers : Args<Records.GroupMembersReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public readonly long? Limit;

        public GroupMembers(Ref? group = null, long? after = null, long? limit = null) : base(Descs.Q_GROUP_MEMBERS)
        {
            Group = group;
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(After);
            v[2] = Slot.Of(Limit);
        }
    }

    /// <summary>`group-set` (79)</summary>
    public sealed class GroupSet : Args<Done>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>3 `introductions` bool, optional</summary>
        public readonly bool? Introductions;
        /// <summary>4 `for_call` bool, optional</summary>
        public readonly bool? ForCall;

        public GroupSet(Ref? group = null, string? name = null, bool? introductions = null, bool? forCall = null) : base(Descs.Q_GROUP_SET)
        {
            Group = group;
            Name = name;
            Introductions = introductions;
            ForCall = forCall;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(Introductions);
            v[3] = Slot.Of(ForCall);
        }
    }

    /// <summary>`group-member` (80)</summary>
    public sealed class GroupMember : Args<Done>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>3 `shown` text, optional</summary>
        public readonly string? Shown;
        /// <summary>4 `introduce` bool, optional</summary>
        public readonly bool? Introduce;

        public GroupMember(Ref? group = null, Ref? who = null, string? shown = null, bool? introduce = null) : base(Descs.Q_GROUP_MEMBER)
        {
            Group = group;
            Who = who;
            Shown = shown;
            Introduce = introduce;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Who);
            v[2] = Slot.Of(Shown);
            v[3] = Slot.Of(Introduce);
        }
    }

    /// <summary>`group-connect` (81)</summary>
    public sealed class GroupConnect : Args<Records.GroupConnectReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>3 `note` text, optional</summary>
        public readonly string? Note;

        public GroupConnect(Ref? group = null, Ref? who = null, string? note = null) : base(Descs.Q_GROUP_CONNECT)
        {
            Group = group;
            Who = who;
            Note = note;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Who);
            v[2] = Slot.Of(Note);
        }
    }

    /// <summary>`group-role` (82)</summary>
    public sealed class GroupRole : Args<Records.GroupRoleReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>3 `role` text, optional</summary>
        public readonly string? Role;

        public GroupRole(Ref? group = null, Ref? who = null, string? role = null) : base(Descs.Q_GROUP_ROLE)
        {
            Group = group;
            Who = who;
            Role = role;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Who);
            v[2] = Slot.Of(Role);
        }
    }

    /// <summary>`group-post-again` (83); the node's own</summary>
    public sealed class GroupPostAgain : Args<Records.GroupPostAgainReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;

        public GroupPostAgain(Ref? group = null) : base(Descs.Q_GROUP_POST_AGAIN)
        {
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
        }
    }

    /// <summary>`group-moved-seen` (84); the node's own</summary>
    public sealed class GroupMovedSeen : Args<Done>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;

        public GroupMovedSeen(Ref? group = null) : base(Descs.Q_GROUP_MOVED_SEEN)
        {
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
        }
    }

    /// <summary>`group-confirm-move` (85)</summary>
    public sealed class GroupConfirmMove : Args<Records.GroupConfirmMoveReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>2 `moves` [bytes], optional</summary>
        public readonly IReadOnlyList<byte[]>? Moves;
        /// <summary>3 `to` [bytes], optional</summary>
        public readonly IReadOnlyList<byte[]>? To;

        public GroupConfirmMove(Ref? group = null, IReadOnlyList<byte[]>? moves = null, IReadOnlyList<byte[]>? to = null) : base(Descs.Q_GROUP_CONFIRM_MOVE)
        {
            Group = group;
            Moves = moves;
            To = to;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Moves);
            v[2] = Slot.Of(To);
        }
    }

    /// <summary>`group-leaving` (86)</summary>
    public sealed class GroupLeaving : Args<Records.GroupLeavingReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;

        public GroupLeaving(Ref? group = null) : base(Descs.Q_GROUP_LEAVING)
        {
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
        }
    }

    /// <summary>`group-rejoin` (87)</summary>
    public sealed class GroupRejoin : Args<Records.GroupRejoinReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public readonly Ref? Group;

        public GroupRejoin(Ref? group = null) : base(Descs.Q_GROUP_REJOIN)
        {
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
        }
    }

    /// <summary>`call` (100)</summary>
    public sealed class Call : Args<Records.CallReply>
    {
        public Call() : base(Descs.Q_CALL)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`call-start` (101)</summary>
    public sealed class CallStart : Args<Done>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `group` ref, optional</summary>
        public readonly Ref? Group;
        /// <summary>3 `formats` [bytes], optional</summary>
        public readonly IReadOnlyList<byte[]>? Formats;
        /// <summary>4 `format_names` [text], optional</summary>
        public readonly IReadOnlyList<string>? FormatNames;
        /// <summary>5 `ring` [ref], optional</summary>
        public readonly IReadOnlyList<Ref>? Ring;

        public CallStart(Ref? who = null, Ref? group = null, IReadOnlyList<byte[]>? formats = null, IReadOnlyList<string>? formatNames = null, IReadOnlyList<Ref>? ring = null) : base(Descs.Q_CALL_START)
        {
            Who = who;
            Group = group;
            Formats = formats;
            FormatNames = formatNames;
            Ring = ring;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Group);
            v[2] = Slot.Of(Formats);
            v[3] = Slot.Of(FormatNames);
            v[4] = Slot.Of(Ring);
        }
    }

    /// <summary>`call-answer` (102)</summary>
    public sealed class CallAnswer : Args<Done>
    {
        /// <summary>1 `formats` [bytes], optional</summary>
        public readonly IReadOnlyList<byte[]>? Formats;
        /// <summary>2 `format_names` [text], optional</summary>
        public readonly IReadOnlyList<string>? FormatNames;
        /// <summary>3 `reach` bool, optional</summary>
        public readonly bool? Reach;
        /// <summary>4 `join` bool, optional</summary>
        public readonly bool? Join;

        public CallAnswer(IReadOnlyList<byte[]>? formats = null, IReadOnlyList<string>? formatNames = null, bool? reach = null, bool? join = null) : base(Descs.Q_CALL_ANSWER)
        {
            Formats = formats;
            FormatNames = formatNames;
            Reach = reach;
            Join = join;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Formats);
            v[1] = Slot.Of(FormatNames);
            v[2] = Slot.Of(Reach);
            v[3] = Slot.Of(Join);
        }
    }

    /// <summary>`call-end` (103)</summary>
    public sealed class CallEnd : Args<Done>
    {
        public CallEnd() : base(Descs.Q_CALL_END)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`call-media` (104); a stream follows</summary>
    public sealed class CallMedia : Args<Done>
    {
        public CallMedia() : base(Descs.Q_CALL_MEDIA)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`clip-copy` (105)</summary>
    public sealed class ClipCopy : Args<Records.ClipCopyReply>
    {
        /// <summary>1 `text` text, optional</summary>
        public readonly string? Text;

        public ClipCopy(string? text = null) : base(Descs.Q_CLIP_COPY)
        {
            Text = text;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Text);
        }
    }

    /// <summary>`clip` (106)</summary>
    public sealed class Clip : Args<Records.ClipReply>
    {
        public Clip() : base(Descs.Q_CLIP)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`files` (120); pages after through files</summary>
    public sealed class Files : Args<Records.FilesReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;
        /// <summary>2 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Files(string? path = null, long? after = null, long? limit = null) : base(Descs.Q_FILES)
        {
            Path = path;
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(After);
            v[2] = Slot.Of(Limit);
        }
    }

    /// <summary>`mkdir` (121)</summary>
    public sealed class Mkdir : Args<Records.MkdirReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;

        public Mkdir(string? path = null) : base(Descs.Q_MKDIR)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>`move` (122)</summary>
    public sealed class Move : Args<Records.MoveReply>
    {
        /// <summary>1 `from` text, optional</summary>
        public readonly string? From;
        /// <summary>2 `to` text, optional</summary>
        public readonly string? To;

        public Move(string? from = null, string? to = null) : base(Descs.Q_MOVE)
        {
            From = from;
            To = to;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(To);
        }
    }

    /// <summary>`remove` (123)</summary>
    public sealed class Remove : Args<Records.RemoveReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;

        public Remove(string? path = null) : base(Descs.Q_REMOVE)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>`copy` (124)</summary>
    public sealed class Copy : Args<Records.CopyReply>
    {
        /// <summary>1 `from` text, optional</summary>
        public readonly string? From;
        /// <summary>2 `to` text, optional</summary>
        public readonly string? To;

        public Copy(string? from = null, string? to = null) : base(Descs.Q_COPY)
        {
            From = from;
            To = to;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(To);
        }
    }

    /// <summary>`put` (125)</summary>
    public sealed class Put : Args<Records.PutReply>
    {
        /// <summary>1 `from` text, optional</summary>
        public readonly string? From;
        /// <summary>2 `to` text, optional</summary>
        public readonly string? To;

        public Put(string? from = null, string? to = null) : base(Descs.Q_PUT)
        {
            From = from;
            To = to;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(To);
        }
    }

    /// <summary>`save` (126)</summary>
    public sealed class Save : Args<Records.SaveReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;
        /// <summary>2 `to` text, optional</summary>
        public readonly string? To;
        /// <summary>3 `version` uint, optional</summary>
        public readonly long? Version;

        public Save(string? path = null, string? to = null, long? version = null) : base(Descs.Q_SAVE)
        {
            Path = path;
            To = to;
            Version = version;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(To);
            v[2] = Slot.Of(Version);
        }
    }

    /// <summary>`write` (127)</summary>
    public sealed class Write : Args<Records.WriteReply>
    {
        /// <summary>1 `from` text, optional</summary>
        public readonly string? From;
        /// <summary>2 `path` text, optional</summary>
        public readonly string? Path;

        public Write(string? from = null, string? path = null) : base(Descs.Q_WRITE)
        {
            From = from;
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(Path);
        }
    }

    /// <summary>`share` (128)</summary>
    public sealed class Share : Args<Records.ShareReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `paths` [text], optional</summary>
        public readonly IReadOnlyList<string>? Paths;
        /// <summary>3 `text` text, optional</summary>
        public readonly string? Text;
        /// <summary>4 `group` ref, optional</summary>
        public readonly Ref? Group;

        public Share(Ref? who = null, IReadOnlyList<string>? paths = null, string? text = null, Ref? group = null) : base(Descs.Q_SHARE)
        {
            Who = who;
            Paths = paths;
            Text = text;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Paths);
            v[2] = Slot.Of(Text);
            v[3] = Slot.Of(Group);
        }
    }

    /// <summary>`mount` (129); the node's own</summary>
    public sealed class Mount : Args<Records.MountReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;

        public Mount(string? path = null) : base(Descs.Q_MOUNT)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>`unmount` (130); the node's own</summary>
    public sealed class Unmount : Args<Done>
    {
        public Unmount() : base(Descs.Q_UNMOUNT)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`flush` (131); the node's own</summary>
    public sealed class Flush : Args<Records.FlushReply>
    {
        public Flush() : base(Descs.Q_FLUSH)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`conflicts` (132); the node's own; pages after through conflicts</summary>
    public sealed class Conflicts : Args<Records.ConflictsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Conflicts(long? after = null, long? limit = null) : base(Descs.Q_CONFLICTS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`history` (133); pages after through versions</summary>
    public sealed class History : Args<Records.HistoryReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;
        /// <summary>2 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public readonly long? Limit;

        public History(string? path = null, long? after = null, long? limit = null) : base(Descs.Q_HISTORY)
        {
            Path = path;
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(After);
            v[2] = Slot.Of(Limit);
        }
    }

    /// <summary>`restore` (134)</summary>
    public sealed class Restore : Args<Records.RestoreReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;
        /// <summary>2 `version` uint, optional</summary>
        public readonly long? Version;

        public Restore(string? path = null, long? version = null) : base(Descs.Q_RESTORE)
        {
            Path = path;
            Version = version;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(Version);
        }
    }

    /// <summary>`pin` (135); the node's own</summary>
    public sealed class Pin : Args<Records.PinReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;

        public Pin(string? path = null) : base(Descs.Q_PIN)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>`unpin` (136); the node's own</summary>
    public sealed class Unpin : Args<Records.UnpinReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;

        public Unpin(string? path = null) : base(Descs.Q_UNPIN)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>`retention` (137); the node's own</summary>
    public sealed class Retention : Args<Records.RetentionReply>
    {
        /// <summary>1 `mode` text, optional</summary>
        public readonly string? Mode;

        public Retention(string? mode = null) : base(Descs.Q_RETENTION)
        {
            Mode = mode;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Mode);
        }
    }

    /// <summary>`keep-old` (138); the node's own</summary>
    public sealed class KeepOld : Args<Records.KeepOldReply>
    {
        /// <summary>1 `keep` text, optional</summary>
        public readonly string? Keep;
        /// <summary>2 `space` ref, optional</summary>
        public readonly Ref? Space;

        public KeepOld(string? keep = null, Ref? space = null) : base(Descs.Q_KEEP_OLD)
        {
            Keep = keep;
            Space = space;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Keep);
            v[1] = Slot.Of(Space);
        }
    }

    /// <summary>`free-space` (139); the node's own</summary>
    public sealed class FreeSpace : Args<Records.FreeSpaceReply>
    {
        /// <summary>1 `dry_run` bool, optional</summary>
        public readonly bool? DryRun;
        /// <summary>2 `unnamed` bool, optional</summary>
        public readonly bool? Unnamed;
        /// <summary>3 `delete` bool, optional</summary>
        public readonly bool? Delete;

        public FreeSpace(bool? dryRun = null, bool? unnamed = null, bool? delete = null) : base(Descs.Q_FREE_SPACE)
        {
            DryRun = dryRun;
            Unnamed = unnamed;
            Delete = delete;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(DryRun);
            v[1] = Slot.Of(Unnamed);
            v[2] = Slot.Of(Delete);
        }
    }

    /// <summary>`space-usage` (140); the node's own; pages after through spaces</summary>
    public sealed class SpaceUsage : Args<Records.SpaceUsageReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public SpaceUsage(long? after = null, long? limit = null) : base(Descs.Q_SPACE_USAGE)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`history-empty` (141); the node's own</summary>
    public sealed class HistoryEmpty : Args<Records.HistoryEmptyReply>
    {
        /// <summary>1 `space` ref, optional</summary>
        public readonly Ref? Space;

        public HistoryEmpty(Ref? space = null) : base(Descs.Q_HISTORY_EMPTY)
        {
            Space = space;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Space);
        }
    }

    /// <summary>`guardians` (150); the node's own</summary>
    public sealed class Guardians : Args<Records.GuardiansReply>
    {
        public Guardians() : base(Descs.Q_GUARDIANS)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`guardians-set` (151); the node's own</summary>
    public sealed class GuardiansSet : Args<Records.GuardiansSetReply>
    {
        /// <summary>1 `who` [ref], optional</summary>
        public readonly IReadOnlyList<Ref>? Who;
        /// <summary>2 `threshold` uint, optional</summary>
        public readonly long? Threshold;
        /// <summary>3 `delay` uint, optional</summary>
        public readonly long? Delay;
        /// <summary>4 `words` text, optional</summary>
        public readonly string? Words;

        public GuardiansSet(IReadOnlyList<Ref>? who = null, long? threshold = null, long? delay = null, string? words = null) : base(Descs.Q_GUARDIANS_SET)
        {
            Who = who;
            Threshold = threshold;
            Delay = delay;
            Words = words;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Threshold);
            v[2] = Slot.Of(Delay);
            v[3] = Slot.Of(Words);
        }
    }

    /// <summary>`guardians-object` (152); the node's own</summary>
    public sealed class GuardiansObject : Args<Done>
    {
        /// <summary>1 `fingerprint` text, optional</summary>
        public readonly string? Fingerprint;

        public GuardiansObject(string? fingerprint = null) : base(Descs.Q_GUARDIANS_OBJECT)
        {
            Fingerprint = fingerprint;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Fingerprint);
        }
    }

    /// <summary>`guardians-ask` (153); the node's own</summary>
    public sealed class GuardiansAsk : Args<Records.GuardiansAskReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;

        public GuardiansAsk(Ref? who = null) : base(Descs.Q_GUARDIANS_ASK)
        {
            Who = who;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
        }
    }

    /// <summary>`guarding` (154); the node's own</summary>
    public sealed class Guarding : Args<Records.GuardingReply>
    {
        public Guarding() : base(Descs.Q_GUARDING)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`guarding-invite` (155); the node's own</summary>
    public sealed class GuardingInvite : Args<Records.GuardingInviteReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `at` text, optional</summary>
        public readonly string? At;

        public GuardingInvite(Ref? who = null, string? at = null) : base(Descs.Q_GUARDING_INVITE)
        {
            Who = who;
            At = at;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(At);
        }
    }

    /// <summary>`guarding-accept` (156); the node's own</summary>
    public sealed class GuardingAccept : Args<Records.GuardingAcceptReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;

        public GuardingAccept(Ref? who = null) : base(Descs.Q_GUARDING_ACCEPT)
        {
            Who = who;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
        }
    }

    /// <summary>`guarding-confirm-change` (157); the node's own</summary>
    public sealed class GuardingConfirmChange : Args<Records.GuardingConfirmChangeReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `fingerprint` text, optional</summary>
        public readonly string? Fingerprint;
        /// <summary>3 `understood` bool, optional</summary>
        public readonly bool? Understood;

        public GuardingConfirmChange(Ref? who = null, string? fingerprint = null, bool? understood = null) : base(Descs.Q_GUARDING_CONFIRM_CHANGE)
        {
            Who = who;
            Fingerprint = fingerprint;
            Understood = understood;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Fingerprint);
            v[2] = Slot.Of(Understood);
        }
    }

    /// <summary>`guarding-never` (158); the node's own</summary>
    public sealed class GuardingNever : Args<Records.GuardingNeverReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `fingerprint` text, optional</summary>
        public readonly string? Fingerprint;

        public GuardingNever(Ref? who = null, string? fingerprint = null) : base(Descs.Q_GUARDING_NEVER)
        {
            Who = who;
            Fingerprint = fingerprint;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Fingerprint);
        }
    }

    /// <summary>`guarding-caution` (159); the node's own</summary>
    public sealed class GuardingCaution : Args<Records.GuardingCautionReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;

        public GuardingCaution(Ref? who = null) : base(Descs.Q_GUARDING_CAUTION)
        {
            Who = who;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
        }
    }

    /// <summary>`guarding-endorse` (160); the node's own</summary>
    public sealed class GuardingEndorse : Args<Records.GuardingEndorseReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `fingerprint` text, optional</summary>
        public readonly string? Fingerprint;
        /// <summary>3 `understood` bool, optional</summary>
        public readonly bool? Understood;

        public GuardingEndorse(Ref? who = null, string? fingerprint = null, bool? understood = null) : base(Descs.Q_GUARDING_ENDORSE)
        {
            Who = who;
            Fingerprint = fingerprint;
            Understood = understood;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Fingerprint);
            v[2] = Slot.Of(Understood);
        }
    }

    /// <summary>`guarding-confirm` (161); the node's own</summary>
    public sealed class GuardingConfirm : Args<Records.GuardingConfirmReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `fingerprint` text, optional</summary>
        public readonly string? Fingerprint;
        /// <summary>3 `understood` bool, optional</summary>
        public readonly bool? Understood;

        public GuardingConfirm(Ref? who = null, string? fingerprint = null, bool? understood = null) : base(Descs.Q_GUARDING_CONFIRM)
        {
            Who = who;
            Fingerprint = fingerprint;
            Understood = understood;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Fingerprint);
            v[2] = Slot.Of(Understood);
        }
    }

    /// <summary>`recover` (162); the node's own</summary>
    public sealed class Recover : Args<Records.RecoverReply>
    {
        public Recover() : base(Descs.Q_RECOVER)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`recover-start` (163); the node's own</summary>
    public sealed class RecoverStart : Args<Records.RecoverStartReply>
    {
        /// <summary>1 `code` text, optional</summary>
        public readonly string? Code;
        /// <summary>2 `identity` ref, optional</summary>
        public readonly Ref? Identity;

        public RecoverStart(string? code = null, Ref? identity = null) : base(Descs.Q_RECOVER_START)
        {
            Code = code;
            Identity = identity;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Code);
            v[1] = Slot.Of(Identity);
        }
    }

    /// <summary>`recover-invite` (164); the node's own</summary>
    public sealed class RecoverInvite : Args<Records.RecoverInviteReply>
    {
        /// <summary>1 `at` text, optional</summary>
        public readonly string? At;

        public RecoverInvite(string? at = null) : base(Descs.Q_RECOVER_INVITE)
        {
            At = at;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(At);
        }
    }

    // 165 `recover-keep-succession`: no longer answered

    /// <summary>`recover-lost-at` (166); the node's own</summary>
    public sealed class RecoverLostAt : Args<Records.RecoverLostAtReply>
    {
        /// <summary>1 `lost_at` uint, optional</summary>
        public readonly long? LostAt;

        public RecoverLostAt(long? lostAt = null) : base(Descs.Q_RECOVER_LOST_AT)
        {
            LostAt = lostAt;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(LostAt);
        }
    }

    /// <summary>`recover-cancel` (167); the node's own</summary>
    public sealed class RecoverCancel : Args<Records.RecoverCancelReply>
    {
        public RecoverCancel() : base(Descs.Q_RECOVER_CANCEL)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`recover-finish` (168); the node's own</summary>
    public sealed class RecoverFinish : Args<Records.RecoverFinishReply>
    {
        /// <summary>1 `without_account` bool, optional</summary>
        public readonly bool? WithoutAccount;
        /// <summary>2 `lost_at` uint, optional</summary>
        public readonly long? LostAt;

        public RecoverFinish(bool? withoutAccount = null, long? lostAt = null) : base(Descs.Q_RECOVER_FINISH)
        {
            WithoutAccount = withoutAccount;
            LostAt = lostAt;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(WithoutAccount);
            v[1] = Slot.Of(LostAt);
        }
    }

    /// <summary>`keep-work` (169); the node's own</summary>
    public sealed class KeepWork : Args<Records.KeepWorkReply>
    {
        /// <summary>1 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>2 `up_to` text, optional</summary>
        public readonly string? UpTo;

        public KeepWork(string? name = null, string? upTo = null) : base(Descs.Q_KEEP_WORK)
        {
            Name = name;
            UpTo = upTo;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(UpTo);
        }
    }

    /// <summary>`recovery-check` (170); the node's own</summary>
    public sealed class RecoveryCheck : Args<Done>
    {
        /// <summary>1 `words` text, optional</summary>
        public readonly string? Words;

        public RecoveryCheck(string? words = null) : base(Descs.Q_RECOVERY_CHECK)
        {
            Words = words;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Words);
        }
    }

    /// <summary>`recovery-sheet` (171); the node's own</summary>
    public sealed class RecoverySheet : Args<Records.RecoverySheetReply>
    {
        public RecoverySheet() : base(Descs.Q_RECOVERY_SHEET)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`restore-from-host` (172); the node's own</summary>
    public sealed class RestoreFromHost : Args<Records.RestoreFromHostReply>
    {
        // 3 `key` text: no longer used, never sent, passed over when read
        /// <summary>1 `words` text, optional</summary>
        public readonly string? Words;
        /// <summary>2 `at` text, optional</summary>
        public readonly string? At;
        /// <summary>4 `key` bytes, optional</summary>
        public readonly byte[]? Key;

        public RestoreFromHost(string? words = null, string? at = null, byte[]? key = null) : base(Descs.Q_RESTORE_FROM_HOST)
        {
            Words = words;
            At = at;
            Key = key;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Words);
            v[1] = Slot.Of(At);
            v[2] = Slot.Of(Key);
        }
    }

    /// <summary>`recover-undo` (173); the node's own</summary>
    public sealed class RecoverUndo : Args<Records.RecoverUndoReply>
    {
        /// <summary>1 `to` bytes, optional</summary>
        public readonly byte[]? To;

        public RecoverUndo(byte[]? to = null) : base(Descs.Q_RECOVER_UNDO)
        {
            To = to;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(To);
        }
    }

    /// <summary>`recover-kept-seen` (174); the node's own</summary>
    public sealed class RecoverKeptSeen : Args<Records.RecoverKeptSeenReply>
    {
        /// <summary>1 `to` [bytes], optional</summary>
        public readonly IReadOnlyList<byte[]>? To;

        public RecoverKeptSeen(IReadOnlyList<byte[]>? to = null) : base(Descs.Q_RECOVER_KEPT_SEEN)
        {
            To = to;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(To);
        }
    }

    /// <summary>`recover-stop-waiting` (175); the node's own</summary>
    public sealed class RecoverStopWaiting : Args<Records.RecoverStopWaitingReply>
    {
        /// <summary>1 `all` bool, optional</summary>
        public readonly bool? All;
        /// <summary>2 `who` ref, optional</summary>
        public readonly Ref? Who;

        public RecoverStopWaiting(bool? all = null, Ref? who = null) : base(Descs.Q_RECOVER_STOP_WAITING)
        {
            All = all;
            Who = who;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(All);
            v[1] = Slot.Of(Who);
        }
    }

    /// <summary>`router` (180); the node's own</summary>
    public sealed class Router : Args<Records.RouterReply>
    {
        /// <summary>1 `on` bool, optional</summary>
        public readonly bool? On;
        /// <summary>2 `this_device` bool, optional</summary>
        public readonly bool? ThisDevice;

        public Router(bool? on = null, bool? thisDevice = null) : base(Descs.Q_ROUTER)
        {
            On = on;
            ThisDevice = thisDevice;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(On);
            v[1] = Slot.Of(ThisDevice);
        }
    }

    /// <summary>`bluetooth` (181); the node's own</summary>
    public sealed class Bluetooth : Args<Records.BluetoothReply>
    {
        /// <summary>1 `mode` text, optional</summary>
        public readonly string? Mode;

        public Bluetooth(string? mode = null) : base(Descs.Q_BLUETOOTH)
        {
            Mode = mode;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Mode);
        }
    }

    /// <summary>`network` (182); the node's own</summary>
    public sealed class Network : Args<Records.NetworkReply>
    {
        /// <summary>1 `mine` bool, optional</summary>
        public readonly bool? Mine;
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;

        public Network(bool? mine = null, string? name = null) : base(Descs.Q_NETWORK)
        {
            Mine = mine;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Mine);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>`host` (183); the node's own</summary>
    public sealed class Host : Args<Records.HostReply>
    {
        /// <summary>1 `addresses` [text], optional</summary>
        public readonly IReadOnlyList<string>? Addresses;

        public Host(IReadOnlyList<string>? addresses = null) : base(Descs.Q_HOST)
        {
            Addresses = addresses;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addresses);
        }
    }

    /// <summary>`host-off` (184); the node's own</summary>
    public sealed class HostOff : Args<Records.HostOffReply>
    {
        public HostOff() : base(Descs.Q_HOST_OFF)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`peer-add` (185); the node's own</summary>
    public sealed class PeerAdd : Args<Records.PeerAddReply>
    {
        /// <summary>1 `addr` text, optional</summary>
        public readonly string? Addr;

        public PeerAdd(string? addr = null) : base(Descs.Q_PEER_ADD)
        {
            Addr = addr;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addr);
        }
    }

    /// <summary>`peer-remove` (186); the node's own</summary>
    public sealed class PeerRemove : Args<Done>
    {
        /// <summary>1 `addr` text, optional</summary>
        public readonly string? Addr;

        public PeerRemove(string? addr = null) : base(Descs.Q_PEER_REMOVE)
        {
            Addr = addr;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addr);
        }
    }

    /// <summary>`peer-list` (187); the node's own; pages after through peers</summary>
    public sealed class PeerList : Args<Records.PeerListReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public PeerList(long? after = null, long? limit = null) : base(Descs.Q_PEER_LIST)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`host-offer` (188)</summary>
    public sealed class HostOffer : Args<Records.HostOfferReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;
        /// <summary>2 `devices` [text], optional</summary>
        public readonly IReadOnlyList<string>? Devices;
        /// <summary>3 `envelopes` uint, optional</summary>
        public readonly long? Envelopes;
        /// <summary>4 `relay_mb` uint, optional</summary>
        public readonly long? RelayMb;

        public HostOffer(Ref? who = null, IReadOnlyList<string>? devices = null, long? envelopes = null, long? relayMb = null) : base(Descs.Q_HOST_OFFER)
        {
            Who = who;
            Devices = devices;
            Envelopes = envelopes;
            RelayMb = relayMb;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
            v[1] = Slot.Of(Devices);
            v[2] = Slot.Of(Envelopes);
            v[3] = Slot.Of(RelayMb);
        }
    }

    /// <summary>`host-accept` (189)</summary>
    public sealed class HostAccept : Args<Records.HostAcceptReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;

        public HostAccept(Ref? who = null) : base(Descs.Q_HOST_ACCEPT)
        {
            Who = who;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
        }
    }

    /// <summary>`host-end` (190)</summary>
    public sealed class HostEnd : Args<Records.HostEndReply>
    {
        /// <summary>1 `who` ref, optional</summary>
        public readonly Ref? Who;

        public HostEnd(Ref? who = null) : base(Descs.Q_HOST_END)
        {
            Who = who;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Who);
        }
    }

    /// <summary>`hosting` (191)</summary>
    public sealed class Hosting : Args<Records.HostingReply>
    {
        public Hosting() : base(Descs.Q_HOSTING)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    // 200 `inspect-on`: the node's tooling, which no window asks

    // 201 `inspect-off`: the node's tooling, which no window asks

    // 202 `inspect`: the node's tooling, which no window asks

    // 203 `inspect-identity`: the node's tooling, which no window asks

    // 204 `inspect-space`: the node's tooling, which no window asks

    // 205 `inspect-entries`: the node's tooling, which no window asks

    // 206 `inspect-entry`: the node's tooling, which no window asks

    // 207 `inspect-nodes`: the node's tooling, which no window asks

    // 208 `inspect-node`: the node's tooling, which no window asks

    // 209 `debug-tree`: the node's tooling, which no window asks

    // 210 `speedtest`: the node's tooling, which no window asks

    /// <summary>`app-questions` (220); pages after through questions</summary>
    public sealed class AppQuestions : Args<Records.AppQuestionsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public AppQuestions(long? after = null, long? limit = null) : base(Descs.Q_APP_QUESTIONS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`app-answer` (221)</summary>
    public sealed class AppAnswer : Args<Done>
    {
        /// <summary>1 `id` uint, optional</summary>
        public readonly long? Id;
        /// <summary>2 `yes` bool, optional</summary>
        public readonly bool? Yes;
        /// <summary>3 `people` [ref], optional</summary>
        public readonly IReadOnlyList<Ref>? People;
        /// <summary>4 `role` text, optional</summary>
        public readonly string? Role;
        /// <summary>5 `space` ref, optional</summary>
        public readonly Ref? Space;

        public AppAnswer(long? id = null, bool? yes = null, IReadOnlyList<Ref>? people = null, string? role = null, Ref? space = null) : base(Descs.Q_APP_ANSWER)
        {
            Id = id;
            Yes = yes;
            People = people;
            Role = role;
            Space = space;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Id);
            v[1] = Slot.Of(Yes);
            v[2] = Slot.Of(People);
            v[3] = Slot.Of(Role);
            v[4] = Slot.Of(Space);
        }
    }

    /// <summary>`approvals` (222); pages after through approvals</summary>
    public sealed class Approvals : Args<Records.ApprovalsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public Approvals(long? after = null, long? limit = null) : base(Descs.Q_APPROVALS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`approval-revoke` (223)</summary>
    public sealed class ApprovalRevoke : Args<Done>
    {
        /// <summary>1 `id` ref, optional</summary>
        public readonly Ref? Id;

        public ApprovalRevoke(Ref? id = null) : base(Descs.Q_APPROVAL_REVOKE)
        {
            Id = id;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Id);
        }
    }

    /// <summary>`app-offers` (224); pages after through offers</summary>
    public sealed class AppOffers : Args<Records.AppOffersReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public readonly long? Limit;

        public AppOffers(long? after = null, long? limit = null) : base(Descs.Q_APP_OFFERS)
        {
            After = after;
            Limit = limit;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`app-join` (225)</summary>
    public sealed class AppJoin : Args<Records.AppJoinReply>
    {
        /// <summary>1 `space` ref, optional</summary>
        public readonly Ref? Space;

        public AppJoin(Ref? space = null) : base(Descs.Q_APP_JOIN)
        {
            Space = space;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Space);
        }
    }

    /// <summary>`wake` (226)</summary>
    public sealed class Wake : Args<Records.WakeReply>
    {
        public Wake() : base(Descs.Q_WAKE)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`deleted` (227); pages after through files</summary>
    public sealed class Deleted : Args<Records.DeletedReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;
        /// <summary>2 `after` uint, optional</summary>
        public readonly long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public readonly long? Limit;
        /// <summary>4 `hidden` bool, optional</summary>
        public readonly bool? Hidden;

        public Deleted(string? path = null, long? after = null, long? limit = null, bool? hidden = null) : base(Descs.Q_DELETED)
        {
            Path = path;
            After = after;
            Limit = limit;
            Hidden = hidden;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(After);
            v[2] = Slot.Of(Limit);
            v[3] = Slot.Of(Hidden);
        }
    }

    /// <summary>`undelete` (228)</summary>
    public sealed class Undelete : Args<Records.UndeleteReply>
    {
        /// <summary>1 `path` text, optional</summary>
        public readonly string? Path;
        /// <summary>2 `id` ref, optional</summary>
        public readonly Ref? Id;

        public Undelete(string? path = null, Ref? id = null) : base(Descs.Q_UNDELETE)
        {
            Path = path;
            Id = id;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(Id);
        }
    }
}

// glossary:technical-end
