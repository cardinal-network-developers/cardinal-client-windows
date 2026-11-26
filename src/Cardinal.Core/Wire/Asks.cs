// Generated from interface/interface.bin (node 4ded0c3 (main: Merge interface-crate), crates/interface/interface.bin; sha-256 894e3a0a3e95f296ed4206cf5ac4364a2149d3e8687f38572cfe176304ce6de7)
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public Status() : base(Descs.Q_STATUS)
        {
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
        public bool? Window;

        public Watch() : base(Descs.Q_WATCH)
        {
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
        public bool? PluggedIn;
        /// <summary>2 `metered` bool, optional</summary>
        public bool? Metered;

        public Conditions() : base(Descs.Q_CONDITIONS)
        {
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
        public string? Why;

        public NetworkChanged() : base(Descs.Q_NETWORK_CHANGED)
        {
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
        public string? Name;
        /// <summary>2 `answers` [text], optional</summary>
        public IReadOnlyList<string>? Answers;
        /// <summary>3 `device` text, optional</summary>
        public string? Device;

        public SetupFinish() : base(Descs.Q_SETUP_FINISH)
        {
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
        public string? Name;

        public Me() : base(Descs.Q_ME)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public Devices() : base(Descs.Q_DEVICES)
        {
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
        public Ref? Device;
        /// <summary>2 `name` text, optional</summary>
        public string? Name;

        public DeviceRename() : base(Descs.Q_DEVICE_RENAME)
        {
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
        public Ref? Who;
        /// <summary>2 `lost` bool, optional</summary>
        public bool? Lost;
        /// <summary>3 `words` text, optional</summary>
        public string? Words;

        public RemoveDevice() : base(Descs.Q_REMOVE_DEVICE)
        {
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
        public string? Device;

        public PairShow() : base(Descs.Q_PAIR_SHOW)
        {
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
        public string? Code;
        /// <summary>2 `at` text, optional</summary>
        public string? At;
        /// <summary>3 `admin` bool, optional</summary>
        public bool? Admin;
        /// <summary>4 `words` text, optional</summary>
        public string? Words;
        /// <summary>5 `device` text, optional</summary>
        public string? Device;

        public PairType() : base(Descs.Q_PAIR_TYPE)
        {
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
        public bool? All;
        /// <summary>2 `after` uint, optional</summary>
        public long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public long? Limit;

        public Contacts() : base(Descs.Q_CONTACTS)
        {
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
        public Ref? Who;
        /// <summary>2 `setting` text, optional</summary>
        public string? Setting;
        /// <summary>3 `name` text, optional</summary>
        public string? Name;
        /// <summary>4 `picture` text, optional</summary>
        public string? Picture;
        /// <summary>5 `category` text, optional</summary>
        public string? Category;
        /// <summary>6 `host` text, optional</summary>
        public string? Host;

        public Contact() : base(Descs.Q_CONTACT)
        {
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
        public Ref? Who;
        /// <summary>2 `look` bool, optional</summary>
        public bool? Look;
        /// <summary>3 `at` text, optional</summary>
        public string? At;
        /// <summary>4 `after` uint, optional</summary>
        public long? After;
        /// <summary>5 `limit` uint, optional</summary>
        public long? Limit;

        public ContactStatus() : base(Descs.Q_CONTACT_STATUS)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public Conversations() : base(Descs.Q_CONVERSATIONS)
        {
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
        public Ref? Who;
        /// <summary>2 `group` ref, optional</summary>
        public Ref? Group;
        /// <summary>3 `before` ref, optional</summary>
        public Ref? Before;
        /// <summary>4 `limit` uint, optional</summary>
        public long? Limit;

        public Messages() : base(Descs.Q_MESSAGES)
        {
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
        public Ref? Who;
        /// <summary>2 `text` text, optional</summary>
        public string? Text;
        /// <summary>3 `reply_to` ref, optional</summary>
        public Ref? ReplyTo;
        /// <summary>4 `attach` [text], optional</summary>
        public IReadOnlyList<string>? Attach;
        /// <summary>5 `group` ref, optional</summary>
        public Ref? Group;

        public Say() : base(Descs.Q_SAY)
        {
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
        public Ref? Who;
        /// <summary>2 `id` ref, optional</summary>
        public Ref? Id;
        /// <summary>3 `index` uint, optional</summary>
        public long? Index;
        /// <summary>4 `to` text, optional</summary>
        public string? To;
        /// <summary>5 `group` ref, optional</summary>
        public Ref? Group;

        public SaveAttachment() : base(Descs.Q_SAVE_ATTACHMENT)
        {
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
        public Ref? Who;
        /// <summary>2 `id` ref, optional</summary>
        public Ref? Id;
        /// <summary>3 `text` text, optional</summary>
        public string? Text;
        /// <summary>4 `group` ref, optional</summary>
        public Ref? Group;

        public EditMessage() : base(Descs.Q_EDIT_MESSAGE)
        {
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
        public Ref? Who;
        /// <summary>2 `id` ref, optional</summary>
        public Ref? Id;
        /// <summary>3 `group` ref, optional</summary>
        public Ref? Group;

        public DeleteMessage() : base(Descs.Q_DELETE_MESSAGE)
        {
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
        public Ref? Who;
        /// <summary>2 `id` ref, optional</summary>
        public Ref? Id;
        /// <summary>3 `text` text, optional</summary>
        public string? Text;
        /// <summary>4 `group` ref, optional</summary>
        public Ref? Group;

        public React() : base(Descs.Q_REACT)
        {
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
        public Ref? Who;
        /// <summary>2 `group` ref, optional</summary>
        public Ref? Group;

        public MarkRead() : base(Descs.Q_MARK_READ)
        {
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
        public bool? On;

        public ReadMarkers() : base(Descs.Q_READ_MARKERS)
        {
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
        public string? Address;
        /// <summary>2 `name` text, optional</summary>
        public string? Name;
        /// <summary>3 `hosts_only` bool, optional</summary>
        public bool? HostsOnly;
        /// <summary>4 `no_introductions` bool, optional</summary>
        public bool? NoIntroductions;

        public Invite() : base(Descs.Q_INVITE)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Address);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(HostsOnly);
            v[3] = Slot.Of(NoIntroductions);
        }
    }

    /// <summary>`accept` (43)</summary>
    public sealed class Accept : Args<Records.AcceptReply>
    {
        /// <summary>1 `code` text, optional</summary>
        public string? Code;
        /// <summary>2 `name` text, optional</summary>
        public string? Name;
        /// <summary>3 `via` text, optional</summary>
        public string? Via;
        /// <summary>4 `hosts_only` bool, optional</summary>
        public bool? HostsOnly;
        /// <summary>5 `no_introductions` bool, optional</summary>
        public bool? NoIntroductions;
        /// <summary>6 `for` ref, optional</summary>
        public Ref? For;

        public Accept() : base(Descs.Q_ACCEPT)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public Invitations() : base(Descs.Q_INVITATIONS)
        {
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
        public Ref? Id;

        public CancelInvitation() : base(Descs.Q_CANCEL_INVITATION)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public Introductions() : base(Descs.Q_INTRODUCTIONS)
        {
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
        public Ref? Who;
        /// <summary>2 `to` ref, optional</summary>
        public Ref? To;
        /// <summary>3 `note` text, optional</summary>
        public string? Note;

        public Introduce() : base(Descs.Q_INTRODUCE)
        {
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
        public Ref? Id;

        public IntroductionAccept() : base(Descs.Q_INTRODUCTION_ACCEPT)
        {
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
        public Ref? Id;

        public IntroductionDecline() : base(Descs.Q_INTRODUCTION_DECLINE)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public Groups() : base(Descs.Q_GROUPS)
        {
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
        /// <summary>1 `name` text, optional</summary>
        public string? Name;
        /// <summary>2 `people` [ref], optional</summary>
        public IReadOnlyList<Ref>? People;
        /// <summary>3 `for_call` bool, optional</summary>
        public bool? ForCall;
        /// <summary>4 `history` bool, optional</summary>
        public bool? History;

        public GroupCreate() : base(Descs.Q_GROUP_CREATE)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(People);
            v[2] = Slot.Of(ForCall);
            v[3] = Slot.Of(History);
        }
    }

    /// <summary>`group-join` (72)</summary>
    public sealed class GroupJoin : Args<Records.GroupJoinReply>
    {
        /// <summary>1 `group` ref, optional</summary>
        public Ref? Group;
        /// <summary>2 `reach` bool, optional</summary>
        public bool? Reach;

        public GroupJoin() : base(Descs.Q_GROUP_JOIN)
        {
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
        public Ref? Group;

        public GroupDecline() : base(Descs.Q_GROUP_DECLINE)
        {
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
        public Ref? Group;
        /// <summary>2 `admins` [ref], optional</summary>
        public IReadOnlyList<Ref>? Admins;
        /// <summary>3 `anyway` bool, optional</summary>
        public bool? Anyway;

        public GroupLeave() : base(Descs.Q_GROUP_LEAVE)
        {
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
        public Ref? Group;
        /// <summary>2 `share` bool, optional</summary>
        public bool? Share;
        /// <summary>3 `host` text, optional</summary>
        public string? Host;

        public GroupReach() : base(Descs.Q_GROUP_REACH)
        {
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
        public Ref? Group;
        /// <summary>2 `people` [ref], optional</summary>
        public IReadOnlyList<Ref>? People;
        /// <summary>3 `shown` text, optional</summary>
        public string? Shown;

        public GroupAdd() : base(Descs.Q_GROUP_ADD)
        {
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
        public Ref? Group;
        /// <summary>2 `who` ref, optional</summary>
        public Ref? Who;

        public GroupRemove() : base(Descs.Q_GROUP_REMOVE)
        {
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
        public Ref? Group;
        /// <summary>2 `after` uint, optional</summary>
        public long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public long? Limit;

        public GroupMembers() : base(Descs.Q_GROUP_MEMBERS)
        {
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
        public Ref? Group;
        /// <summary>2 `name` text, optional</summary>
        public string? Name;
        /// <summary>3 `introductions` bool, optional</summary>
        public bool? Introductions;
        /// <summary>4 `for_call` bool, optional</summary>
        public bool? ForCall;

        public GroupSet() : base(Descs.Q_GROUP_SET)
        {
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
        public Ref? Group;
        /// <summary>2 `who` ref, optional</summary>
        public Ref? Who;
        /// <summary>3 `shown` text, optional</summary>
        public string? Shown;
        /// <summary>4 `introduce` bool, optional</summary>
        public bool? Introduce;

        public GroupMember() : base(Descs.Q_GROUP_MEMBER)
        {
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
        public Ref? Group;
        /// <summary>2 `who` ref, optional</summary>
        public Ref? Who;
        /// <summary>3 `note` text, optional</summary>
        public string? Note;

        public GroupConnect() : base(Descs.Q_GROUP_CONNECT)
        {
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
        public Ref? Group;
        /// <summary>2 `who` ref, optional</summary>
        public Ref? Who;
        /// <summary>3 `role` text, optional</summary>
        public string? Role;

        public GroupRole() : base(Descs.Q_GROUP_ROLE)
        {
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
        public Ref? Group;

        public GroupPostAgain() : base(Descs.Q_GROUP_POST_AGAIN)
        {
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
        public Ref? Group;

        public GroupMovedSeen() : base(Descs.Q_GROUP_MOVED_SEEN)
        {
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
        public Ref? Group;
        /// <summary>2 `moves` [bytes], optional</summary>
        public IReadOnlyList<byte[]>? Moves;
        /// <summary>3 `to` [bytes], optional</summary>
        public IReadOnlyList<byte[]>? To;

        public GroupConfirmMove() : base(Descs.Q_GROUP_CONFIRM_MOVE)
        {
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
        public Ref? Group;

        public GroupLeaving() : base(Descs.Q_GROUP_LEAVING)
        {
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
        public Ref? Group;

        public GroupRejoin() : base(Descs.Q_GROUP_REJOIN)
        {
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
        public Ref? Who;
        /// <summary>2 `group` ref, optional</summary>
        public Ref? Group;
        /// <summary>3 `formats` [bytes], optional</summary>
        public IReadOnlyList<byte[]>? Formats;
        /// <summary>4 `format_names` [text], optional</summary>
        public IReadOnlyList<string>? FormatNames;
        /// <summary>5 `ring` [ref], optional</summary>
        public IReadOnlyList<Ref>? Ring;

        public CallStart() : base(Descs.Q_CALL_START)
        {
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
        public IReadOnlyList<byte[]>? Formats;
        /// <summary>2 `format_names` [text], optional</summary>
        public IReadOnlyList<string>? FormatNames;
        /// <summary>3 `reach` bool, optional</summary>
        public bool? Reach;
        /// <summary>4 `join` bool, optional</summary>
        public bool? Join;

        public CallAnswer() : base(Descs.Q_CALL_ANSWER)
        {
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
        public string? Text;

        public ClipCopy() : base(Descs.Q_CLIP_COPY)
        {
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
        public string? Path;
        /// <summary>2 `after` uint, optional</summary>
        public long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public long? Limit;

        public Files() : base(Descs.Q_FILES)
        {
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
        public string? Path;

        public Mkdir() : base(Descs.Q_MKDIR)
        {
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
        public string? From;
        /// <summary>2 `to` text, optional</summary>
        public string? To;

        public Move() : base(Descs.Q_MOVE)
        {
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
        public string? Path;

        public Remove() : base(Descs.Q_REMOVE)
        {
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
        public string? From;
        /// <summary>2 `to` text, optional</summary>
        public string? To;

        public Copy() : base(Descs.Q_COPY)
        {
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
        public string? From;
        /// <summary>2 `to` text, optional</summary>
        public string? To;

        public Put() : base(Descs.Q_PUT)
        {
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
        public string? Path;
        /// <summary>2 `to` text, optional</summary>
        public string? To;
        /// <summary>3 `version` uint, optional</summary>
        public long? Version;

        public Save() : base(Descs.Q_SAVE)
        {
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
        public string? From;
        /// <summary>2 `path` text, optional</summary>
        public string? Path;

        public Write() : base(Descs.Q_WRITE)
        {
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
        public Ref? Who;
        /// <summary>2 `paths` [text], optional</summary>
        public IReadOnlyList<string>? Paths;
        /// <summary>3 `text` text, optional</summary>
        public string? Text;
        /// <summary>4 `group` ref, optional</summary>
        public Ref? Group;

        public Share() : base(Descs.Q_SHARE)
        {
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
        public string? Path;

        public Mount() : base(Descs.Q_MOUNT)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public Conflicts() : base(Descs.Q_CONFLICTS)
        {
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
        public string? Path;
        /// <summary>2 `after` uint, optional</summary>
        public long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public long? Limit;

        public History() : base(Descs.Q_HISTORY)
        {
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
        public string? Path;
        /// <summary>2 `version` uint, optional</summary>
        public long? Version;

        public Restore() : base(Descs.Q_RESTORE)
        {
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
        public string? Path;

        public Pin() : base(Descs.Q_PIN)
        {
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
        public string? Path;

        public Unpin() : base(Descs.Q_UNPIN)
        {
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
        public string? Mode;

        public Retention() : base(Descs.Q_RETENTION)
        {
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
        public string? Keep;
        /// <summary>2 `space` ref, optional</summary>
        public Ref? Space;

        public KeepOld() : base(Descs.Q_KEEP_OLD)
        {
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
        public bool? DryRun;
        /// <summary>2 `unnamed` bool, optional</summary>
        public bool? Unnamed;
        /// <summary>3 `delete` bool, optional</summary>
        public bool? Delete;

        public FreeSpace() : base(Descs.Q_FREE_SPACE)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public SpaceUsage() : base(Descs.Q_SPACE_USAGE)
        {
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
        public Ref? Space;

        public HistoryEmpty() : base(Descs.Q_HISTORY_EMPTY)
        {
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
        public IReadOnlyList<Ref>? Who;
        /// <summary>2 `threshold` uint, optional</summary>
        public long? Threshold;
        /// <summary>3 `delay` uint, optional</summary>
        public long? Delay;
        /// <summary>4 `words` text, optional</summary>
        public string? Words;

        public GuardiansSet() : base(Descs.Q_GUARDIANS_SET)
        {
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
        public string? Fingerprint;

        public GuardiansObject() : base(Descs.Q_GUARDIANS_OBJECT)
        {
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
        public Ref? Who;

        public GuardiansAsk() : base(Descs.Q_GUARDIANS_ASK)
        {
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
        public Ref? Who;
        /// <summary>2 `at` text, optional</summary>
        public string? At;

        public GuardingInvite() : base(Descs.Q_GUARDING_INVITE)
        {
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
        public Ref? Who;

        public GuardingAccept() : base(Descs.Q_GUARDING_ACCEPT)
        {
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
        public Ref? Who;
        /// <summary>2 `fingerprint` text, optional</summary>
        public string? Fingerprint;
        /// <summary>3 `understood` bool, optional</summary>
        public bool? Understood;

        public GuardingConfirmChange() : base(Descs.Q_GUARDING_CONFIRM_CHANGE)
        {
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
        public Ref? Who;
        /// <summary>2 `fingerprint` text, optional</summary>
        public string? Fingerprint;

        public GuardingNever() : base(Descs.Q_GUARDING_NEVER)
        {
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
        public Ref? Who;

        public GuardingCaution() : base(Descs.Q_GUARDING_CAUTION)
        {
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
        public Ref? Who;
        /// <summary>2 `fingerprint` text, optional</summary>
        public string? Fingerprint;
        /// <summary>3 `understood` bool, optional</summary>
        public bool? Understood;

        public GuardingEndorse() : base(Descs.Q_GUARDING_ENDORSE)
        {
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
        public Ref? Who;
        /// <summary>2 `fingerprint` text, optional</summary>
        public string? Fingerprint;
        /// <summary>3 `understood` bool, optional</summary>
        public bool? Understood;

        public GuardingConfirm() : base(Descs.Q_GUARDING_CONFIRM)
        {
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
        public string? Code;
        /// <summary>2 `identity` ref, optional</summary>
        public Ref? Identity;

        public RecoverStart() : base(Descs.Q_RECOVER_START)
        {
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
        public string? At;

        public RecoverInvite() : base(Descs.Q_RECOVER_INVITE)
        {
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
        public long? LostAt;

        public RecoverLostAt() : base(Descs.Q_RECOVER_LOST_AT)
        {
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
        public bool? WithoutAccount;
        /// <summary>2 `lost_at` uint, optional</summary>
        public long? LostAt;

        public RecoverFinish() : base(Descs.Q_RECOVER_FINISH)
        {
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
        public string? Name;
        /// <summary>2 `up_to` text, optional</summary>
        public string? UpTo;

        public KeepWork() : base(Descs.Q_KEEP_WORK)
        {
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
        public string? Words;

        public RecoveryCheck() : base(Descs.Q_RECOVERY_CHECK)
        {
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
        public string? Words;
        /// <summary>2 `at` text, optional</summary>
        public string? At;
        /// <summary>4 `key` bytes, optional</summary>
        public byte[]? Key;

        public RestoreFromHost() : base(Descs.Q_RESTORE_FROM_HOST)
        {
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
        public byte[]? To;

        public RecoverUndo() : base(Descs.Q_RECOVER_UNDO)
        {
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
        public IReadOnlyList<byte[]>? To;

        public RecoverKeptSeen() : base(Descs.Q_RECOVER_KEPT_SEEN)
        {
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
        public bool? All;
        /// <summary>2 `who` ref, optional</summary>
        public Ref? Who;

        public RecoverStopWaiting() : base(Descs.Q_RECOVER_STOP_WAITING)
        {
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
        public bool? On;
        /// <summary>2 `this_device` bool, optional</summary>
        public bool? ThisDevice;

        public Router() : base(Descs.Q_ROUTER)
        {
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
        public string? Mode;

        public Bluetooth() : base(Descs.Q_BLUETOOTH)
        {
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
        public bool? Mine;
        /// <summary>2 `name` text, optional</summary>
        public string? Name;

        public Network() : base(Descs.Q_NETWORK)
        {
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
        public IReadOnlyList<string>? Addresses;

        public Host() : base(Descs.Q_HOST)
        {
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
        public string? Addr;

        public PeerAdd() : base(Descs.Q_PEER_ADD)
        {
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
        public string? Addr;

        public PeerRemove() : base(Descs.Q_PEER_REMOVE)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public PeerList() : base(Descs.Q_PEER_LIST)
        {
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
        public Ref? Who;
        /// <summary>2 `devices` [text], optional</summary>
        public IReadOnlyList<string>? Devices;
        /// <summary>3 `envelopes` uint, optional</summary>
        public long? Envelopes;
        /// <summary>4 `relay_mb` uint, optional</summary>
        public long? RelayMb;

        public HostOffer() : base(Descs.Q_HOST_OFFER)
        {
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
        public Ref? Who;

        public HostAccept() : base(Descs.Q_HOST_ACCEPT)
        {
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
        public Ref? Who;

        public HostEnd() : base(Descs.Q_HOST_END)
        {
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

    /// <summary>`inspect-on` (200); the node's own</summary>
    public sealed class InspectOn : Args<Records.InspectOnReply>
    {
        /// <summary>1 `minutes` uint, optional</summary>
        public long? Minutes;

        public InspectOn() : base(Descs.Q_INSPECT_ON)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Minutes);
        }
    }

    /// <summary>`inspect-off` (201); the node's own</summary>
    public sealed class InspectOff : Args<Records.InspectOffReply>
    {
        public InspectOff() : base(Descs.Q_INSPECT_OFF)
        {
        }

        internal override void WireValues(Slot[] v)
        {
        }
    }

    /// <summary>`inspect` (202); the node's own; pages after through others, spaces</summary>
    public sealed class Inspect : Args<Records.InspectReply>
    {
        /// <summary>1 `token` ref, optional</summary>
        public Ref? Token;
        /// <summary>2 `after` uint, optional</summary>
        public long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public long? Limit;

        public Inspect() : base(Descs.Q_INSPECT)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Token);
            v[1] = Slot.Of(After);
            v[2] = Slot.Of(Limit);
        }
    }

    /// <summary>`inspect-identity` (203); the node's own; pages after through attached, entries, stalled</summary>
    public sealed class InspectIdentity : Args<Records.InspectIdentityReply>
    {
        /// <summary>1 `token` ref, optional</summary>
        public Ref? Token;
        /// <summary>2 `who` ref, optional</summary>
        public Ref? Who;
        /// <summary>3 `entry` ref, optional</summary>
        public Ref? Entry;
        /// <summary>4 `path` [int or text], optional</summary>
        public IReadOnlyList<Scalar>? Path;
        /// <summary>5 `value_bytes` uint, optional</summary>
        public long? ValueBytes;
        /// <summary>6 `items` uint, optional</summary>
        public long? Items;
        /// <summary>7 `after` uint, optional</summary>
        public long? After;
        /// <summary>8 `limit` uint, optional</summary>
        public long? Limit;

        public InspectIdentity() : base(Descs.Q_INSPECT_IDENTITY)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Token);
            v[1] = Slot.Of(Who);
            v[2] = Slot.Of(Entry);
            v[3] = Slot.Of(Path);
            v[4] = Slot.Of(ValueBytes);
            v[5] = Slot.Of(Items);
            v[6] = Slot.Of(After);
            v[7] = Slot.Of(Limit);
        }
    }

    /// <summary>`inspect-space` (204); the node's own; pages after through epochs, heads, kinds, members, reach</summary>
    public sealed class InspectSpace : Args<Records.InspectSpaceReply>
    {
        /// <summary>1 `token` ref, optional</summary>
        public Ref? Token;
        /// <summary>2 `space` ref, optional</summary>
        public Ref? Space;
        /// <summary>3 `value_bytes` uint, optional</summary>
        public long? ValueBytes;
        /// <summary>4 `items` uint, optional</summary>
        public long? Items;
        /// <summary>5 `after` uint, optional</summary>
        public long? After;
        /// <summary>6 `limit` uint, optional</summary>
        public long? Limit;

        public InspectSpace() : base(Descs.Q_INSPECT_SPACE)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Token);
            v[1] = Slot.Of(Space);
            v[2] = Slot.Of(ValueBytes);
            v[3] = Slot.Of(Items);
            v[4] = Slot.Of(After);
            v[5] = Slot.Of(Limit);
        }
    }

    /// <summary>`inspect-entries` (205); the node's own; pages after through entries</summary>
    public sealed class InspectEntries : Args<Records.InspectEntriesReply>
    {
        // 4 `offset` uint: no longer used, never sent, passed over when read
        // 5 `count` uint: no longer used, never sent, passed over when read
        /// <summary>1 `token` ref, optional</summary>
        public Ref? Token;
        /// <summary>2 `space` ref, optional</summary>
        public Ref? Space;
        /// <summary>3 `view` text, optional</summary>
        public string? View;
        /// <summary>6 `after` uint, optional</summary>
        public long? After;
        /// <summary>7 `limit` uint, optional</summary>
        public long? Limit;

        public InspectEntries() : base(Descs.Q_INSPECT_ENTRIES)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Token);
            v[1] = Slot.Of(Space);
            v[2] = Slot.Of(View);
            v[3] = Slot.Of(After);
            v[4] = Slot.Of(Limit);
        }
    }

    /// <summary>`inspect-entry` (206); the node's own; pages after through children, ops, signatures</summary>
    public sealed class InspectEntry : Args<Records.InspectEntryReply>
    {
        /// <summary>1 `token` ref, optional</summary>
        public Ref? Token;
        /// <summary>2 `space` ref, optional</summary>
        public Ref? Space;
        /// <summary>3 `entry` ref, optional</summary>
        public Ref? Entry;
        /// <summary>4 `sealed_id` ref, optional</summary>
        public Ref? SealedId;
        /// <summary>5 `path` [int or text], optional</summary>
        public IReadOnlyList<Scalar>? Path;
        /// <summary>6 `value_bytes` uint, optional</summary>
        public long? ValueBytes;
        /// <summary>7 `items` uint, optional</summary>
        public long? Items;
        /// <summary>8 `after` uint, optional</summary>
        public long? After;
        /// <summary>9 `limit` uint, optional</summary>
        public long? Limit;

        public InspectEntry() : base(Descs.Q_INSPECT_ENTRY)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Token);
            v[1] = Slot.Of(Space);
            v[2] = Slot.Of(Entry);
            v[3] = Slot.Of(SealedId);
            v[4] = Slot.Of(Path);
            v[5] = Slot.Of(ValueBytes);
            v[6] = Slot.Of(Items);
            v[7] = Slot.Of(After);
            v[8] = Slot.Of(Limit);
        }
    }

    /// <summary>`inspect-nodes` (207); the node's own; pages after through nodes</summary>
    public sealed class InspectNodes : Args<Records.InspectNodesReply>
    {
        // 5 `offset` uint: no longer used, never sent, passed over when read
        // 6 `count` uint: no longer used, never sent, passed over when read
        /// <summary>1 `token` ref, optional</summary>
        public Ref? Token;
        /// <summary>2 `space` ref, optional</summary>
        public Ref? Space;
        /// <summary>3 `kind` kind, optional</summary>
        public Kind? Kind;
        /// <summary>4 `parent` ref, optional</summary>
        public Ref? Parent;
        /// <summary>7 `after` uint, optional</summary>
        public long? After;
        /// <summary>8 `limit` uint, optional</summary>
        public long? Limit;

        public InspectNodes() : base(Descs.Q_INSPECT_NODES)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Token);
            v[1] = Slot.Of(Space);
            v[2] = Slot.Of(Kind);
            v[3] = Slot.Of(Parent);
            v[4] = Slot.Of(After);
            v[5] = Slot.Of(Limit);
        }
    }

    /// <summary>`inspect-node` (208); the node's own; pages after through fields, history, values</summary>
    public sealed class InspectNode : Args<Records.InspectNodeReply>
    {
        /// <summary>1 `token` ref, optional</summary>
        public Ref? Token;
        /// <summary>2 `space` ref, optional</summary>
        public Ref? Space;
        /// <summary>3 `node` ref, optional</summary>
        public Ref? Node;
        /// <summary>4 `path` [int or text], optional</summary>
        public IReadOnlyList<Scalar>? Path;
        /// <summary>5 `value_bytes` uint, optional</summary>
        public long? ValueBytes;
        /// <summary>6 `items` uint, optional</summary>
        public long? Items;
        /// <summary>7 `after` uint, optional</summary>
        public long? After;
        /// <summary>8 `limit` uint, optional</summary>
        public long? Limit;

        public InspectNode() : base(Descs.Q_INSPECT_NODE)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Token);
            v[1] = Slot.Of(Space);
            v[2] = Slot.Of(Node);
            v[3] = Slot.Of(Path);
            v[4] = Slot.Of(ValueBytes);
            v[5] = Slot.Of(Items);
            v[6] = Slot.Of(After);
            v[7] = Slot.Of(Limit);
        }
    }

    /// <summary>`debug-tree` (209); the node's own; pages after through items, stuck, unshown</summary>
    public sealed class DebugTree : Args<Records.DebugTreeReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public DebugTree() : base(Descs.Q_DEBUG_TREE)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(After);
            v[1] = Slot.Of(Limit);
        }
    }

    /// <summary>`speedtest` (210); the node's own</summary>
    public sealed class Speedtest : Args<Records.SpeedtestReply>
    {
        /// <summary>1 `device` ref, optional</summary>
        public Ref? Device;

        public Speedtest() : base(Descs.Q_SPEEDTEST)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Device);
        }
    }

    /// <summary>`app-questions` (220); pages after through questions</summary>
    public sealed class AppQuestions : Args<Records.AppQuestionsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public AppQuestions() : base(Descs.Q_APP_QUESTIONS)
        {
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
        public long? Id;
        /// <summary>2 `yes` bool, optional</summary>
        public bool? Yes;
        /// <summary>3 `people` [ref], optional</summary>
        public IReadOnlyList<Ref>? People;
        /// <summary>4 `role` text, optional</summary>
        public string? Role;

        public AppAnswer() : base(Descs.Q_APP_ANSWER)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Id);
            v[1] = Slot.Of(Yes);
            v[2] = Slot.Of(People);
            v[3] = Slot.Of(Role);
        }
    }

    /// <summary>`approvals` (222); pages after through approvals</summary>
    public sealed class Approvals : Args<Records.ApprovalsReply>
    {
        /// <summary>1 `after` uint, optional</summary>
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public Approvals() : base(Descs.Q_APPROVALS)
        {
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
        public Ref? Id;

        public ApprovalRevoke() : base(Descs.Q_APPROVAL_REVOKE)
        {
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
        public long? After;
        /// <summary>2 `limit` uint, optional</summary>
        public long? Limit;

        public AppOffers() : base(Descs.Q_APP_OFFERS)
        {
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
        public Ref? Space;

        public AppJoin() : base(Descs.Q_APP_JOIN)
        {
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
        public string? Path;
        /// <summary>2 `after` uint, optional</summary>
        public long? After;
        /// <summary>3 `limit` uint, optional</summary>
        public long? Limit;
        /// <summary>4 `hidden` bool, optional</summary>
        public bool? Hidden;

        public Deleted() : base(Descs.Q_DELETED)
        {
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
        public string? Path;
        /// <summary>2 `id` ref, optional</summary>
        public Ref? Id;

        public Undelete() : base(Descs.Q_UNDELETE)
        {
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(Id);
        }
    }
}

// glossary:technical-end
