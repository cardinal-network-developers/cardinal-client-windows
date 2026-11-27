// Generated from interface/interface.bin (node f03582c (branch interface-followups, the same wire as main 4320b4e), crates/interface/interface.bin; sha-256 f7e9a7fca2b6618710a666f7870c7036abd35199cdab1904c20b63ab51ff459c)
// by generator/ (dotnet run --project generator -- write .). Do not change it by hand:
// every build of Cardinal.Core checks it is what interface.bin gives (CheckGenerated).
// Its strings are the interface's own names, never shown to a person:
// glossary:technical-begin

#nullable enable

namespace Cardinal.Core.Typed;

/// <summary>The records the replies, events and frames hold, by the tables' names, each its fields.</summary>
public static class Records
{
    /// <summary>*app offer*</summary>
    public sealed class AppOffer : WireRecord
    {
        /// <summary>1 `application` text, optional</summary>
        public readonly string? Application;
        /// <summary>2 `from` text</summary>
        public readonly string From;
        /// <summary>3 `name` text</summary>
        public readonly string Name;
        /// <summary>4 `sentence` text, optional</summary>
        public readonly string? Sentence;
        /// <summary>5 `space` bytes (32)</summary>
        public readonly byte[] Space;

        public AppOffer(string? application, string from, string name, string? sentence, byte[] space) : base(Descs.R_APP_OFFER)
        {
            Application = application;
            From = from;
            Name = name;
            Sentence = sentence;
            Space = space;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Application);
            v[1] = Slot.Of(From);
            v[2] = Slot.Of(Name);
            v[3] = Slot.Of(Sentence);
            v[4] = Slot.Of(Space);
        }
    }

    /// <summary>*app question*</summary>
    public sealed class AppQuestion : WireRecord
    {
        /// <summary>1 `asks` text</summary>
        public readonly string Asks;
        /// <summary>2 `id` uint</summary>
        public readonly long Id;
        /// <summary>3 `name` text</summary>
        public readonly string Name;
        /// <summary>4 `program` text</summary>
        public readonly string Program;
        /// <summary>5 `role` text, optional</summary>
        public readonly string? Role;
        /// <summary>6 `what` text</summary>
        public readonly string What;

        public AppQuestion(string asks, long id, string name, string program, string? role, string what) : base(Descs.R_APP_QUESTION)
        {
            Asks = asks;
            Id = id;
            Name = name;
            Program = program;
            Role = role;
            What = what;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Asks);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Name);
            v[3] = Slot.Of(Program);
            v[4] = Slot.Of(Role);
            v[5] = Slot.Of(What);
        }
    }

    /// <summary>*approval*</summary>
    public sealed class Approval : WireRecord
    {
        /// <summary>1 `change` bool</summary>
        public readonly bool Change;
        /// <summary>2 `covers` text</summary>
        public readonly string Covers;
        /// <summary>3 `device` text, optional</summary>
        public readonly string? Device;
        /// <summary>4 `family` bytes (32)</summary>
        public readonly byte[] Family;
        /// <summary>5 `id` bytes (16)</summary>
        public readonly byte[] Id;
        /// <summary>6 `name` text</summary>
        public readonly string Name;
        /// <summary>7 `program` text</summary>
        public readonly string Program;
        /// <summary>8 `revoked` bool</summary>
        public readonly bool Revoked;
        /// <summary>9 `this_device` bool</summary>
        public readonly bool ThisDevice;

        public Approval(bool change, string covers, string? device, byte[] family, byte[] id, string name, string program, bool revoked, bool thisDevice) : base(Descs.R_APPROVAL)
        {
            Change = change;
            Covers = covers;
            Device = device;
            Family = family;
            Id = id;
            Name = name;
            Program = program;
            Revoked = revoked;
            ThisDevice = thisDevice;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Change);
            v[1] = Slot.Of(Covers);
            v[2] = Slot.Of(Device);
            v[3] = Slot.Of(Family);
            v[4] = Slot.Of(Id);
            v[5] = Slot.Of(Name);
            v[6] = Slot.Of(Program);
            v[7] = Slot.Of(Revoked);
            v[8] = Slot.Of(ThisDevice);
        }
    }

    /// <summary>*attachment*</summary>
    public sealed class Attachment : WireRecord
    {
        /// <summary>1 `name` text</summary>
        public readonly string Name;
        /// <summary>2 `size` uint, optional</summary>
        public readonly long? Size;
        /// <summary>3 `type` text</summary>
        public readonly string Type;

        public Attachment(string name, long? size, string type) : base(Descs.R_ATTACHMENT)
        {
            Name = name;
            Size = size;
            Type = type;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(Size);
            v[2] = Slot.Of(Type);
        }
    }

    /// <summary>*bluetooth*</summary>
    public sealed class Bluetooth : WireRecord
    {
        /// <summary>1 `available` bool, optional</summary>
        public readonly bool? Available;
        /// <summary>2 `channels_in` uint</summary>
        public readonly long ChannelsIn;
        /// <summary>3 `error` text, optional</summary>
        public readonly string? Error;
        /// <summary>4 `mode` text</summary>
        public readonly string Mode;
        /// <summary>5 `on` bool</summary>
        public readonly bool On;
        /// <summary>6 `psm` uint, optional</summary>
        public readonly long? Psm;
        /// <summary>7 `radio` text, optional</summary>
        public readonly string? Radio;
        /// <summary>8 `recognized` uint</summary>
        public readonly long Recognized;
        /// <summary>9 `seen` uint</summary>
        public readonly long Seen;
        /// <summary>10 `why_not` text, optional</summary>
        public readonly string? WhyNot;
        /// <summary>11 `windows` uint</summary>
        public readonly long Windows;
        /// <summary>12 `too_old` bool, optional</summary>
        public readonly bool? TooOld;

        public Bluetooth(bool? available, long channelsIn, string? error, string mode, bool on, long? psm, string? radio, long recognized, long seen, string? whyNot, long windows, bool? tooOld) : base(Descs.R_BLUETOOTH)
        {
            Available = available;
            ChannelsIn = channelsIn;
            Error = error;
            Mode = mode;
            On = on;
            Psm = psm;
            Radio = radio;
            Recognized = recognized;
            Seen = seen;
            WhyNot = whyNot;
            Windows = windows;
            TooOld = tooOld;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Available);
            v[1] = Slot.Of(ChannelsIn);
            v[2] = Slot.Of(Error);
            v[3] = Slot.Of(Mode);
            v[4] = Slot.Of(On);
            v[5] = Slot.Of(Psm);
            v[6] = Slot.Of(Radio);
            v[7] = Slot.Of(Recognized);
            v[8] = Slot.Of(Seen);
            v[9] = Slot.Of(WhyNot);
            v[10] = Slot.Of(Windows);
            v[11] = Slot.Of(TooOld);
        }
    }

    /// <summary>*call*</summary>
    public sealed class Call : WireRecord
    {
        /// <summary>1 `frames` *frames*, optional</summary>
        public readonly Records.Frames? Frames;
        /// <summary>2 `group` bytes (32), optional</summary>
        public readonly byte[]? Group;
        /// <summary>3 `id` bytes (16)</summary>
        public readonly byte[] Id;
        /// <summary>4 `linked` uint, optional</summary>
        public readonly long? Linked;
        /// <summary>5 `name` text</summary>
        public readonly string Name;
        /// <summary>6 `offered` [bytes (32)], optional</summary>
        public readonly IReadOnlyList<byte[]>? Offered;
        /// <summary>7 `people` uint, optional</summary>
        public readonly long? People;
        /// <summary>8 `picture` text, optional</summary>
        public readonly string? Picture;
        /// <summary>9 `seconds` uint, optional</summary>
        public readonly long? Seconds;
        /// <summary>10 `state` text</summary>
        public readonly string State;
        /// <summary>11 `taken` [bytes (32)], optional</summary>
        public readonly IReadOnlyList<byte[]>? Taken;
        /// <summary>12 `who` bytes (8)</summary>
        public readonly byte[] Who;
        /// <summary>13 `voices` [*voice*], optional</summary>
        public readonly IReadOnlyList<Records.Voice>? Voices;
        /// <summary>14 `they_take` [bytes (32)], optional</summary>
        public readonly IReadOnlyList<byte[]>? TheyTake;
        /// <summary>15 `camera` bool, optional</summary>
        public readonly bool? Camera;
        /// <summary>16 `caller` *member*, optional</summary>
        public readonly Records.Member? Caller;
        /// <summary>17 `admins` [*member*], optional</summary>
        public readonly IReadOnlyList<Records.Member>? Admins;
        /// <summary>18 `joins` bool, optional</summary>
        public readonly bool? Joins;
        /// <summary>19 `reach` *group reach*, optional</summary>
        public readonly Records.GroupReach? Reach;
        /// <summary>20 `for_call` bool, optional</summary>
        public readonly bool? ForCall;

        public Call(Records.Frames? frames, byte[]? group, byte[] id, long? linked, string name, IReadOnlyList<byte[]>? offered, long? people, string? picture, long? seconds, string state, IReadOnlyList<byte[]>? taken, byte[] who, IReadOnlyList<Records.Voice>? voices, IReadOnlyList<byte[]>? theyTake, bool? camera, Records.Member? caller, IReadOnlyList<Records.Member>? admins, bool? joins, Records.GroupReach? reach, bool? forCall) : base(Descs.R_CALL)
        {
            Frames = frames;
            Group = group;
            Id = id;
            Linked = linked;
            Name = name;
            Offered = offered;
            People = people;
            Picture = picture;
            Seconds = seconds;
            State = state;
            Taken = taken;
            Who = who;
            Voices = voices;
            TheyTake = theyTake;
            Camera = camera;
            Caller = caller;
            Admins = admins;
            Joins = joins;
            Reach = reach;
            ForCall = forCall;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Frames);
            v[1] = Slot.Of(Group);
            v[2] = Slot.Of(Id);
            v[3] = Slot.Of(Linked);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Offered);
            v[6] = Slot.Of(People);
            v[7] = Slot.Of(Picture);
            v[8] = Slot.Of(Seconds);
            v[9] = Slot.Of(State);
            v[10] = Slot.Of(Taken);
            v[11] = Slot.Of(Who);
            v[12] = Slot.Of(Voices);
            v[13] = Slot.Of(TheyTake);
            v[14] = Slot.Of(Camera);
            v[15] = Slot.Of(Caller);
            v[16] = Slot.Of(Admins);
            v[17] = Slot.Of(Joins);
            v[18] = Slot.Of(Reach);
            v[19] = Slot.Of(ForCall);
        }
    }

    /// <summary>*call ended*</summary>
    public sealed class CallEnded : WireRecord
    {
        /// <summary>1 `group` bytes (32), optional</summary>
        public readonly byte[]? Group;
        /// <summary>2 `how` text</summary>
        public readonly string How;
        /// <summary>3 `id` bytes (16)</summary>
        public readonly byte[] Id;
        /// <summary>4 `name` text</summary>
        public readonly string Name;
        /// <summary>5 `who` bytes (8)</summary>
        public readonly byte[] Who;
        /// <summary>6 `at` uint, optional</summary>
        public readonly long? At;

        public CallEnded(byte[]? group, string how, byte[] id, string name, byte[] who, long? at) : base(Descs.R_CALL_ENDED)
        {
            Group = group;
            How = how;
            Id = id;
            Name = name;
            Who = who;
            At = at;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(How);
            v[2] = Slot.Of(Id);
            v[3] = Slot.Of(Name);
            v[4] = Slot.Of(Who);
            v[5] = Slot.Of(At);
        }
    }

    /// <summary>*conditions*</summary>
    public sealed class Conditions : WireRecord
    {
        /// <summary>1 `helps` bool</summary>
        public readonly bool Helps;
        /// <summary>2 `metered` bool</summary>
        public readonly bool Metered;
        /// <summary>3 `plugged_in` bool, optional</summary>
        public readonly bool? PluggedIn;

        public Conditions(bool helps, bool metered, bool? pluggedIn) : base(Descs.R_CONDITIONS)
        {
            Helps = helps;
            Metered = metered;
            PluggedIn = pluggedIn;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Helps);
            v[1] = Slot.Of(Metered);
            v[2] = Slot.Of(PluggedIn);
        }
    }

    /// <summary>*conflict*</summary>
    public sealed class Conflict : WireRecord
    {
        /// <summary>1 `copies` [text]</summary>
        public readonly IReadOnlyList<string> Copies;
        /// <summary>2 `delete_conflict` bool</summary>
        public readonly bool DeleteConflict;
        /// <summary>3 `path` text</summary>
        public readonly string Path;
        /// <summary>4 `versions` [*version*]</summary>
        public readonly IReadOnlyList<Records.Version> Versions;

        public Conflict(IReadOnlyList<string> copies, bool deleteConflict, string path, IReadOnlyList<Records.Version> versions) : base(Descs.R_CONFLICT)
        {
            Copies = copies;
            DeleteConflict = deleteConflict;
            Path = path;
            Versions = versions;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Copies);
            v[1] = Slot.Of(DeleteConflict);
            v[2] = Slot.Of(Path);
            v[3] = Slot.Of(Versions);
        }
    }

    /// <summary>*contact*</summary>
    public sealed class Contact : WireRecord
    {
        /// <summary>1 `category` text</summary>
        public readonly string Category;
        /// <summary>2 `connected` bool</summary>
        public readonly bool Connected;
        /// <summary>3 `identity` bytes (8)</summary>
        public readonly byte[] Identity;
        /// <summary>4 `introductions` bool</summary>
        public readonly bool Introductions;
        /// <summary>5 `met` *met*, optional</summary>
        public readonly Records.Met? Met;
        /// <summary>6 `name` text</summary>
        public readonly string Name;
        /// <summary>7 `nearby` bool</summary>
        public readonly bool Nearby;
        /// <summary>8 `own` bool</summary>
        public readonly bool Own;
        /// <summary>9 `picture` text, optional</summary>
        public readonly string? Picture;
        /// <summary>10 `recovered` text, optional</summary>
        public readonly string? Recovered;
        /// <summary>11 `refused` bool</summary>
        public readonly bool Refused;
        /// <summary>12 `relayed` bool</summary>
        public readonly bool Relayed;
        /// <summary>13 `suggested` text, optional</summary>
        public readonly string? Suggested;
        /// <summary>14 `trusted` bool</summary>
        public readonly bool Trusted;
        /// <summary>15 `recovered_seen` uint, optional</summary>
        public readonly long? RecoveredSeen;
        /// <summary>16 `recovered_new_guardians` bool, optional</summary>
        public readonly bool? RecoveredNewGuardians;
        /// <summary>17 `recovered_delay` uint, optional</summary>
        public readonly long? RecoveredDelay;
        /// <summary>18 `unreadable` text, optional</summary>
        public readonly string? Unreadable;

        public Contact(string category, bool connected, byte[] identity, bool introductions, Records.Met? met, string name, bool nearby, bool own, string? picture, string? recovered, bool refused, bool relayed, string? suggested, bool trusted, long? recoveredSeen, bool? recoveredNewGuardians, long? recoveredDelay, string? unreadable) : base(Descs.R_CONTACT)
        {
            Category = category;
            Connected = connected;
            Identity = identity;
            Introductions = introductions;
            Met = met;
            Name = name;
            Nearby = nearby;
            Own = own;
            Picture = picture;
            Recovered = recovered;
            Refused = refused;
            Relayed = relayed;
            Suggested = suggested;
            Trusted = trusted;
            RecoveredSeen = recoveredSeen;
            RecoveredNewGuardians = recoveredNewGuardians;
            RecoveredDelay = recoveredDelay;
            Unreadable = unreadable;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Category);
            v[1] = Slot.Of(Connected);
            v[2] = Slot.Of(Identity);
            v[3] = Slot.Of(Introductions);
            v[4] = Slot.Of(Met);
            v[5] = Slot.Of(Name);
            v[6] = Slot.Of(Nearby);
            v[7] = Slot.Of(Own);
            v[8] = Slot.Of(Picture);
            v[9] = Slot.Of(Recovered);
            v[10] = Slot.Of(Refused);
            v[11] = Slot.Of(Relayed);
            v[12] = Slot.Of(Suggested);
            v[13] = Slot.Of(Trusted);
            v[14] = Slot.Of(RecoveredSeen);
            v[15] = Slot.Of(RecoveredNewGuardians);
            v[16] = Slot.Of(RecoveredDelay);
            v[17] = Slot.Of(Unreadable);
        }
    }

    /// <summary>*contact reach*</summary>
    public sealed class ContactReach : WireRecord
    {
        /// <summary>1 `named` [text]</summary>
        public readonly IReadOnlyList<string> Named;
        /// <summary>2 `said_no` bool</summary>
        public readonly bool SaidNo;
        /// <summary>3 `shared` bool</summary>
        public readonly bool Shared;
        /// <summary>4 `waiting` bool</summary>
        public readonly bool Waiting;

        public ContactReach(IReadOnlyList<string> named, bool saidNo, bool shared, bool waiting) : base(Descs.R_CONTACT_REACH)
        {
            Named = named;
            SaidNo = saidNo;
            Shared = shared;
            Waiting = waiting;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Named);
            v[1] = Slot.Of(SaidNo);
            v[2] = Slot.Of(Shared);
            v[3] = Slot.Of(Waiting);
        }
    }

    /// <summary>*contact's device*</summary>
    public sealed class ContactsDevice : WireRecord
    {
        /// <summary>1 `addr` text, optional</summary>
        public readonly string? Addr;
        /// <summary>2 `bytes_received` uint, optional</summary>
        public readonly long? BytesReceived;
        /// <summary>3 `bytes_sent` uint, optional</summary>
        public readonly long? BytesSent;
        /// <summary>4 `carrier` text, optional</summary>
        public readonly string? Carrier;
        /// <summary>5 `heard_ms_ago` uint, optional</summary>
        public readonly long? HeardMsAgo;
        /// <summary>6 `kept_in_touch` bool</summary>
        public readonly bool KeptInTouch;
        /// <summary>7 `key` bytes (8)</summary>
        public readonly byte[] Key;
        /// <summary>8 `online` bool</summary>
        public readonly bool Online;
        /// <summary>9 `open_for_s` uint, optional</summary>
        public readonly long? OpenForS;
        /// <summary>10 `opened_by` text, optional</summary>
        public readonly string? OpenedBy;
        /// <summary>11 `packets_dropped` uint, optional</summary>
        public readonly long? PacketsDropped;
        /// <summary>12 `packets_lost` uint, optional</summary>
        public readonly long? PacketsLost;
        /// <summary>13 `route` text, optional</summary>
        public readonly string? Route;
        /// <summary>14 `rtt_ms` uint, optional</summary>
        public readonly long? RttMs;
        /// <summary>15 `they_see_you_at` text, optional</summary>
        public readonly string? TheySeeYouAt;
        /// <summary>16 `through` text, optional</summary>
        public readonly string? Through;
        /// <summary>17 `unreadable` *unreadable*, optional</summary>
        public readonly Records.Unreadable? Unreadable;
        /// <summary>18 `kept_alive_s` uint, optional</summary>
        public readonly long? KeptAliveS;
        /// <summary>19 `path` *known path*, optional</summary>
        public readonly Records.KnownPath? Path;
        /// <summary>20 `neighbour` bool</summary>
        public readonly bool Neighbour;

        public ContactsDevice(string? addr, long? bytesReceived, long? bytesSent, string? carrier, long? heardMsAgo, bool keptInTouch, byte[] key, bool online, long? openForS, string? openedBy, long? packetsDropped, long? packetsLost, string? route, long? rttMs, string? theySeeYouAt, string? through, Records.Unreadable? unreadable, long? keptAliveS, Records.KnownPath? path, bool neighbour) : base(Descs.R_CONTACT_S_DEVICE)
        {
            Addr = addr;
            BytesReceived = bytesReceived;
            BytesSent = bytesSent;
            Carrier = carrier;
            HeardMsAgo = heardMsAgo;
            KeptInTouch = keptInTouch;
            Key = key;
            Online = online;
            OpenForS = openForS;
            OpenedBy = openedBy;
            PacketsDropped = packetsDropped;
            PacketsLost = packetsLost;
            Route = route;
            RttMs = rttMs;
            TheySeeYouAt = theySeeYouAt;
            Through = through;
            Unreadable = unreadable;
            KeptAliveS = keptAliveS;
            Path = path;
            Neighbour = neighbour;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addr);
            v[1] = Slot.Of(BytesReceived);
            v[2] = Slot.Of(BytesSent);
            v[3] = Slot.Of(Carrier);
            v[4] = Slot.Of(HeardMsAgo);
            v[5] = Slot.Of(KeptInTouch);
            v[6] = Slot.Of(Key);
            v[7] = Slot.Of(Online);
            v[8] = Slot.Of(OpenForS);
            v[9] = Slot.Of(OpenedBy);
            v[10] = Slot.Of(PacketsDropped);
            v[11] = Slot.Of(PacketsLost);
            v[12] = Slot.Of(Route);
            v[13] = Slot.Of(RttMs);
            v[14] = Slot.Of(TheySeeYouAt);
            v[15] = Slot.Of(Through);
            v[16] = Slot.Of(Unreadable);
            v[17] = Slot.Of(KeptAliveS);
            v[18] = Slot.Of(Path);
            v[19] = Slot.Of(Neighbour);
        }
    }

    /// <summary>*conversation*</summary>
    public sealed class Conversation : WireRecord
    {
        /// <summary>1 `connected` bool</summary>
        public readonly bool Connected;
        /// <summary>2 `id` bytes (8)</summary>
        public readonly byte[] Id;
        /// <summary>3 `introductions` bool</summary>
        public readonly bool Introductions;
        /// <summary>4 `last` *last message*, optional</summary>
        public readonly Records.LastMessage? Last;
        /// <summary>5 `name` text</summary>
        public readonly string Name;
        /// <summary>6 `nearby` bool</summary>
        public readonly bool Nearby;
        /// <summary>7 `own` bool</summary>
        public readonly bool Own;
        /// <summary>8 `picture` text, optional</summary>
        public readonly string? Picture;
        /// <summary>9 `reach` *contact reach*</summary>
        public readonly Records.ContactReach Reach;
        /// <summary>10 `relayed` bool</summary>
        public readonly bool Relayed;
        /// <summary>11 `suggested` text, optional</summary>
        public readonly string? Suggested;
        /// <summary>12 `trusted` bool</summary>
        public readonly bool Trusted;
        /// <summary>13 `unread` uint</summary>
        public readonly long Unread;

        public Conversation(bool connected, byte[] id, bool introductions, Records.LastMessage? last, string name, bool nearby, bool own, string? picture, Records.ContactReach reach, bool relayed, string? suggested, bool trusted, long unread) : base(Descs.R_CONVERSATION)
        {
            Connected = connected;
            Id = id;
            Introductions = introductions;
            Last = last;
            Name = name;
            Nearby = nearby;
            Own = own;
            Picture = picture;
            Reach = reach;
            Relayed = relayed;
            Suggested = suggested;
            Trusted = trusted;
            Unread = unread;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Connected);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Introductions);
            v[3] = Slot.Of(Last);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Nearby);
            v[6] = Slot.Of(Own);
            v[7] = Slot.Of(Picture);
            v[8] = Slot.Of(Reach);
            v[9] = Slot.Of(Relayed);
            v[10] = Slot.Of(Suggested);
            v[11] = Slot.Of(Trusted);
            v[12] = Slot.Of(Unread);
        }
    }

    /// <summary>*copies*</summary>
    public sealed class Copies : WireRecord
    {
        /// <summary>1 `blobs` uint</summary>
        public readonly long Blobs;
        /// <summary>2 `count` uint</summary>
        public readonly long Count;
        /// <summary>3 `eligible` uint</summary>
        public readonly long Eligible;
        /// <summary>4 `holders` [*holder*]</summary>
        public readonly IReadOnlyList<Records.Holder> Holders;
        /// <summary>5 `interval_ms` uint</summary>
        public readonly long IntervalMs;
        /// <summary>6 `now` uint</summary>
        public readonly long Now;
        /// <summary>7 `older_than_ms` uint</summary>
        public readonly long OlderThanMs;

        public Copies(long blobs, long count, long eligible, IReadOnlyList<Records.Holder> holders, long intervalMs, long now, long olderThanMs) : base(Descs.R_COPIES)
        {
            Blobs = blobs;
            Count = count;
            Eligible = eligible;
            Holders = holders;
            IntervalMs = intervalMs;
            Now = now;
            OlderThanMs = olderThanMs;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Blobs);
            v[1] = Slot.Of(Count);
            v[2] = Slot.Of(Eligible);
            v[3] = Slot.Of(Holders);
            v[4] = Slot.Of(IntervalMs);
            v[5] = Slot.Of(Now);
            v[6] = Slot.Of(OlderThanMs);
        }
    }

    /// <summary>*data held*</summary>
    public sealed class DataHeld : WireRecord
    {
        /// <summary>1 `bytes` uint</summary>
        public readonly long Bytes;
        /// <summary>2 `identity` bool</summary>
        public readonly bool Identity;
        /// <summary>3 `local` uint</summary>
        public readonly long Local;
        /// <summary>4 `local_bytes` uint</summary>
        public readonly long LocalBytes;
        /// <summary>5 `objects` uint</summary>
        public readonly long Objects;
        /// <summary>6 `other` bool</summary>
        public readonly bool Other;
        /// <summary>7 `spaces` uint</summary>
        public readonly long Spaces;
        /// <summary>8 `unsaved` uint</summary>
        public readonly long Unsaved;
        /// <summary>9 `unsaved_bytes` uint</summary>
        public readonly long UnsavedBytes;

        public DataHeld(long bytes, bool identity, long local, long localBytes, long objects, bool other, long spaces, long unsaved, long unsavedBytes) : base(Descs.R_DATA_HELD)
        {
            Bytes = bytes;
            Identity = identity;
            Local = local;
            LocalBytes = localBytes;
            Objects = objects;
            Other = other;
            Spaces = spaces;
            Unsaved = unsaved;
            UnsavedBytes = unsavedBytes;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Bytes);
            v[1] = Slot.Of(Identity);
            v[2] = Slot.Of(Local);
            v[3] = Slot.Of(LocalBytes);
            v[4] = Slot.Of(Objects);
            v[5] = Slot.Of(Other);
            v[6] = Slot.Of(Spaces);
            v[7] = Slot.Of(Unsaved);
            v[8] = Slot.Of(UnsavedBytes);
        }
    }

    /// <summary>*deleted file*</summary>
    public sealed class DeletedFile : WireRecord
    {
        /// <summary>1 `by` text, optional</summary>
        public readonly string? By;
        /// <summary>2 `folder` bool</summary>
        public readonly bool Folder;
        /// <summary>3 `id` bytes (16)</summary>
        public readonly byte[] Id;
        /// <summary>4 `mine` bool, optional</summary>
        public readonly bool? Mine;
        /// <summary>5 `name` text</summary>
        public readonly string Name;
        /// <summary>6 `size` uint, optional</summary>
        public readonly long? Size;
        /// <summary>7 `time` uint, optional</summary>
        public readonly long? Time;

        public DeletedFile(string? by, bool folder, byte[] id, bool? mine, string name, long? size, long? time) : base(Descs.R_DELETED_FILE)
        {
            By = by;
            Folder = folder;
            Id = id;
            Mine = mine;
            Name = name;
            Size = size;
            Time = time;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(By);
            v[1] = Slot.Of(Folder);
            v[2] = Slot.Of(Id);
            v[3] = Slot.Of(Mine);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Size);
            v[6] = Slot.Of(Time);
        }
    }

    /// <summary>*device*</summary>
    public sealed class Device : WireRecord
    {
        /// <summary>1 `addr` text, optional</summary>
        public readonly string? Addr;
        /// <summary>2 `carrier` text, optional</summary>
        public readonly string? Carrier;
        /// <summary>3 `fetch` *fetch*, optional</summary>
        public readonly Records.Fetch? Fetch;
        /// <summary>4 `key` bytes (8)</summary>
        public readonly byte[] Key;
        /// <summary>5 `name` text</summary>
        public readonly string Name;
        /// <summary>6 `online` bool</summary>
        public readonly bool Online;
        /// <summary>7 `power` text</summary>
        public readonly string Power;
        /// <summary>8 `this` bool</summary>
        public readonly bool This;
        /// <summary>9 `through` text, optional</summary>
        public readonly string? Through;
        /// <summary>10 `unreadable` *unreadable*, optional</summary>
        public readonly Records.Unreadable? Unreadable;
        /// <summary>11 `dials` uint, optional</summary>
        public readonly long? Dials;
        /// <summary>12 `redial_s` uint, optional</summary>
        public readonly long? RedialS;

        public Device(string? addr, string? carrier, Records.Fetch? fetch, byte[] key, string name, bool online, string power, bool @this, string? through, Records.Unreadable? unreadable, long? dials, long? redialS) : base(Descs.R_DEVICE)
        {
            Addr = addr;
            Carrier = carrier;
            Fetch = fetch;
            Key = key;
            Name = name;
            Online = online;
            Power = power;
            This = @this;
            Through = through;
            Unreadable = unreadable;
            Dials = dials;
            RedialS = redialS;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addr);
            v[1] = Slot.Of(Carrier);
            v[2] = Slot.Of(Fetch);
            v[3] = Slot.Of(Key);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Online);
            v[6] = Slot.Of(Power);
            v[7] = Slot.Of(This);
            v[8] = Slot.Of(Through);
            v[9] = Slot.Of(Unreadable);
            v[10] = Slot.Of(Dials);
            v[11] = Slot.Of(RedialS);
        }
    }

    /// <summary>*endpoint*</summary>
    public sealed class Endpoint : WireRecord
    {
        /// <summary>1 `endpoint` text</summary>
        public readonly string Endpoint_;
        /// <summary>2 `local` bool</summary>
        public readonly bool Local;
        /// <summary>3 `tried` bool</summary>
        public readonly bool Tried;
        /// <summary>4 `why_not` text, optional</summary>
        public readonly string? WhyNot;

        public Endpoint(string endpoint, bool local, bool tried, string? whyNot) : base(Descs.R_ENDPOINT)
        {
            Endpoint_ = endpoint;
            Local = local;
            Tried = tried;
            WhyNot = whyNot;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Endpoint_);
            v[1] = Slot.Of(Local);
            v[2] = Slot.Of(Tried);
            v[3] = Slot.Of(WhyNot);
        }
    }

    /// <summary>*fetch*</summary>
    public sealed class Fetch : WireRecord
    {
        /// <summary>1 `latency_ms` uint</summary>
        public readonly long LatencyMs;
        /// <summary>2 `rate` uint</summary>
        public readonly long Rate;
        /// <summary>3 `received` uint</summary>
        public readonly long Received;
        /// <summary>4 `replies` uint</summary>
        public readonly long Replies;

        public Fetch(long latencyMs, long rate, long received, long replies) : base(Descs.R_FETCH)
        {
            LatencyMs = latencyMs;
            Rate = rate;
            Received = received;
            Replies = replies;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(LatencyMs);
            v[1] = Slot.Of(Rate);
            v[2] = Slot.Of(Received);
            v[3] = Slot.Of(Replies);
        }
    }

    /// <summary>*file*</summary>
    public sealed class File : WireRecord
    {
        /// <summary>1 `added_by` text, optional</summary>
        public readonly string? AddedBy;
        /// <summary>2 `category` bool, optional</summary>
        public readonly bool? Category;
        /// <summary>3 `folder` bool</summary>
        public readonly bool Folder;
        /// <summary>4 `mine` bool, optional</summary>
        public readonly bool? Mine;
        /// <summary>5 `name` text</summary>
        public readonly string Name;
        /// <summary>6 `size` uint, optional</summary>
        public readonly long? Size;
        /// <summary>7 `time` uint, optional</summary>
        public readonly long? Time;
        /// <summary>8 `versions` uint, optional</summary>
        public readonly long? Versions;
        /// <summary>9 `who` bytes (8), optional</summary>
        public readonly byte[]? Who;
        /// <summary>10 `group` bytes (32), optional</summary>
        public readonly byte[]? Group;

        public File(string? addedBy, bool? category, bool folder, bool? mine, string name, long? size, long? time, long? versions, byte[]? who, byte[]? group) : base(Descs.R_FILE)
        {
            AddedBy = addedBy;
            Category = category;
            Folder = folder;
            Mine = mine;
            Name = name;
            Size = size;
            Time = time;
            Versions = versions;
            Who = who;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(AddedBy);
            v[1] = Slot.Of(Category);
            v[2] = Slot.Of(Folder);
            v[3] = Slot.Of(Mine);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Size);
            v[6] = Slot.Of(Time);
            v[7] = Slot.Of(Versions);
            v[8] = Slot.Of(Who);
            v[9] = Slot.Of(Group);
        }
    }

    /// <summary>*frames*</summary>
    public sealed class Frames : WireRecord
    {
        /// <summary>1 `in` uint</summary>
        public readonly long In;
        /// <summary>2 `new` uint</summary>
        public readonly long New;

        public Frames(long @in, long @new) : base(Descs.R_FRAMES)
        {
            In = @in;
            New = @new;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(In);
            v[1] = Slot.Of(New);
        }
    }

    /// <summary>*group*</summary>
    public sealed class Group : WireRecord
    {
        /// <summary>1 `admin` bool</summary>
        public readonly bool Admin;
        /// <summary>2 `did_not_stand` [bytes (32)]</summary>
        public readonly IReadOnlyList<byte[]> DidNotStand;
        /// <summary>3 `did_not_stand_changes` [*group change*]</summary>
        public readonly IReadOnlyList<Records.GroupChange> DidNotStandChanges;
        /// <summary>4 `ended` text, optional</summary>
        public readonly string? Ended;
        /// <summary>5 `group` bytes (32)</summary>
        public readonly byte[] Group_;
        /// <summary>6 `held_back` uint</summary>
        public readonly long HeldBack;
        /// <summary>7 `introductions` bool</summary>
        public readonly bool Introductions;
        /// <summary>8 `last` *last message*, optional</summary>
        public readonly Records.LastMessage? Last;
        /// <summary>9 `members` uint</summary>
        public readonly long Members;
        /// <summary>10 `moved` *group change*, optional</summary>
        public readonly Records.GroupChange? Moved;
        /// <summary>11 `name` text</summary>
        public readonly string Name;
        /// <summary>12 `not_posted` uint</summary>
        public readonly long NotPosted;
        /// <summary>13 `public` bool</summary>
        public readonly bool Public;
        /// <summary>14 `reach` *group reach*</summary>
        public readonly Records.GroupReach Reach;
        /// <summary>15 `role` text, optional</summary>
        public readonly string? Role;
        /// <summary>16 `unread` uint</summary>
        public readonly long Unread;
        /// <summary>17 `was` bytes (32), optional</summary>
        public readonly byte[]? Was;
        /// <summary>18 `confirm` [bytes (32)], optional</summary>
        public readonly IReadOnlyList<byte[]>? Confirm;
        /// <summary>19 `to_confirm` [*group change*], optional</summary>
        public readonly IReadOnlyList<Records.GroupChange>? ToConfirm;
        /// <summary>20 `for_call` bool, optional</summary>
        public readonly bool? ForCall;
        /// <summary>21 `last_call` *call ended*, optional</summary>
        public readonly Records.CallEnded? LastCall;

        public Group(bool admin, IReadOnlyList<byte[]> didNotStand, IReadOnlyList<Records.GroupChange> didNotStandChanges, string? ended, byte[] group, long heldBack, bool introductions, Records.LastMessage? last, long members, Records.GroupChange? moved, string name, long notPosted, bool @public, Records.GroupReach reach, string? role, long unread, byte[]? was, IReadOnlyList<byte[]>? confirm, IReadOnlyList<Records.GroupChange>? toConfirm, bool? forCall, Records.CallEnded? lastCall) : base(Descs.R_GROUP)
        {
            Admin = admin;
            DidNotStand = didNotStand;
            DidNotStandChanges = didNotStandChanges;
            Ended = ended;
            Group_ = group;
            HeldBack = heldBack;
            Introductions = introductions;
            Last = last;
            Members = members;
            Moved = moved;
            Name = name;
            NotPosted = notPosted;
            Public = @public;
            Reach = reach;
            Role = role;
            Unread = unread;
            Was = was;
            Confirm = confirm;
            ToConfirm = toConfirm;
            ForCall = forCall;
            LastCall = lastCall;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Admin);
            v[1] = Slot.Of(DidNotStand);
            v[2] = Slot.Of(DidNotStandChanges);
            v[3] = Slot.Of(Ended);
            v[4] = Slot.Of(Group_);
            v[5] = Slot.Of(HeldBack);
            v[6] = Slot.Of(Introductions);
            v[7] = Slot.Of(Last);
            v[8] = Slot.Of(Members);
            v[9] = Slot.Of(Moved);
            v[10] = Slot.Of(Name);
            v[11] = Slot.Of(NotPosted);
            v[12] = Slot.Of(Public);
            v[13] = Slot.Of(Reach);
            v[14] = Slot.Of(Role);
            v[15] = Slot.Of(Unread);
            v[16] = Slot.Of(Was);
            v[17] = Slot.Of(Confirm);
            v[18] = Slot.Of(ToConfirm);
            v[19] = Slot.Of(ForCall);
            v[20] = Slot.Of(LastCall);
        }
    }

    /// <summary>*group change*</summary>
    public sealed class GroupChange : WireRecord
    {
        /// <summary>1 `at` uint, optional</summary>
        public readonly long? At;
        /// <summary>2 `by` text, optional</summary>
        public readonly string? By;
        /// <summary>3 `group` bytes (32), optional</summary>
        public readonly byte[]? Group;
        /// <summary>4 `roles` [*role change*]</summary>
        public readonly IReadOnlyList<Records.RoleChange> Roles;
        /// <summary>5 `seen` uint, optional</summary>
        public readonly long? Seen;
        /// <summary>6 `taken_out` [text]</summary>
        public readonly IReadOnlyList<string> TakenOut;
        /// <summary>7 `device` text, optional</summary>
        public readonly string? Device;
        /// <summary>8 `to` bytes (32), optional</summary>
        public readonly byte[]? To;

        public GroupChange(long? at, string? by, byte[]? group, IReadOnlyList<Records.RoleChange> roles, long? seen, IReadOnlyList<string> takenOut, string? device, byte[]? to) : base(Descs.R_GROUP_CHANGE)
        {
            At = at;
            By = by;
            Group = group;
            Roles = roles;
            Seen = seen;
            TakenOut = takenOut;
            Device = device;
            To = to;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(At);
            v[1] = Slot.Of(By);
            v[2] = Slot.Of(Group);
            v[3] = Slot.Of(Roles);
            v[4] = Slot.Of(Seen);
            v[5] = Slot.Of(TakenOut);
            v[6] = Slot.Of(Device);
            v[7] = Slot.Of(To);
        }
    }

    /// <summary>*group reach*</summary>
    public sealed class GroupReach : WireRecord
    {
        /// <summary>1 `added` [text]</summary>
        public readonly IReadOnlyList<string> Added;
        /// <summary>2 `ask` bool</summary>
        public readonly bool Ask;
        /// <summary>3 `public` bool</summary>
        public readonly bool Public;
        /// <summary>4 `said_no` bool</summary>
        public readonly bool SaidNo;
        /// <summary>5 `set` bool</summary>
        public readonly bool Set;
        /// <summary>6 `shared` bool</summary>
        public readonly bool Shared;
        /// <summary>7 `waiting` bool</summary>
        public readonly bool Waiting;
        /// <summary>8 `what` [text]</summary>
        public readonly IReadOnlyList<string> What;
        /// <summary>9 `who` [text]</summary>
        public readonly IReadOnlyList<string> Who;
        /// <summary>10 `named` [text], optional</summary>
        public readonly IReadOnlyList<string>? Named;

        public GroupReach(IReadOnlyList<string> added, bool ask, bool @public, bool saidNo, bool set, bool shared, bool waiting, IReadOnlyList<string> what, IReadOnlyList<string> who, IReadOnlyList<string>? named) : base(Descs.R_GROUP_REACH)
        {
            Added = added;
            Ask = ask;
            Public = @public;
            SaidNo = saidNo;
            Set = set;
            Shared = shared;
            Waiting = waiting;
            What = what;
            Who = who;
            Named = named;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Added);
            v[1] = Slot.Of(Ask);
            v[2] = Slot.Of(Public);
            v[3] = Slot.Of(SaidNo);
            v[4] = Slot.Of(Set);
            v[5] = Slot.Of(Shared);
            v[6] = Slot.Of(Waiting);
            v[7] = Slot.Of(What);
            v[8] = Slot.Of(Who);
            v[9] = Slot.Of(Named);
        }
    }

    /// <summary>*group shown*</summary>
    public sealed class GroupShown : WireRecord
    {
        /// <summary>1 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>2 `name` text</summary>
        public readonly string Name;
        /// <summary>3 `what` [text]</summary>
        public readonly IReadOnlyList<string> What;

        public GroupShown(byte[] group, string name, IReadOnlyList<string> what) : base(Descs.R_GROUP_SHOWN)
        {
            Group = group;
            Name = name;
            What = what;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(What);
        }
    }

    /// <summary>*guarded*</summary>
    public sealed class Guarded : WireRecord
    {
        /// <summary>1 `account_copy` bool</summary>
        public readonly bool AccountCopy;
        /// <summary>2 `changes` [*guardian change*]</summary>
        public readonly IReadOnlyList<Records.GuardianChange> Changes;
        /// <summary>3 `delay` uint</summary>
        public readonly long Delay;
        /// <summary>4 `delay_text` text</summary>
        public readonly string DelayText;
        /// <summary>5 `guardians` uint</summary>
        public readonly long Guardians;
        /// <summary>6 `helpers` uint</summary>
        public readonly long Helpers;
        /// <summary>7 `id` bytes (32)</summary>
        public readonly byte[] Id;
        /// <summary>8 `name` text</summary>
        public readonly string Name;
        /// <summary>9 `never` [text]</summary>
        public readonly IReadOnlyList<string> Never;
        /// <summary>10 `persona` bytes (32)</summary>
        public readonly byte[] Persona;
        /// <summary>11 `persona_at` text, optional</summary>
        public readonly string? PersonaAt;
        /// <summary>12 `recoveries` [*recovery*]</summary>
        public readonly IReadOnlyList<Records.Recovery> Recoveries;
        /// <summary>13 `threshold` uint</summary>
        public readonly long Threshold;
        /// <summary>14 `waiting` uint</summary>
        public readonly long Waiting;
        /// <summary>15 `warning` text, optional</summary>
        public readonly string? Warning;

        public Guarded(bool accountCopy, IReadOnlyList<Records.GuardianChange> changes, long delay, string delayText, long guardians, long helpers, byte[] id, string name, IReadOnlyList<string> never, byte[] persona, string? personaAt, IReadOnlyList<Records.Recovery> recoveries, long threshold, long waiting, string? warning) : base(Descs.R_GUARDED)
        {
            AccountCopy = accountCopy;
            Changes = changes;
            Delay = delay;
            DelayText = delayText;
            Guardians = guardians;
            Helpers = helpers;
            Id = id;
            Name = name;
            Never = never;
            Persona = persona;
            PersonaAt = personaAt;
            Recoveries = recoveries;
            Threshold = threshold;
            Waiting = waiting;
            Warning = warning;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(AccountCopy);
            v[1] = Slot.Of(Changes);
            v[2] = Slot.Of(Delay);
            v[3] = Slot.Of(DelayText);
            v[4] = Slot.Of(Guardians);
            v[5] = Slot.Of(Helpers);
            v[6] = Slot.Of(Id);
            v[7] = Slot.Of(Name);
            v[8] = Slot.Of(Never);
            v[9] = Slot.Of(Persona);
            v[10] = Slot.Of(PersonaAt);
            v[11] = Slot.Of(Recoveries);
            v[12] = Slot.Of(Threshold);
            v[13] = Slot.Of(Waiting);
            v[14] = Slot.Of(Warning);
        }
    }

    /// <summary>*guardian change*</summary>
    public sealed class GuardianChange : WireRecord
    {
        /// <summary>1 `caution` text, optional</summary>
        public readonly string? Caution;
        /// <summary>2 `confirm_delay` uint</summary>
        public readonly long ConfirmDelay;
        /// <summary>3 `confirm_delay_text` text</summary>
        public readonly string ConfirmDelayText;
        /// <summary>4 `confirm_from_ms` uint, optional</summary>
        public readonly long? ConfirmFromMs;
        /// <summary>5 `confirmed` uint</summary>
        public readonly long Confirmed;
        /// <summary>6 `confirmed_by_me` bool, optional</summary>
        public readonly bool? ConfirmedByMe;
        /// <summary>7 `delay` uint</summary>
        public readonly long Delay;
        /// <summary>8 `delay_text` text</summary>
        public readonly string DelayText;
        /// <summary>9 `fingerprint` text</summary>
        public readonly string Fingerprint;
        /// <summary>10 `guardians` uint</summary>
        public readonly long Guardians;
        /// <summary>11 `id` bytes</summary>
        public readonly byte[] Id;
        /// <summary>12 `in_effect` bool, optional</summary>
        public readonly bool? InEffect;
        /// <summary>13 `names` [text], optional</summary>
        public readonly IReadOnlyList<string>? Names;
        /// <summary>14 `needed` uint, optional</summary>
        public readonly long? Needed;
        /// <summary>15 `never` bool, optional</summary>
        public readonly bool? Never;
        /// <summary>16 `objected` bool</summary>
        public readonly bool Objected;
        /// <summary>17 `threshold` uint</summary>
        public readonly long Threshold;
        /// <summary>18 `waits_until_ms` uint, optional</summary>
        public readonly long? WaitsUntilMs;

        public GuardianChange(string? caution, long confirmDelay, string confirmDelayText, long? confirmFromMs, long confirmed, bool? confirmedByMe, long delay, string delayText, string fingerprint, long guardians, byte[] id, bool? inEffect, IReadOnlyList<string>? names, long? needed, bool? never, bool objected, long threshold, long? waitsUntilMs) : base(Descs.R_GUARDIAN_CHANGE)
        {
            Caution = caution;
            ConfirmDelay = confirmDelay;
            ConfirmDelayText = confirmDelayText;
            ConfirmFromMs = confirmFromMs;
            Confirmed = confirmed;
            ConfirmedByMe = confirmedByMe;
            Delay = delay;
            DelayText = delayText;
            Fingerprint = fingerprint;
            Guardians = guardians;
            Id = id;
            InEffect = inEffect;
            Names = names;
            Needed = needed;
            Never = never;
            Objected = objected;
            Threshold = threshold;
            WaitsUntilMs = waitsUntilMs;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Caution);
            v[1] = Slot.Of(ConfirmDelay);
            v[2] = Slot.Of(ConfirmDelayText);
            v[3] = Slot.Of(ConfirmFromMs);
            v[4] = Slot.Of(Confirmed);
            v[5] = Slot.Of(ConfirmedByMe);
            v[6] = Slot.Of(Delay);
            v[7] = Slot.Of(DelayText);
            v[8] = Slot.Of(Fingerprint);
            v[9] = Slot.Of(Guardians);
            v[10] = Slot.Of(Id);
            v[11] = Slot.Of(InEffect);
            v[12] = Slot.Of(Names);
            v[13] = Slot.Of(Needed);
            v[14] = Slot.Of(Never);
            v[15] = Slot.Of(Objected);
            v[16] = Slot.Of(Threshold);
            v[17] = Slot.Of(WaitsUntilMs);
        }
    }

    /// <summary>*holder*</summary>
    public sealed class Holder : WireRecord
    {
        /// <summary>1 `checking` bool</summary>
        public readonly bool Checking;
        /// <summary>2 `counted` bool</summary>
        public readonly bool Counted;
        /// <summary>3 `key` bytes (8)</summary>
        public readonly byte[] Key;
        /// <summary>4 `last_check` uint, optional</summary>
        public readonly long? LastCheck;
        /// <summary>5 `last_fail` uint, optional</summary>
        public readonly long? LastFail;
        /// <summary>6 `last_pass` uint, optional</summary>
        public readonly long? LastPass;
        /// <summary>7 `missed` uint</summary>
        public readonly long Missed;
        /// <summary>8 `name` text</summary>
        public readonly string Name;
        /// <summary>9 `online` bool</summary>
        public readonly bool Online;
        /// <summary>10 `reason` text, optional</summary>
        public readonly string? Reason;
        /// <summary>11 `state` text</summary>
        public readonly string State;
        /// <summary>12 `this` bool</summary>
        public readonly bool This;

        public Holder(bool checking, bool counted, byte[] key, long? lastCheck, long? lastFail, long? lastPass, long missed, string name, bool online, string? reason, string state, bool @this) : base(Descs.R_HOLDER)
        {
            Checking = checking;
            Counted = counted;
            Key = key;
            LastCheck = lastCheck;
            LastFail = lastFail;
            LastPass = lastPass;
            Missed = missed;
            Name = name;
            Online = online;
            Reason = reason;
            State = state;
            This = @this;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Checking);
            v[1] = Slot.Of(Counted);
            v[2] = Slot.Of(Key);
            v[3] = Slot.Of(LastCheck);
            v[4] = Slot.Of(LastFail);
            v[5] = Slot.Of(LastPass);
            v[6] = Slot.Of(Missed);
            v[7] = Slot.Of(Name);
            v[8] = Slot.Of(Online);
            v[9] = Slot.Of(Reason);
            v[10] = Slot.Of(State);
            v[11] = Slot.Of(This);
        }
    }

    /// <summary>*host*</summary>
    public sealed class Host : WireRecord
    {
        // 2 `key` text: no longer used, never sent, passed over when read
        /// <summary>1 `addresses` [text]</summary>
        public readonly IReadOnlyList<string> Addresses;
        /// <summary>3 `name` text</summary>
        public readonly string Name;
        /// <summary>4 `key` bytes (32)</summary>
        public readonly byte[] Key;

        public Host(IReadOnlyList<string> addresses, string name, byte[] key) : base(Descs.R_HOST)
        {
            Addresses = addresses;
            Name = name;
            Key = key;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addresses);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(Key);
        }
    }

    /// <summary>*hostable*</summary>
    public sealed class Hostable : WireRecord
    {
        /// <summary>1 `name` text</summary>
        public readonly string Name;
        /// <summary>2 `outside` bool</summary>
        public readonly bool Outside;
        /// <summary>3 `sees` text</summary>
        public readonly string Sees;
        /// <summary>4 `services` [text]</summary>
        public readonly IReadOnlyList<string> Services;

        public Hostable(string name, bool outside, string sees, IReadOnlyList<string> services) : base(Descs.R_HOSTABLE)
        {
            Name = name;
            Outside = outside;
            Sees = sees;
            Services = services;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(Outside);
            v[2] = Slot.Of(Sees);
            v[3] = Slot.Of(Services);
        }
    }

    /// <summary>*hosting*</summary>
    public sealed class Hosting : WireRecord
    {
        /// <summary>1 `accepted` bool</summary>
        public readonly bool Accepted;
        /// <summary>2 `devices` [text]</summary>
        public readonly IReadOnlyList<string> Devices;
        /// <summary>3 `ended` bool</summary>
        public readonly bool Ended;
        /// <summary>4 `envelopes` uint, optional</summary>
        public readonly long? Envelopes;
        /// <summary>5 `mine` bool</summary>
        public readonly bool Mine;
        /// <summary>6 `name` text</summary>
        public readonly string Name;
        /// <summary>7 `relay_bytes` uint, optional</summary>
        public readonly long? RelayBytes;
        /// <summary>8 `sees` text</summary>
        public readonly string Sees;
        /// <summary>9 `waiting` uint, optional</summary>
        public readonly long? Waiting;
        /// <summary>10 `who` bytes (32)</summary>
        public readonly byte[] Who;
        /// <summary>11 `serving` [*hostable*]</summary>
        public readonly IReadOnlyList<Records.Hostable> Serving;
        /// <summary>12 `offered_at` uint, optional</summary>
        public readonly long? OfferedAt;
        /// <summary>13 `after` bytes (16), optional</summary>
        public readonly byte[]? After;
        /// <summary>14 `accepted_at` uint, optional</summary>
        public readonly long? AcceptedAt;
        /// <summary>15 `ended_at` uint, optional</summary>
        public readonly long? EndedAt;
        /// <summary>16 `ended_by` bytes (32), optional</summary>
        public readonly byte[]? EndedBy;
        /// <summary>17 `declined` bool</summary>
        public readonly bool Declined;

        public Hosting(bool accepted, IReadOnlyList<string> devices, bool ended, long? envelopes, bool mine, string name, long? relayBytes, string sees, long? waiting, byte[] who, IReadOnlyList<Records.Hostable> serving, long? offeredAt, byte[]? after, long? acceptedAt, long? endedAt, byte[]? endedBy, bool declined) : base(Descs.R_HOSTING)
        {
            Accepted = accepted;
            Devices = devices;
            Ended = ended;
            Envelopes = envelopes;
            Mine = mine;
            Name = name;
            RelayBytes = relayBytes;
            Sees = sees;
            Waiting = waiting;
            Who = who;
            Serving = serving;
            OfferedAt = offeredAt;
            After = after;
            AcceptedAt = acceptedAt;
            EndedAt = endedAt;
            EndedBy = endedBy;
            Declined = declined;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Accepted);
            v[1] = Slot.Of(Devices);
            v[2] = Slot.Of(Ended);
            v[3] = Slot.Of(Envelopes);
            v[4] = Slot.Of(Mine);
            v[5] = Slot.Of(Name);
            v[6] = Slot.Of(RelayBytes);
            v[7] = Slot.Of(Sees);
            v[8] = Slot.Of(Waiting);
            v[9] = Slot.Of(Who);
            v[10] = Slot.Of(Serving);
            v[11] = Slot.Of(OfferedAt);
            v[12] = Slot.Of(After);
            v[13] = Slot.Of(AcceptedAt);
            v[14] = Slot.Of(EndedAt);
            v[15] = Slot.Of(EndedBy);
            v[16] = Slot.Of(Declined);
        }
    }

    /// <summary>*inspection*</summary>
    public sealed class Inspection : WireRecord
    {
        /// <summary>1 `on` bool</summary>
        public readonly bool On;
        /// <summary>2 `until` uint, optional</summary>
        public readonly long? Until;

        public Inspection(bool on, long? until) : base(Descs.R_INSPECTION)
        {
            On = on;
            Until = until;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(On);
            v[1] = Slot.Of(Until);
        }
    }

    /// <summary>*introduction*</summary>
    public sealed class Introduction : WireRecord
    {
        /// <summary>1 `from` text</summary>
        public readonly string From;
        /// <summary>2 `group` text, optional</summary>
        public readonly string? Group;
        /// <summary>3 `id` bytes (16)</summary>
        public readonly byte[] Id;
        /// <summary>4 `kind` text</summary>
        public readonly string Kind;
        /// <summary>5 `name` text</summary>
        public readonly string Name;
        /// <summary>6 `note` text, optional</summary>
        public readonly string? Note;

        public Introduction(string from, string? group, byte[] id, string kind, string name, string? note) : base(Descs.R_INTRODUCTION)
        {
            From = from;
            Group = group;
            Id = id;
            Kind = kind;
            Name = name;
            Note = note;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(Group);
            v[2] = Slot.Of(Id);
            v[3] = Slot.Of(Kind);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Note);
        }
    }

    /// <summary>*invitation*</summary>
    public sealed class Invitation : WireRecord
    {
        /// <summary>1 `cancelled` bool</summary>
        public readonly bool Cancelled;
        /// <summary>2 `expired` bool</summary>
        public readonly bool Expired;
        /// <summary>3 `hosts_only` bool</summary>
        public readonly bool HostsOnly;
        /// <summary>4 `id` bytes (16)</summary>
        public readonly byte[] Id;
        /// <summary>5 `made` uint, optional</summary>
        public readonly long? Made;
        /// <summary>6 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>7 `outstanding` bool</summary>
        public readonly bool Outstanding;
        /// <summary>8 `used` uint</summary>
        public readonly long Used;
        /// <summary>9 `uses` uint</summary>
        public readonly long Uses;

        public Invitation(bool cancelled, bool expired, bool hostsOnly, byte[] id, long? made, string? name, bool outstanding, long used, long uses) : base(Descs.R_INVITATION)
        {
            Cancelled = cancelled;
            Expired = expired;
            HostsOnly = hostsOnly;
            Id = id;
            Made = made;
            Name = name;
            Outstanding = outstanding;
            Used = used;
            Uses = uses;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Cancelled);
            v[1] = Slot.Of(Expired);
            v[2] = Slot.Of(HostsOnly);
            v[3] = Slot.Of(Id);
            v[4] = Slot.Of(Made);
            v[5] = Slot.Of(Name);
            v[6] = Slot.Of(Outstanding);
            v[7] = Slot.Of(Used);
            v[8] = Slot.Of(Uses);
        }
    }

    /// <summary>*kept change*</summary>
    public sealed class KeptChange : WireRecord
    {
        /// <summary>1 `at` uint, optional</summary>
        public readonly long? At;
        /// <summary>2 `by` text</summary>
        public readonly string By;
        /// <summary>3 `can_undo` bool</summary>
        public readonly bool CanUndo;
        /// <summary>4 `device` text, optional</summary>
        public readonly string? Device;
        /// <summary>5 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>6 `handed_to` text, optional</summary>
        public readonly string? HandedTo;
        /// <summary>7 `name` text</summary>
        public readonly string Name;
        /// <summary>8 `roles` [*role change*]</summary>
        public readonly IReadOnlyList<Records.RoleChange> Roles;
        /// <summary>9 `taken_out` [text]</summary>
        public readonly IReadOnlyList<string> TakenOut;
        /// <summary>10 `to` bytes (32)</summary>
        public readonly byte[] To;
        /// <summary>11 `undo` text</summary>
        public readonly string Undo;
        /// <summary>12 `undone` bytes (32), optional</summary>
        public readonly byte[]? Undone;

        public KeptChange(long? at, string by, bool canUndo, string? device, byte[] group, string? handedTo, string name, IReadOnlyList<Records.RoleChange> roles, IReadOnlyList<string> takenOut, byte[] to, string undo, byte[]? undone) : base(Descs.R_KEPT_CHANGE)
        {
            At = at;
            By = by;
            CanUndo = canUndo;
            Device = device;
            Group = group;
            HandedTo = handedTo;
            Name = name;
            Roles = roles;
            TakenOut = takenOut;
            To = to;
            Undo = undo;
            Undone = undone;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(At);
            v[1] = Slot.Of(By);
            v[2] = Slot.Of(CanUndo);
            v[3] = Slot.Of(Device);
            v[4] = Slot.Of(Group);
            v[5] = Slot.Of(HandedTo);
            v[6] = Slot.Of(Name);
            v[7] = Slot.Of(Roles);
            v[8] = Slot.Of(TakenOut);
            v[9] = Slot.Of(To);
            v[10] = Slot.Of(Undo);
            v[11] = Slot.Of(Undone);
        }
    }

    /// <summary>*known path*</summary>
    public sealed class KnownPath : WireRecord
    {
        /// <summary>1 `addr` text</summary>
        public readonly string Addr;
        /// <summary>2 `checking` bool</summary>
        public readonly bool Checking;
        /// <summary>3 `confirmed_s_ago` uint, optional</summary>
        public readonly long? ConfirmedSAgo;
        /// <summary>4 `misses` uint</summary>
        public readonly long Misses;
        /// <summary>5 `next_check_s` uint</summary>
        public readonly long NextCheckS;
        /// <summary>6 `probes` uint</summary>
        public readonly long Probes;
        /// <summary>7 `wait_s` uint</summary>
        public readonly long WaitS;

        public KnownPath(string addr, bool checking, long? confirmedSAgo, long misses, long nextCheckS, long probes, long waitS) : base(Descs.R_KNOWN_PATH)
        {
            Addr = addr;
            Checking = checking;
            ConfirmedSAgo = confirmedSAgo;
            Misses = misses;
            NextCheckS = nextCheckS;
            Probes = probes;
            WaitS = waitS;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addr);
            v[1] = Slot.Of(Checking);
            v[2] = Slot.Of(ConfirmedSAgo);
            v[3] = Slot.Of(Misses);
            v[4] = Slot.Of(NextCheckS);
            v[5] = Slot.Of(Probes);
            v[6] = Slot.Of(WaitS);
        }
    }

    /// <summary>*last message*</summary>
    public sealed class LastMessage : WireRecord
    {
        /// <summary>1 `from` text, optional</summary>
        public readonly string? From;
        /// <summary>2 `mine` bool</summary>
        public readonly bool Mine;
        /// <summary>3 `text` text</summary>
        public readonly string Text;
        /// <summary>4 `time` uint, optional</summary>
        public readonly long? Time;

        public LastMessage(string? from, bool mine, string text, long? time) : base(Descs.R_LAST_MESSAGE)
        {
            From = from;
            Mine = mine;
            Text = text;
            Time = time;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(Mine);
            v[2] = Slot.Of(Text);
            v[3] = Slot.Of(Time);
        }
    }

    /// <summary>*lost device*</summary>
    public sealed class LostDevice : WireRecord
    {
        /// <summary>1 `key` bytes (8)</summary>
        public readonly byte[] Key;
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>3 `set_aside` uint, optional</summary>
        public readonly long? SetAside;

        public LostDevice(byte[] key, string? name, long? setAside) : base(Descs.R_LOST_DEVICE)
        {
            Key = key;
            Name = name;
            SetAside = setAside;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Key);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(SetAside);
        }
    }

    /// <summary>*member*</summary>
    public sealed class Member : WireRecord
    {
        /// <summary>1 `contact` bool</summary>
        public readonly bool Contact;
        /// <summary>2 `id` bytes (8)</summary>
        public readonly byte[] Id;
        /// <summary>3 `introduce` bool</summary>
        public readonly bool Introduce;
        /// <summary>4 `left` bool</summary>
        public readonly bool Left;
        /// <summary>5 `name` text</summary>
        public readonly string Name;
        /// <summary>6 `own` bool, optional</summary>
        public readonly bool? Own;
        /// <summary>7 `picture` text, optional</summary>
        public readonly string? Picture;
        /// <summary>8 `role` text</summary>
        public readonly string Role;
        /// <summary>9 `shown` text, optional</summary>
        public readonly string? Shown;
        /// <summary>10 `suggested` text, optional</summary>
        public readonly string? Suggested;
        /// <summary>11 `taken_out` bool, optional</summary>
        public readonly bool? TakenOut;
        /// <summary>12 `you` bool</summary>
        public readonly bool You;
        /// <summary>13 `reach` text, optional</summary>
        public readonly string? Reach;
        /// <summary>14 `reaches_you` bool, optional</summary>
        public readonly bool? ReachesYou;
        /// <summary>15 `through` text, optional</summary>
        public readonly string? Through;

        public Member(bool contact, byte[] id, bool introduce, bool left, string name, bool? own, string? picture, string role, string? shown, string? suggested, bool? takenOut, bool you, string? reach, bool? reachesYou, string? through) : base(Descs.R_MEMBER)
        {
            Contact = contact;
            Id = id;
            Introduce = introduce;
            Left = left;
            Name = name;
            Own = own;
            Picture = picture;
            Role = role;
            Shown = shown;
            Suggested = suggested;
            TakenOut = takenOut;
            You = you;
            Reach = reach;
            ReachesYou = reachesYou;
            Through = through;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Contact);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Introduce);
            v[3] = Slot.Of(Left);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Own);
            v[6] = Slot.Of(Picture);
            v[7] = Slot.Of(Role);
            v[8] = Slot.Of(Shown);
            v[9] = Slot.Of(Suggested);
            v[10] = Slot.Of(TakenOut);
            v[11] = Slot.Of(You);
            v[12] = Slot.Of(Reach);
            v[13] = Slot.Of(ReachesYou);
            v[14] = Slot.Of(Through);
        }
    }

    /// <summary>*message*</summary>
    public sealed class Message : WireRecord
    {
        /// <summary>1 `attachments` [*attachment*]</summary>
        public readonly IReadOnlyList<Records.Attachment> Attachments;
        /// <summary>2 `edited` bool</summary>
        public readonly bool Edited;
        /// <summary>3 `from` text, optional</summary>
        public readonly string? From;
        /// <summary>4 `id` bytes (16)</summary>
        public readonly byte[] Id;
        /// <summary>5 `mine` bool</summary>
        public readonly bool Mine;
        /// <summary>6 `picture` text, optional</summary>
        public readonly string? Picture;
        /// <summary>7 `reactions` [*reaction*]</summary>
        public readonly IReadOnlyList<Records.Reaction> Reactions;
        /// <summary>8 `read_by` uint, optional</summary>
        public readonly long? ReadBy;
        /// <summary>9 `reply_to` bytes (16), optional</summary>
        public readonly byte[]? ReplyTo;
        /// <summary>10 `state` text, optional</summary>
        public readonly string? State;
        /// <summary>11 `text` text</summary>
        public readonly string Text;
        /// <summary>12 `time` uint, optional</summary>
        public readonly long? Time;

        public Message(IReadOnlyList<Records.Attachment> attachments, bool edited, string? from, byte[] id, bool mine, string? picture, IReadOnlyList<Records.Reaction> reactions, long? readBy, byte[]? replyTo, string? state, string text, long? time) : base(Descs.R_MESSAGE)
        {
            Attachments = attachments;
            Edited = edited;
            From = from;
            Id = id;
            Mine = mine;
            Picture = picture;
            Reactions = reactions;
            ReadBy = readBy;
            ReplyTo = replyTo;
            State = state;
            Text = text;
            Time = time;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Attachments);
            v[1] = Slot.Of(Edited);
            v[2] = Slot.Of(From);
            v[3] = Slot.Of(Id);
            v[4] = Slot.Of(Mine);
            v[5] = Slot.Of(Picture);
            v[6] = Slot.Of(Reactions);
            v[7] = Slot.Of(ReadBy);
            v[8] = Slot.Of(ReplyTo);
            v[9] = Slot.Of(State);
            v[10] = Slot.Of(Text);
            v[11] = Slot.Of(Time);
        }
    }

    /// <summary>*met*</summary>
    public sealed class Met : WireRecord
    {
        /// <summary>1 `by` text, optional</summary>
        public readonly string? By;
        /// <summary>2 `group` text, optional</summary>
        public readonly string? Group;
        /// <summary>3 `how` text</summary>
        public readonly string How;
        /// <summary>4 `via` text, optional</summary>
        public readonly string? Via;

        public Met(string? by, string? group, string how, string? via) : base(Descs.R_MET)
        {
            By = by;
            Group = group;
            How = how;
            Via = via;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(By);
            v[1] = Slot.Of(Group);
            v[2] = Slot.Of(How);
            v[3] = Slot.Of(Via);
        }
    }

    /// <summary>*nearby*</summary>
    public sealed class Nearby : WireRecord
    {
        /// <summary>1 `they_give_secret` bool</summary>
        public readonly bool TheyGiveSecret;
        /// <summary>2 `you_give_secret` bool</summary>
        public readonly bool YouGiveSecret;

        public Nearby(bool theyGiveSecret, bool youGiveSecret) : base(Descs.R_NEARBY)
        {
            TheyGiveSecret = theyGiveSecret;
            YouGiveSecret = youGiveSecret;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(TheyGiveSecret);
            v[1] = Slot.Of(YouGiveSecret);
        }
    }

    /// <summary>*network*</summary>
    public sealed class Network : WireRecord
    {
        /// <summary>1 `answered` bool, optional</summary>
        public readonly bool? Answered;
        /// <summary>2 `ask` bool</summary>
        public readonly bool Ask;
        /// <summary>3 `known` bool</summary>
        public readonly bool Known;
        /// <summary>4 `mine` bool</summary>
        public readonly bool Mine;
        /// <summary>5 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>6 `router` text, optional</summary>
        public readonly string? Router;
        /// <summary>7 `routers` bool</summary>
        public readonly bool Routers;

        public Network(bool? answered, bool ask, bool known, bool mine, string? name, string? router, bool routers) : base(Descs.R_NETWORK)
        {
            Answered = answered;
            Ask = ask;
            Known = known;
            Mine = mine;
            Name = name;
            Router = router;
            Routers = routers;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Answered);
            v[1] = Slot.Of(Ask);
            v[2] = Slot.Of(Known);
            v[3] = Slot.Of(Mine);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Router);
            v[6] = Slot.Of(Routers);
        }
    }

    /// <summary>*no longer needed*</summary>
    public sealed class NoLongerNeeded : WireRecord
    {
        /// <summary>1 `at_ms` uint</summary>
        public readonly long AtMs;
        /// <summary>2 `id` bytes (32)</summary>
        public readonly byte[] Id;
        /// <summary>3 `name` text</summary>
        public readonly string Name;
        /// <summary>4 `text` text</summary>
        public readonly string Text;

        public NoLongerNeeded(long atMs, byte[] id, string name, string text) : base(Descs.R_NO_LONGER_NEEDED)
        {
            AtMs = atMs;
            Id = id;
            Name = name;
            Text = text;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(AtMs);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Name);
            v[3] = Slot.Of(Text);
        }
    }

    /// <summary>*offer*</summary>
    public sealed class Offer : WireRecord
    {
        /// <summary>1 `from` text</summary>
        public readonly string From;
        /// <summary>2 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>3 `members` uint</summary>
        public readonly long Members;
        /// <summary>4 `name` text</summary>
        public readonly string Name;
        /// <summary>5 `public` bool</summary>
        public readonly bool Public;
        /// <summary>6 `reach` *group reach*</summary>
        public readonly Records.GroupReach Reach;
        /// <summary>7 `for_call` bool, optional</summary>
        public readonly bool? ForCall;
        /// <summary>8 `last_call` *call ended*, optional</summary>
        public readonly Records.CallEnded? LastCall;

        public Offer(string from, byte[] group, long members, string name, bool @public, Records.GroupReach reach, bool? forCall, Records.CallEnded? lastCall) : base(Descs.R_OFFER)
        {
            From = from;
            Group = group;
            Members = members;
            Name = name;
            Public = @public;
            Reach = reach;
            ForCall = forCall;
            LastCall = lastCall;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(Group);
            v[2] = Slot.Of(Members);
            v[3] = Slot.Of(Name);
            v[4] = Slot.Of(Public);
            v[5] = Slot.Of(Reach);
            v[6] = Slot.Of(ForCall);
            v[7] = Slot.Of(LastCall);
        }
    }

    /// <summary>*old versions*</summary>
    public sealed class OldVersions : WireRecord
    {
        /// <summary>1 `at` uint, optional</summary>
        public readonly long? At;
        /// <summary>2 `bytes` uint, optional</summary>
        public readonly long? Bytes;
        /// <summary>3 `keep` text</summary>
        public readonly string Keep;
        /// <summary>4 `only_here` *only here*, optional</summary>
        public readonly Records.OnlyHere? OnlyHere;
        /// <summary>5 `unchecked` bool, optional</summary>
        public readonly bool? Unchecked;

        public OldVersions(long? at, long? bytes, string keep, Records.OnlyHere? onlyHere, bool? @unchecked) : base(Descs.R_OLD_VERSIONS)
        {
            At = at;
            Bytes = bytes;
            Keep = keep;
            OnlyHere = onlyHere;
            Unchecked = @unchecked;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(At);
            v[1] = Slot.Of(Bytes);
            v[2] = Slot.Of(Keep);
            v[3] = Slot.Of(OnlyHere);
            v[4] = Slot.Of(Unchecked);
        }
    }

    /// <summary>*only here*</summary>
    public sealed class OnlyHere : WireRecord
    {
        /// <summary>1 `bytes` uint</summary>
        public readonly long Bytes;
        /// <summary>2 `files` uint</summary>
        public readonly long Files;

        public OnlyHere(long bytes, long files) : base(Descs.R_ONLY_HERE)
        {
            Bytes = bytes;
            Files = files;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Bytes);
            v[1] = Slot.Of(Files);
        }
    }

    /// <summary>*pair again*</summary>
    public sealed class PairAgain : WireRecord
    {
        /// <summary>1 `key` bytes (8)</summary>
        public readonly byte[] Key;
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;

        public PairAgain(byte[] key, string? name) : base(Descs.R_PAIR_AGAIN)
        {
            Key = key;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Key);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>*pairing*</summary>
    public sealed class Pairing : WireRecord
    {
        /// <summary>1 `admin` text, optional</summary>
        public readonly string? Admin;
        /// <summary>2 `code` text, optional</summary>
        public readonly string? Code;
        /// <summary>3 `error` text, optional</summary>
        public readonly string? Error;
        /// <summary>4 `state` text</summary>
        public readonly string State;
        /// <summary>5 `power` text, optional</summary>
        public readonly string? Power;

        public Pairing(string? admin, string? code, string? error, string state, string? power) : base(Descs.R_PAIRING)
        {
            Admin = admin;
            Code = code;
            Error = error;
            State = state;
            Power = power;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Admin);
            v[1] = Slot.Of(Code);
            v[2] = Slot.Of(Error);
            v[3] = Slot.Of(State);
            v[4] = Slot.Of(Power);
        }
    }

    /// <summary>*peer*</summary>
    public sealed class Peer : WireRecord
    {
        /// <summary>1 `addr` text</summary>
        public readonly string Addr;
        /// <summary>2 `device` text, optional</summary>
        public readonly string? Device;

        public Peer(string addr, string? device) : base(Descs.R_PEER)
        {
            Addr = addr;
            Device = device;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addr);
            v[1] = Slot.Of(Device);
        }
    }

    /// <summary>*place*</summary>
    public sealed class Place : WireRecord
    {
        /// <summary>1 `kind` text</summary>
        public readonly string Kind;
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>3 `who` bytes (8), optional</summary>
        public readonly byte[]? Who;
        /// <summary>4 `group` bytes (32), optional</summary>
        public readonly byte[]? Group;

        public Place(string kind, string? name, byte[]? who, byte[]? group) : base(Descs.R_PLACE)
        {
            Kind = kind;
            Name = name;
            Who = who;
            Group = group;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Kind);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(Who);
            v[3] = Slot.Of(Group);
        }
    }

    /// <summary>*progress*</summary>
    public sealed class Progress : WireRecord
    {
        /// <summary>1 `bytes_fetched` uint</summary>
        public readonly long BytesFetched;
        /// <summary>2 `bytes_pending` uint</summary>
        public readonly long BytesPending;
        /// <summary>3 `bytes_wanted` uint</summary>
        public readonly long BytesWanted;
        /// <summary>4 `files_pending` uint</summary>
        public readonly long FilesPending;
        /// <summary>5 `last_error` text, optional</summary>
        public readonly string? LastError;
        /// <summary>6 `rate` uint</summary>
        public readonly long Rate;

        public Progress(long bytesFetched, long bytesPending, long bytesWanted, long filesPending, string? lastError, long rate) : base(Descs.R_PROGRESS)
        {
            BytesFetched = bytesFetched;
            BytesPending = bytesPending;
            BytesWanted = bytesWanted;
            FilesPending = filesPending;
            LastError = lastError;
            Rate = rate;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(BytesFetched);
            v[1] = Slot.Of(BytesPending);
            v[2] = Slot.Of(BytesWanted);
            v[3] = Slot.Of(FilesPending);
            v[4] = Slot.Of(LastError);
            v[5] = Slot.Of(Rate);
        }
    }

    /// <summary>*reach seen*</summary>
    public sealed class ReachSeen : WireRecord
    {
        /// <summary>1 `device` bytes (8), optional</summary>
        public readonly byte[]? Device;
        /// <summary>2 `endpoints` [*endpoint*]</summary>
        public readonly IReadOnlyList<Records.Endpoint> Endpoints;
        /// <summary>3 `host` bytes (8)</summary>
        public readonly byte[] Host;
        /// <summary>4 `session` bool</summary>
        public readonly bool Session;
        /// <summary>5 `this_device` bool</summary>
        public readonly bool ThisDevice;

        public ReachSeen(byte[]? device, IReadOnlyList<Records.Endpoint> endpoints, byte[] host, bool session, bool thisDevice) : base(Descs.R_REACH_SEEN)
        {
            Device = device;
            Endpoints = endpoints;
            Host = host;
            Session = session;
            ThisDevice = thisDevice;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Device);
            v[1] = Slot.Of(Endpoints);
            v[2] = Slot.Of(Host);
            v[3] = Slot.Of(Session);
            v[4] = Slot.Of(ThisDevice);
        }
    }

    /// <summary>*reaction*</summary>
    public sealed class Reaction : WireRecord
    {
        /// <summary>1 `count` uint</summary>
        public readonly long Count;
        /// <summary>2 `mine` bool</summary>
        public readonly bool Mine;
        /// <summary>3 `text` text</summary>
        public readonly string Text;

        public Reaction(long count, bool mine, string text) : base(Descs.R_REACTION)
        {
            Count = count;
            Mine = mine;
            Text = text;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Count);
            v[1] = Slot.Of(Mine);
            v[2] = Slot.Of(Text);
        }
    }

    /// <summary>*recovery*</summary>
    public sealed class Recovery : WireRecord
    {
        /// <summary>1 `caution` text, optional</summary>
        public readonly string? Caution;
        /// <summary>2 `confirm_from_ms` uint, optional</summary>
        public readonly long? ConfirmFromMs;
        /// <summary>3 `confirmed` uint</summary>
        public readonly long Confirmed;
        /// <summary>4 `confirmed_by_me` bool, optional</summary>
        public readonly bool? ConfirmedByMe;
        /// <summary>5 `endorsed` uint</summary>
        public readonly long Endorsed;
        /// <summary>6 `endorsed_by_me` bool, optional</summary>
        public readonly bool? EndorsedByMe;
        /// <summary>7 `fingerprint` text</summary>
        public readonly string Fingerprint;
        /// <summary>8 `id` bytes (32), optional</summary>
        public readonly byte[]? Id;
        /// <summary>9 `in_effect` bool</summary>
        public readonly bool InEffect;
        /// <summary>10 `keeps_keys` bool, optional</summary>
        public readonly bool? KeepsKeys;
        /// <summary>11 `objected` bool</summary>
        public readonly bool Objected;
        /// <summary>12 `pending` bool, optional</summary>
        public readonly bool? Pending;

        public Recovery(string? caution, long? confirmFromMs, long confirmed, bool? confirmedByMe, long endorsed, bool? endorsedByMe, string fingerprint, byte[]? id, bool inEffect, bool? keepsKeys, bool objected, bool? pending) : base(Descs.R_RECOVERY)
        {
            Caution = caution;
            ConfirmFromMs = confirmFromMs;
            Confirmed = confirmed;
            ConfirmedByMe = confirmedByMe;
            Endorsed = endorsed;
            EndorsedByMe = endorsedByMe;
            Fingerprint = fingerprint;
            Id = id;
            InEffect = inEffect;
            KeepsKeys = keepsKeys;
            Objected = objected;
            Pending = pending;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Caution);
            v[1] = Slot.Of(ConfirmFromMs);
            v[2] = Slot.Of(Confirmed);
            v[3] = Slot.Of(ConfirmedByMe);
            v[4] = Slot.Of(Endorsed);
            v[5] = Slot.Of(EndorsedByMe);
            v[6] = Slot.Of(Fingerprint);
            v[7] = Slot.Of(Id);
            v[8] = Slot.Of(InEffect);
            v[9] = Slot.Of(KeepsKeys);
            v[10] = Slot.Of(Objected);
            v[11] = Slot.Of(Pending);
        }
    }

    /// <summary>*redial*</summary>
    public sealed class Redial : WireRecord
    {
        /// <summary>1 `alone` bool</summary>
        public readonly bool Alone;
        /// <summary>2 `helps` bool</summary>
        public readonly bool Helps;
        /// <summary>3 `sparing` *sparing*, optional</summary>
        public readonly Records.Sparing? Sparing;

        public Redial(bool alone, bool helps, Records.Sparing? sparing) : base(Descs.R_REDIAL)
        {
            Alone = alone;
            Helps = helps;
            Sparing = sparing;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Alone);
            v[1] = Slot.Of(Helps);
            v[2] = Slot.Of(Sparing);
        }
    }

    /// <summary>*rejoin*</summary>
    public sealed class Rejoin : WireRecord
    {
        /// <summary>1 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>2 `members` uint</summary>
        public readonly long Members;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public Rejoin(byte[] group, long members, string name) : base(Descs.R_REJOIN)
        {
            Group = group;
            Members = members;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Members);
            v[2] = Slot.Of(Name);
        }
    }

    /// <summary>*relayed for*</summary>
    public sealed class RelayedFor : WireRecord
    {
        /// <summary>1 `a` text</summary>
        public readonly string A;
        /// <summary>2 `a_id` bytes (8)</summary>
        public readonly byte[] AId;
        /// <summary>3 `b` text</summary>
        public readonly string B;
        /// <summary>4 `b_id` bytes (8)</summary>
        public readonly byte[] BId;

        public RelayedFor(string a, byte[] aId, string b, byte[] bId) : base(Descs.R_RELAYED_FOR)
        {
            A = a;
            AId = aId;
            B = b;
            BId = bId;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(A);
            v[1] = Slot.Of(AId);
            v[2] = Slot.Of(B);
            v[3] = Slot.Of(BId);
        }
    }

    /// <summary>*role change*</summary>
    public sealed class RoleChange : WireRecord
    {
        /// <summary>1 `from` text</summary>
        public readonly string From;
        /// <summary>2 `name` text</summary>
        public readonly string Name;
        /// <summary>3 `to` text</summary>
        public readonly string To;

        public RoleChange(string from, string name, string to) : base(Descs.R_ROLE_CHANGE)
        {
            From = from;
            Name = name;
            To = to;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(To);
        }
    }

    /// <summary>*router*</summary>
    public sealed class Router : WireRecord
    {
        /// <summary>1 `error` text, optional</summary>
        public readonly string? Error;
        /// <summary>2 `everywhere` bool</summary>
        public readonly bool Everywhere;
        /// <summary>3 `external` text, optional</summary>
        public readonly string? External;
        /// <summary>4 `named` [text]</summary>
        public readonly IReadOnlyList<string> Named;
        /// <summary>5 `network` *network*</summary>
        public readonly Records.Network Network;
        /// <summary>6 `on` bool</summary>
        public readonly bool On;
        /// <summary>7 `protocol` text, optional</summary>
        public readonly string? Protocol;
        /// <summary>8 `seconds_left` uint, optional</summary>
        public readonly long? SecondsLeft;
        /// <summary>9 `this_device` bool</summary>
        public readonly bool ThisDevice;

        public Router(string? error, bool everywhere, string? external, IReadOnlyList<string> named, Records.Network network, bool on, string? protocol, long? secondsLeft, bool thisDevice) : base(Descs.R_ROUTER)
        {
            Error = error;
            Everywhere = everywhere;
            External = external;
            Named = named;
            Network = network;
            On = on;
            Protocol = protocol;
            SecondsLeft = secondsLeft;
            ThisDevice = thisDevice;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Error);
            v[1] = Slot.Of(Everywhere);
            v[2] = Slot.Of(External);
            v[3] = Slot.Of(Named);
            v[4] = Slot.Of(Network);
            v[5] = Slot.Of(On);
            v[6] = Slot.Of(Protocol);
            v[7] = Slot.Of(SecondsLeft);
            v[8] = Slot.Of(ThisDevice);
        }
    }

    /// <summary>*set aside*</summary>
    public sealed class SetAside : WireRecord
    {
        /// <summary>1 `entry` bytes (8)</summary>
        public readonly byte[] Entry;
        /// <summary>2 `space` bytes (8)</summary>
        public readonly byte[] Space;
        /// <summary>3 `time_ms` uint, optional</summary>
        public readonly long? TimeMs;

        public SetAside(byte[] entry, byte[] space, long? timeMs) : base(Descs.R_SET_ASIDE)
        {
            Entry = entry;
            Space = space;
            TimeMs = timeMs;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Entry);
            v[1] = Slot.Of(Space);
            v[2] = Slot.Of(TimeMs);
        }
    }

    /// <summary>*space*</summary>
    public sealed class Space : WireRecord
    {
        /// <summary>1 `entries` uint</summary>
        public readonly long Entries;
        /// <summary>2 `id` bytes (8)</summary>
        public readonly byte[] Id;
        /// <summary>3 `kind` text</summary>
        public readonly string Kind;
        /// <summary>4 `set_aside` uint</summary>
        public readonly long SetAside;
        /// <summary>5 `valid` uint</summary>
        public readonly long Valid;

        public Space(long entries, byte[] id, string kind, long setAside, long valid) : base(Descs.R_SPACE)
        {
            Entries = entries;
            Id = id;
            Kind = kind;
            SetAside = setAside;
            Valid = valid;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Entries);
            v[1] = Slot.Of(Id);
            v[2] = Slot.Of(Kind);
            v[3] = Slot.Of(SetAside);
            v[4] = Slot.Of(Valid);
        }
    }

    /// <summary>*space usage*</summary>
    public sealed class SpaceUsage : WireRecord
    {
        /// <summary>1 `full` bool</summary>
        public readonly bool Full;
        /// <summary>2 `history_bytes` uint</summary>
        public readonly long HistoryBytes;
        /// <summary>3 `history_days` uint, optional</summary>
        public readonly long? HistoryDays;
        /// <summary>4 `live_bytes` uint</summary>
        public readonly long LiveBytes;
        /// <summary>5 `log_bytes` uint</summary>
        public readonly long LogBytes;
        /// <summary>6 `name` text</summary>
        public readonly string Name;
        /// <summary>7 `retention` text</summary>
        public readonly string Retention;
        /// <summary>8 `space` bytes (32)</summary>
        public readonly byte[] Space;

        public SpaceUsage(bool full, long historyBytes, long? historyDays, long liveBytes, long logBytes, string name, string retention, byte[] space) : base(Descs.R_SPACE_USAGE)
        {
            Full = full;
            HistoryBytes = historyBytes;
            HistoryDays = historyDays;
            LiveBytes = liveBytes;
            LogBytes = logBytes;
            Name = name;
            Retention = retention;
            Space = space;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Full);
            v[1] = Slot.Of(HistoryBytes);
            v[2] = Slot.Of(HistoryDays);
            v[3] = Slot.Of(LiveBytes);
            v[4] = Slot.Of(LogBytes);
            v[5] = Slot.Of(Name);
            v[6] = Slot.Of(Retention);
            v[7] = Slot.Of(Space);
        }
    }

    /// <summary>*sparing*</summary>
    public sealed class Sparing : WireRecord
    {
        /// <summary>1 `next_s` uint</summary>
        public readonly long NextS;
        /// <summary>2 `wait_s` uint</summary>
        public readonly long WaitS;

        public Sparing(long nextS, long waitS) : base(Descs.R_SPARING)
        {
            NextS = nextS;
            WaitS = waitS;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(NextS);
            v[1] = Slot.Of(WaitS);
        }
    }

    /// <summary>*step*</summary>
    public sealed class Step : WireRecord
    {
        /// <summary>1 `at` uint</summary>
        public readonly long At;
        /// <summary>2 `ok` bool, optional</summary>
        public readonly bool? Ok;
        /// <summary>3 `text` text</summary>
        public readonly string Text;

        public Step(long at, bool? ok, string text) : base(Descs.R_STEP)
        {
            At = at;
            Ok = ok;
            Text = text;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(At);
            v[1] = Slot.Of(Ok);
            v[2] = Slot.Of(Text);
        }
    }

    /// <summary>*succession*</summary>
    public sealed class Succession : WireRecord
    {
        /// <summary>1 `id` text</summary>
        public readonly string Id;
        /// <summary>2 `space` text</summary>
        public readonly string Space;

        public Succession(string id, string space) : base(Descs.R_SUCCESSION)
        {
            Id = id;
            Space = space;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Id);
            v[1] = Slot.Of(Space);
        }
    }

    /// <summary>*unreadable*</summary>
    public sealed class Unreadable : WireRecord
    {
        /// <summary>1 `reason` text</summary>
        public readonly string Reason;
        /// <summary>2 `retry_in_s` uint</summary>
        public readonly long RetryInS;
        /// <summary>3 `says` text</summary>
        public readonly string Says;
        /// <summary>4 `since` uint</summary>
        public readonly long Since;
        /// <summary>5 `theirs` bool</summary>
        public readonly bool Theirs;
        /// <summary>6 `version` text, optional</summary>
        public readonly string? Version;

        public Unreadable(string reason, long retryInS, string says, long since, bool theirs, string? version) : base(Descs.R_UNREADABLE)
        {
            Reason = reason;
            RetryInS = retryInS;
            Says = says;
            Since = since;
            Theirs = theirs;
            Version = version;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Reason);
            v[1] = Slot.Of(RetryInS);
            v[2] = Slot.Of(Says);
            v[3] = Slot.Of(Since);
            v[4] = Slot.Of(Theirs);
            v[5] = Slot.Of(Version);
        }
    }

    /// <summary>*version*</summary>
    public sealed class Version : WireRecord
    {
        /// <summary>1 `current` bool, optional</summary>
        public readonly bool? Current;
        /// <summary>2 `device` text</summary>
        public readonly string Device;
        /// <summary>3 `here` bool, optional</summary>
        public readonly bool? Here;
        /// <summary>4 `size` uint, optional</summary>
        public readonly long? Size;
        /// <summary>5 `time` uint, optional</summary>
        public readonly long? Time;
        /// <summary>6 `version` uint, optional</summary>
        public readonly long? Version_;
        /// <summary>7 `by` text, optional</summary>
        public readonly string? By;

        public Version(bool? current, string device, bool? here, long? size, long? time, long? version, string? by) : base(Descs.R_VERSION)
        {
            Current = current;
            Device = device;
            Here = here;
            Size = size;
            Time = time;
            Version_ = version;
            By = by;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Current);
            v[1] = Slot.Of(Device);
            v[2] = Slot.Of(Here);
            v[3] = Slot.Of(Size);
            v[4] = Slot.Of(Time);
            v[5] = Slot.Of(Version_);
            v[6] = Slot.Of(By);
        }
    }

    /// <summary>*voice*</summary>
    public sealed class Voice : WireRecord
    {
        /// <summary>1 `contact` bool</summary>
        public readonly bool Contact;
        /// <summary>2 `identity` bytes (8)</summary>
        public readonly byte[] Identity;
        /// <summary>3 `name` text</summary>
        public readonly string Name;
        /// <summary>4 `picture` text, optional</summary>
        public readonly string? Picture;
        /// <summary>5 `voice` bytes (8)</summary>
        public readonly byte[] Voice_;
        /// <summary>6 `you` bool</summary>
        public readonly bool You;
        /// <summary>7 `camera` bool</summary>
        public readonly bool Camera;

        public Voice(bool contact, byte[] identity, string name, string? picture, byte[] voice, bool you, bool camera) : base(Descs.R_VOICE)
        {
            Contact = contact;
            Identity = identity;
            Name = name;
            Picture = picture;
            Voice_ = voice;
            You = you;
            Camera = camera;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Contact);
            v[1] = Slot.Of(Identity);
            v[2] = Slot.Of(Name);
            v[3] = Slot.Of(Picture);
            v[4] = Slot.Of(Voice_);
            v[5] = Slot.Of(You);
            v[6] = Slot.Of(Camera);
        }
    }

    /// <summary>What `hello` answers, from key 2.</summary>
    public sealed class HelloReply : WireRecord
    {
        /// <summary>2 `api` uint</summary>
        public readonly long Api;
        /// <summary>3 `version` text</summary>
        public readonly string Version;

        public HelloReply(long api, string version) : base(Descs.Q_HELLO_REPLY)
        {
            Api = api;
            Version = version;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Api);
            v[1] = Slot.Of(Version);
        }
    }

    /// <summary>What `status` answers, from key 2.</summary>
    public sealed class StatusReply : WireRecord
    {
        /// <summary>2 `bluetooth` *bluetooth*</summary>
        public readonly Records.Bluetooth Bluetooth;
        /// <summary>3 `carrying_calls` uint</summary>
        public readonly long CarryingCalls;
        /// <summary>4 `conditions` *conditions*</summary>
        public readonly Records.Conditions Conditions;
        /// <summary>5 `conflicts` uint</summary>
        public readonly long Conflicts;
        /// <summary>6 `copies` *copies*, optional</summary>
        public readonly Records.Copies? Copies;
        /// <summary>7 `devices` [*device*]</summary>
        public readonly IReadOnlyList<Records.Device> Devices;
        /// <summary>8 `files_ready` bool</summary>
        public readonly bool FilesReady;
        /// <summary>9 `home` text</summary>
        public readonly string Home;
        /// <summary>10 `hosts` uint, optional</summary>
        public readonly long? Hosts;
        /// <summary>11 `identity` bytes (8), optional</summary>
        public readonly byte[]? Identity;
        /// <summary>12 `identity_id` bytes (32), optional</summary>
        public readonly byte[]? IdentityId;
        /// <summary>13 `inspection` *inspection*</summary>
        public readonly Records.Inspection Inspection;
        /// <summary>14 `left_behind` [text]</summary>
        public readonly IReadOnlyList<string> LeftBehind;
        /// <summary>15 `listen` text</summary>
        public readonly string Listen;
        /// <summary>16 `mount` text, optional</summary>
        public readonly string? Mount;
        /// <summary>17 `mount_unavailable` text, optional</summary>
        public readonly string? MountUnavailable;
        /// <summary>18 `mounted` text, optional</summary>
        public readonly string? Mounted;
        /// <summary>19 `moved_from` uint, optional</summary>
        public readonly long? MovedFrom;
        /// <summary>20 `name` text</summary>
        public readonly string Name;
        /// <summary>21 `network` *network*</summary>
        public readonly Records.Network Network;
        /// <summary>22 `not_saved` uint</summary>
        public readonly long NotSaved;
        /// <summary>23 `not_saved_undone` uint</summary>
        public readonly long NotSavedUndone;
        /// <summary>24 `old` *old versions*</summary>
        public readonly Records.OldVersions Old;
        /// <summary>25 `pairing` *pairing*, optional</summary>
        public readonly Records.Pairing? Pairing;
        /// <summary>26 `peers` [text]</summary>
        public readonly IReadOnlyList<string> Peers;
        /// <summary>27 `pending_changes` bool</summary>
        public readonly bool PendingChanges;
        /// <summary>28 `progress` *progress*</summary>
        public readonly Records.Progress Progress;
        /// <summary>29 `read_markers` bool</summary>
        public readonly bool ReadMarkers;
        /// <summary>30 `removed` bool</summary>
        public readonly bool Removed;
        /// <summary>31 `retention` text</summary>
        public readonly string Retention;
        /// <summary>32 `router` *router*</summary>
        public readonly Records.Router Router;
        /// <summary>33 `spaces` [*space*]</summary>
        public readonly IReadOnlyList<Records.Space> Spaces;
        /// <summary>34 `uptime_s` uint</summary>
        public readonly long UptimeS;
        /// <summary>35 `more` bool</summary>
        public readonly bool More;
        /// <summary>36 `next` uint, optional</summary>
        public readonly long? Next;
        /// <summary>37 `redial` *redial*</summary>
        public readonly Records.Redial Redial;
        /// <summary>38 `always_on` [text]</summary>
        public readonly IReadOnlyList<string> AlwaysOn;

        public StatusReply(Records.Bluetooth bluetooth, long carryingCalls, Records.Conditions conditions, long conflicts, Records.Copies? copies, IReadOnlyList<Records.Device> devices, bool filesReady, string home, long? hosts, byte[]? identity, byte[]? identityId, Records.Inspection inspection, IReadOnlyList<string> leftBehind, string listen, string? mount, string? mountUnavailable, string? mounted, long? movedFrom, string name, Records.Network network, long notSaved, long notSavedUndone, Records.OldVersions old, Records.Pairing? pairing, IReadOnlyList<string> peers, bool pendingChanges, Records.Progress progress, bool readMarkers, bool removed, string retention, Records.Router router, IReadOnlyList<Records.Space> spaces, long uptimeS, bool more, long? next, Records.Redial redial, IReadOnlyList<string> alwaysOn) : base(Descs.Q_STATUS_REPLY)
        {
            Bluetooth = bluetooth;
            CarryingCalls = carryingCalls;
            Conditions = conditions;
            Conflicts = conflicts;
            Copies = copies;
            Devices = devices;
            FilesReady = filesReady;
            Home = home;
            Hosts = hosts;
            Identity = identity;
            IdentityId = identityId;
            Inspection = inspection;
            LeftBehind = leftBehind;
            Listen = listen;
            Mount = mount;
            MountUnavailable = mountUnavailable;
            Mounted = mounted;
            MovedFrom = movedFrom;
            Name = name;
            Network = network;
            NotSaved = notSaved;
            NotSavedUndone = notSavedUndone;
            Old = old;
            Pairing = pairing;
            Peers = peers;
            PendingChanges = pendingChanges;
            Progress = progress;
            ReadMarkers = readMarkers;
            Removed = removed;
            Retention = retention;
            Router = router;
            Spaces = spaces;
            UptimeS = uptimeS;
            More = more;
            Next = next;
            Redial = redial;
            AlwaysOn = alwaysOn;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Bluetooth);
            v[1] = Slot.Of(CarryingCalls);
            v[2] = Slot.Of(Conditions);
            v[3] = Slot.Of(Conflicts);
            v[4] = Slot.Of(Copies);
            v[5] = Slot.Of(Devices);
            v[6] = Slot.Of(FilesReady);
            v[7] = Slot.Of(Home);
            v[8] = Slot.Of(Hosts);
            v[9] = Slot.Of(Identity);
            v[10] = Slot.Of(IdentityId);
            v[11] = Slot.Of(Inspection);
            v[12] = Slot.Of(LeftBehind);
            v[13] = Slot.Of(Listen);
            v[14] = Slot.Of(Mount);
            v[15] = Slot.Of(MountUnavailable);
            v[16] = Slot.Of(Mounted);
            v[17] = Slot.Of(MovedFrom);
            v[18] = Slot.Of(Name);
            v[19] = Slot.Of(Network);
            v[20] = Slot.Of(NotSaved);
            v[21] = Slot.Of(NotSavedUndone);
            v[22] = Slot.Of(Old);
            v[23] = Slot.Of(Pairing);
            v[24] = Slot.Of(Peers);
            v[25] = Slot.Of(PendingChanges);
            v[26] = Slot.Of(Progress);
            v[27] = Slot.Of(ReadMarkers);
            v[28] = Slot.Of(Removed);
            v[29] = Slot.Of(Retention);
            v[30] = Slot.Of(Router);
            v[31] = Slot.Of(Spaces);
            v[32] = Slot.Of(UptimeS);
            v[33] = Slot.Of(More);
            v[34] = Slot.Of(Next);
            v[35] = Slot.Of(Redial);
            v[36] = Slot.Of(AlwaysOn);
        }
    }

    /// <summary>What `conditions` answers, from key 2.</summary>
    public sealed class ConditionsReply : WireRecord
    {
        /// <summary>2 `helps` bool</summary>
        public readonly bool Helps;
        /// <summary>3 `metered` bool</summary>
        public readonly bool Metered;
        /// <summary>4 `plugged_in` bool, optional</summary>
        public readonly bool? PluggedIn;

        public ConditionsReply(bool helps, bool metered, bool? pluggedIn) : base(Descs.Q_CONDITIONS_REPLY)
        {
            Helps = helps;
            Metered = metered;
            PluggedIn = pluggedIn;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Helps);
            v[1] = Slot.Of(Metered);
            v[2] = Slot.Of(PluggedIn);
        }
    }

    /// <summary>What `network-changed` answers, from key 2.</summary>
    public sealed class NetworkChangedReply : WireRecord
    {
        /// <summary>2 `checking` uint</summary>
        public readonly long Checking;

        public NetworkChangedReply(long checking) : base(Descs.Q_NETWORK_CHANGED_REPLY)
        {
            Checking = checking;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Checking);
        }
    }

    /// <summary>What `setup-begin` answers, from key 2.</summary>
    public sealed class SetupBeginReply : WireRecord
    {
        /// <summary>2 `ask` [uint]</summary>
        public readonly IReadOnlyList<long> Ask;
        /// <summary>3 `words` [text]</summary>
        public readonly IReadOnlyList<string> Words;

        public SetupBeginReply(IReadOnlyList<long> ask, IReadOnlyList<string> words) : base(Descs.Q_SETUP_BEGIN_REPLY)
        {
            Ask = ask;
            Words = words;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Ask);
            v[1] = Slot.Of(Words);
        }
    }

    /// <summary>What `setup-finish` answers, from key 2.</summary>
    public sealed class SetupFinishReply : WireRecord
    {
        /// <summary>2 `device` text</summary>
        public readonly string Device;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public SetupFinishReply(string device, string name) : base(Descs.Q_SETUP_FINISH_REPLY)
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

    /// <summary>What `me` answers, from key 2.</summary>
    public sealed class MeReply : WireRecord
    {
        /// <summary>2 `name` text</summary>
        public readonly string Name;
        /// <summary>3 `set` bool</summary>
        public readonly bool Set;

        public MeReply(string name, bool set) : base(Descs.Q_ME_REPLY)
        {
            Name = name;
            Set = set;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(Set);
        }
    }

    /// <summary>What `devices` answers, from key 2.</summary>
    public sealed class DevicesReply : WireRecord
    {
        /// <summary>2 `devices` [*device*]</summary>
        public readonly IReadOnlyList<Records.Device> Devices;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public DevicesReply(IReadOnlyList<Records.Device> devices, bool more, long? next) : base(Descs.Q_DEVICES_REPLY)
        {
            Devices = devices;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Devices);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `device-rename` answers, from key 2.</summary>
    public sealed class DeviceRenameReply : WireRecord
    {
        /// <summary>2 `key` bytes (8)</summary>
        public readonly byte[] Key;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public DeviceRenameReply(byte[] key, string name) : base(Descs.Q_DEVICE_RENAME_REPLY)
        {
            Key = key;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Key);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>What `remove-device` answers, from key 2.</summary>
    public sealed class RemoveDeviceReply : WireRecord
    {
        /// <summary>2 `dropped` uint</summary>
        public readonly long Dropped;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public RemoveDeviceReply(long dropped, string name) : base(Descs.Q_REMOVE_DEVICE_REPLY)
        {
            Dropped = dropped;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Dropped);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>What `pair-show` answers, from key 2.</summary>
    public sealed class PairShowReply : WireRecord
    {
        /// <summary>2 `addrs` [text]</summary>
        public readonly IReadOnlyList<string> Addrs;
        /// <summary>3 `code` text</summary>
        public readonly string Code;

        public PairShowReply(IReadOnlyList<string> addrs, string code) : base(Descs.Q_PAIR_SHOW_REPLY)
        {
            Addrs = addrs;
            Code = code;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addrs);
            v[1] = Slot.Of(Code);
        }
    }

    /// <summary>What `pair-status` answers, from key 2.</summary>
    public sealed class PairStatusReply : WireRecord
    {
        /// <summary>2 `admin` text, optional</summary>
        public readonly string? Admin;
        /// <summary>3 `code` text, optional</summary>
        public readonly string? Code;
        /// <summary>4 `error` text, optional</summary>
        public readonly string? Error;
        /// <summary>5 `files` bool, optional</summary>
        public readonly bool? Files;
        /// <summary>6 `state` text</summary>
        public readonly string State;
        /// <summary>7 `power` text, optional</summary>
        public readonly string? Power;

        public PairStatusReply(string? admin, string? code, string? error, bool? files, string state, string? power) : base(Descs.Q_PAIR_STATUS_REPLY)
        {
            Admin = admin;
            Code = code;
            Error = error;
            Files = files;
            State = state;
            Power = power;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Admin);
            v[1] = Slot.Of(Code);
            v[2] = Slot.Of(Error);
            v[3] = Slot.Of(Files);
            v[4] = Slot.Of(State);
            v[5] = Slot.Of(Power);
        }
    }

    /// <summary>What `pair-type` answers, from key 2.</summary>
    public sealed class PairTypeReply : WireRecord
    {
        /// <summary>2 `name` text</summary>
        public readonly string Name;

        public PairTypeReply(string name) : base(Descs.Q_PAIR_TYPE_REPLY)
        {
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
        }
    }

    /// <summary>What `contacts` answers, from key 2.</summary>
    public sealed class ContactsReply : WireRecord
    {
        /// <summary>2 `contacts` [*contact*]</summary>
        public readonly IReadOnlyList<Records.Contact> Contacts;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public ContactsReply(IReadOnlyList<Records.Contact> contacts, bool more, long? next) : base(Descs.Q_CONTACTS_REPLY)
        {
            Contacts = contacts;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Contacts);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `contact` answers, from key 2.</summary>
    public sealed class ContactReply : WireRecord
    {
        /// <summary>2 `category` text, optional</summary>
        public readonly string? Category;
        /// <summary>3 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>4 `own` bool, optional</summary>
        public readonly bool? Own;
        /// <summary>5 `picture` text, optional</summary>
        public readonly string? Picture;
        /// <summary>6 `reach` [*group shown*], optional</summary>
        public readonly IReadOnlyList<Records.GroupShown>? Reach;
        /// <summary>7 `suggested` text, optional</summary>
        public readonly string? Suggested;
        /// <summary>8 `named` text, optional</summary>
        public readonly string? Named;

        public ContactReply(string? category, string? name, bool? own, string? picture, IReadOnlyList<Records.GroupShown>? reach, string? suggested, string? named) : base(Descs.Q_CONTACT_REPLY)
        {
            Category = category;
            Name = name;
            Own = own;
            Picture = picture;
            Reach = reach;
            Suggested = suggested;
            Named = named;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Category);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(Own);
            v[3] = Slot.Of(Picture);
            v[4] = Slot.Of(Reach);
            v[5] = Slot.Of(Suggested);
            v[6] = Slot.Of(Named);
        }
    }

    /// <summary>What `contact-status` answers, from key 2.</summary>
    public sealed class ContactStatusReply : WireRecord
    {
        /// <summary>2 `devices` [*contact's device*]</summary>
        public readonly IReadOnlyList<Records.ContactsDevice> Devices;
        /// <summary>3 `direct_sessions` bool</summary>
        public readonly bool DirectSessions;
        /// <summary>4 `identity` bytes (8)</summary>
        public readonly byte[] Identity;
        /// <summary>5 `in_use_for_s` uint, optional</summary>
        public readonly long? InUseForS;
        /// <summary>6 `introductions` bool</summary>
        public readonly bool Introductions;
        /// <summary>7 `last_look` [*step*]</summary>
        public readonly IReadOnlyList<Records.Step> LastLook;
        /// <summary>8 `look_every_s` uint</summary>
        public readonly long LookEveryS;
        /// <summary>9 `looked_for` text</summary>
        public readonly string LookedFor;
        /// <summary>10 `looked_s_ago` uint, optional</summary>
        public readonly long? LookedSAgo;
        /// <summary>11 `looking` bool</summary>
        public readonly bool Looking;
        /// <summary>12 `looking_since` uint, optional</summary>
        public readonly long? LookingSince;
        /// <summary>13 `looks_without_session` uint</summary>
        public readonly long LooksWithoutSession;
        /// <summary>14 `name` text</summary>
        public readonly string Name;
        /// <summary>15 `nearby` *nearby*</summary>
        public readonly Records.Nearby Nearby;
        /// <summary>16 `nearby_tries` [*step*]</summary>
        public readonly IReadOnlyList<Records.Step> NearbyTries;
        /// <summary>17 `own` bool</summary>
        public readonly bool Own;
        /// <summary>18 `refused` bool</summary>
        public readonly bool Refused;
        /// <summary>19 `router` *router*</summary>
        public readonly Records.Router Router;
        /// <summary>20 `sessions` [*step*]</summary>
        public readonly IReadOnlyList<Records.Step> Sessions;
        /// <summary>21 `suggested` text, optional</summary>
        public readonly string? Suggested;
        /// <summary>22 `their_reach` [*reach seen*]</summary>
        public readonly IReadOnlyList<Records.ReachSeen> TheirReach;
        /// <summary>23 `trusted` bool</summary>
        public readonly bool Trusted;
        /// <summary>24 `your_reach` [*reach seen*]</summary>
        public readonly IReadOnlyList<Records.ReachSeen> YourReach;
        /// <summary>25 `more` bool</summary>
        public readonly bool More;
        /// <summary>26 `next` uint, optional</summary>
        public readonly long? Next;

        public ContactStatusReply(IReadOnlyList<Records.ContactsDevice> devices, bool directSessions, byte[] identity, long? inUseForS, bool introductions, IReadOnlyList<Records.Step> lastLook, long lookEveryS, string lookedFor, long? lookedSAgo, bool looking, long? lookingSince, long looksWithoutSession, string name, Records.Nearby nearby, IReadOnlyList<Records.Step> nearbyTries, bool own, bool refused, Records.Router router, IReadOnlyList<Records.Step> sessions, string? suggested, IReadOnlyList<Records.ReachSeen> theirReach, bool trusted, IReadOnlyList<Records.ReachSeen> yourReach, bool more, long? next) : base(Descs.Q_CONTACT_STATUS_REPLY)
        {
            Devices = devices;
            DirectSessions = directSessions;
            Identity = identity;
            InUseForS = inUseForS;
            Introductions = introductions;
            LastLook = lastLook;
            LookEveryS = lookEveryS;
            LookedFor = lookedFor;
            LookedSAgo = lookedSAgo;
            Looking = looking;
            LookingSince = lookingSince;
            LooksWithoutSession = looksWithoutSession;
            Name = name;
            Nearby = nearby;
            NearbyTries = nearbyTries;
            Own = own;
            Refused = refused;
            Router = router;
            Sessions = sessions;
            Suggested = suggested;
            TheirReach = theirReach;
            Trusted = trusted;
            YourReach = yourReach;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Devices);
            v[1] = Slot.Of(DirectSessions);
            v[2] = Slot.Of(Identity);
            v[3] = Slot.Of(InUseForS);
            v[4] = Slot.Of(Introductions);
            v[5] = Slot.Of(LastLook);
            v[6] = Slot.Of(LookEveryS);
            v[7] = Slot.Of(LookedFor);
            v[8] = Slot.Of(LookedSAgo);
            v[9] = Slot.Of(Looking);
            v[10] = Slot.Of(LookingSince);
            v[11] = Slot.Of(LooksWithoutSession);
            v[12] = Slot.Of(Name);
            v[13] = Slot.Of(Nearby);
            v[14] = Slot.Of(NearbyTries);
            v[15] = Slot.Of(Own);
            v[16] = Slot.Of(Refused);
            v[17] = Slot.Of(Router);
            v[18] = Slot.Of(Sessions);
            v[19] = Slot.Of(Suggested);
            v[20] = Slot.Of(TheirReach);
            v[21] = Slot.Of(Trusted);
            v[22] = Slot.Of(YourReach);
            v[23] = Slot.Of(More);
            v[24] = Slot.Of(Next);
        }
    }

    /// <summary>What `conversations` answers, from key 2.</summary>
    public sealed class ConversationsReply : WireRecord
    {
        /// <summary>2 `conversations` [*conversation*]</summary>
        public readonly IReadOnlyList<Records.Conversation> Conversations;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public ConversationsReply(IReadOnlyList<Records.Conversation> conversations, bool more, long? next) : base(Descs.Q_CONVERSATIONS_REPLY)
        {
            Conversations = conversations;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Conversations);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `messages` answers, from key 2.</summary>
    public sealed class MessagesReply : WireRecord
    {
        /// <summary>2 `group` bytes (32), optional</summary>
        public readonly byte[]? Group;
        /// <summary>3 `messages` [*message*]</summary>
        public readonly IReadOnlyList<Records.Message> Messages;
        /// <summary>4 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>5 `more` bool</summary>
        public readonly bool More;
        /// <summary>6 `next` bytes (16), optional</summary>
        public readonly byte[]? Next;

        public MessagesReply(byte[]? group, IReadOnlyList<Records.Message> messages, string? name, bool more, byte[]? next) : base(Descs.Q_MESSAGES_REPLY)
        {
            Group = group;
            Messages = messages;
            Name = name;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Messages);
            v[2] = Slot.Of(Name);
            v[3] = Slot.Of(More);
            v[4] = Slot.Of(Next);
        }
    }

    /// <summary>What `say` answers, from key 2.</summary>
    public sealed class SayReply : WireRecord
    {
        /// <summary>2 `reachable` bool, optional</summary>
        public readonly bool? Reachable;

        public SayReply(bool? reachable) : base(Descs.Q_SAY_REPLY)
        {
            Reachable = reachable;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Reachable);
        }
    }

    /// <summary>What `save-attachment` answers, from key 2.</summary>
    public sealed class SaveAttachmentReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;
        /// <summary>3 `size` uint</summary>
        public readonly long Size;

        public SaveAttachmentReply(string path, long size) : base(Descs.Q_SAVE_ATTACHMENT_REPLY)
        {
            Path = path;
            Size = size;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(Size);
        }
    }

    /// <summary>What `mark-read` answers, from key 2.</summary>
    public sealed class MarkReadReply : WireRecord
    {
        /// <summary>2 `kept` bool</summary>
        public readonly bool Kept;
        /// <summary>3 `marked` bool</summary>
        public readonly bool Marked;
        /// <summary>4 `why` text, optional</summary>
        public readonly string? Why;

        public MarkReadReply(bool kept, bool marked, string? why) : base(Descs.Q_MARK_READ_REPLY)
        {
            Kept = kept;
            Marked = marked;
            Why = why;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Kept);
            v[1] = Slot.Of(Marked);
            v[2] = Slot.Of(Why);
        }
    }

    /// <summary>What `read-markers` answers, from key 2.</summary>
    public sealed class ReadMarkersReply : WireRecord
    {
        /// <summary>2 `on` bool</summary>
        public readonly bool On;

        public ReadMarkersReply(bool on) : base(Descs.Q_READ_MARKERS_REPLY)
        {
            On = on;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(On);
        }
    }

    /// <summary>What `invite` answers, from key 2.</summary>
    public sealed class InviteReply : WireRecord
    {
        /// <summary>2 `code` text</summary>
        public readonly string Code;

        public InviteReply(string code) : base(Descs.Q_INVITE_REPLY)
        {
            Code = code;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Code);
        }
    }

    /// <summary>What `accept` answers, from key 2.</summary>
    public sealed class AcceptReply : WireRecord
    {
        /// <summary>2 `name` text</summary>
        public readonly string Name;
        /// <summary>3 `recovery_of` bytes (32), optional</summary>
        public readonly byte[]? RecoveryOf;

        public AcceptReply(string name, byte[]? recoveryOf) : base(Descs.Q_ACCEPT_REPLY)
        {
            Name = name;
            RecoveryOf = recoveryOf;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(RecoveryOf);
        }
    }

    /// <summary>What `invitations` answers, from key 2.</summary>
    public sealed class InvitationsReply : WireRecord
    {
        /// <summary>2 `invitations` [*invitation*]</summary>
        public readonly IReadOnlyList<Records.Invitation> Invitations;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public InvitationsReply(IReadOnlyList<Records.Invitation> invitations, bool more, long? next) : base(Descs.Q_INVITATIONS_REPLY)
        {
            Invitations = invitations;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Invitations);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `introductions` answers, from key 2.</summary>
    public sealed class IntroductionsReply : WireRecord
    {
        /// <summary>2 `introductions` [*introduction*]</summary>
        public readonly IReadOnlyList<Records.Introduction> Introductions;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public IntroductionsReply(IReadOnlyList<Records.Introduction> introductions, bool more, long? next) : base(Descs.Q_INTRODUCTIONS_REPLY)
        {
            Introductions = introductions;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Introductions);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `introduction-accept` answers, from key 2.</summary>
    public sealed class IntroductionAcceptReply : WireRecord
    {
        /// <summary>2 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>3 `recovery_of` bytes (32), optional</summary>
        public readonly byte[]? RecoveryOf;

        public IntroductionAcceptReply(string? name, byte[]? recoveryOf) : base(Descs.Q_INTRODUCTION_ACCEPT_REPLY)
        {
            Name = name;
            RecoveryOf = recoveryOf;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
            v[1] = Slot.Of(RecoveryOf);
        }
    }

    /// <summary>What `groups` answers, from key 2.</summary>
    public sealed class GroupsReply : WireRecord
    {
        /// <summary>2 `groups` [*group*]</summary>
        public readonly IReadOnlyList<Records.Group> Groups;
        /// <summary>3 `offers` [*offer*]</summary>
        public readonly IReadOnlyList<Records.Offer> Offers;
        /// <summary>4 `more` bool</summary>
        public readonly bool More;
        /// <summary>5 `next` uint, optional</summary>
        public readonly long? Next;
        /// <summary>6 `rejoin` [*rejoin*], optional</summary>
        public readonly IReadOnlyList<Records.Rejoin>? Rejoin;

        public GroupsReply(IReadOnlyList<Records.Group> groups, IReadOnlyList<Records.Offer> offers, bool more, long? next, IReadOnlyList<Records.Rejoin>? rejoin) : base(Descs.Q_GROUPS_REPLY)
        {
            Groups = groups;
            Offers = offers;
            More = more;
            Next = next;
            Rejoin = rejoin;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Groups);
            v[1] = Slot.Of(Offers);
            v[2] = Slot.Of(More);
            v[3] = Slot.Of(Next);
            v[4] = Slot.Of(Rejoin);
        }
    }

    /// <summary>What `group-create` answers, from key 2.</summary>
    public sealed class GroupCreateReply : WireRecord
    {
        /// <summary>2 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public GroupCreateReply(byte[] group, string name) : base(Descs.Q_GROUP_CREATE_REPLY)
        {
            Group = group;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>What `group-join` answers, from key 2.</summary>
    public sealed class GroupJoinReply : WireRecord
    {
        /// <summary>2 `group` bytes (32), optional</summary>
        public readonly byte[]? Group;
        /// <summary>3 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>4 `shared` bool, optional</summary>
        public readonly bool? Shared;
        /// <summary>5 `waiting` bool, optional</summary>
        public readonly bool? Waiting;

        public GroupJoinReply(byte[]? group, string? name, bool? shared, bool? waiting) : base(Descs.Q_GROUP_JOIN_REPLY)
        {
            Group = group;
            Name = name;
            Shared = shared;
            Waiting = waiting;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(Shared);
            v[3] = Slot.Of(Waiting);
        }
    }

    /// <summary>What `group-leave` answers, from key 2.</summary>
    public sealed class GroupLeaveReply : WireRecord
    {
        /// <summary>2 `admins` [text]</summary>
        public readonly IReadOnlyList<string> Admins;

        public GroupLeaveReply(IReadOnlyList<string> admins) : base(Descs.Q_GROUP_LEAVE_REPLY)
        {
            Admins = admins;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Admins);
        }
    }

    /// <summary>What `group-reach` answers, from key 2.</summary>
    public sealed class GroupReachReply : WireRecord
    {
        /// <summary>2 `shared` bool, optional</summary>
        public readonly bool? Shared;
        /// <summary>3 `waiting` bool, optional</summary>
        public readonly bool? Waiting;
        /// <summary>4 `taken_out` bool, optional</summary>
        public readonly bool? TakenOut;

        public GroupReachReply(bool? shared, bool? waiting, bool? takenOut) : base(Descs.Q_GROUP_REACH_REPLY)
        {
            Shared = shared;
            Waiting = waiting;
            TakenOut = takenOut;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Shared);
            v[1] = Slot.Of(Waiting);
            v[2] = Slot.Of(TakenOut);
        }
    }

    /// <summary>What `group-remove` answers, from key 2.</summary>
    public sealed class GroupRemoveReply : WireRecord
    {
        /// <summary>2 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>3 `left_out` [bytes (32)]</summary>
        public readonly IReadOnlyList<byte[]> LeftOut;
        /// <summary>4 `was` bytes (32)</summary>
        public readonly byte[] Was;

        public GroupRemoveReply(byte[] group, IReadOnlyList<byte[]> leftOut, byte[] was) : base(Descs.Q_GROUP_REMOVE_REPLY)
        {
            Group = group;
            LeftOut = leftOut;
            Was = was;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(LeftOut);
            v[2] = Slot.Of(Was);
        }
    }

    /// <summary>What `group-members` answers, from key 2.</summary>
    public sealed class GroupMembersReply : WireRecord
    {
        /// <summary>2 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>3 `members` [*member*]</summary>
        public readonly IReadOnlyList<Records.Member> Members;
        /// <summary>4 `name` text</summary>
        public readonly string Name;
        /// <summary>5 `more` bool</summary>
        public readonly bool More;
        /// <summary>6 `next` uint, optional</summary>
        public readonly long? Next;

        public GroupMembersReply(byte[] group, IReadOnlyList<Records.Member> members, string name, bool more, long? next) : base(Descs.Q_GROUP_MEMBERS_REPLY)
        {
            Group = group;
            Members = members;
            Name = name;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Members);
            v[2] = Slot.Of(Name);
            v[3] = Slot.Of(More);
            v[4] = Slot.Of(Next);
        }
    }

    /// <summary>What `group-connect` answers, from key 2.</summary>
    public sealed class GroupConnectReply : WireRecord
    {
        /// <summary>2 `asked` bool, optional</summary>
        public readonly bool? Asked;

        public GroupConnectReply(bool? asked) : base(Descs.Q_GROUP_CONNECT_REPLY)
        {
            Asked = asked;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Asked);
        }
    }

    /// <summary>What `group-role` answers, from key 2.</summary>
    public sealed class GroupRoleReply : WireRecord
    {
        /// <summary>2 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>3 `was` bytes (32), optional</summary>
        public readonly byte[]? Was;

        public GroupRoleReply(byte[] group, byte[]? was) : base(Descs.Q_GROUP_ROLE_REPLY)
        {
            Group = group;
            Was = was;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Was);
        }
    }

    /// <summary>What `group-post-again` answers, from key 2.</summary>
    public sealed class GroupPostAgainReply : WireRecord
    {
        /// <summary>2 `posted` uint</summary>
        public readonly long Posted;

        public GroupPostAgainReply(long posted) : base(Descs.Q_GROUP_POST_AGAIN_REPLY)
        {
            Posted = posted;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Posted);
        }
    }

    /// <summary>What `group-confirm-move` answers, from key 2.</summary>
    public sealed class GroupConfirmMoveReply : WireRecord
    {
        /// <summary>2 `kept` uint</summary>
        public readonly long Kept;

        public GroupConfirmMoveReply(long kept) : base(Descs.Q_GROUP_CONFIRM_MOVE_REPLY)
        {
            Kept = kept;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Kept);
        }
    }

    /// <summary>What `group-leaving` answers, from key 2.</summary>
    public sealed class GroupLeavingReply : WireRecord
    {
        /// <summary>2 `admins` [text]</summary>
        public readonly IReadOnlyList<string> Admins;
        /// <summary>3 `choose_admin` bool</summary>
        public readonly bool ChooseAdmin;
        /// <summary>4 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>5 `name` text</summary>
        public readonly string Name;
        /// <summary>6 `relayed_for` [*relayed for*]</summary>
        public readonly IReadOnlyList<Records.RelayedFor> RelayedFor;

        public GroupLeavingReply(IReadOnlyList<string> admins, bool chooseAdmin, byte[] group, string name, IReadOnlyList<Records.RelayedFor> relayedFor) : base(Descs.Q_GROUP_LEAVING_REPLY)
        {
            Admins = admins;
            ChooseAdmin = chooseAdmin;
            Group = group;
            Name = name;
            RelayedFor = relayedFor;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Admins);
            v[1] = Slot.Of(ChooseAdmin);
            v[2] = Slot.Of(Group);
            v[3] = Slot.Of(Name);
            v[4] = Slot.Of(RelayedFor);
        }
    }

    /// <summary>What `group-rejoin` answers, from key 2.</summary>
    public sealed class GroupRejoinReply : WireRecord
    {
        /// <summary>2 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public GroupRejoinReply(byte[] group, string name) : base(Descs.Q_GROUP_REJOIN_REPLY)
        {
            Group = group;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>What `call` answers, from key 2.</summary>
    public sealed class CallReply : WireRecord
    {
        /// <summary>2 `call` *call*, optional</summary>
        public readonly Records.Call? Call;
        /// <summary>3 `ended` *call ended*, optional</summary>
        public readonly Records.CallEnded? Ended;

        public CallReply(Records.Call? call, Records.CallEnded? ended) : base(Descs.Q_CALL_REPLY)
        {
            Call = call;
            Ended = ended;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Call);
            v[1] = Slot.Of(Ended);
        }
    }

    /// <summary>What `clip-copy` answers, from key 2.</summary>
    public sealed class ClipCopyReply : WireRecord
    {
        /// <summary>2 `devices` uint</summary>
        public readonly long Devices;

        public ClipCopyReply(long devices) : base(Descs.Q_CLIP_COPY_REPLY)
        {
            Devices = devices;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Devices);
        }
    }

    /// <summary>What `clip` answers, from key 2.</summary>
    public sealed class ClipReply : WireRecord
    {
        /// <summary>2 `from` text, optional</summary>
        public readonly string? From;
        /// <summary>3 `here` bool, optional</summary>
        public readonly bool? Here;
        /// <summary>4 `seconds` uint, optional</summary>
        public readonly long? Seconds;
        /// <summary>5 `text` text, optional</summary>
        public readonly string? Text;

        public ClipReply(string? from, bool? here, long? seconds, string? text) : base(Descs.Q_CLIP_REPLY)
        {
            From = from;
            Here = here;
            Seconds = seconds;
            Text = text;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(From);
            v[1] = Slot.Of(Here);
            v[2] = Slot.Of(Seconds);
            v[3] = Slot.Of(Text);
        }
    }

    /// <summary>What `files` answers, from key 2.</summary>
    public sealed class FilesReply : WireRecord
    {
        /// <summary>2 `files` [*file*]</summary>
        public readonly IReadOnlyList<Records.File> Files;
        /// <summary>3 `path` text</summary>
        public readonly string Path;
        /// <summary>4 `place` *place*</summary>
        public readonly Records.Place Place;
        /// <summary>5 `more` bool</summary>
        public readonly bool More;
        /// <summary>6 `next` uint, optional</summary>
        public readonly long? Next;

        public FilesReply(IReadOnlyList<Records.File> files, string path, Records.Place place, bool more, long? next) : base(Descs.Q_FILES_REPLY)
        {
            Files = files;
            Path = path;
            Place = place;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Files);
            v[1] = Slot.Of(Path);
            v[2] = Slot.Of(Place);
            v[3] = Slot.Of(More);
            v[4] = Slot.Of(Next);
        }
    }

    /// <summary>What `mkdir` answers, from key 2.</summary>
    public sealed class MkdirReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;

        public MkdirReply(string path) : base(Descs.Q_MKDIR_REPLY)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>What `move` answers, from key 2.</summary>
    public sealed class MoveReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;

        public MoveReply(string path) : base(Descs.Q_MOVE_REPLY)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>What `remove` answers, from key 2.</summary>
    public sealed class RemoveReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;

        public RemoveReply(string path) : base(Descs.Q_REMOVE_REPLY)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>What `copy` answers, from key 2.</summary>
    public sealed class CopyReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;

        public CopyReply(string path) : base(Descs.Q_COPY_REPLY)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>What `put` answers, from key 2.</summary>
    public sealed class PutReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;

        public PutReply(string path) : base(Descs.Q_PUT_REPLY)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>What `save` answers, from key 2.</summary>
    public sealed class SaveReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;
        /// <summary>3 `size` uint</summary>
        public readonly long Size;

        public SaveReply(string path, long size) : base(Descs.Q_SAVE_REPLY)
        {
            Path = path;
            Size = size;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(Size);
        }
    }

    /// <summary>What `write` answers, from key 2.</summary>
    public sealed class WriteReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;

        public WriteReply(string path) : base(Descs.Q_WRITE_REPLY)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>What `share` answers, from key 2.</summary>
    public sealed class ShareReply : WireRecord
    {
        /// <summary>2 `message` bool</summary>
        public readonly bool Message;
        /// <summary>3 `path` text</summary>
        public readonly string Path;

        public ShareReply(bool message, string path) : base(Descs.Q_SHARE_REPLY)
        {
            Message = message;
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Message);
            v[1] = Slot.Of(Path);
        }
    }

    /// <summary>What `mount` answers, from key 2.</summary>
    public sealed class MountReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;

        public MountReply(string path) : base(Descs.Q_MOUNT_REPLY)
        {
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
        }
    }

    /// <summary>What `flush` answers, from key 2.</summary>
    public sealed class FlushReply : WireRecord
    {
        /// <summary>2 `entries` uint</summary>
        public readonly long Entries;

        public FlushReply(long entries) : base(Descs.Q_FLUSH_REPLY)
        {
            Entries = entries;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Entries);
        }
    }

    /// <summary>What `conflicts` answers, from key 2.</summary>
    public sealed class ConflictsReply : WireRecord
    {
        /// <summary>2 `conflicts` [*conflict*]</summary>
        public readonly IReadOnlyList<Records.Conflict> Conflicts;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public ConflictsReply(IReadOnlyList<Records.Conflict> conflicts, bool more, long? next) : base(Descs.Q_CONFLICTS_REPLY)
        {
            Conflicts = conflicts;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Conflicts);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `history` answers, from key 2.</summary>
    public sealed class HistoryReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;
        /// <summary>3 `versions` [*version*]</summary>
        public readonly IReadOnlyList<Records.Version> Versions;
        /// <summary>4 `more` bool</summary>
        public readonly bool More;
        /// <summary>5 `next` uint, optional</summary>
        public readonly long? Next;

        public HistoryReply(string path, IReadOnlyList<Records.Version> versions, bool more, long? next) : base(Descs.Q_HISTORY_REPLY)
        {
            Path = path;
            Versions = versions;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Path);
            v[1] = Slot.Of(Versions);
            v[2] = Slot.Of(More);
            v[3] = Slot.Of(Next);
        }
    }

    /// <summary>What `restore` answers, from key 2.</summary>
    public sealed class RestoreReply : WireRecord
    {
        /// <summary>2 `path` text</summary>
        public readonly string Path;
        /// <summary>3 `version` uint</summary>
        public readonly long Version;

        public RestoreReply(string path, long version) : base(Descs.Q_RESTORE_REPLY)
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

    /// <summary>What `pin` answers, from key 2.</summary>
    public sealed class PinReply : WireRecord
    {
        /// <summary>2 `on_demand` bool</summary>
        public readonly bool OnDemand;
        /// <summary>3 `path` text</summary>
        public readonly string Path;

        public PinReply(bool onDemand, string path) : base(Descs.Q_PIN_REPLY)
        {
            OnDemand = onDemand;
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(OnDemand);
            v[1] = Slot.Of(Path);
        }
    }

    /// <summary>What `unpin` answers, from key 2.</summary>
    public sealed class UnpinReply : WireRecord
    {
        /// <summary>2 `on_demand` bool</summary>
        public readonly bool OnDemand;
        /// <summary>3 `path` text</summary>
        public readonly string Path;

        public UnpinReply(bool onDemand, string path) : base(Descs.Q_UNPIN_REPLY)
        {
            OnDemand = onDemand;
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(OnDemand);
            v[1] = Slot.Of(Path);
        }
    }

    /// <summary>What `retention` answers, from key 2.</summary>
    public sealed class RetentionReply : WireRecord
    {
        /// <summary>2 `retention` text</summary>
        public readonly string Retention;

        public RetentionReply(string retention) : base(Descs.Q_RETENTION_REPLY)
        {
            Retention = retention;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Retention);
        }
    }

    /// <summary>What `keep-old` answers, from key 2.</summary>
    public sealed class KeepOldReply : WireRecord
    {
        /// <summary>2 `keep` text</summary>
        public readonly string Keep;

        public KeepOldReply(string keep) : base(Descs.Q_KEEP_OLD_REPLY)
        {
            Keep = keep;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Keep);
        }
    }

    /// <summary>What `free-space` answers, from key 2.</summary>
    public sealed class FreeSpaceReply : WireRecord
    {
        /// <summary>2 `bytes` uint</summary>
        public readonly long Bytes;
        /// <summary>3 `deleted` bool, optional</summary>
        public readonly bool? Deleted;
        /// <summary>4 `left` uint, optional</summary>
        public readonly long? Left;
        /// <summary>5 `objects` uint</summary>
        public readonly long Objects;
        /// <summary>6 `only_here` *only here*, optional</summary>
        public readonly Records.OnlyHere? OnlyHere;
        /// <summary>7 `unchecked` bool, optional</summary>
        public readonly bool? Unchecked;
        /// <summary>8 `unsure` [text], optional</summary>
        public readonly IReadOnlyList<string>? Unsure;

        public FreeSpaceReply(long bytes, bool? deleted, long? left, long objects, Records.OnlyHere? onlyHere, bool? @unchecked, IReadOnlyList<string>? unsure) : base(Descs.Q_FREE_SPACE_REPLY)
        {
            Bytes = bytes;
            Deleted = deleted;
            Left = left;
            Objects = objects;
            OnlyHere = onlyHere;
            Unchecked = @unchecked;
            Unsure = unsure;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Bytes);
            v[1] = Slot.Of(Deleted);
            v[2] = Slot.Of(Left);
            v[3] = Slot.Of(Objects);
            v[4] = Slot.Of(OnlyHere);
            v[5] = Slot.Of(Unchecked);
            v[6] = Slot.Of(Unsure);
        }
    }

    /// <summary>What `space-usage` answers, from key 2.</summary>
    public sealed class SpaceUsageReply : WireRecord
    {
        /// <summary>2 `spaces` [*space usage*]</summary>
        public readonly IReadOnlyList<Records.SpaceUsage> Spaces;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public SpaceUsageReply(IReadOnlyList<Records.SpaceUsage> spaces, bool more, long? next) : base(Descs.Q_SPACE_USAGE_REPLY)
        {
            Spaces = spaces;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Spaces);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `history-empty` answers, from key 2.</summary>
    public sealed class HistoryEmptyReply : WireRecord
    {
        /// <summary>2 `bytes` uint</summary>
        public readonly long Bytes;
        /// <summary>3 `left` uint</summary>
        public readonly long Left;
        /// <summary>4 `objects` uint</summary>
        public readonly long Objects;

        public HistoryEmptyReply(long bytes, long left, long objects) : base(Descs.Q_HISTORY_EMPTY_REPLY)
        {
            Bytes = bytes;
            Left = left;
            Objects = objects;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Bytes);
            v[1] = Slot.Of(Left);
            v[2] = Slot.Of(Objects);
        }
    }

    /// <summary>What `guardians` answers, from key 2.</summary>
    public sealed class GuardiansReply : WireRecord
    {
        /// <summary>2 `asked` [text]</summary>
        public readonly IReadOnlyList<string> Asked;
        /// <summary>3 `changes` [*guardian change*]</summary>
        public readonly IReadOnlyList<Records.GuardianChange> Changes;
        /// <summary>4 `copy_full` [text]</summary>
        public readonly IReadOnlyList<string> CopyFull;
        /// <summary>5 `data` bool</summary>
        public readonly bool Data;
        /// <summary>6 `delay` uint</summary>
        public readonly long Delay;
        /// <summary>7 `delay_text` text</summary>
        public readonly string DelayText;
        /// <summary>8 `frozen` bool</summary>
        public readonly bool Frozen;
        /// <summary>9 `guardians` uint</summary>
        public readonly long Guardians;
        /// <summary>10 `names` [text]</summary>
        public readonly IReadOnlyList<string> Names;
        /// <summary>11 `ready` [text]</summary>
        public readonly IReadOnlyList<string> Ready;
        /// <summary>12 `recoveries` [*recovery*]</summary>
        public readonly IReadOnlyList<Records.Recovery> Recoveries;
        /// <summary>13 `threshold` uint</summary>
        public readonly long Threshold;

        public GuardiansReply(IReadOnlyList<string> asked, IReadOnlyList<Records.GuardianChange> changes, IReadOnlyList<string> copyFull, bool data, long delay, string delayText, bool frozen, long guardians, IReadOnlyList<string> names, IReadOnlyList<string> ready, IReadOnlyList<Records.Recovery> recoveries, long threshold) : base(Descs.Q_GUARDIANS_REPLY)
        {
            Asked = asked;
            Changes = changes;
            CopyFull = copyFull;
            Data = data;
            Delay = delay;
            DelayText = delayText;
            Frozen = frozen;
            Guardians = guardians;
            Names = names;
            Ready = ready;
            Recoveries = recoveries;
            Threshold = threshold;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Asked);
            v[1] = Slot.Of(Changes);
            v[2] = Slot.Of(CopyFull);
            v[3] = Slot.Of(Data);
            v[4] = Slot.Of(Delay);
            v[5] = Slot.Of(DelayText);
            v[6] = Slot.Of(Frozen);
            v[7] = Slot.Of(Guardians);
            v[8] = Slot.Of(Names);
            v[9] = Slot.Of(Ready);
            v[10] = Slot.Of(Recoveries);
            v[11] = Slot.Of(Threshold);
        }
    }

    /// <summary>What `guardians-set` answers, from key 2.</summary>
    public sealed class GuardiansSetReply : WireRecord
    {
        /// <summary>2 `delay` uint</summary>
        public readonly long Delay;
        /// <summary>3 `delay_text` text</summary>
        public readonly string DelayText;
        /// <summary>4 `names` [text]</summary>
        public readonly IReadOnlyList<string> Names;
        /// <summary>5 `pending` bool</summary>
        public readonly bool Pending;
        /// <summary>6 `threshold` uint</summary>
        public readonly long Threshold;

        public GuardiansSetReply(long delay, string delayText, IReadOnlyList<string> names, bool pending, long threshold) : base(Descs.Q_GUARDIANS_SET_REPLY)
        {
            Delay = delay;
            DelayText = delayText;
            Names = names;
            Pending = pending;
            Threshold = threshold;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Delay);
            v[1] = Slot.Of(DelayText);
            v[2] = Slot.Of(Names);
            v[3] = Slot.Of(Pending);
            v[4] = Slot.Of(Threshold);
        }
    }

    /// <summary>What `guardians-ask` answers, from key 2.</summary>
    public sealed class GuardiansAskReply : WireRecord
    {
        /// <summary>2 `name` text</summary>
        public readonly string Name;

        public GuardiansAskReply(string name) : base(Descs.Q_GUARDIANS_ASK_REPLY)
        {
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Name);
        }
    }

    /// <summary>What `guarding` answers, from key 2.</summary>
    public sealed class GuardingReply : WireRecord
    {
        /// <summary>2 `accepted` [text]</summary>
        public readonly IReadOnlyList<string> Accepted;
        /// <summary>3 `asked` [text]</summary>
        public readonly IReadOnlyList<string> Asked;
        /// <summary>4 `guarding` [*guarded*]</summary>
        public readonly IReadOnlyList<Records.Guarded> Guarding;
        /// <summary>5 `named_in_change` [text]</summary>
        public readonly IReadOnlyList<string> NamedInChange;
        /// <summary>6 `now_ms` uint</summary>
        public readonly long NowMs;
        /// <summary>7 `no_longer_needed` [*no longer needed*]</summary>
        public readonly IReadOnlyList<Records.NoLongerNeeded> NoLongerNeeded;

        public GuardingReply(IReadOnlyList<string> accepted, IReadOnlyList<string> asked, IReadOnlyList<Records.Guarded> guarding, IReadOnlyList<string> namedInChange, long nowMs, IReadOnlyList<Records.NoLongerNeeded> noLongerNeeded) : base(Descs.Q_GUARDING_REPLY)
        {
            Accepted = accepted;
            Asked = asked;
            Guarding = guarding;
            NamedInChange = namedInChange;
            NowMs = nowMs;
            NoLongerNeeded = noLongerNeeded;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Accepted);
            v[1] = Slot.Of(Asked);
            v[2] = Slot.Of(Guarding);
            v[3] = Slot.Of(NamedInChange);
            v[4] = Slot.Of(NowMs);
            v[5] = Slot.Of(NoLongerNeeded);
        }
    }

    /// <summary>What `guarding-invite` answers, from key 2.</summary>
    public sealed class GuardingInviteReply : WireRecord
    {
        /// <summary>2 `code` text</summary>
        public readonly string Code;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public GuardingInviteReply(string code, string name) : base(Descs.Q_GUARDING_INVITE_REPLY)
        {
            Code = code;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Code);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>What `guarding-accept` answers, from key 2.</summary>
    public sealed class GuardingAcceptReply : WireRecord
    {
        /// <summary>2 `already` bool</summary>
        public readonly bool Already;
        /// <summary>3 `name` text</summary>
        public readonly string Name;
        /// <summary>4 `persona` bytes (32)</summary>
        public readonly byte[] Persona;

        public GuardingAcceptReply(bool already, string name, byte[] persona) : base(Descs.Q_GUARDING_ACCEPT_REPLY)
        {
            Already = already;
            Name = name;
            Persona = persona;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Already);
            v[1] = Slot.Of(Name);
            v[2] = Slot.Of(Persona);
        }
    }

    /// <summary>What `guarding-confirm-change` answers, from key 2.</summary>
    public sealed class GuardingConfirmChangeReply : WireRecord
    {
        /// <summary>2 `accepted` [text]</summary>
        public readonly IReadOnlyList<string> Accepted;
        /// <summary>3 `asked` [text]</summary>
        public readonly IReadOnlyList<string> Asked;
        /// <summary>4 `guarding` [*guarded*]</summary>
        public readonly IReadOnlyList<Records.Guarded> Guarding;
        /// <summary>5 `named_in_change` [text]</summary>
        public readonly IReadOnlyList<string> NamedInChange;
        /// <summary>6 `now_ms` uint</summary>
        public readonly long NowMs;
        /// <summary>7 `no_longer_needed` [*no longer needed*]</summary>
        public readonly IReadOnlyList<Records.NoLongerNeeded> NoLongerNeeded;

        public GuardingConfirmChangeReply(IReadOnlyList<string> accepted, IReadOnlyList<string> asked, IReadOnlyList<Records.Guarded> guarding, IReadOnlyList<string> namedInChange, long nowMs, IReadOnlyList<Records.NoLongerNeeded> noLongerNeeded) : base(Descs.Q_GUARDING_CONFIRM_CHANGE_REPLY)
        {
            Accepted = accepted;
            Asked = asked;
            Guarding = guarding;
            NamedInChange = namedInChange;
            NowMs = nowMs;
            NoLongerNeeded = noLongerNeeded;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Accepted);
            v[1] = Slot.Of(Asked);
            v[2] = Slot.Of(Guarding);
            v[3] = Slot.Of(NamedInChange);
            v[4] = Slot.Of(NowMs);
            v[5] = Slot.Of(NoLongerNeeded);
        }
    }

    /// <summary>What `guarding-never` answers, from key 2.</summary>
    public sealed class GuardingNeverReply : WireRecord
    {
        /// <summary>2 `accepted` [text]</summary>
        public readonly IReadOnlyList<string> Accepted;
        /// <summary>3 `asked` [text]</summary>
        public readonly IReadOnlyList<string> Asked;
        /// <summary>4 `guarding` [*guarded*]</summary>
        public readonly IReadOnlyList<Records.Guarded> Guarding;
        /// <summary>5 `named_in_change` [text]</summary>
        public readonly IReadOnlyList<string> NamedInChange;
        /// <summary>6 `now_ms` uint</summary>
        public readonly long NowMs;
        /// <summary>7 `no_longer_needed` [*no longer needed*]</summary>
        public readonly IReadOnlyList<Records.NoLongerNeeded> NoLongerNeeded;

        public GuardingNeverReply(IReadOnlyList<string> accepted, IReadOnlyList<string> asked, IReadOnlyList<Records.Guarded> guarding, IReadOnlyList<string> namedInChange, long nowMs, IReadOnlyList<Records.NoLongerNeeded> noLongerNeeded) : base(Descs.Q_GUARDING_NEVER_REPLY)
        {
            Accepted = accepted;
            Asked = asked;
            Guarding = guarding;
            NamedInChange = namedInChange;
            NowMs = nowMs;
            NoLongerNeeded = noLongerNeeded;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Accepted);
            v[1] = Slot.Of(Asked);
            v[2] = Slot.Of(Guarding);
            v[3] = Slot.Of(NamedInChange);
            v[4] = Slot.Of(NowMs);
            v[5] = Slot.Of(NoLongerNeeded);
        }
    }

    /// <summary>What `guarding-caution` answers, from key 2.</summary>
    public sealed class GuardingCautionReply : WireRecord
    {
        /// <summary>2 `caution` text</summary>
        public readonly string Caution;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public GuardingCautionReply(string caution, string name) : base(Descs.Q_GUARDING_CAUTION_REPLY)
        {
            Caution = caution;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Caution);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>What `guarding-endorse` answers, from key 2.</summary>
    public sealed class GuardingEndorseReply : WireRecord
    {
        /// <summary>2 `accepted` [text]</summary>
        public readonly IReadOnlyList<string> Accepted;
        /// <summary>3 `asked` [text]</summary>
        public readonly IReadOnlyList<string> Asked;
        /// <summary>4 `guarding` [*guarded*]</summary>
        public readonly IReadOnlyList<Records.Guarded> Guarding;
        /// <summary>5 `named_in_change` [text]</summary>
        public readonly IReadOnlyList<string> NamedInChange;
        /// <summary>6 `now_ms` uint</summary>
        public readonly long NowMs;
        /// <summary>7 `no_longer_needed` [*no longer needed*]</summary>
        public readonly IReadOnlyList<Records.NoLongerNeeded> NoLongerNeeded;

        public GuardingEndorseReply(IReadOnlyList<string> accepted, IReadOnlyList<string> asked, IReadOnlyList<Records.Guarded> guarding, IReadOnlyList<string> namedInChange, long nowMs, IReadOnlyList<Records.NoLongerNeeded> noLongerNeeded) : base(Descs.Q_GUARDING_ENDORSE_REPLY)
        {
            Accepted = accepted;
            Asked = asked;
            Guarding = guarding;
            NamedInChange = namedInChange;
            NowMs = nowMs;
            NoLongerNeeded = noLongerNeeded;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Accepted);
            v[1] = Slot.Of(Asked);
            v[2] = Slot.Of(Guarding);
            v[3] = Slot.Of(NamedInChange);
            v[4] = Slot.Of(NowMs);
            v[5] = Slot.Of(NoLongerNeeded);
        }
    }

    /// <summary>What `guarding-confirm` answers, from key 2.</summary>
    public sealed class GuardingConfirmReply : WireRecord
    {
        /// <summary>2 `accepted` [text]</summary>
        public readonly IReadOnlyList<string> Accepted;
        /// <summary>3 `asked` [text]</summary>
        public readonly IReadOnlyList<string> Asked;
        /// <summary>4 `guarding` [*guarded*]</summary>
        public readonly IReadOnlyList<Records.Guarded> Guarding;
        /// <summary>5 `named_in_change` [text]</summary>
        public readonly IReadOnlyList<string> NamedInChange;
        /// <summary>6 `now_ms` uint</summary>
        public readonly long NowMs;
        /// <summary>7 `no_longer_needed` [*no longer needed*]</summary>
        public readonly IReadOnlyList<Records.NoLongerNeeded> NoLongerNeeded;

        public GuardingConfirmReply(IReadOnlyList<string> accepted, IReadOnlyList<string> asked, IReadOnlyList<Records.Guarded> guarding, IReadOnlyList<string> namedInChange, long nowMs, IReadOnlyList<Records.NoLongerNeeded> noLongerNeeded) : base(Descs.Q_GUARDING_CONFIRM_REPLY)
        {
            Accepted = accepted;
            Asked = asked;
            Guarding = guarding;
            NamedInChange = namedInChange;
            NowMs = nowMs;
            NoLongerNeeded = noLongerNeeded;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Accepted);
            v[1] = Slot.Of(Asked);
            v[2] = Slot.Of(Guarding);
            v[3] = Slot.Of(NamedInChange);
            v[4] = Slot.Of(NowMs);
            v[5] = Slot.Of(NoLongerNeeded);
        }
    }

    /// <summary>What `recover` answers, from key 2.</summary>
    public sealed class RecoverReply : WireRecord
    {
        // 15 `successions` [*succession*]: no longer used, never sent, passed over when read
        /// <summary>2 `asked` bool, optional</summary>
        public readonly bool? Asked;
        /// <summary>3 `confirmed` uint, optional</summary>
        public readonly long? Confirmed;
        /// <summary>4 `endorsed` uint, optional</summary>
        public readonly long? Endorsed;
        /// <summary>5 `fingerprint` text, optional</summary>
        public readonly string? Fingerprint;
        /// <summary>6 `guardians` uint, optional</summary>
        public readonly long? Guardians;
        /// <summary>7 `held` uint, optional</summary>
        public readonly long? Held;
        /// <summary>8 `helper` bool, optional</summary>
        public readonly bool? Helper;
        /// <summary>9 `identity` bytes (32), optional</summary>
        public readonly byte[]? Identity;
        /// <summary>10 `in_effect` bool, optional</summary>
        public readonly bool? InEffect;
        /// <summary>11 `lost_at` uint, optional</summary>
        public readonly long? LostAt;
        /// <summary>12 `lost_devices` [*lost device*], optional</summary>
        public readonly IReadOnlyList<Records.LostDevice>? LostDevices;
        /// <summary>13 `pair_again` [*pair again*], optional</summary>
        public readonly IReadOnlyList<Records.PairAgain>? PairAgain;
        /// <summary>14 `proposed` uint, optional</summary>
        public readonly long? Proposed;
        /// <summary>16 `threshold` uint, optional</summary>
        public readonly long? Threshold;
        /// <summary>17 `under_way` bool</summary>
        public readonly bool UnderWay;
        /// <summary>18 `finished` bool, optional</summary>
        public readonly bool? Finished;
        /// <summary>19 `words` text, optional</summary>
        public readonly string? Words;
        /// <summary>20 `kept_changes` [*kept change*], optional</summary>
        public readonly IReadOnlyList<Records.KeptChange>? KeptChanges;
        /// <summary>21 `not_heard` [text], optional</summary>
        public readonly IReadOnlyList<string>? NotHeard;

        public RecoverReply(bool? asked, long? confirmed, long? endorsed, string? fingerprint, long? guardians, long? held, bool? helper, byte[]? identity, bool? inEffect, long? lostAt, IReadOnlyList<Records.LostDevice>? lostDevices, IReadOnlyList<Records.PairAgain>? pairAgain, long? proposed, long? threshold, bool underWay, bool? finished, string? words, IReadOnlyList<Records.KeptChange>? keptChanges, IReadOnlyList<string>? notHeard) : base(Descs.Q_RECOVER_REPLY)
        {
            Asked = asked;
            Confirmed = confirmed;
            Endorsed = endorsed;
            Fingerprint = fingerprint;
            Guardians = guardians;
            Held = held;
            Helper = helper;
            Identity = identity;
            InEffect = inEffect;
            LostAt = lostAt;
            LostDevices = lostDevices;
            PairAgain = pairAgain;
            Proposed = proposed;
            Threshold = threshold;
            UnderWay = underWay;
            Finished = finished;
            Words = words;
            KeptChanges = keptChanges;
            NotHeard = notHeard;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Asked);
            v[1] = Slot.Of(Confirmed);
            v[2] = Slot.Of(Endorsed);
            v[3] = Slot.Of(Fingerprint);
            v[4] = Slot.Of(Guardians);
            v[5] = Slot.Of(Held);
            v[6] = Slot.Of(Helper);
            v[7] = Slot.Of(Identity);
            v[8] = Slot.Of(InEffect);
            v[9] = Slot.Of(LostAt);
            v[10] = Slot.Of(LostDevices);
            v[11] = Slot.Of(PairAgain);
            v[12] = Slot.Of(Proposed);
            v[13] = Slot.Of(Threshold);
            v[14] = Slot.Of(UnderWay);
            v[15] = Slot.Of(Finished);
            v[16] = Slot.Of(Words);
            v[17] = Slot.Of(KeptChanges);
            v[18] = Slot.Of(NotHeard);
        }
    }

    /// <summary>What `recover-start` answers, from key 2.</summary>
    public sealed class RecoverStartReply : WireRecord
    {
        /// <summary>2 `fingerprint` text</summary>
        public readonly string Fingerprint;
        /// <summary>3 `identity` bytes (32), optional</summary>
        public readonly byte[]? Identity;

        public RecoverStartReply(string fingerprint, byte[]? identity) : base(Descs.Q_RECOVER_START_REPLY)
        {
            Fingerprint = fingerprint;
            Identity = identity;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Fingerprint);
            v[1] = Slot.Of(Identity);
        }
    }

    /// <summary>What `recover-invite` answers, from key 2.</summary>
    public sealed class RecoverInviteReply : WireRecord
    {
        /// <summary>2 `code` text</summary>
        public readonly string Code;
        /// <summary>3 `fingerprint` text</summary>
        public readonly string Fingerprint;

        public RecoverInviteReply(string code, string fingerprint) : base(Descs.Q_RECOVER_INVITE_REPLY)
        {
            Code = code;
            Fingerprint = fingerprint;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Code);
            v[1] = Slot.Of(Fingerprint);
        }
    }

    /// <summary>What `recover-lost-at` answers, from key 2.</summary>
    public sealed class RecoverLostAtReply : WireRecord
    {
        /// <summary>2 `lost_devices` [*lost device*]</summary>
        public readonly IReadOnlyList<Records.LostDevice> LostDevices;

        public RecoverLostAtReply(IReadOnlyList<Records.LostDevice> lostDevices) : base(Descs.Q_RECOVER_LOST_AT_REPLY)
        {
            LostDevices = lostDevices;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(LostDevices);
        }
    }

    /// <summary>What `recover-cancel` answers, from key 2.</summary>
    public sealed class RecoverCancelReply : WireRecord
    {
        /// <summary>2 `fingerprint` text, optional</summary>
        public readonly string? Fingerprint;

        public RecoverCancelReply(string? fingerprint) : base(Descs.Q_RECOVER_CANCEL_REPLY)
        {
            Fingerprint = fingerprint;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Fingerprint);
        }
    }

    /// <summary>What `recover-finish` answers, from key 2.</summary>
    public sealed class RecoverFinishReply : WireRecord
    {
        /// <summary>2 `account` bool</summary>
        public readonly bool Account;
        /// <summary>3 `lost_devices` [*lost device*]</summary>
        public readonly IReadOnlyList<Records.LostDevice> LostDevices;
        /// <summary>4 `pair_again` [*pair again*]</summary>
        public readonly IReadOnlyList<Records.PairAgain> PairAgain;
        /// <summary>5 `words` text</summary>
        public readonly string Words;
        /// <summary>6 `not_heard` [text], optional</summary>
        public readonly IReadOnlyList<string>? NotHeard;

        public RecoverFinishReply(bool account, IReadOnlyList<Records.LostDevice> lostDevices, IReadOnlyList<Records.PairAgain> pairAgain, string words, IReadOnlyList<string>? notHeard) : base(Descs.Q_RECOVER_FINISH_REPLY)
        {
            Account = account;
            LostDevices = lostDevices;
            PairAgain = pairAgain;
            Words = words;
            NotHeard = notHeard;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Account);
            v[1] = Slot.Of(LostDevices);
            v[2] = Slot.Of(PairAgain);
            v[3] = Slot.Of(Words);
            v[4] = Slot.Of(NotHeard);
        }
    }

    /// <summary>What `keep-work` answers, from key 2.</summary>
    public sealed class KeepWorkReply : WireRecord
    {
        /// <summary>2 `kept` uint</summary>
        public readonly long Kept;
        /// <summary>3 `set_aside` [*set aside*]</summary>
        public readonly IReadOnlyList<Records.SetAside> SetAside;

        public KeepWorkReply(long kept, IReadOnlyList<Records.SetAside> setAside) : base(Descs.Q_KEEP_WORK_REPLY)
        {
            Kept = kept;
            SetAside = setAside;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Kept);
            v[1] = Slot.Of(SetAside);
        }
    }

    /// <summary>What `recovery-sheet` answers, from key 2.</summary>
    public sealed class RecoverySheetReply : WireRecord
    {
        /// <summary>2 `hosts` [*host*]</summary>
        public readonly IReadOnlyList<Records.Host> Hosts;

        public RecoverySheetReply(IReadOnlyList<Records.Host> hosts) : base(Descs.Q_RECOVERY_SHEET_REPLY)
        {
            Hosts = hosts;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Hosts);
        }
    }

    /// <summary>What `restore-from-host` answers, from key 2.</summary>
    public sealed class RestoreFromHostReply : WireRecord
    {
        /// <summary>2 `at` text</summary>
        public readonly string At;

        public RestoreFromHostReply(string at) : base(Descs.Q_RESTORE_FROM_HOST_REPLY)
        {
            At = at;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(At);
        }
    }

    /// <summary>What `recover-undo` answers, from key 2.</summary>
    public sealed class RecoverUndoReply : WireRecord
    {
        /// <summary>2 `group` bytes (32)</summary>
        public readonly byte[] Group;
        /// <summary>3 `kept_changes` [*kept change*]</summary>
        public readonly IReadOnlyList<Records.KeptChange> KeptChanges;

        public RecoverUndoReply(byte[] group, IReadOnlyList<Records.KeptChange> keptChanges) : base(Descs.Q_RECOVER_UNDO_REPLY)
        {
            Group = group;
            KeptChanges = keptChanges;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Group);
            v[1] = Slot.Of(KeptChanges);
        }
    }

    /// <summary>What `recover-kept-seen` answers, from key 2.</summary>
    public sealed class RecoverKeptSeenReply : WireRecord
    {
        /// <summary>2 `kept_changes` [*kept change*]</summary>
        public readonly IReadOnlyList<Records.KeptChange> KeptChanges;

        public RecoverKeptSeenReply(IReadOnlyList<Records.KeptChange> keptChanges) : base(Descs.Q_RECOVER_KEPT_SEEN_REPLY)
        {
            KeptChanges = keptChanges;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(KeptChanges);
        }
    }

    /// <summary>What `recover-stop-waiting` answers, from key 2.</summary>
    public sealed class RecoverStopWaitingReply : WireRecord
    {
        /// <summary>2 `not_heard` [text]</summary>
        public readonly IReadOnlyList<string> NotHeard;
        /// <summary>3 `stopped` [text]</summary>
        public readonly IReadOnlyList<string> Stopped;

        public RecoverStopWaitingReply(IReadOnlyList<string> notHeard, IReadOnlyList<string> stopped) : base(Descs.Q_RECOVER_STOP_WAITING_REPLY)
        {
            NotHeard = notHeard;
            Stopped = stopped;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(NotHeard);
            v[1] = Slot.Of(Stopped);
        }
    }

    /// <summary>What `router` answers, from key 2.</summary>
    public sealed class RouterReply : WireRecord
    {
        /// <summary>2 `error` text, optional</summary>
        public readonly string? Error;
        /// <summary>3 `everywhere` bool</summary>
        public readonly bool Everywhere;
        /// <summary>4 `external` text, optional</summary>
        public readonly string? External;
        /// <summary>5 `named` [text]</summary>
        public readonly IReadOnlyList<string> Named;
        /// <summary>6 `network` *network*</summary>
        public readonly Records.Network Network;
        /// <summary>7 `on` bool</summary>
        public readonly bool On;
        /// <summary>8 `protocol` text, optional</summary>
        public readonly string? Protocol;
        /// <summary>9 `seconds_left` uint, optional</summary>
        public readonly long? SecondsLeft;
        /// <summary>10 `this_device` bool</summary>
        public readonly bool ThisDevice;

        public RouterReply(string? error, bool everywhere, string? external, IReadOnlyList<string> named, Records.Network network, bool on, string? protocol, long? secondsLeft, bool thisDevice) : base(Descs.Q_ROUTER_REPLY)
        {
            Error = error;
            Everywhere = everywhere;
            External = external;
            Named = named;
            Network = network;
            On = on;
            Protocol = protocol;
            SecondsLeft = secondsLeft;
            ThisDevice = thisDevice;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Error);
            v[1] = Slot.Of(Everywhere);
            v[2] = Slot.Of(External);
            v[3] = Slot.Of(Named);
            v[4] = Slot.Of(Network);
            v[5] = Slot.Of(On);
            v[6] = Slot.Of(Protocol);
            v[7] = Slot.Of(SecondsLeft);
            v[8] = Slot.Of(ThisDevice);
        }
    }

    /// <summary>What `bluetooth` answers, from key 2.</summary>
    public sealed class BluetoothReply : WireRecord
    {
        /// <summary>2 `available` bool, optional</summary>
        public readonly bool? Available;
        /// <summary>3 `channels_in` uint</summary>
        public readonly long ChannelsIn;
        /// <summary>4 `error` text, optional</summary>
        public readonly string? Error;
        /// <summary>5 `mode` text</summary>
        public readonly string Mode;
        /// <summary>6 `on` bool</summary>
        public readonly bool On;
        /// <summary>7 `psm` uint, optional</summary>
        public readonly long? Psm;
        /// <summary>8 `radio` text, optional</summary>
        public readonly string? Radio;
        /// <summary>9 `recognized` uint</summary>
        public readonly long Recognized;
        /// <summary>10 `seen` uint</summary>
        public readonly long Seen;
        /// <summary>11 `why_not` text, optional</summary>
        public readonly string? WhyNot;
        /// <summary>12 `windows` uint</summary>
        public readonly long Windows;
        /// <summary>13 `too_old` bool, optional</summary>
        public readonly bool? TooOld;

        public BluetoothReply(bool? available, long channelsIn, string? error, string mode, bool on, long? psm, string? radio, long recognized, long seen, string? whyNot, long windows, bool? tooOld) : base(Descs.Q_BLUETOOTH_REPLY)
        {
            Available = available;
            ChannelsIn = channelsIn;
            Error = error;
            Mode = mode;
            On = on;
            Psm = psm;
            Radio = radio;
            Recognized = recognized;
            Seen = seen;
            WhyNot = whyNot;
            Windows = windows;
            TooOld = tooOld;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Available);
            v[1] = Slot.Of(ChannelsIn);
            v[2] = Slot.Of(Error);
            v[3] = Slot.Of(Mode);
            v[4] = Slot.Of(On);
            v[5] = Slot.Of(Psm);
            v[6] = Slot.Of(Radio);
            v[7] = Slot.Of(Recognized);
            v[8] = Slot.Of(Seen);
            v[9] = Slot.Of(WhyNot);
            v[10] = Slot.Of(Windows);
            v[11] = Slot.Of(TooOld);
        }
    }

    /// <summary>What `network` answers, from key 2.</summary>
    public sealed class NetworkReply : WireRecord
    {
        /// <summary>2 `answered` bool, optional</summary>
        public readonly bool? Answered;
        /// <summary>3 `ask` bool</summary>
        public readonly bool Ask;
        /// <summary>4 `known` bool</summary>
        public readonly bool Known;
        /// <summary>5 `mine` bool</summary>
        public readonly bool Mine;
        /// <summary>6 `name` text, optional</summary>
        public readonly string? Name;
        /// <summary>7 `router` text, optional</summary>
        public readonly string? Router;
        /// <summary>8 `routers` bool</summary>
        public readonly bool Routers;

        public NetworkReply(bool? answered, bool ask, bool known, bool mine, string? name, string? router, bool routers) : base(Descs.Q_NETWORK_REPLY)
        {
            Answered = answered;
            Ask = ask;
            Known = known;
            Mine = mine;
            Name = name;
            Router = router;
            Routers = routers;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Answered);
            v[1] = Slot.Of(Ask);
            v[2] = Slot.Of(Known);
            v[3] = Slot.Of(Mine);
            v[4] = Slot.Of(Name);
            v[5] = Slot.Of(Router);
            v[6] = Slot.Of(Routers);
        }
    }

    /// <summary>What `host` answers, from key 2.</summary>
    public sealed class HostReply : WireRecord
    {
        /// <summary>2 `hosts` [*host*]</summary>
        public readonly IReadOnlyList<Records.Host> Hosts;
        /// <summary>3 `warnings` [text]</summary>
        public readonly IReadOnlyList<string> Warnings;

        public HostReply(IReadOnlyList<Records.Host> hosts, IReadOnlyList<string> warnings) : base(Descs.Q_HOST_REPLY)
        {
            Hosts = hosts;
            Warnings = warnings;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Hosts);
            v[1] = Slot.Of(Warnings);
        }
    }

    /// <summary>What `host-off` answers, from key 2.</summary>
    public sealed class HostOffReply : WireRecord
    {
        /// <summary>2 `hosts` [*host*]</summary>
        public readonly IReadOnlyList<Records.Host> Hosts;

        public HostOffReply(IReadOnlyList<Records.Host> hosts) : base(Descs.Q_HOST_OFF_REPLY)
        {
            Hosts = hosts;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Hosts);
        }
    }

    /// <summary>What `peer-add` answers, from key 2.</summary>
    public sealed class PeerAddReply : WireRecord
    {
        /// <summary>2 `addr` text</summary>
        public readonly string Addr;

        public PeerAddReply(string addr) : base(Descs.Q_PEER_ADD_REPLY)
        {
            Addr = addr;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Addr);
        }
    }

    /// <summary>What `peer-list` answers, from key 2.</summary>
    public sealed class PeerListReply : WireRecord
    {
        /// <summary>2 `peers` [*peer*]</summary>
        public readonly IReadOnlyList<Records.Peer> Peers;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public PeerListReply(IReadOnlyList<Records.Peer> peers, bool more, long? next) : base(Descs.Q_PEER_LIST_REPLY)
        {
            Peers = peers;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Peers);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `host-offer` answers, from key 2.</summary>
    public sealed class HostOfferReply : WireRecord
    {
        /// <summary>2 `devices` [text]</summary>
        public readonly IReadOnlyList<string> Devices;
        /// <summary>3 `sees` text</summary>
        public readonly string Sees;
        /// <summary>4 `on` [*hostable*]</summary>
        public readonly IReadOnlyList<Records.Hostable> On;

        public HostOfferReply(IReadOnlyList<string> devices, string sees, IReadOnlyList<Records.Hostable> on) : base(Descs.Q_HOST_OFFER_REPLY)
        {
            Devices = devices;
            Sees = sees;
            On = on;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Devices);
            v[1] = Slot.Of(Sees);
            v[2] = Slot.Of(On);
        }
    }

    /// <summary>What `host-accept` answers, from key 2.</summary>
    public sealed class HostAcceptReply : WireRecord
    {
        /// <summary>2 `sees` text</summary>
        public readonly string Sees;

        public HostAcceptReply(string sees) : base(Descs.Q_HOST_ACCEPT_REPLY)
        {
            Sees = sees;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Sees);
        }
    }

    /// <summary>What `host-end` answers, from key 2.</summary>
    public sealed class HostEndReply : WireRecord
    {
        /// <summary>2 `ended` bool</summary>
        public readonly bool Ended;

        public HostEndReply(bool ended) : base(Descs.Q_HOST_END_REPLY)
        {
            Ended = ended;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Ended);
        }
    }

    /// <summary>What `hosting` answers, from key 2.</summary>
    public sealed class HostingReply : WireRecord
    {
        /// <summary>2 `can` [text]</summary>
        public readonly IReadOnlyList<string> Can;
        /// <summary>3 `hosting` [*hosting*]</summary>
        public readonly IReadOnlyList<Records.Hosting> Hosting;
        /// <summary>4 `why_not` text, optional</summary>
        public readonly string? WhyNot;
        /// <summary>5 `devices` [*hostable*]</summary>
        public readonly IReadOnlyList<Records.Hostable> Devices;

        public HostingReply(IReadOnlyList<string> can, IReadOnlyList<Records.Hosting> hosting, string? whyNot, IReadOnlyList<Records.Hostable> devices) : base(Descs.Q_HOSTING_REPLY)
        {
            Can = can;
            Hosting = hosting;
            WhyNot = whyNot;
            Devices = devices;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Can);
            v[1] = Slot.Of(Hosting);
            v[2] = Slot.Of(WhyNot);
            v[3] = Slot.Of(Devices);
        }
    }

    /// <summary>What `app-questions` answers, from key 2.</summary>
    public sealed class AppQuestionsReply : WireRecord
    {
        /// <summary>2 `questions` [*app question*]</summary>
        public readonly IReadOnlyList<Records.AppQuestion> Questions;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public AppQuestionsReply(IReadOnlyList<Records.AppQuestion> questions, bool more, long? next) : base(Descs.Q_APP_QUESTIONS_REPLY)
        {
            Questions = questions;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Questions);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `approvals` answers, from key 2.</summary>
    public sealed class ApprovalsReply : WireRecord
    {
        /// <summary>2 `approvals` [*approval*]</summary>
        public readonly IReadOnlyList<Records.Approval> Approvals;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public ApprovalsReply(IReadOnlyList<Records.Approval> approvals, bool more, long? next) : base(Descs.Q_APPROVALS_REPLY)
        {
            Approvals = approvals;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Approvals);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `app-offers` answers, from key 2.</summary>
    public sealed class AppOffersReply : WireRecord
    {
        /// <summary>2 `offers` [*app offer*]</summary>
        public readonly IReadOnlyList<Records.AppOffer> Offers;
        /// <summary>3 `more` bool</summary>
        public readonly bool More;
        /// <summary>4 `next` uint, optional</summary>
        public readonly long? Next;

        public AppOffersReply(IReadOnlyList<Records.AppOffer> offers, bool more, long? next) : base(Descs.Q_APP_OFFERS_REPLY)
        {
            Offers = offers;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Offers);
            v[1] = Slot.Of(More);
            v[2] = Slot.Of(Next);
        }
    }

    /// <summary>What `app-join` answers, from key 2.</summary>
    public sealed class AppJoinReply : WireRecord
    {
        /// <summary>2 `space` bytes (32)</summary>
        public readonly byte[] Space;
        /// <summary>3 `name` text</summary>
        public readonly string Name;

        public AppJoinReply(byte[] space, string name) : base(Descs.Q_APP_JOIN_REPLY)
        {
            Space = space;
            Name = name;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Space);
            v[1] = Slot.Of(Name);
        }
    }

    /// <summary>What `wake` answers, from key 2.</summary>
    public sealed class WakeReply : WireRecord
    {
        /// <summary>2 `checking` uint</summary>
        public readonly long Checking;

        public WakeReply(long checking) : base(Descs.Q_WAKE_REPLY)
        {
            Checking = checking;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Checking);
        }
    }

    /// <summary>What `deleted` answers, from key 2.</summary>
    public sealed class DeletedReply : WireRecord
    {
        /// <summary>2 `files` [*deleted file*]</summary>
        public readonly IReadOnlyList<Records.DeletedFile> Files;
        /// <summary>3 `path` text</summary>
        public readonly string Path;
        /// <summary>4 `more` bool</summary>
        public readonly bool More;
        /// <summary>5 `next` uint, optional</summary>
        public readonly long? Next;

        public DeletedReply(IReadOnlyList<Records.DeletedFile> files, string path, bool more, long? next) : base(Descs.Q_DELETED_REPLY)
        {
            Files = files;
            Path = path;
            More = more;
            Next = next;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Files);
            v[1] = Slot.Of(Path);
            v[2] = Slot.Of(More);
            v[3] = Slot.Of(Next);
        }
    }

    /// <summary>What `undelete` answers, from key 2.</summary>
    public sealed class UndeleteReply : WireRecord
    {
        /// <summary>2 `id` bytes (16)</summary>
        public readonly byte[] Id;
        /// <summary>3 `path` text</summary>
        public readonly string Path;

        public UndeleteReply(byte[] id, string path) : base(Descs.Q_UNDELETE_REPLY)
        {
            Id = id;
            Path = path;
        }

        internal override void WireValues(Slot[] v)
        {
            v[0] = Slot.Of(Id);
            v[1] = Slot.Of(Path);
        }
    }

    /// <summary>`call-media`'s frames, by what key 0 says.</summary>
    public static class CallMedia
    {
        /// <summary>`audio` (1)</summary>
        public sealed class Audio : WireRecord
        {
            /// <summary>1 `audio` bytes</summary>
            public readonly byte[] Audio_;
            /// <summary>3 `from` bytes (8), optional</summary>
            public readonly byte[]? From;

            public Audio(byte[] audio, byte[]? from) : base(Descs.F_AUDIO)
            {
                Audio_ = audio;
                From = from;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(Audio_);
                v[1] = Slot.Of(From);
            }
        }

        /// <summary>`frame` (2)</summary>
        public sealed class Frame : WireRecord
        {
            /// <summary>1 `frame` bytes</summary>
            public readonly byte[] Frame_;
            /// <summary>2 `format` bytes (32)</summary>
            public readonly byte[] Format;
            /// <summary>3 `from` bytes (8), optional</summary>
            public readonly byte[]? From;
            /// <summary>4 `size` uint, optional</summary>
            public readonly long? Size;

            public Frame(byte[] frame, byte[] format, byte[]? from, long? size) : base(Descs.F_FRAME)
            {
                Frame_ = frame;
                Format = format;
                From = from;
                Size = size;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(Frame_);
                v[1] = Slot.Of(Format);
                v[2] = Slot.Of(From);
                v[3] = Slot.Of(Size);
            }
        }

        /// <summary>`viewport` (3)</summary>
        public sealed class Viewport : WireRecord
        {
            /// <summary>1 `width` uint</summary>
            public readonly long Width;
            /// <summary>2 `height` uint</summary>
            public readonly long Height;
            /// <summary>3 `from` bytes (8), optional</summary>
            public readonly byte[]? From;

            public Viewport(long width, long height, byte[]? from) : base(Descs.F_VIEWPORT)
            {
                Width = width;
                Height = height;
                From = from;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(Width);
                v[1] = Slot.Of(Height);
                v[2] = Slot.Of(From);
            }
        }

        /// <summary>`level` (4)</summary>
        public sealed class Level : WireRecord
        {
            /// <summary>1 `level` uint</summary>
            public readonly long Level_;
            /// <summary>3 `from` bytes (8), optional</summary>
            public readonly byte[]? From;

            public Level(long level, byte[]? from) : base(Descs.F_LEVEL)
            {
                Level_ = level;
                From = from;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(Level_);
                v[1] = Slot.Of(From);
            }
        }

        /// <summary>`asked` (5)</summary>
        public sealed class Asked : WireRecord
        {
            /// <summary>1 `small` bool</summary>
            public readonly bool Small;
            /// <summary>2 `large` bool</summary>
            public readonly bool Large;

            public Asked(bool small, bool large) : base(Descs.F_ASKED)
            {
                Small = small;
                Large = large;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(Small);
                v[1] = Slot.Of(Large);
            }
        }

        /// <summary>`key` (6)</summary>
        public sealed class Key : WireRecord
        {
            /// <summary>3 `from` bytes (8), optional</summary>
            public readonly byte[]? From;
            /// <summary>4 `size` uint</summary>
            public readonly long Size;

            public Key(byte[]? from, long size) : base(Descs.F_KEY)
            {
                From = from;
                Size = size;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(From);
                v[1] = Slot.Of(Size);
            }
        }

        /// <summary>`camera` (7)</summary>
        public sealed class Camera : WireRecord
        {
            /// <summary>1 `camera` bool</summary>
            public readonly bool Camera_;

            public Camera(bool camera) : base(Descs.F_CAMERA)
            {
                Camera_ = camera;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(Camera_);
            }
        }

        /// <summary>Every kind, to read one by.</summary>
        internal static readonly MessageDesc[] Kinds = [Descs.F_AUDIO, Descs.F_FRAME, Descs.F_VIEWPORT, Descs.F_LEVEL, Descs.F_ASKED, Descs.F_KEY, Descs.F_CAMERA];
    }

    /// <summary>`watch`'s events, by what key 0 says.</summary>
    public static class Watch
    {
        /// <summary>`changed` (1)</summary>
        public sealed class Changed : WireRecord
        {
            /// <summary>1 `seq` uint</summary>
            public readonly long Seq;

            public Changed(long seq) : base(Descs.E_CHANGED)
            {
                Seq = seq;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(Seq);
            }
        }

        /// <summary>Every kind, to read one by.</summary>
        internal static readonly MessageDesc[] Kinds = [Descs.E_CHANGED];
    }

    /// <summary>What the service's program writes when asked with an option, numbered as a reply is.</summary>
    public static class Program
    {
        /// <summary>`--store`</summary>
        public sealed class Store : WireRecord
        {
            /// <summary>2 `holds` *data held*</summary>
            public readonly Records.DataHeld Holds;
            /// <summary>3 `refusal` text, optional</summary>
            public readonly string? Refusal;
            /// <summary>4 `store` text</summary>
            public readonly string Store_;
            /// <summary>5 `written_by` text, optional</summary>
            public readonly string? WrittenBy;

            public Store(Records.DataHeld holds, string? refusal, string store, string? writtenBy) : base(Descs.P_STORE)
            {
                Holds = holds;
                Refusal = refusal;
                Store_ = store;
                WrittenBy = writtenBy;
            }

            internal override void WireValues(Slot[] v)
            {
                v[0] = Slot.Of(Holds);
                v[1] = Slot.Of(Refusal);
                v[2] = Slot.Of(Store_);
                v[3] = Slot.Of(WrittenBy);
            }
        }

        /// <summary>`--clear`</summary>
        public sealed class Clear : WireRecord
        {
            public Clear() : base(Descs.P_CLEAR)
            {
            }

            internal override void WireValues(Slot[] v)
            {
            }
        }
    }
}

/// <summary>Every record's list of fields, as Desc reads it: `number:name:type`, `?` before a type a message may leave out.</summary>
internal static class Descs
{
    /// <summary>The interface these records are of, as `hello` answers it.</summary>
    internal const long Version = 3;

    /// <summary>The most a message may be, either way, in bytes.</summary>
    internal const int MaxMessage = 262144;

    /// <summary>The oldest service whose replies these records read, as `hello`'s `version` says it.</summary>
    internal const string MinService = "0.1.27";

    /// <summary>What a refusal with no why is said as, where its status has no name.</summary>
    internal const string UnnamedStatus = "failed";

    /// <summary>A status's name, as a tool shows it; null for one with none.</summary>
    internal static string? StatusName(long n) => n switch
    {
        0 => "ok",
        1 => "failed",
        2 => "malformed",
        3 => "unknown request",
        4 => "too large",
        5 => "needs words",
        6 => "needs for",
        _ => null,
    };

    internal static readonly Desc<Records.AppOffer> R_APP_OFFER = new("app offer", "1:application:?T|2:from:T|3:name:T|4:sentence:?T|5:space:B32", RecordMaker.One, 0);
    internal static readonly Desc<Records.AppQuestion> R_APP_QUESTION = new("app question", "1:asks:T|2:id:U|3:name:T|4:program:T|5:role:?T|6:what:T", RecordMaker.One, 1);
    internal static readonly Desc<Records.Approval> R_APPROVAL = new("approval", "1:change:O|2:covers:T|3:device:?T|4:family:B32|5:id:B16|6:name:T|7:program:T|8:revoked:O|9:this_device:O", RecordMaker.One, 2);
    internal static readonly Desc<Records.Attachment> R_ATTACHMENT = new("attachment", "1:name:T|2:size:?U|3:type:T", RecordMaker.One, 3);
    internal static readonly Desc<Records.Bluetooth> R_BLUETOOTH = new("bluetooth", "1:available:?O|2:channels_in:U|3:error:?T|4:mode:T|5:on:O|6:psm:?U|7:radio:?T|8:recognized:U|9:seen:U|10:why_not:?T|11:windows:U|12:too_old:?O", RecordMaker.One, 4);
    internal static readonly Desc<Records.Call> R_CALL = new("call", "1:frames:?@frames|2:group:?B32|3:id:B16|4:linked:?U|5:name:T|6:offered:?LB32|7:people:?U|8:picture:?T|9:seconds:?U|10:state:T|11:taken:?LB32|12:who:B8|13:voices:?L@voice|14:they_take:?LB32|15:camera:?O|16:caller:?@member|17:admins:?L@member|18:joins:?O|19:reach:?@group reach|20:for_call:?O", RecordMaker.One, 5);
    internal static readonly Desc<Records.CallEnded> R_CALL_ENDED = new("call ended", "1:group:?B32|2:how:T|3:id:B16|4:name:T|5:who:B8|6:at:?U", RecordMaker.One, 6);
    internal static readonly Desc<Records.Conditions> R_CONDITIONS = new("conditions", "1:helps:O|2:metered:O|3:plugged_in:?O", RecordMaker.One, 7);
    internal static readonly Desc<Records.Conflict> R_CONFLICT = new("conflict", "1:copies:LT|2:delete_conflict:O|3:path:T|4:versions:L@version", RecordMaker.One, 8);
    internal static readonly Desc<Records.Contact> R_CONTACT = new("contact", "1:category:T|2:connected:O|3:identity:B8|4:introductions:O|5:met:?@met|6:name:T|7:nearby:O|8:own:O|9:picture:?T|10:recovered:?T|11:refused:O|12:relayed:O|13:suggested:?T|14:trusted:O|15:recovered_seen:?U|16:recovered_new_guardians:?O|17:recovered_delay:?U|18:unreadable:?T", RecordMaker.One, 9);
    internal static readonly Desc<Records.ContactReach> R_CONTACT_REACH = new("contact reach", "1:named:LT|2:said_no:O|3:shared:O|4:waiting:O", RecordMaker.One, 10);
    internal static readonly Desc<Records.ContactsDevice> R_CONTACT_S_DEVICE = new("contact's device", "1:addr:?T|2:bytes_received:?U|3:bytes_sent:?U|4:carrier:?T|5:heard_ms_ago:?U|6:kept_in_touch:O|7:key:B8|8:online:O|9:open_for_s:?U|10:opened_by:?T|11:packets_dropped:?U|12:packets_lost:?U|13:route:?T|14:rtt_ms:?U|15:they_see_you_at:?T|16:through:?T|17:unreadable:?@unreadable|18:kept_alive_s:?U|19:path:?@known path|20:neighbour:O", RecordMaker.One, 11);
    internal static readonly Desc<Records.Conversation> R_CONVERSATION = new("conversation", "1:connected:O|2:id:B8|3:introductions:O|4:last:?@last message|5:name:T|6:nearby:O|7:own:O|8:picture:?T|9:reach:@contact reach|10:relayed:O|11:suggested:?T|12:trusted:O|13:unread:U", RecordMaker.One, 12);
    internal static readonly Desc<Records.Copies> R_COPIES = new("copies", "1:blobs:U|2:count:U|3:eligible:U|4:holders:L@holder|5:interval_ms:U|6:now:U|7:older_than_ms:U", RecordMaker.One, 13);
    internal static readonly Desc<Records.DataHeld> R_DATA_HELD = new("data held", "1:bytes:U|2:identity:O|3:local:U|4:local_bytes:U|5:objects:U|6:other:O|7:spaces:U|8:unsaved:U|9:unsaved_bytes:U", RecordMaker.One, 14);
    internal static readonly Desc<Records.DeletedFile> R_DELETED_FILE = new("deleted file", "1:by:?T|2:folder:O|3:id:B16|4:mine:?O|5:name:T|6:size:?U|7:time:?U", RecordMaker.One, 15);
    internal static readonly Desc<Records.Device> R_DEVICE = new("device", "1:addr:?T|2:carrier:?T|3:fetch:?@fetch|4:key:B8|5:name:T|6:online:O|7:power:T|8:this:O|9:through:?T|10:unreadable:?@unreadable|11:dials:?U|12:redial_s:?U", RecordMaker.One, 16);
    internal static readonly Desc<Records.Endpoint> R_ENDPOINT = new("endpoint", "1:endpoint:T|2:local:O|3:tried:O|4:why_not:?T", RecordMaker.One, 17);
    internal static readonly Desc<Records.Fetch> R_FETCH = new("fetch", "1:latency_ms:U|2:rate:U|3:received:U|4:replies:U", RecordMaker.One, 18);
    internal static readonly Desc<Records.File> R_FILE = new("file", "1:added_by:?T|2:category:?O|3:folder:O|4:mine:?O|5:name:T|6:size:?U|7:time:?U|8:versions:?U|9:who:?B8|10:group:?B32", RecordMaker.One, 19);
    internal static readonly Desc<Records.Frames> R_FRAMES = new("frames", "1:in:U|2:new:U", RecordMaker.One, 20);
    internal static readonly Desc<Records.Group> R_GROUP = new("group", "1:admin:O|2:did_not_stand:LB32|3:did_not_stand_changes:L@group change|4:ended:?T|5:group:B32|6:held_back:U|7:introductions:O|8:last:?@last message|9:members:U|10:moved:?@group change|11:name:T|12:not_posted:U|13:public:O|14:reach:@group reach|15:role:?T|16:unread:U|17:was:?B32|18:confirm:?LB32|19:to_confirm:?L@group change|20:for_call:?O|21:last_call:?@call ended", RecordMaker.One, 21);
    internal static readonly Desc<Records.GroupChange> R_GROUP_CHANGE = new("group change", "1:at:?U|2:by:?T|3:group:?B32|4:roles:L@role change|5:seen:?U|6:taken_out:LT|7:device:?T|8:to:?B32", RecordMaker.One, 22);
    internal static readonly Desc<Records.GroupReach> R_GROUP_REACH = new("group reach", "1:added:LT|2:ask:O|3:public:O|4:said_no:O|5:set:O|6:shared:O|7:waiting:O|8:what:LT|9:who:LT|10:named:?LT", RecordMaker.One, 23);
    internal static readonly Desc<Records.GroupShown> R_GROUP_SHOWN = new("group shown", "1:group:B32|2:name:T|3:what:LT", RecordMaker.One, 24);
    internal static readonly Desc<Records.Guarded> R_GUARDED = new("guarded", "1:account_copy:O|2:changes:L@guardian change|3:delay:U|4:delay_text:T|5:guardians:U|6:helpers:U|7:id:B32|8:name:T|9:never:LT|10:persona:B32|11:persona_at:?T|12:recoveries:L@recovery|13:threshold:U|14:waiting:U|15:warning:?T", RecordMaker.One, 25);
    internal static readonly Desc<Records.GuardianChange> R_GUARDIAN_CHANGE = new("guardian change", "1:caution:?T|2:confirm_delay:U|3:confirm_delay_text:T|4:confirm_from_ms:?U|5:confirmed:U|6:confirmed_by_me:?O|7:delay:U|8:delay_text:T|9:fingerprint:T|10:guardians:U|11:id:B|12:in_effect:?O|13:names:?LT|14:needed:?U|15:never:?O|16:objected:O|17:threshold:U|18:waits_until_ms:?U", RecordMaker.One, 26);
    internal static readonly Desc<Records.Holder> R_HOLDER = new("holder", "1:checking:O|2:counted:O|3:key:B8|4:last_check:?U|5:last_fail:?U|6:last_pass:?U|7:missed:U|8:name:T|9:online:O|10:reason:?T|11:state:T|12:this:O", RecordMaker.One, 27);
    internal static readonly Desc<Records.Host> R_HOST = new("host", "1:addresses:LT|3:name:T|4:key:B32", RecordMaker.One, 28);
    internal static readonly Desc<Records.Hostable> R_HOSTABLE = new("hostable", "1:name:T|2:outside:O|3:sees:T|4:services:LT", RecordMaker.One, 29);
    internal static readonly Desc<Records.Hosting> R_HOSTING = new("hosting", "1:accepted:O|2:devices:LT|3:ended:O|4:envelopes:?U|5:mine:O|6:name:T|7:relay_bytes:?U|8:sees:T|9:waiting:?U|10:who:B32|11:serving:L@hostable|12:offered_at:?U|13:after:?B16|14:accepted_at:?U|15:ended_at:?U|16:ended_by:?B32|17:declined:O", RecordMaker.One, 30);
    internal static readonly Desc<Records.Inspection> R_INSPECTION = new("inspection", "1:on:O|2:until:?U", RecordMaker.One, 31);
    internal static readonly Desc<Records.Introduction> R_INTRODUCTION = new("introduction", "1:from:T|2:group:?T|3:id:B16|4:kind:T|5:name:T|6:note:?T", RecordMaker.One, 32);
    internal static readonly Desc<Records.Invitation> R_INVITATION = new("invitation", "1:cancelled:O|2:expired:O|3:hosts_only:O|4:id:B16|5:made:?U|6:name:?T|7:outstanding:O|8:used:U|9:uses:U", RecordMaker.One, 33);
    internal static readonly Desc<Records.KeptChange> R_KEPT_CHANGE = new("kept change", "1:at:?U|2:by:T|3:can_undo:O|4:device:?T|5:group:B32|6:handed_to:?T|7:name:T|8:roles:L@role change|9:taken_out:LT|10:to:B32|11:undo:T|12:undone:?B32", RecordMaker.One, 34);
    internal static readonly Desc<Records.KnownPath> R_KNOWN_PATH = new("known path", "1:addr:T|2:checking:O|3:confirmed_s_ago:?U|4:misses:U|5:next_check_s:U|6:probes:U|7:wait_s:U", RecordMaker.One, 35);
    internal static readonly Desc<Records.LastMessage> R_LAST_MESSAGE = new("last message", "1:from:?T|2:mine:O|3:text:T|4:time:?U", RecordMaker.One, 36);
    internal static readonly Desc<Records.LostDevice> R_LOST_DEVICE = new("lost device", "1:key:B8|2:name:?T|3:set_aside:?U", RecordMaker.One, 37);
    internal static readonly Desc<Records.Member> R_MEMBER = new("member", "1:contact:O|2:id:B8|3:introduce:O|4:left:O|5:name:T|6:own:?O|7:picture:?T|8:role:T|9:shown:?T|10:suggested:?T|11:taken_out:?O|12:you:O|13:reach:?T|14:reaches_you:?O|15:through:?T", RecordMaker.One, 38);
    internal static readonly Desc<Records.Message> R_MESSAGE = new("message", "1:attachments:L@attachment|2:edited:O|3:from:?T|4:id:B16|5:mine:O|6:picture:?T|7:reactions:L@reaction|8:read_by:?U|9:reply_to:?B16|10:state:?T|11:text:T|12:time:?U", RecordMaker.One, 39);
    internal static readonly Desc<Records.Met> R_MET = new("met", "1:by:?T|2:group:?T|3:how:T|4:via:?T", RecordMaker.One, 40);
    internal static readonly Desc<Records.Nearby> R_NEARBY = new("nearby", "1:they_give_secret:O|2:you_give_secret:O", RecordMaker.One, 41);
    internal static readonly Desc<Records.Network> R_NETWORK = new("network", "1:answered:?O|2:ask:O|3:known:O|4:mine:O|5:name:?T|6:router:?T|7:routers:O", RecordMaker.One, 42);
    internal static readonly Desc<Records.NoLongerNeeded> R_NO_LONGER_NEEDED = new("no longer needed", "1:at_ms:U|2:id:B32|3:name:T|4:text:T", RecordMaker.One, 43);
    internal static readonly Desc<Records.Offer> R_OFFER = new("offer", "1:from:T|2:group:B32|3:members:U|4:name:T|5:public:O|6:reach:@group reach|7:for_call:?O|8:last_call:?@call ended", RecordMaker.One, 44);
    internal static readonly Desc<Records.OldVersions> R_OLD_VERSIONS = new("old versions", "1:at:?U|2:bytes:?U|3:keep:T|4:only_here:?@only here|5:unchecked:?O", RecordMaker.One, 45);
    internal static readonly Desc<Records.OnlyHere> R_ONLY_HERE = new("only here", "1:bytes:U|2:files:U", RecordMaker.One, 46);
    internal static readonly Desc<Records.PairAgain> R_PAIR_AGAIN = new("pair again", "1:key:B8|2:name:?T", RecordMaker.One, 47);
    internal static readonly Desc<Records.Pairing> R_PAIRING = new("pairing", "1:admin:?T|2:code:?T|3:error:?T|4:state:T|5:power:?T", RecordMaker.One, 48);
    internal static readonly Desc<Records.Peer> R_PEER = new("peer", "1:addr:T|2:device:?T", RecordMaker.One, 49);
    internal static readonly Desc<Records.Place> R_PLACE = new("place", "1:kind:T|2:name:?T|3:who:?B8|4:group:?B32", RecordMaker.One, 50);
    internal static readonly Desc<Records.Progress> R_PROGRESS = new("progress", "1:bytes_fetched:U|2:bytes_pending:U|3:bytes_wanted:U|4:files_pending:U|5:last_error:?T|6:rate:U", RecordMaker.One, 51);
    internal static readonly Desc<Records.ReachSeen> R_REACH_SEEN = new("reach seen", "1:device:?B8|2:endpoints:L@endpoint|3:host:B8|4:session:O|5:this_device:O", RecordMaker.One, 52);
    internal static readonly Desc<Records.Reaction> R_REACTION = new("reaction", "1:count:U|2:mine:O|3:text:T", RecordMaker.One, 53);
    internal static readonly Desc<Records.Recovery> R_RECOVERY = new("recovery", "1:caution:?T|2:confirm_from_ms:?U|3:confirmed:U|4:confirmed_by_me:?O|5:endorsed:U|6:endorsed_by_me:?O|7:fingerprint:T|8:id:?B32|9:in_effect:O|10:keeps_keys:?O|11:objected:O|12:pending:?O", RecordMaker.One, 54);
    internal static readonly Desc<Records.Redial> R_REDIAL = new("redial", "1:alone:O|2:helps:O|3:sparing:?@sparing", RecordMaker.One, 55);
    internal static readonly Desc<Records.Rejoin> R_REJOIN = new("rejoin", "1:group:B32|2:members:U|3:name:T", RecordMaker.One, 56);
    internal static readonly Desc<Records.RelayedFor> R_RELAYED_FOR = new("relayed for", "1:a:T|2:a_id:B8|3:b:T|4:b_id:B8", RecordMaker.One, 57);
    internal static readonly Desc<Records.RoleChange> R_ROLE_CHANGE = new("role change", "1:from:T|2:name:T|3:to:T", RecordMaker.One, 58);
    internal static readonly Desc<Records.Router> R_ROUTER = new("router", "1:error:?T|2:everywhere:O|3:external:?T|4:named:LT|5:network:@network|6:on:O|7:protocol:?T|8:seconds_left:?U|9:this_device:O", RecordMaker.One, 59);
    internal static readonly Desc<Records.SetAside> R_SET_ASIDE = new("set aside", "1:entry:B8|2:space:B8|3:time_ms:?U", RecordMaker.One, 60);
    internal static readonly Desc<Records.Space> R_SPACE = new("space", "1:entries:U|2:id:B8|3:kind:T|4:set_aside:U|5:valid:U", RecordMaker.One, 61);
    internal static readonly Desc<Records.SpaceUsage> R_SPACE_USAGE = new("space usage", "1:full:O|2:history_bytes:U|3:history_days:?U|4:live_bytes:U|5:log_bytes:U|6:name:T|7:retention:T|8:space:B32", RecordMaker.One, 62);
    internal static readonly Desc<Records.Sparing> R_SPARING = new("sparing", "1:next_s:U|2:wait_s:U", RecordMaker.One, 63);
    internal static readonly Desc<Records.Step> R_STEP = new("step", "1:at:U|2:ok:?O|3:text:T", RecordMaker.One, 64);
    internal static readonly Desc<Records.Succession> R_SUCCESSION = new("succession", "1:id:T|2:space:T", RecordMaker.One, 65);
    internal static readonly Desc<Records.Unreadable> R_UNREADABLE = new("unreadable", "1:reason:T|2:retry_in_s:U|3:says:T|4:since:U|5:theirs:O|6:version:?T", RecordMaker.One, 66);
    internal static readonly Desc<Records.Version> R_VERSION = new("version", "1:current:?O|2:device:T|3:here:?O|4:size:?U|5:time:?U|6:version:?U|7:by:?T", RecordMaker.One, 67);
    internal static readonly Desc<Records.Voice> R_VOICE = new("voice", "1:contact:O|2:identity:B8|3:name:T|4:picture:?T|5:voice:B8|6:you:O|7:camera:O", RecordMaker.One, 68);
    internal static readonly Desc<Records.HelloReply> Q_HELLO_REPLY = new("hello reply", "2:api:U|3:version:T", ReplyMaker.One, 0);
    internal static readonly RequestDesc<Records.HelloReply> Q_HELLO = new(1, "hello", Page.Whole, "", "", Q_HELLO_REPLY, false, false, "", ArgsMaker.One, 0);
    internal static readonly Desc<Records.StatusReply> Q_STATUS_REPLY = new("status reply", "2:bluetooth:@bluetooth|3:carrying_calls:U|4:conditions:@conditions|5:conflicts:U|6:copies:?@copies|7:devices:L@device|8:files_ready:O|9:home:T|10:hosts:?U|11:identity:?B8|12:identity_id:?B32|13:inspection:@inspection|14:left_behind:LT|15:listen:T|16:mount:?T|17:mount_unavailable:?T|18:mounted:?T|19:moved_from:?U|20:name:T|21:network:@network|22:not_saved:U|23:not_saved_undone:U|24:old:@old versions|25:pairing:?@pairing|26:peers:LT|27:pending_changes:O|28:progress:@progress|29:read_markers:O|30:removed:O|31:retention:T|32:router:@router|33:spaces:L@space|34:uptime_s:U|35:more:O|36:next:?U|37:redial:@redial|38:always_on:LT", ReplyMaker.One, 1);
    internal static readonly RequestDesc<Records.StatusReply> Q_STATUS = new(2, "status", Page.After, "devices,left_behind,peers,spaces,always_on", "after,limit", Q_STATUS_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 1);
    internal static readonly RequestDesc<Done> Q_WATCH = new(3, "watch", Page.Whole, "", "", Desc.Done, true, false, "1:window:?O", ArgsMaker.One, 2);
    internal static readonly RequestDesc<Done> Q_STOP = new(4, "stop", Page.Whole, "", "", Desc.Done, false, true, "", ArgsMaker.One, 3);
    internal static readonly RequestDesc<Done> Q_RELOAD = new(5, "reload", Page.Whole, "", "", Desc.Done, false, true, "", ArgsMaker.One, 4);
    internal static readonly Desc<Records.ConditionsReply> Q_CONDITIONS_REPLY = new("conditions reply", "2:helps:O|3:metered:O|4:plugged_in:?O", ReplyMaker.One, 2);
    internal static readonly RequestDesc<Records.ConditionsReply> Q_CONDITIONS = new(6, "conditions", Page.Whole, "", "", Q_CONDITIONS_REPLY, false, false, "1:plugged_in:?O|2:metered:?O", ArgsMaker.One, 5);
    internal static readonly Desc<Records.NetworkChangedReply> Q_NETWORK_CHANGED_REPLY = new("network-changed reply", "2:checking:U", ReplyMaker.One, 3);
    internal static readonly RequestDesc<Records.NetworkChangedReply> Q_NETWORK_CHANGED = new(7, "network-changed", Page.Whole, "", "", Q_NETWORK_CHANGED_REPLY, false, false, "1:why:?T", ArgsMaker.One, 6);
    internal static readonly Desc<Records.SetupBeginReply> Q_SETUP_BEGIN_REPLY = new("setup-begin reply", "2:ask:LU|3:words:LT", ReplyMaker.One, 4);
    internal static readonly RequestDesc<Records.SetupBeginReply> Q_SETUP_BEGIN = new(8, "setup-begin", Page.Whole, "", "", Q_SETUP_BEGIN_REPLY, false, false, "", ArgsMaker.One, 7);
    internal static readonly Desc<Records.SetupFinishReply> Q_SETUP_FINISH_REPLY = new("setup-finish reply", "2:device:T|3:name:T", ReplyMaker.One, 5);
    internal static readonly RequestDesc<Records.SetupFinishReply> Q_SETUP_FINISH = new(9, "setup-finish", Page.Whole, "", "", Q_SETUP_FINISH_REPLY, false, false, "1:name:?T|2:answers:?LT|3:device:?T", ArgsMaker.One, 8);
    internal static readonly Desc<Records.MeReply> Q_ME_REPLY = new("me reply", "2:name:T|3:set:O", ReplyMaker.One, 6);
    internal static readonly RequestDesc<Records.MeReply> Q_ME = new(10, "me", Page.Whole, "", "", Q_ME_REPLY, false, false, "1:name:?T", ArgsMaker.One, 9);
    internal static readonly Desc<Records.DevicesReply> Q_DEVICES_REPLY = new("devices reply", "2:devices:L@device|3:more:O|4:next:?U", ReplyMaker.One, 7);
    internal static readonly RequestDesc<Records.DevicesReply> Q_DEVICES = new(11, "devices", Page.After, "devices", "after,limit", Q_DEVICES_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 10);
    internal static readonly Desc<Records.DeviceRenameReply> Q_DEVICE_RENAME_REPLY = new("device-rename reply", "2:key:B8|3:name:T", ReplyMaker.One, 8);
    internal static readonly RequestDesc<Records.DeviceRenameReply> Q_DEVICE_RENAME = new(12, "device-rename", Page.Whole, "", "", Q_DEVICE_RENAME_REPLY, false, false, "1:device:?R|2:name:?T", ArgsMaker.One, 11);
    internal static readonly Desc<Records.RemoveDeviceReply> Q_REMOVE_DEVICE_REPLY = new("remove-device reply", "2:dropped:U|3:name:T", ReplyMaker.One, 9);
    internal static readonly RequestDesc<Records.RemoveDeviceReply> Q_REMOVE_DEVICE = new(13, "remove-device", Page.Whole, "", "", Q_REMOVE_DEVICE_REPLY, false, true, "1:who:?R|2:lost:?O|3:words:?T", ArgsMaker.One, 12);
    internal static readonly Desc<Records.PairShowReply> Q_PAIR_SHOW_REPLY = new("pair-show reply", "2:addrs:LT|3:code:T", ReplyMaker.One, 10);
    internal static readonly RequestDesc<Records.PairShowReply> Q_PAIR_SHOW = new(14, "pair-show", Page.Whole, "", "", Q_PAIR_SHOW_REPLY, false, false, "2:device:?T", ArgsMaker.One, 13);
    internal static readonly Desc<Records.PairStatusReply> Q_PAIR_STATUS_REPLY = new("pair-status reply", "2:admin:?T|3:code:?T|4:error:?T|5:files:?O|6:state:T|7:power:?T", ReplyMaker.One, 11);
    internal static readonly RequestDesc<Records.PairStatusReply> Q_PAIR_STATUS = new(15, "pair-status", Page.Whole, "", "", Q_PAIR_STATUS_REPLY, false, false, "", ArgsMaker.One, 14);
    internal static readonly Desc<Records.PairTypeReply> Q_PAIR_TYPE_REPLY = new("pair-type reply", "2:name:T", ReplyMaker.One, 12);
    internal static readonly RequestDesc<Records.PairTypeReply> Q_PAIR_TYPE = new(16, "pair-type", Page.Whole, "", "", Q_PAIR_TYPE_REPLY, false, false, "1:code:?T|2:at:?T|3:admin:?O|4:words:?T|5:device:?T", ArgsMaker.One, 15);
    internal static readonly Desc<Records.ContactsReply> Q_CONTACTS_REPLY = new("contacts reply", "2:contacts:L@contact|3:more:O|4:next:?U", ReplyMaker.One, 13);
    internal static readonly RequestDesc<Records.ContactsReply> Q_CONTACTS = new(30, "contacts", Page.After, "contacts", "after,limit", Q_CONTACTS_REPLY, false, true, "1:all:?O|2:after:?U|3:limit:?U", ArgsMaker.One, 16);
    internal static readonly Desc<Records.ContactReply> Q_CONTACT_REPLY = new("contact reply", "2:category:?T|3:name:?T|4:own:?O|5:picture:?T|6:reach:?L@group shown|7:suggested:?T|8:named:?T", ReplyMaker.One, 14);
    internal static readonly RequestDesc<Records.ContactReply> Q_CONTACT = new(31, "contact", Page.Whole, "", "", Q_CONTACT_REPLY, false, false, "1:who:?R|2:setting:?T|3:name:?T|4:picture:?T|5:category:?T|6:host:?T", ArgsMaker.One, 17);
    internal static readonly Desc<Records.ContactStatusReply> Q_CONTACT_STATUS_REPLY = new("contact-status reply", "2:devices:L@contact's device|3:direct_sessions:O|4:identity:B8|5:in_use_for_s:?U|6:introductions:O|7:last_look:L@step|8:look_every_s:U|9:looked_for:T|10:looked_s_ago:?U|11:looking:O|12:looking_since:?U|13:looks_without_session:U|14:name:T|15:nearby:@nearby|16:nearby_tries:L@step|17:own:O|18:refused:O|19:router:@router|20:sessions:L@step|21:suggested:?T|22:their_reach:L@reach seen|23:trusted:O|24:your_reach:L@reach seen|25:more:O|26:next:?U", ReplyMaker.One, 15);
    internal static readonly RequestDesc<Records.ContactStatusReply> Q_CONTACT_STATUS = new(32, "contact-status", Page.After, "devices,last_look,nearby_tries,sessions,their_reach,your_reach", "after,limit", Q_CONTACT_STATUS_REPLY, false, false, "1:who:?R|2:look:?O|3:at:?T|4:after:?U|5:limit:?U", ArgsMaker.One, 18);
    internal static readonly Desc<Records.ConversationsReply> Q_CONVERSATIONS_REPLY = new("conversations reply", "2:conversations:L@conversation|3:more:O|4:next:?U", ReplyMaker.One, 16);
    internal static readonly RequestDesc<Records.ConversationsReply> Q_CONVERSATIONS = new(33, "conversations", Page.After, "conversations", "after,limit", Q_CONVERSATIONS_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 19);
    internal static readonly Desc<Records.MessagesReply> Q_MESSAGES_REPLY = new("messages reply", "2:group:?B32|3:messages:L@message|4:name:?T|5:more:O|6:next:?B16", ReplyMaker.One, 17);
    internal static readonly RequestDesc<Records.MessagesReply> Q_MESSAGES = new(34, "messages", Page.Before, "messages", "before,limit", Q_MESSAGES_REPLY, false, false, "1:who:?R|2:group:?R|3:before:?R|4:limit:?U", ArgsMaker.One, 20);
    internal static readonly Desc<Records.SayReply> Q_SAY_REPLY = new("say reply", "2:reachable:?O", ReplyMaker.One, 18);
    internal static readonly RequestDesc<Records.SayReply> Q_SAY = new(35, "say", Page.Whole, "", "", Q_SAY_REPLY, false, false, "1:who:?R|2:text:?T|3:reply_to:?R|4:attach:?LT|5:group:?R", ArgsMaker.One, 21);
    internal static readonly Desc<Records.SaveAttachmentReply> Q_SAVE_ATTACHMENT_REPLY = new("save-attachment reply", "2:path:T|3:size:U", ReplyMaker.One, 19);
    internal static readonly RequestDesc<Records.SaveAttachmentReply> Q_SAVE_ATTACHMENT = new(36, "save-attachment", Page.Whole, "", "", Q_SAVE_ATTACHMENT_REPLY, false, false, "1:who:?R|2:id:?R|3:index:?U|4:to:?T|5:group:?R", ArgsMaker.One, 22);
    internal static readonly RequestDesc<Done> Q_EDIT_MESSAGE = new(37, "edit-message", Page.Whole, "", "", Desc.Done, false, false, "1:who:?R|2:id:?R|3:text:?T|4:group:?R", ArgsMaker.One, 23);
    internal static readonly RequestDesc<Done> Q_DELETE_MESSAGE = new(38, "delete-message", Page.Whole, "", "", Desc.Done, false, false, "1:who:?R|2:id:?R|3:group:?R", ArgsMaker.One, 24);
    internal static readonly RequestDesc<Done> Q_REACT = new(39, "react", Page.Whole, "", "", Desc.Done, false, false, "1:who:?R|2:id:?R|3:text:?T|4:group:?R", ArgsMaker.One, 25);
    internal static readonly Desc<Records.MarkReadReply> Q_MARK_READ_REPLY = new("mark-read reply", "2:kept:O|3:marked:O|4:why:?T", ReplyMaker.One, 20);
    internal static readonly RequestDesc<Records.MarkReadReply> Q_MARK_READ = new(40, "mark-read", Page.Whole, "", "", Q_MARK_READ_REPLY, false, false, "1:who:?R|2:group:?R", ArgsMaker.One, 26);
    internal static readonly Desc<Records.ReadMarkersReply> Q_READ_MARKERS_REPLY = new("read-markers reply", "2:on:O", ReplyMaker.One, 21);
    internal static readonly RequestDesc<Records.ReadMarkersReply> Q_READ_MARKERS = new(41, "read-markers", Page.Whole, "", "", Q_READ_MARKERS_REPLY, false, true, "1:on:?O", ArgsMaker.One, 27);
    internal static readonly Desc<Records.InviteReply> Q_INVITE_REPLY = new("invite reply", "2:code:T", ReplyMaker.One, 22);
    internal static readonly RequestDesc<Records.InviteReply> Q_INVITE = new(42, "invite", Page.Whole, "", "", Q_INVITE_REPLY, false, false, "1:address:?T|2:name:?T|3:hosts_only:?O|4:no_introductions:?O", ArgsMaker.One, 28);
    internal static readonly Desc<Records.AcceptReply> Q_ACCEPT_REPLY = new("accept reply", "2:name:T|3:recovery_of:?B32", ReplyMaker.One, 23);
    internal static readonly RequestDesc<Records.AcceptReply> Q_ACCEPT = new(43, "accept", Page.Whole, "", "", Q_ACCEPT_REPLY, false, false, "1:code:?T|2:name:?T|3:via:?T|4:hosts_only:?O|5:no_introductions:?O|6:for:?R", ArgsMaker.One, 29);
    internal static readonly Desc<Records.InvitationsReply> Q_INVITATIONS_REPLY = new("invitations reply", "2:invitations:L@invitation|3:more:O|4:next:?U", ReplyMaker.One, 24);
    internal static readonly RequestDesc<Records.InvitationsReply> Q_INVITATIONS = new(44, "invitations", Page.After, "invitations", "after,limit", Q_INVITATIONS_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 30);
    internal static readonly RequestDesc<Done> Q_CANCEL_INVITATION = new(45, "cancel-invitation", Page.Whole, "", "", Desc.Done, false, false, "1:id:?R", ArgsMaker.One, 31);
    internal static readonly Desc<Records.IntroductionsReply> Q_INTRODUCTIONS_REPLY = new("introductions reply", "2:introductions:L@introduction|3:more:O|4:next:?U", ReplyMaker.One, 25);
    internal static readonly RequestDesc<Records.IntroductionsReply> Q_INTRODUCTIONS = new(46, "introductions", Page.After, "introductions", "after,limit", Q_INTRODUCTIONS_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 32);
    internal static readonly RequestDesc<Done> Q_INTRODUCE = new(47, "introduce", Page.Whole, "", "", Desc.Done, false, false, "1:who:?R|2:to:?R|3:note:?T", ArgsMaker.One, 33);
    internal static readonly Desc<Records.IntroductionAcceptReply> Q_INTRODUCTION_ACCEPT_REPLY = new("introduction-accept reply", "2:name:?T|3:recovery_of:?B32", ReplyMaker.One, 26);
    internal static readonly RequestDesc<Records.IntroductionAcceptReply> Q_INTRODUCTION_ACCEPT = new(48, "introduction-accept", Page.Whole, "", "", Q_INTRODUCTION_ACCEPT_REPLY, false, false, "1:id:?R", ArgsMaker.One, 34);
    internal static readonly RequestDesc<Done> Q_INTRODUCTION_DECLINE = new(49, "introduction-decline", Page.Whole, "", "", Desc.Done, false, false, "1:id:?R", ArgsMaker.One, 35);
    internal static readonly Desc<Records.GroupsReply> Q_GROUPS_REPLY = new("groups reply", "2:groups:L@group|3:offers:L@offer|4:more:O|5:next:?U|6:rejoin:?L@rejoin", ReplyMaker.One, 27);
    internal static readonly RequestDesc<Records.GroupsReply> Q_GROUPS = new(70, "groups", Page.After, "groups,offers,rejoin", "after,limit", Q_GROUPS_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 36);
    internal static readonly Desc<Records.GroupCreateReply> Q_GROUP_CREATE_REPLY = new("group-create reply", "2:group:B32|3:name:T", ReplyMaker.One, 28);
    internal static readonly RequestDesc<Records.GroupCreateReply> Q_GROUP_CREATE = new(71, "group-create", Page.Whole, "", "", Q_GROUP_CREATE_REPLY, false, false, "1:name:?T|2:people:?LR|3:for_call:?O|4:history:?O", ArgsMaker.One, 37);
    internal static readonly Desc<Records.GroupJoinReply> Q_GROUP_JOIN_REPLY = new("group-join reply", "2:group:?B32|3:name:?T|4:shared:?O|5:waiting:?O", ReplyMaker.One, 29);
    internal static readonly RequestDesc<Records.GroupJoinReply> Q_GROUP_JOIN = new(72, "group-join", Page.Whole, "", "", Q_GROUP_JOIN_REPLY, false, false, "1:group:?R|2:reach:?O", ArgsMaker.One, 38);
    internal static readonly RequestDesc<Done> Q_GROUP_DECLINE = new(73, "group-decline", Page.Whole, "", "", Desc.Done, false, false, "1:group:?R", ArgsMaker.One, 39);
    internal static readonly Desc<Records.GroupLeaveReply> Q_GROUP_LEAVE_REPLY = new("group-leave reply", "2:admins:LT", ReplyMaker.One, 30);
    internal static readonly RequestDesc<Records.GroupLeaveReply> Q_GROUP_LEAVE = new(74, "group-leave", Page.Whole, "", "", Q_GROUP_LEAVE_REPLY, false, false, "1:group:?R|2:admins:?LR|3:anyway:?O", ArgsMaker.One, 40);
    internal static readonly Desc<Records.GroupReachReply> Q_GROUP_REACH_REPLY = new("group-reach reply", "2:shared:?O|3:waiting:?O|4:taken_out:?O", ReplyMaker.One, 31);
    internal static readonly RequestDesc<Records.GroupReachReply> Q_GROUP_REACH = new(75, "group-reach", Page.Whole, "", "", Q_GROUP_REACH_REPLY, false, false, "1:group:?R|2:share:?O|3:host:?T", ArgsMaker.One, 41);
    internal static readonly RequestDesc<Done> Q_GROUP_ADD = new(76, "group-add", Page.Whole, "", "", Desc.Done, false, false, "1:group:?R|2:people:?LR|3:shown:?T", ArgsMaker.One, 42);
    internal static readonly Desc<Records.GroupRemoveReply> Q_GROUP_REMOVE_REPLY = new("group-remove reply", "2:group:B32|3:left_out:LB32|4:was:B32", ReplyMaker.One, 32);
    internal static readonly RequestDesc<Records.GroupRemoveReply> Q_GROUP_REMOVE = new(77, "group-remove", Page.Whole, "", "", Q_GROUP_REMOVE_REPLY, false, false, "1:group:?R|2:who:?R", ArgsMaker.One, 43);
    internal static readonly Desc<Records.GroupMembersReply> Q_GROUP_MEMBERS_REPLY = new("group-members reply", "2:group:B32|3:members:L@member|4:name:T|5:more:O|6:next:?U", ReplyMaker.One, 33);
    internal static readonly RequestDesc<Records.GroupMembersReply> Q_GROUP_MEMBERS = new(78, "group-members", Page.After, "members", "after,limit", Q_GROUP_MEMBERS_REPLY, false, false, "1:group:?R|2:after:?U|3:limit:?U", ArgsMaker.One, 44);
    internal static readonly RequestDesc<Done> Q_GROUP_SET = new(79, "group-set", Page.Whole, "", "", Desc.Done, false, false, "1:group:?R|2:name:?T|3:introductions:?O|4:for_call:?O", ArgsMaker.One, 45);
    internal static readonly RequestDesc<Done> Q_GROUP_MEMBER = new(80, "group-member", Page.Whole, "", "", Desc.Done, false, false, "1:group:?R|2:who:?R|3:shown:?T|4:introduce:?O", ArgsMaker.One, 46);
    internal static readonly Desc<Records.GroupConnectReply> Q_GROUP_CONNECT_REPLY = new("group-connect reply", "2:asked:?O", ReplyMaker.One, 34);
    internal static readonly RequestDesc<Records.GroupConnectReply> Q_GROUP_CONNECT = new(81, "group-connect", Page.Whole, "", "", Q_GROUP_CONNECT_REPLY, false, false, "1:group:?R|2:who:?R|3:note:?T", ArgsMaker.One, 47);
    internal static readonly Desc<Records.GroupRoleReply> Q_GROUP_ROLE_REPLY = new("group-role reply", "2:group:B32|3:was:?B32", ReplyMaker.One, 35);
    internal static readonly RequestDesc<Records.GroupRoleReply> Q_GROUP_ROLE = new(82, "group-role", Page.Whole, "", "", Q_GROUP_ROLE_REPLY, false, false, "1:group:?R|2:who:?R|3:role:?T", ArgsMaker.One, 48);
    internal static readonly Desc<Records.GroupPostAgainReply> Q_GROUP_POST_AGAIN_REPLY = new("group-post-again reply", "2:posted:U", ReplyMaker.One, 36);
    internal static readonly RequestDesc<Records.GroupPostAgainReply> Q_GROUP_POST_AGAIN = new(83, "group-post-again", Page.Whole, "", "", Q_GROUP_POST_AGAIN_REPLY, false, true, "1:group:?R", ArgsMaker.One, 49);
    internal static readonly RequestDesc<Done> Q_GROUP_MOVED_SEEN = new(84, "group-moved-seen", Page.Whole, "", "", Desc.Done, false, true, "1:group:?R", ArgsMaker.One, 50);
    internal static readonly Desc<Records.GroupConfirmMoveReply> Q_GROUP_CONFIRM_MOVE_REPLY = new("group-confirm-move reply", "2:kept:U", ReplyMaker.One, 37);
    internal static readonly RequestDesc<Records.GroupConfirmMoveReply> Q_GROUP_CONFIRM_MOVE = new(85, "group-confirm-move", Page.Whole, "", "", Q_GROUP_CONFIRM_MOVE_REPLY, false, false, "1:group:?R|2:moves:?LB|3:to:?LB", ArgsMaker.One, 51);
    internal static readonly Desc<Records.GroupLeavingReply> Q_GROUP_LEAVING_REPLY = new("group-leaving reply", "2:admins:LT|3:choose_admin:O|4:group:B32|5:name:T|6:relayed_for:L@relayed for", ReplyMaker.One, 38);
    internal static readonly RequestDesc<Records.GroupLeavingReply> Q_GROUP_LEAVING = new(86, "group-leaving", Page.Whole, "", "", Q_GROUP_LEAVING_REPLY, false, false, "1:group:?R", ArgsMaker.One, 52);
    internal static readonly Desc<Records.GroupRejoinReply> Q_GROUP_REJOIN_REPLY = new("group-rejoin reply", "2:group:B32|3:name:T", ReplyMaker.One, 39);
    internal static readonly RequestDesc<Records.GroupRejoinReply> Q_GROUP_REJOIN = new(87, "group-rejoin", Page.Whole, "", "", Q_GROUP_REJOIN_REPLY, false, false, "1:group:?R", ArgsMaker.One, 53);
    internal static readonly Desc<Records.CallReply> Q_CALL_REPLY = new("call reply", "2:call:?@call|3:ended:?@call ended", ReplyMaker.One, 40);
    internal static readonly RequestDesc<Records.CallReply> Q_CALL = new(100, "call", Page.Whole, "", "", Q_CALL_REPLY, false, false, "", ArgsMaker.One, 54);
    internal static readonly RequestDesc<Done> Q_CALL_START = new(101, "call-start", Page.Whole, "", "", Desc.Done, false, false, "1:who:?R|2:group:?R|3:formats:?LB|4:format_names:?LT|5:ring:?LR", ArgsMaker.One, 55);
    internal static readonly RequestDesc<Done> Q_CALL_ANSWER = new(102, "call-answer", Page.Whole, "", "", Desc.Done, false, false, "1:formats:?LB|2:format_names:?LT|3:reach:?O|4:join:?O", ArgsMaker.One, 56);
    internal static readonly RequestDesc<Done> Q_CALL_END = new(103, "call-end", Page.Whole, "", "", Desc.Done, false, false, "", ArgsMaker.One, 57);
    internal static readonly RequestDesc<Done> Q_CALL_MEDIA = new(104, "call-media", Page.Whole, "", "", Desc.Done, true, false, "", ArgsMaker.One, 58);
    internal static readonly Desc<Records.ClipCopyReply> Q_CLIP_COPY_REPLY = new("clip-copy reply", "2:devices:U", ReplyMaker.One, 41);
    internal static readonly RequestDesc<Records.ClipCopyReply> Q_CLIP_COPY = new(105, "clip-copy", Page.Whole, "", "", Q_CLIP_COPY_REPLY, false, false, "1:text:?T", ArgsMaker.One, 59);
    internal static readonly Desc<Records.ClipReply> Q_CLIP_REPLY = new("clip reply", "2:from:?T|3:here:?O|4:seconds:?U|5:text:?T", ReplyMaker.One, 42);
    internal static readonly RequestDesc<Records.ClipReply> Q_CLIP = new(106, "clip", Page.Whole, "", "", Q_CLIP_REPLY, false, false, "", ArgsMaker.One, 60);
    internal static readonly Desc<Records.FilesReply> Q_FILES_REPLY = new("files reply", "2:files:L@file|3:path:T|4:place:@place|5:more:O|6:next:?U", ReplyMaker.One, 43);
    internal static readonly RequestDesc<Records.FilesReply> Q_FILES = new(120, "files", Page.After, "files", "after,limit", Q_FILES_REPLY, false, false, "1:path:?T|2:after:?U|3:limit:?U", ArgsMaker.One, 61);
    internal static readonly Desc<Records.MkdirReply> Q_MKDIR_REPLY = new("mkdir reply", "2:path:T", ReplyMaker.One, 44);
    internal static readonly RequestDesc<Records.MkdirReply> Q_MKDIR = new(121, "mkdir", Page.Whole, "", "", Q_MKDIR_REPLY, false, false, "1:path:?T", ArgsMaker.One, 62);
    internal static readonly Desc<Records.MoveReply> Q_MOVE_REPLY = new("move reply", "2:path:T", ReplyMaker.One, 45);
    internal static readonly RequestDesc<Records.MoveReply> Q_MOVE = new(122, "move", Page.Whole, "", "", Q_MOVE_REPLY, false, false, "1:from:?T|2:to:?T", ArgsMaker.One, 63);
    internal static readonly Desc<Records.RemoveReply> Q_REMOVE_REPLY = new("remove reply", "2:path:T", ReplyMaker.One, 46);
    internal static readonly RequestDesc<Records.RemoveReply> Q_REMOVE = new(123, "remove", Page.Whole, "", "", Q_REMOVE_REPLY, false, false, "1:path:?T", ArgsMaker.One, 64);
    internal static readonly Desc<Records.CopyReply> Q_COPY_REPLY = new("copy reply", "2:path:T", ReplyMaker.One, 47);
    internal static readonly RequestDesc<Records.CopyReply> Q_COPY = new(124, "copy", Page.Whole, "", "", Q_COPY_REPLY, false, false, "1:from:?T|2:to:?T", ArgsMaker.One, 65);
    internal static readonly Desc<Records.PutReply> Q_PUT_REPLY = new("put reply", "2:path:T", ReplyMaker.One, 48);
    internal static readonly RequestDesc<Records.PutReply> Q_PUT = new(125, "put", Page.Whole, "", "", Q_PUT_REPLY, false, false, "1:from:?T|2:to:?T", ArgsMaker.One, 66);
    internal static readonly Desc<Records.SaveReply> Q_SAVE_REPLY = new("save reply", "2:path:T|3:size:U", ReplyMaker.One, 49);
    internal static readonly RequestDesc<Records.SaveReply> Q_SAVE = new(126, "save", Page.Whole, "", "", Q_SAVE_REPLY, false, false, "1:path:?T|2:to:?T|3:version:?U", ArgsMaker.One, 67);
    internal static readonly Desc<Records.WriteReply> Q_WRITE_REPLY = new("write reply", "2:path:T", ReplyMaker.One, 50);
    internal static readonly RequestDesc<Records.WriteReply> Q_WRITE = new(127, "write", Page.Whole, "", "", Q_WRITE_REPLY, false, false, "1:from:?T|2:path:?T", ArgsMaker.One, 68);
    internal static readonly Desc<Records.ShareReply> Q_SHARE_REPLY = new("share reply", "2:message:O|3:path:T", ReplyMaker.One, 51);
    internal static readonly RequestDesc<Records.ShareReply> Q_SHARE = new(128, "share", Page.Whole, "", "", Q_SHARE_REPLY, false, false, "1:who:?R|2:paths:?LT|3:text:?T|4:group:?R", ArgsMaker.One, 69);
    internal static readonly Desc<Records.MountReply> Q_MOUNT_REPLY = new("mount reply", "2:path:T", ReplyMaker.One, 52);
    internal static readonly RequestDesc<Records.MountReply> Q_MOUNT = new(129, "mount", Page.Whole, "", "", Q_MOUNT_REPLY, false, true, "1:path:?T", ArgsMaker.One, 70);
    internal static readonly RequestDesc<Done> Q_UNMOUNT = new(130, "unmount", Page.Whole, "", "", Desc.Done, false, true, "", ArgsMaker.One, 71);
    internal static readonly Desc<Records.FlushReply> Q_FLUSH_REPLY = new("flush reply", "2:entries:U", ReplyMaker.One, 53);
    internal static readonly RequestDesc<Records.FlushReply> Q_FLUSH = new(131, "flush", Page.Whole, "", "", Q_FLUSH_REPLY, false, true, "", ArgsMaker.One, 72);
    internal static readonly Desc<Records.ConflictsReply> Q_CONFLICTS_REPLY = new("conflicts reply", "2:conflicts:L@conflict|3:more:O|4:next:?U", ReplyMaker.One, 54);
    internal static readonly RequestDesc<Records.ConflictsReply> Q_CONFLICTS = new(132, "conflicts", Page.After, "conflicts", "after,limit", Q_CONFLICTS_REPLY, false, true, "1:after:?U|2:limit:?U", ArgsMaker.One, 73);
    internal static readonly Desc<Records.HistoryReply> Q_HISTORY_REPLY = new("history reply", "2:path:T|3:versions:L@version|4:more:O|5:next:?U", ReplyMaker.One, 55);
    internal static readonly RequestDesc<Records.HistoryReply> Q_HISTORY = new(133, "history", Page.After, "versions", "after,limit", Q_HISTORY_REPLY, false, false, "1:path:?T|2:after:?U|3:limit:?U", ArgsMaker.One, 74);
    internal static readonly Desc<Records.RestoreReply> Q_RESTORE_REPLY = new("restore reply", "2:path:T|3:version:U", ReplyMaker.One, 56);
    internal static readonly RequestDesc<Records.RestoreReply> Q_RESTORE = new(134, "restore", Page.Whole, "", "", Q_RESTORE_REPLY, false, false, "1:path:?T|2:version:?U", ArgsMaker.One, 75);
    internal static readonly Desc<Records.PinReply> Q_PIN_REPLY = new("pin reply", "2:on_demand:O|3:path:T", ReplyMaker.One, 57);
    internal static readonly RequestDesc<Records.PinReply> Q_PIN = new(135, "pin", Page.Whole, "", "", Q_PIN_REPLY, false, true, "1:path:?T", ArgsMaker.One, 76);
    internal static readonly Desc<Records.UnpinReply> Q_UNPIN_REPLY = new("unpin reply", "2:on_demand:O|3:path:T", ReplyMaker.One, 58);
    internal static readonly RequestDesc<Records.UnpinReply> Q_UNPIN = new(136, "unpin", Page.Whole, "", "", Q_UNPIN_REPLY, false, true, "1:path:?T", ArgsMaker.One, 77);
    internal static readonly Desc<Records.RetentionReply> Q_RETENTION_REPLY = new("retention reply", "2:retention:T", ReplyMaker.One, 59);
    internal static readonly RequestDesc<Records.RetentionReply> Q_RETENTION = new(137, "retention", Page.Whole, "", "", Q_RETENTION_REPLY, false, true, "1:mode:?T", ArgsMaker.One, 78);
    internal static readonly Desc<Records.KeepOldReply> Q_KEEP_OLD_REPLY = new("keep-old reply", "2:keep:T", ReplyMaker.One, 60);
    internal static readonly RequestDesc<Records.KeepOldReply> Q_KEEP_OLD = new(138, "keep-old", Page.Whole, "", "", Q_KEEP_OLD_REPLY, false, true, "1:keep:?T|2:space:?R", ArgsMaker.One, 79);
    internal static readonly Desc<Records.FreeSpaceReply> Q_FREE_SPACE_REPLY = new("free-space reply", "2:bytes:U|3:deleted:?O|4:left:?U|5:objects:U|6:only_here:?@only here|7:unchecked:?O|8:unsure:?LT", ReplyMaker.One, 61);
    internal static readonly RequestDesc<Records.FreeSpaceReply> Q_FREE_SPACE = new(139, "free-space", Page.Whole, "", "", Q_FREE_SPACE_REPLY, false, true, "1:dry_run:?O|2:unnamed:?O|3:delete:?O", ArgsMaker.One, 80);
    internal static readonly Desc<Records.SpaceUsageReply> Q_SPACE_USAGE_REPLY = new("space-usage reply", "2:spaces:L@space usage|3:more:O|4:next:?U", ReplyMaker.One, 62);
    internal static readonly RequestDesc<Records.SpaceUsageReply> Q_SPACE_USAGE = new(140, "space-usage", Page.After, "spaces", "after,limit", Q_SPACE_USAGE_REPLY, false, true, "1:after:?U|2:limit:?U", ArgsMaker.One, 81);
    internal static readonly Desc<Records.HistoryEmptyReply> Q_HISTORY_EMPTY_REPLY = new("history-empty reply", "2:bytes:U|3:left:U|4:objects:U", ReplyMaker.One, 63);
    internal static readonly RequestDesc<Records.HistoryEmptyReply> Q_HISTORY_EMPTY = new(141, "history-empty", Page.Whole, "", "", Q_HISTORY_EMPTY_REPLY, false, true, "1:space:?R", ArgsMaker.One, 82);
    internal static readonly Desc<Records.GuardiansReply> Q_GUARDIANS_REPLY = new("guardians reply", "2:asked:LT|3:changes:L@guardian change|4:copy_full:LT|5:data:O|6:delay:U|7:delay_text:T|8:frozen:O|9:guardians:U|10:names:LT|11:ready:LT|12:recoveries:L@recovery|13:threshold:U", ReplyMaker.One, 64);
    internal static readonly RequestDesc<Records.GuardiansReply> Q_GUARDIANS = new(150, "guardians", Page.Whole, "", "", Q_GUARDIANS_REPLY, false, true, "", ArgsMaker.One, 83);
    internal static readonly Desc<Records.GuardiansSetReply> Q_GUARDIANS_SET_REPLY = new("guardians-set reply", "2:delay:U|3:delay_text:T|4:names:LT|5:pending:O|6:threshold:U", ReplyMaker.One, 65);
    internal static readonly RequestDesc<Records.GuardiansSetReply> Q_GUARDIANS_SET = new(151, "guardians-set", Page.Whole, "", "", Q_GUARDIANS_SET_REPLY, false, true, "1:who:?LR|2:threshold:?U|3:delay:?U|4:words:?T", ArgsMaker.One, 84);
    internal static readonly RequestDesc<Done> Q_GUARDIANS_OBJECT = new(152, "guardians-object", Page.Whole, "", "", Desc.Done, false, true, "1:fingerprint:?T", ArgsMaker.One, 85);
    internal static readonly Desc<Records.GuardiansAskReply> Q_GUARDIANS_ASK_REPLY = new("guardians-ask reply", "2:name:T", ReplyMaker.One, 66);
    internal static readonly RequestDesc<Records.GuardiansAskReply> Q_GUARDIANS_ASK = new(153, "guardians-ask", Page.Whole, "", "", Q_GUARDIANS_ASK_REPLY, false, true, "1:who:?R", ArgsMaker.One, 86);
    internal static readonly Desc<Records.GuardingReply> Q_GUARDING_REPLY = new("guarding reply", "2:accepted:LT|3:asked:LT|4:guarding:L@guarded|5:named_in_change:LT|6:now_ms:U|7:no_longer_needed:L@no longer needed", ReplyMaker.One, 67);
    internal static readonly RequestDesc<Records.GuardingReply> Q_GUARDING = new(154, "guarding", Page.Whole, "", "", Q_GUARDING_REPLY, false, true, "", ArgsMaker.One, 87);
    internal static readonly Desc<Records.GuardingInviteReply> Q_GUARDING_INVITE_REPLY = new("guarding-invite reply", "2:code:T|3:name:T", ReplyMaker.One, 68);
    internal static readonly RequestDesc<Records.GuardingInviteReply> Q_GUARDING_INVITE = new(155, "guarding-invite", Page.Whole, "", "", Q_GUARDING_INVITE_REPLY, false, true, "1:who:?R|2:at:?T", ArgsMaker.One, 88);
    internal static readonly Desc<Records.GuardingAcceptReply> Q_GUARDING_ACCEPT_REPLY = new("guarding-accept reply", "2:already:O|3:name:T|4:persona:B32", ReplyMaker.One, 69);
    internal static readonly RequestDesc<Records.GuardingAcceptReply> Q_GUARDING_ACCEPT = new(156, "guarding-accept", Page.Whole, "", "", Q_GUARDING_ACCEPT_REPLY, false, true, "1:who:?R", ArgsMaker.One, 89);
    internal static readonly Desc<Records.GuardingConfirmChangeReply> Q_GUARDING_CONFIRM_CHANGE_REPLY = new("guarding-confirm-change reply", "2:accepted:LT|3:asked:LT|4:guarding:L@guarded|5:named_in_change:LT|6:now_ms:U|7:no_longer_needed:L@no longer needed", ReplyMaker.One, 70);
    internal static readonly RequestDesc<Records.GuardingConfirmChangeReply> Q_GUARDING_CONFIRM_CHANGE = new(157, "guarding-confirm-change", Page.Whole, "", "", Q_GUARDING_CONFIRM_CHANGE_REPLY, false, true, "1:who:?R|2:fingerprint:?T|3:understood:?O", ArgsMaker.One, 90);
    internal static readonly Desc<Records.GuardingNeverReply> Q_GUARDING_NEVER_REPLY = new("guarding-never reply", "2:accepted:LT|3:asked:LT|4:guarding:L@guarded|5:named_in_change:LT|6:now_ms:U|7:no_longer_needed:L@no longer needed", ReplyMaker.One, 71);
    internal static readonly RequestDesc<Records.GuardingNeverReply> Q_GUARDING_NEVER = new(158, "guarding-never", Page.Whole, "", "", Q_GUARDING_NEVER_REPLY, false, true, "1:who:?R|2:fingerprint:?T", ArgsMaker.One, 91);
    internal static readonly Desc<Records.GuardingCautionReply> Q_GUARDING_CAUTION_REPLY = new("guarding-caution reply", "2:caution:T|3:name:T", ReplyMaker.One, 72);
    internal static readonly RequestDesc<Records.GuardingCautionReply> Q_GUARDING_CAUTION = new(159, "guarding-caution", Page.Whole, "", "", Q_GUARDING_CAUTION_REPLY, false, true, "1:who:?R", ArgsMaker.One, 92);
    internal static readonly Desc<Records.GuardingEndorseReply> Q_GUARDING_ENDORSE_REPLY = new("guarding-endorse reply", "2:accepted:LT|3:asked:LT|4:guarding:L@guarded|5:named_in_change:LT|6:now_ms:U|7:no_longer_needed:L@no longer needed", ReplyMaker.One, 73);
    internal static readonly RequestDesc<Records.GuardingEndorseReply> Q_GUARDING_ENDORSE = new(160, "guarding-endorse", Page.Whole, "", "", Q_GUARDING_ENDORSE_REPLY, false, true, "1:who:?R|2:fingerprint:?T|3:understood:?O", ArgsMaker.One, 93);
    internal static readonly Desc<Records.GuardingConfirmReply> Q_GUARDING_CONFIRM_REPLY = new("guarding-confirm reply", "2:accepted:LT|3:asked:LT|4:guarding:L@guarded|5:named_in_change:LT|6:now_ms:U|7:no_longer_needed:L@no longer needed", ReplyMaker.One, 74);
    internal static readonly RequestDesc<Records.GuardingConfirmReply> Q_GUARDING_CONFIRM = new(161, "guarding-confirm", Page.Whole, "", "", Q_GUARDING_CONFIRM_REPLY, false, true, "1:who:?R|2:fingerprint:?T|3:understood:?O", ArgsMaker.One, 94);
    internal static readonly Desc<Records.RecoverReply> Q_RECOVER_REPLY = new("recover reply", "2:asked:?O|3:confirmed:?U|4:endorsed:?U|5:fingerprint:?T|6:guardians:?U|7:held:?U|8:helper:?O|9:identity:?B32|10:in_effect:?O|11:lost_at:?U|12:lost_devices:?L@lost device|13:pair_again:?L@pair again|14:proposed:?U|16:threshold:?U|17:under_way:O|18:finished:?O|19:words:?T|20:kept_changes:?L@kept change|21:not_heard:?LT", ReplyMaker.One, 75);
    internal static readonly RequestDesc<Records.RecoverReply> Q_RECOVER = new(162, "recover", Page.Whole, "", "", Q_RECOVER_REPLY, false, true, "", ArgsMaker.One, 95);
    internal static readonly Desc<Records.RecoverStartReply> Q_RECOVER_START_REPLY = new("recover-start reply", "2:fingerprint:T|3:identity:?B32", ReplyMaker.One, 76);
    internal static readonly RequestDesc<Records.RecoverStartReply> Q_RECOVER_START = new(163, "recover-start", Page.Whole, "", "", Q_RECOVER_START_REPLY, false, true, "1:code:?T|2:identity:?R", ArgsMaker.One, 96);
    internal static readonly Desc<Records.RecoverInviteReply> Q_RECOVER_INVITE_REPLY = new("recover-invite reply", "2:code:T|3:fingerprint:T", ReplyMaker.One, 77);
    internal static readonly RequestDesc<Records.RecoverInviteReply> Q_RECOVER_INVITE = new(164, "recover-invite", Page.Whole, "", "", Q_RECOVER_INVITE_REPLY, false, true, "1:at:?T", ArgsMaker.One, 97);
    internal static readonly Desc<Records.RecoverLostAtReply> Q_RECOVER_LOST_AT_REPLY = new("recover-lost-at reply", "2:lost_devices:L@lost device", ReplyMaker.One, 78);
    internal static readonly RequestDesc<Records.RecoverLostAtReply> Q_RECOVER_LOST_AT = new(166, "recover-lost-at", Page.Whole, "", "", Q_RECOVER_LOST_AT_REPLY, false, true, "1:lost_at:?U", ArgsMaker.One, 98);
    internal static readonly Desc<Records.RecoverCancelReply> Q_RECOVER_CANCEL_REPLY = new("recover-cancel reply", "2:fingerprint:?T", ReplyMaker.One, 79);
    internal static readonly RequestDesc<Records.RecoverCancelReply> Q_RECOVER_CANCEL = new(167, "recover-cancel", Page.Whole, "", "", Q_RECOVER_CANCEL_REPLY, false, true, "", ArgsMaker.One, 99);
    internal static readonly Desc<Records.RecoverFinishReply> Q_RECOVER_FINISH_REPLY = new("recover-finish reply", "2:account:O|3:lost_devices:L@lost device|4:pair_again:L@pair again|5:words:T|6:not_heard:?LT", ReplyMaker.One, 80);
    internal static readonly RequestDesc<Records.RecoverFinishReply> Q_RECOVER_FINISH = new(168, "recover-finish", Page.Whole, "", "", Q_RECOVER_FINISH_REPLY, false, true, "1:without_account:?O|2:lost_at:?U", ArgsMaker.One, 100);
    internal static readonly Desc<Records.KeepWorkReply> Q_KEEP_WORK_REPLY = new("keep-work reply", "2:kept:U|3:set_aside:L@set aside", ReplyMaker.One, 81);
    internal static readonly RequestDesc<Records.KeepWorkReply> Q_KEEP_WORK = new(169, "keep-work", Page.Whole, "", "", Q_KEEP_WORK_REPLY, false, true, "1:name:?T|2:up_to:?T", ArgsMaker.One, 101);
    internal static readonly RequestDesc<Done> Q_RECOVERY_CHECK = new(170, "recovery-check", Page.Whole, "", "", Desc.Done, false, true, "1:words:?T", ArgsMaker.One, 102);
    internal static readonly Desc<Records.RecoverySheetReply> Q_RECOVERY_SHEET_REPLY = new("recovery-sheet reply", "2:hosts:L@host", ReplyMaker.One, 82);
    internal static readonly RequestDesc<Records.RecoverySheetReply> Q_RECOVERY_SHEET = new(171, "recovery-sheet", Page.Whole, "", "", Q_RECOVERY_SHEET_REPLY, false, true, "", ArgsMaker.One, 103);
    internal static readonly Desc<Records.RestoreFromHostReply> Q_RESTORE_FROM_HOST_REPLY = new("restore-from-host reply", "2:at:T", ReplyMaker.One, 83);
    internal static readonly RequestDesc<Records.RestoreFromHostReply> Q_RESTORE_FROM_HOST = new(172, "restore-from-host", Page.Whole, "", "", Q_RESTORE_FROM_HOST_REPLY, false, true, "1:words:?T|2:at:?T|4:key:?B", ArgsMaker.One, 104);
    internal static readonly Desc<Records.RecoverUndoReply> Q_RECOVER_UNDO_REPLY = new("recover-undo reply", "2:group:B32|3:kept_changes:L@kept change", ReplyMaker.One, 84);
    internal static readonly RequestDesc<Records.RecoverUndoReply> Q_RECOVER_UNDO = new(173, "recover-undo", Page.Whole, "", "", Q_RECOVER_UNDO_REPLY, false, true, "1:to:?B", ArgsMaker.One, 105);
    internal static readonly Desc<Records.RecoverKeptSeenReply> Q_RECOVER_KEPT_SEEN_REPLY = new("recover-kept-seen reply", "2:kept_changes:L@kept change", ReplyMaker.One, 85);
    internal static readonly RequestDesc<Records.RecoverKeptSeenReply> Q_RECOVER_KEPT_SEEN = new(174, "recover-kept-seen", Page.Whole, "", "", Q_RECOVER_KEPT_SEEN_REPLY, false, true, "1:to:?LB", ArgsMaker.One, 106);
    internal static readonly Desc<Records.RecoverStopWaitingReply> Q_RECOVER_STOP_WAITING_REPLY = new("recover-stop-waiting reply", "2:not_heard:LT|3:stopped:LT", ReplyMaker.One, 86);
    internal static readonly RequestDesc<Records.RecoverStopWaitingReply> Q_RECOVER_STOP_WAITING = new(175, "recover-stop-waiting", Page.Whole, "", "", Q_RECOVER_STOP_WAITING_REPLY, false, true, "1:all:?O|2:who:?R", ArgsMaker.One, 107);
    internal static readonly Desc<Records.RouterReply> Q_ROUTER_REPLY = new("router reply", "2:error:?T|3:everywhere:O|4:external:?T|5:named:LT|6:network:@network|7:on:O|8:protocol:?T|9:seconds_left:?U|10:this_device:O", ReplyMaker.One, 87);
    internal static readonly RequestDesc<Records.RouterReply> Q_ROUTER = new(180, "router", Page.Whole, "", "", Q_ROUTER_REPLY, false, true, "1:on:?O|2:this_device:?O", ArgsMaker.One, 108);
    internal static readonly Desc<Records.BluetoothReply> Q_BLUETOOTH_REPLY = new("bluetooth reply", "2:available:?O|3:channels_in:U|4:error:?T|5:mode:T|6:on:O|7:psm:?U|8:radio:?T|9:recognized:U|10:seen:U|11:why_not:?T|12:windows:U|13:too_old:?O", ReplyMaker.One, 88);
    internal static readonly RequestDesc<Records.BluetoothReply> Q_BLUETOOTH = new(181, "bluetooth", Page.Whole, "", "", Q_BLUETOOTH_REPLY, false, true, "1:mode:?T", ArgsMaker.One, 109);
    internal static readonly Desc<Records.NetworkReply> Q_NETWORK_REPLY = new("network reply", "2:answered:?O|3:ask:O|4:known:O|5:mine:O|6:name:?T|7:router:?T|8:routers:O", ReplyMaker.One, 89);
    internal static readonly RequestDesc<Records.NetworkReply> Q_NETWORK = new(182, "network", Page.Whole, "", "", Q_NETWORK_REPLY, false, true, "1:mine:?O|2:name:?T", ArgsMaker.One, 110);
    internal static readonly Desc<Records.HostReply> Q_HOST_REPLY = new("host reply", "2:hosts:L@host|3:warnings:LT", ReplyMaker.One, 90);
    internal static readonly RequestDesc<Records.HostReply> Q_HOST = new(183, "host", Page.Whole, "", "", Q_HOST_REPLY, false, true, "1:addresses:?LT", ArgsMaker.One, 111);
    internal static readonly Desc<Records.HostOffReply> Q_HOST_OFF_REPLY = new("host-off reply", "2:hosts:L@host", ReplyMaker.One, 91);
    internal static readonly RequestDesc<Records.HostOffReply> Q_HOST_OFF = new(184, "host-off", Page.Whole, "", "", Q_HOST_OFF_REPLY, false, true, "", ArgsMaker.One, 112);
    internal static readonly Desc<Records.PeerAddReply> Q_PEER_ADD_REPLY = new("peer-add reply", "2:addr:T", ReplyMaker.One, 92);
    internal static readonly RequestDesc<Records.PeerAddReply> Q_PEER_ADD = new(185, "peer-add", Page.Whole, "", "", Q_PEER_ADD_REPLY, false, true, "1:addr:?T", ArgsMaker.One, 113);
    internal static readonly RequestDesc<Done> Q_PEER_REMOVE = new(186, "peer-remove", Page.Whole, "", "", Desc.Done, false, true, "1:addr:?T", ArgsMaker.One, 114);
    internal static readonly Desc<Records.PeerListReply> Q_PEER_LIST_REPLY = new("peer-list reply", "2:peers:L@peer|3:more:O|4:next:?U", ReplyMaker.One, 93);
    internal static readonly RequestDesc<Records.PeerListReply> Q_PEER_LIST = new(187, "peer-list", Page.After, "peers", "after,limit", Q_PEER_LIST_REPLY, false, true, "1:after:?U|2:limit:?U", ArgsMaker.One, 115);
    internal static readonly Desc<Records.HostOfferReply> Q_HOST_OFFER_REPLY = new("host-offer reply", "2:devices:LT|3:sees:T|4:on:L@hostable", ReplyMaker.One, 94);
    internal static readonly RequestDesc<Records.HostOfferReply> Q_HOST_OFFER = new(188, "host-offer", Page.Whole, "", "", Q_HOST_OFFER_REPLY, false, false, "1:who:?R|2:devices:?LT|3:envelopes:?U|4:relay_mb:?U", ArgsMaker.One, 116);
    internal static readonly Desc<Records.HostAcceptReply> Q_HOST_ACCEPT_REPLY = new("host-accept reply", "2:sees:T", ReplyMaker.One, 95);
    internal static readonly RequestDesc<Records.HostAcceptReply> Q_HOST_ACCEPT = new(189, "host-accept", Page.Whole, "", "", Q_HOST_ACCEPT_REPLY, false, false, "1:who:?R", ArgsMaker.One, 117);
    internal static readonly Desc<Records.HostEndReply> Q_HOST_END_REPLY = new("host-end reply", "2:ended:O", ReplyMaker.One, 96);
    internal static readonly RequestDesc<Records.HostEndReply> Q_HOST_END = new(190, "host-end", Page.Whole, "", "", Q_HOST_END_REPLY, false, false, "1:who:?R", ArgsMaker.One, 118);
    internal static readonly Desc<Records.HostingReply> Q_HOSTING_REPLY = new("hosting reply", "2:can:LT|3:hosting:L@hosting|4:why_not:?T|5:devices:L@hostable", ReplyMaker.One, 97);
    internal static readonly RequestDesc<Records.HostingReply> Q_HOSTING = new(191, "hosting", Page.Whole, "", "", Q_HOSTING_REPLY, false, false, "", ArgsMaker.One, 119);
    internal static readonly Desc<Records.AppQuestionsReply> Q_APP_QUESTIONS_REPLY = new("app-questions reply", "2:questions:L@app question|3:more:O|4:next:?U", ReplyMaker.One, 98);
    internal static readonly RequestDesc<Records.AppQuestionsReply> Q_APP_QUESTIONS = new(220, "app-questions", Page.After, "questions", "after,limit", Q_APP_QUESTIONS_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 120);
    internal static readonly RequestDesc<Done> Q_APP_ANSWER = new(221, "app-answer", Page.Whole, "", "", Desc.Done, false, false, "1:id:?U|2:yes:?O|3:people:?LR|4:role:?T", ArgsMaker.One, 121);
    internal static readonly Desc<Records.ApprovalsReply> Q_APPROVALS_REPLY = new("approvals reply", "2:approvals:L@approval|3:more:O|4:next:?U", ReplyMaker.One, 99);
    internal static readonly RequestDesc<Records.ApprovalsReply> Q_APPROVALS = new(222, "approvals", Page.After, "approvals", "after,limit", Q_APPROVALS_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 122);
    internal static readonly RequestDesc<Done> Q_APPROVAL_REVOKE = new(223, "approval-revoke", Page.Whole, "", "", Desc.Done, false, false, "1:id:?R", ArgsMaker.One, 123);
    internal static readonly Desc<Records.AppOffersReply> Q_APP_OFFERS_REPLY = new("app-offers reply", "2:offers:L@app offer|3:more:O|4:next:?U", ReplyMaker.One, 100);
    internal static readonly RequestDesc<Records.AppOffersReply> Q_APP_OFFERS = new(224, "app-offers", Page.After, "offers", "after,limit", Q_APP_OFFERS_REPLY, false, false, "1:after:?U|2:limit:?U", ArgsMaker.One, 124);
    internal static readonly Desc<Records.AppJoinReply> Q_APP_JOIN_REPLY = new("app-join reply", "2:space:B32|3:name:T", ReplyMaker.One, 101);
    internal static readonly RequestDesc<Records.AppJoinReply> Q_APP_JOIN = new(225, "app-join", Page.Whole, "", "", Q_APP_JOIN_REPLY, false, false, "1:space:?R", ArgsMaker.One, 125);
    internal static readonly Desc<Records.WakeReply> Q_WAKE_REPLY = new("wake reply", "2:checking:U", ReplyMaker.One, 102);
    internal static readonly RequestDesc<Records.WakeReply> Q_WAKE = new(226, "wake", Page.Whole, "", "", Q_WAKE_REPLY, false, false, "", ArgsMaker.One, 126);
    internal static readonly Desc<Records.DeletedReply> Q_DELETED_REPLY = new("deleted reply", "2:files:L@deleted file|3:path:T|4:more:O|5:next:?U", ReplyMaker.One, 103);
    internal static readonly RequestDesc<Records.DeletedReply> Q_DELETED = new(227, "deleted", Page.After, "files", "after,limit", Q_DELETED_REPLY, false, false, "1:path:?T|2:after:?U|3:limit:?U|4:hidden:?O", ArgsMaker.One, 127);
    internal static readonly Desc<Records.UndeleteReply> Q_UNDELETE_REPLY = new("undelete reply", "2:id:B16|3:path:T", ReplyMaker.One, 104);
    internal static readonly RequestDesc<Records.UndeleteReply> Q_UNDELETE = new(228, "undelete", Page.Whole, "", "", Q_UNDELETE_REPLY, false, false, "1:path:?T|2:id:?R", ArgsMaker.One, 128);
    internal static readonly MessageDesc<Records.CallMedia.Audio> F_AUDIO = new(1, "audio", "1:audio:B|3:from:?B8", MessageMaker.One, 0);
    internal static readonly MessageDesc<Records.CallMedia.Frame> F_FRAME = new(2, "frame", "1:frame:B|2:format:B32|3:from:?B8|4:size:?U", MessageMaker.One, 1);
    internal static readonly MessageDesc<Records.CallMedia.Viewport> F_VIEWPORT = new(3, "viewport", "1:width:U|2:height:U|3:from:?B8", MessageMaker.One, 2);
    internal static readonly MessageDesc<Records.CallMedia.Level> F_LEVEL = new(4, "level", "1:level:U|3:from:?B8", MessageMaker.One, 3);
    internal static readonly MessageDesc<Records.CallMedia.Asked> F_ASKED = new(5, "asked", "1:small:O|2:large:O", MessageMaker.One, 4);
    internal static readonly MessageDesc<Records.CallMedia.Key> F_KEY = new(6, "key", "3:from:?B8|4:size:U", MessageMaker.One, 5);
    internal static readonly MessageDesc<Records.CallMedia.Camera> F_CAMERA = new(7, "camera", "1:camera:O", MessageMaker.One, 6);
    internal static readonly MessageDesc<Records.Watch.Changed> E_CHANGED = new(1, "changed", "1:seq:U", MessageMaker.One, 7);
    internal static readonly Desc<Records.Program.Store> P_STORE = new("--store", "2:holds:@data held|3:refusal:?T|4:store:T|5:written_by:?T", ReplyMaker.One, 105);
    internal static readonly Desc<Records.Program.Clear> P_CLEAR = new("--clear", "", ReplyMaker.One, 106);
    internal static readonly Desc<Done> ERROR = new("error", "1:why:T|2:at:?U|3:id:?B", DoneMaker.One, 0);

    private static readonly Dictionary<string, Desc> ByName = new()
    {
        ["app offer"] = R_APP_OFFER,
        ["app question"] = R_APP_QUESTION,
        ["approval"] = R_APPROVAL,
        ["attachment"] = R_ATTACHMENT,
        ["bluetooth"] = R_BLUETOOTH,
        ["call"] = R_CALL,
        ["call ended"] = R_CALL_ENDED,
        ["conditions"] = R_CONDITIONS,
        ["conflict"] = R_CONFLICT,
        ["contact"] = R_CONTACT,
        ["contact reach"] = R_CONTACT_REACH,
        ["contact's device"] = R_CONTACT_S_DEVICE,
        ["conversation"] = R_CONVERSATION,
        ["copies"] = R_COPIES,
        ["data held"] = R_DATA_HELD,
        ["deleted file"] = R_DELETED_FILE,
        ["device"] = R_DEVICE,
        ["endpoint"] = R_ENDPOINT,
        ["fetch"] = R_FETCH,
        ["file"] = R_FILE,
        ["frames"] = R_FRAMES,
        ["group"] = R_GROUP,
        ["group change"] = R_GROUP_CHANGE,
        ["group reach"] = R_GROUP_REACH,
        ["group shown"] = R_GROUP_SHOWN,
        ["guarded"] = R_GUARDED,
        ["guardian change"] = R_GUARDIAN_CHANGE,
        ["holder"] = R_HOLDER,
        ["host"] = R_HOST,
        ["hostable"] = R_HOSTABLE,
        ["hosting"] = R_HOSTING,
        ["inspection"] = R_INSPECTION,
        ["introduction"] = R_INTRODUCTION,
        ["invitation"] = R_INVITATION,
        ["kept change"] = R_KEPT_CHANGE,
        ["known path"] = R_KNOWN_PATH,
        ["last message"] = R_LAST_MESSAGE,
        ["lost device"] = R_LOST_DEVICE,
        ["member"] = R_MEMBER,
        ["message"] = R_MESSAGE,
        ["met"] = R_MET,
        ["nearby"] = R_NEARBY,
        ["network"] = R_NETWORK,
        ["no longer needed"] = R_NO_LONGER_NEEDED,
        ["offer"] = R_OFFER,
        ["old versions"] = R_OLD_VERSIONS,
        ["only here"] = R_ONLY_HERE,
        ["pair again"] = R_PAIR_AGAIN,
        ["pairing"] = R_PAIRING,
        ["peer"] = R_PEER,
        ["place"] = R_PLACE,
        ["progress"] = R_PROGRESS,
        ["reach seen"] = R_REACH_SEEN,
        ["reaction"] = R_REACTION,
        ["recovery"] = R_RECOVERY,
        ["redial"] = R_REDIAL,
        ["rejoin"] = R_REJOIN,
        ["relayed for"] = R_RELAYED_FOR,
        ["role change"] = R_ROLE_CHANGE,
        ["router"] = R_ROUTER,
        ["set aside"] = R_SET_ASIDE,
        ["space"] = R_SPACE,
        ["space usage"] = R_SPACE_USAGE,
        ["sparing"] = R_SPARING,
        ["step"] = R_STEP,
        ["succession"] = R_SUCCESSION,
        ["unreadable"] = R_UNREADABLE,
        ["version"] = R_VERSION,
        ["voice"] = R_VOICE,
    };

    /// <summary>The record of this name in the tables, for the fields that hold one.</summary>
    internal static Desc Named(string name) =>
        ByName.GetValueOrDefault(name) ?? throw new InvalidOperationException($"no record {name}");

    /// <summary>Every request answered, by number.</summary>
    internal static readonly IReadOnlyList<RequestDesc> Requests =
    [
        Q_HELLO,
        Q_STATUS,
        Q_WATCH,
        Q_STOP,
        Q_RELOAD,
        Q_CONDITIONS,
        Q_NETWORK_CHANGED,
        Q_SETUP_BEGIN,
        Q_SETUP_FINISH,
        Q_ME,
        Q_DEVICES,
        Q_DEVICE_RENAME,
        Q_REMOVE_DEVICE,
        Q_PAIR_SHOW,
        Q_PAIR_STATUS,
        Q_PAIR_TYPE,
        Q_CONTACTS,
        Q_CONTACT,
        Q_CONTACT_STATUS,
        Q_CONVERSATIONS,
        Q_MESSAGES,
        Q_SAY,
        Q_SAVE_ATTACHMENT,
        Q_EDIT_MESSAGE,
        Q_DELETE_MESSAGE,
        Q_REACT,
        Q_MARK_READ,
        Q_READ_MARKERS,
        Q_INVITE,
        Q_ACCEPT,
        Q_INVITATIONS,
        Q_CANCEL_INVITATION,
        Q_INTRODUCTIONS,
        Q_INTRODUCE,
        Q_INTRODUCTION_ACCEPT,
        Q_INTRODUCTION_DECLINE,
        Q_GROUPS,
        Q_GROUP_CREATE,
        Q_GROUP_JOIN,
        Q_GROUP_DECLINE,
        Q_GROUP_LEAVE,
        Q_GROUP_REACH,
        Q_GROUP_ADD,
        Q_GROUP_REMOVE,
        Q_GROUP_MEMBERS,
        Q_GROUP_SET,
        Q_GROUP_MEMBER,
        Q_GROUP_CONNECT,
        Q_GROUP_ROLE,
        Q_GROUP_POST_AGAIN,
        Q_GROUP_MOVED_SEEN,
        Q_GROUP_CONFIRM_MOVE,
        Q_GROUP_LEAVING,
        Q_GROUP_REJOIN,
        Q_CALL,
        Q_CALL_START,
        Q_CALL_ANSWER,
        Q_CALL_END,
        Q_CALL_MEDIA,
        Q_CLIP_COPY,
        Q_CLIP,
        Q_FILES,
        Q_MKDIR,
        Q_MOVE,
        Q_REMOVE,
        Q_COPY,
        Q_PUT,
        Q_SAVE,
        Q_WRITE,
        Q_SHARE,
        Q_MOUNT,
        Q_UNMOUNT,
        Q_FLUSH,
        Q_CONFLICTS,
        Q_HISTORY,
        Q_RESTORE,
        Q_PIN,
        Q_UNPIN,
        Q_RETENTION,
        Q_KEEP_OLD,
        Q_FREE_SPACE,
        Q_SPACE_USAGE,
        Q_HISTORY_EMPTY,
        Q_GUARDIANS,
        Q_GUARDIANS_SET,
        Q_GUARDIANS_OBJECT,
        Q_GUARDIANS_ASK,
        Q_GUARDING,
        Q_GUARDING_INVITE,
        Q_GUARDING_ACCEPT,
        Q_GUARDING_CONFIRM_CHANGE,
        Q_GUARDING_NEVER,
        Q_GUARDING_CAUTION,
        Q_GUARDING_ENDORSE,
        Q_GUARDING_CONFIRM,
        Q_RECOVER,
        Q_RECOVER_START,
        Q_RECOVER_INVITE,
        Q_RECOVER_LOST_AT,
        Q_RECOVER_CANCEL,
        Q_RECOVER_FINISH,
        Q_KEEP_WORK,
        Q_RECOVERY_CHECK,
        Q_RECOVERY_SHEET,
        Q_RESTORE_FROM_HOST,
        Q_RECOVER_UNDO,
        Q_RECOVER_KEPT_SEEN,
        Q_RECOVER_STOP_WAITING,
        Q_ROUTER,
        Q_BLUETOOTH,
        Q_NETWORK,
        Q_HOST,
        Q_HOST_OFF,
        Q_PEER_ADD,
        Q_PEER_REMOVE,
        Q_PEER_LIST,
        Q_HOST_OFFER,
        Q_HOST_ACCEPT,
        Q_HOST_END,
        Q_HOSTING,
        Q_APP_QUESTIONS,
        Q_APP_ANSWER,
        Q_APPROVALS,
        Q_APPROVAL_REVOKE,
        Q_APP_OFFERS,
        Q_APP_JOIN,
        Q_WAKE,
        Q_DELETED,
        Q_UNDELETE,
    ];
}

/// <summary>Every status a reply's key 0 may be, by its name (`apps.md`, Errors).</summary>
public static class Statuses
{
    public const long Ok = 0;
    public const long Failed = 1;
    public const long Malformed = 2;
    public const long UnknownRequest = 3;
    public const long TooLarge = 4;
    public const long NeedsWords = 5;
    public const long NeedsFor = 6;
}

internal sealed class RecordMaker : Maker
{
    internal static readonly RecordMaker One = new();

    internal override WireRecord Make(int id, Slot[] v) => id switch
    {
        0 => new Records.AppOffer((string?)v[0].O, (string)v[1].O!, (string)v[2].O!, (string?)v[3].O, (byte[])v[4].O!),
        1 => new Records.AppQuestion((string)v[0].O!, v[1].N, (string)v[2].O!, (string)v[3].O!, (string?)v[4].O, (string)v[5].O!),
        2 => new Records.Approval(v[0].Bool, (string)v[1].O!, (string?)v[2].O, (byte[])v[3].O!, (byte[])v[4].O!, (string)v[5].O!, (string)v[6].O!, v[7].Bool, v[8].Bool),
        3 => new Records.Attachment((string)v[0].O!, v[1].OptN, (string)v[2].O!),
        4 => new Records.Bluetooth(v[0].OptBool, v[1].N, (string?)v[2].O, (string)v[3].O!, v[4].Bool, v[5].OptN, (string?)v[6].O, v[7].N, v[8].N, (string?)v[9].O, v[10].N, v[11].OptBool),
        5 => new Records.Call((Records.Frames?)v[0].O, (byte[]?)v[1].O, (byte[])v[2].O!, v[3].OptN, (string)v[4].O!, (IReadOnlyList<byte[]>?)v[5].O, v[6].OptN, (string?)v[7].O, v[8].OptN, (string)v[9].O!, (IReadOnlyList<byte[]>?)v[10].O, (byte[])v[11].O!, (IReadOnlyList<Records.Voice>?)v[12].O, (IReadOnlyList<byte[]>?)v[13].O, v[14].OptBool, (Records.Member?)v[15].O, (IReadOnlyList<Records.Member>?)v[16].O, v[17].OptBool, (Records.GroupReach?)v[18].O, v[19].OptBool),
        6 => new Records.CallEnded((byte[]?)v[0].O, (string)v[1].O!, (byte[])v[2].O!, (string)v[3].O!, (byte[])v[4].O!, v[5].OptN),
        7 => new Records.Conditions(v[0].Bool, v[1].Bool, v[2].OptBool),
        8 => new Records.Conflict((IReadOnlyList<string>)v[0].O!, v[1].Bool, (string)v[2].O!, (IReadOnlyList<Records.Version>)v[3].O!),
        9 => new Records.Contact((string)v[0].O!, v[1].Bool, (byte[])v[2].O!, v[3].Bool, (Records.Met?)v[4].O, (string)v[5].O!, v[6].Bool, v[7].Bool, (string?)v[8].O, (string?)v[9].O, v[10].Bool, v[11].Bool, (string?)v[12].O, v[13].Bool, v[14].OptN, v[15].OptBool, v[16].OptN, (string?)v[17].O),
        10 => new Records.ContactReach((IReadOnlyList<string>)v[0].O!, v[1].Bool, v[2].Bool, v[3].Bool),
        11 => new Records.ContactsDevice((string?)v[0].O, v[1].OptN, v[2].OptN, (string?)v[3].O, v[4].OptN, v[5].Bool, (byte[])v[6].O!, v[7].Bool, v[8].OptN, (string?)v[9].O, v[10].OptN, v[11].OptN, (string?)v[12].O, v[13].OptN, (string?)v[14].O, (string?)v[15].O, (Records.Unreadable?)v[16].O, v[17].OptN, (Records.KnownPath?)v[18].O, v[19].Bool),
        12 => new Records.Conversation(v[0].Bool, (byte[])v[1].O!, v[2].Bool, (Records.LastMessage?)v[3].O, (string)v[4].O!, v[5].Bool, v[6].Bool, (string?)v[7].O, (Records.ContactReach)v[8].O!, v[9].Bool, (string?)v[10].O, v[11].Bool, v[12].N),
        13 => new Records.Copies(v[0].N, v[1].N, v[2].N, (IReadOnlyList<Records.Holder>)v[3].O!, v[4].N, v[5].N, v[6].N),
        14 => new Records.DataHeld(v[0].N, v[1].Bool, v[2].N, v[3].N, v[4].N, v[5].Bool, v[6].N, v[7].N, v[8].N),
        15 => new Records.DeletedFile((string?)v[0].O, v[1].Bool, (byte[])v[2].O!, v[3].OptBool, (string)v[4].O!, v[5].OptN, v[6].OptN),
        16 => new Records.Device((string?)v[0].O, (string?)v[1].O, (Records.Fetch?)v[2].O, (byte[])v[3].O!, (string)v[4].O!, v[5].Bool, (string)v[6].O!, v[7].Bool, (string?)v[8].O, (Records.Unreadable?)v[9].O, v[10].OptN, v[11].OptN),
        17 => new Records.Endpoint((string)v[0].O!, v[1].Bool, v[2].Bool, (string?)v[3].O),
        18 => new Records.Fetch(v[0].N, v[1].N, v[2].N, v[3].N),
        19 => new Records.File((string?)v[0].O, v[1].OptBool, v[2].Bool, v[3].OptBool, (string)v[4].O!, v[5].OptN, v[6].OptN, v[7].OptN, (byte[]?)v[8].O, (byte[]?)v[9].O),
        20 => new Records.Frames(v[0].N, v[1].N),
        21 => new Records.Group(v[0].Bool, (IReadOnlyList<byte[]>)v[1].O!, (IReadOnlyList<Records.GroupChange>)v[2].O!, (string?)v[3].O, (byte[])v[4].O!, v[5].N, v[6].Bool, (Records.LastMessage?)v[7].O, v[8].N, (Records.GroupChange?)v[9].O, (string)v[10].O!, v[11].N, v[12].Bool, (Records.GroupReach)v[13].O!, (string?)v[14].O, v[15].N, (byte[]?)v[16].O, (IReadOnlyList<byte[]>?)v[17].O, (IReadOnlyList<Records.GroupChange>?)v[18].O, v[19].OptBool, (Records.CallEnded?)v[20].O),
        22 => new Records.GroupChange(v[0].OptN, (string?)v[1].O, (byte[]?)v[2].O, (IReadOnlyList<Records.RoleChange>)v[3].O!, v[4].OptN, (IReadOnlyList<string>)v[5].O!, (string?)v[6].O, (byte[]?)v[7].O),
        23 => new Records.GroupReach((IReadOnlyList<string>)v[0].O!, v[1].Bool, v[2].Bool, v[3].Bool, v[4].Bool, v[5].Bool, v[6].Bool, (IReadOnlyList<string>)v[7].O!, (IReadOnlyList<string>)v[8].O!, (IReadOnlyList<string>?)v[9].O),
        24 => new Records.GroupShown((byte[])v[0].O!, (string)v[1].O!, (IReadOnlyList<string>)v[2].O!),
        25 => new Records.Guarded(v[0].Bool, (IReadOnlyList<Records.GuardianChange>)v[1].O!, v[2].N, (string)v[3].O!, v[4].N, v[5].N, (byte[])v[6].O!, (string)v[7].O!, (IReadOnlyList<string>)v[8].O!, (byte[])v[9].O!, (string?)v[10].O, (IReadOnlyList<Records.Recovery>)v[11].O!, v[12].N, v[13].N, (string?)v[14].O),
        26 => new Records.GuardianChange((string?)v[0].O, v[1].N, (string)v[2].O!, v[3].OptN, v[4].N, v[5].OptBool, v[6].N, (string)v[7].O!, (string)v[8].O!, v[9].N, (byte[])v[10].O!, v[11].OptBool, (IReadOnlyList<string>?)v[12].O, v[13].OptN, v[14].OptBool, v[15].Bool, v[16].N, v[17].OptN),
        27 => new Records.Holder(v[0].Bool, v[1].Bool, (byte[])v[2].O!, v[3].OptN, v[4].OptN, v[5].OptN, v[6].N, (string)v[7].O!, v[8].Bool, (string?)v[9].O, (string)v[10].O!, v[11].Bool),
        28 => new Records.Host((IReadOnlyList<string>)v[0].O!, (string)v[1].O!, (byte[])v[2].O!),
        29 => new Records.Hostable((string)v[0].O!, v[1].Bool, (string)v[2].O!, (IReadOnlyList<string>)v[3].O!),
        30 => new Records.Hosting(v[0].Bool, (IReadOnlyList<string>)v[1].O!, v[2].Bool, v[3].OptN, v[4].Bool, (string)v[5].O!, v[6].OptN, (string)v[7].O!, v[8].OptN, (byte[])v[9].O!, (IReadOnlyList<Records.Hostable>)v[10].O!, v[11].OptN, (byte[]?)v[12].O, v[13].OptN, v[14].OptN, (byte[]?)v[15].O, v[16].Bool),
        31 => new Records.Inspection(v[0].Bool, v[1].OptN),
        32 => new Records.Introduction((string)v[0].O!, (string?)v[1].O, (byte[])v[2].O!, (string)v[3].O!, (string)v[4].O!, (string?)v[5].O),
        33 => new Records.Invitation(v[0].Bool, v[1].Bool, v[2].Bool, (byte[])v[3].O!, v[4].OptN, (string?)v[5].O, v[6].Bool, v[7].N, v[8].N),
        34 => new Records.KeptChange(v[0].OptN, (string)v[1].O!, v[2].Bool, (string?)v[3].O, (byte[])v[4].O!, (string?)v[5].O, (string)v[6].O!, (IReadOnlyList<Records.RoleChange>)v[7].O!, (IReadOnlyList<string>)v[8].O!, (byte[])v[9].O!, (string)v[10].O!, (byte[]?)v[11].O),
        35 => new Records.KnownPath((string)v[0].O!, v[1].Bool, v[2].OptN, v[3].N, v[4].N, v[5].N, v[6].N),
        36 => new Records.LastMessage((string?)v[0].O, v[1].Bool, (string)v[2].O!, v[3].OptN),
        37 => new Records.LostDevice((byte[])v[0].O!, (string?)v[1].O, v[2].OptN),
        38 => new Records.Member(v[0].Bool, (byte[])v[1].O!, v[2].Bool, v[3].Bool, (string)v[4].O!, v[5].OptBool, (string?)v[6].O, (string)v[7].O!, (string?)v[8].O, (string?)v[9].O, v[10].OptBool, v[11].Bool, (string?)v[12].O, v[13].OptBool, (string?)v[14].O),
        39 => new Records.Message((IReadOnlyList<Records.Attachment>)v[0].O!, v[1].Bool, (string?)v[2].O, (byte[])v[3].O!, v[4].Bool, (string?)v[5].O, (IReadOnlyList<Records.Reaction>)v[6].O!, v[7].OptN, (byte[]?)v[8].O, (string?)v[9].O, (string)v[10].O!, v[11].OptN),
        40 => new Records.Met((string?)v[0].O, (string?)v[1].O, (string)v[2].O!, (string?)v[3].O),
        41 => new Records.Nearby(v[0].Bool, v[1].Bool),
        42 => new Records.Network(v[0].OptBool, v[1].Bool, v[2].Bool, v[3].Bool, (string?)v[4].O, (string?)v[5].O, v[6].Bool),
        43 => new Records.NoLongerNeeded(v[0].N, (byte[])v[1].O!, (string)v[2].O!, (string)v[3].O!),
        44 => new Records.Offer((string)v[0].O!, (byte[])v[1].O!, v[2].N, (string)v[3].O!, v[4].Bool, (Records.GroupReach)v[5].O!, v[6].OptBool, (Records.CallEnded?)v[7].O),
        45 => new Records.OldVersions(v[0].OptN, v[1].OptN, (string)v[2].O!, (Records.OnlyHere?)v[3].O, v[4].OptBool),
        46 => new Records.OnlyHere(v[0].N, v[1].N),
        47 => new Records.PairAgain((byte[])v[0].O!, (string?)v[1].O),
        48 => new Records.Pairing((string?)v[0].O, (string?)v[1].O, (string?)v[2].O, (string)v[3].O!, (string?)v[4].O),
        49 => new Records.Peer((string)v[0].O!, (string?)v[1].O),
        50 => new Records.Place((string)v[0].O!, (string?)v[1].O, (byte[]?)v[2].O, (byte[]?)v[3].O),
        51 => new Records.Progress(v[0].N, v[1].N, v[2].N, v[3].N, (string?)v[4].O, v[5].N),
        52 => new Records.ReachSeen((byte[]?)v[0].O, (IReadOnlyList<Records.Endpoint>)v[1].O!, (byte[])v[2].O!, v[3].Bool, v[4].Bool),
        53 => new Records.Reaction(v[0].N, v[1].Bool, (string)v[2].O!),
        54 => new Records.Recovery((string?)v[0].O, v[1].OptN, v[2].N, v[3].OptBool, v[4].N, v[5].OptBool, (string)v[6].O!, (byte[]?)v[7].O, v[8].Bool, v[9].OptBool, v[10].Bool, v[11].OptBool),
        55 => new Records.Redial(v[0].Bool, v[1].Bool, (Records.Sparing?)v[2].O),
        56 => new Records.Rejoin((byte[])v[0].O!, v[1].N, (string)v[2].O!),
        57 => new Records.RelayedFor((string)v[0].O!, (byte[])v[1].O!, (string)v[2].O!, (byte[])v[3].O!),
        58 => new Records.RoleChange((string)v[0].O!, (string)v[1].O!, (string)v[2].O!),
        59 => new Records.Router((string?)v[0].O, v[1].Bool, (string?)v[2].O, (IReadOnlyList<string>)v[3].O!, (Records.Network)v[4].O!, v[5].Bool, (string?)v[6].O, v[7].OptN, v[8].Bool),
        60 => new Records.SetAside((byte[])v[0].O!, (byte[])v[1].O!, v[2].OptN),
        61 => new Records.Space(v[0].N, (byte[])v[1].O!, (string)v[2].O!, v[3].N, v[4].N),
        62 => new Records.SpaceUsage(v[0].Bool, v[1].N, v[2].OptN, v[3].N, v[4].N, (string)v[5].O!, (string)v[6].O!, (byte[])v[7].O!),
        63 => new Records.Sparing(v[0].N, v[1].N),
        64 => new Records.Step(v[0].N, v[1].OptBool, (string)v[2].O!),
        65 => new Records.Succession((string)v[0].O!, (string)v[1].O!),
        66 => new Records.Unreadable((string)v[0].O!, v[1].N, (string)v[2].O!, v[3].N, v[4].Bool, (string?)v[5].O),
        67 => new Records.Version(v[0].OptBool, (string)v[1].O!, v[2].OptBool, v[3].OptN, v[4].OptN, v[5].OptN, (string?)v[6].O),
        68 => new Records.Voice(v[0].Bool, (byte[])v[1].O!, (string)v[2].O!, (string?)v[3].O, (byte[])v[4].O!, v[5].Bool, v[6].Bool),
        _ => throw new InvalidOperationException($"no record {id}"),
    };
}

internal sealed class ReplyMaker : Maker
{
    internal static readonly ReplyMaker One = new();

    internal override WireRecord Make(int id, Slot[] v) => id switch
    {
        0 => new Records.HelloReply(v[0].N, (string)v[1].O!),
        1 => new Records.StatusReply((Records.Bluetooth)v[0].O!, v[1].N, (Records.Conditions)v[2].O!, v[3].N, (Records.Copies?)v[4].O, (IReadOnlyList<Records.Device>)v[5].O!, v[6].Bool, (string)v[7].O!, v[8].OptN, (byte[]?)v[9].O, (byte[]?)v[10].O, (Records.Inspection)v[11].O!, (IReadOnlyList<string>)v[12].O!, (string)v[13].O!, (string?)v[14].O, (string?)v[15].O, (string?)v[16].O, v[17].OptN, (string)v[18].O!, (Records.Network)v[19].O!, v[20].N, v[21].N, (Records.OldVersions)v[22].O!, (Records.Pairing?)v[23].O, (IReadOnlyList<string>)v[24].O!, v[25].Bool, (Records.Progress)v[26].O!, v[27].Bool, v[28].Bool, (string)v[29].O!, (Records.Router)v[30].O!, (IReadOnlyList<Records.Space>)v[31].O!, v[32].N, v[33].Bool, v[34].OptN, (Records.Redial)v[35].O!, (IReadOnlyList<string>)v[36].O!),
        2 => new Records.ConditionsReply(v[0].Bool, v[1].Bool, v[2].OptBool),
        3 => new Records.NetworkChangedReply(v[0].N),
        4 => new Records.SetupBeginReply((IReadOnlyList<long>)v[0].O!, (IReadOnlyList<string>)v[1].O!),
        5 => new Records.SetupFinishReply((string)v[0].O!, (string)v[1].O!),
        6 => new Records.MeReply((string)v[0].O!, v[1].Bool),
        7 => new Records.DevicesReply((IReadOnlyList<Records.Device>)v[0].O!, v[1].Bool, v[2].OptN),
        8 => new Records.DeviceRenameReply((byte[])v[0].O!, (string)v[1].O!),
        9 => new Records.RemoveDeviceReply(v[0].N, (string)v[1].O!),
        10 => new Records.PairShowReply((IReadOnlyList<string>)v[0].O!, (string)v[1].O!),
        11 => new Records.PairStatusReply((string?)v[0].O, (string?)v[1].O, (string?)v[2].O, v[3].OptBool, (string)v[4].O!, (string?)v[5].O),
        12 => new Records.PairTypeReply((string)v[0].O!),
        13 => new Records.ContactsReply((IReadOnlyList<Records.Contact>)v[0].O!, v[1].Bool, v[2].OptN),
        14 => new Records.ContactReply((string?)v[0].O, (string?)v[1].O, v[2].OptBool, (string?)v[3].O, (IReadOnlyList<Records.GroupShown>?)v[4].O, (string?)v[5].O, (string?)v[6].O),
        15 => new Records.ContactStatusReply((IReadOnlyList<Records.ContactsDevice>)v[0].O!, v[1].Bool, (byte[])v[2].O!, v[3].OptN, v[4].Bool, (IReadOnlyList<Records.Step>)v[5].O!, v[6].N, (string)v[7].O!, v[8].OptN, v[9].Bool, v[10].OptN, v[11].N, (string)v[12].O!, (Records.Nearby)v[13].O!, (IReadOnlyList<Records.Step>)v[14].O!, v[15].Bool, v[16].Bool, (Records.Router)v[17].O!, (IReadOnlyList<Records.Step>)v[18].O!, (string?)v[19].O, (IReadOnlyList<Records.ReachSeen>)v[20].O!, v[21].Bool, (IReadOnlyList<Records.ReachSeen>)v[22].O!, v[23].Bool, v[24].OptN),
        16 => new Records.ConversationsReply((IReadOnlyList<Records.Conversation>)v[0].O!, v[1].Bool, v[2].OptN),
        17 => new Records.MessagesReply((byte[]?)v[0].O, (IReadOnlyList<Records.Message>)v[1].O!, (string?)v[2].O, v[3].Bool, (byte[]?)v[4].O),
        18 => new Records.SayReply(v[0].OptBool),
        19 => new Records.SaveAttachmentReply((string)v[0].O!, v[1].N),
        20 => new Records.MarkReadReply(v[0].Bool, v[1].Bool, (string?)v[2].O),
        21 => new Records.ReadMarkersReply(v[0].Bool),
        22 => new Records.InviteReply((string)v[0].O!),
        23 => new Records.AcceptReply((string)v[0].O!, (byte[]?)v[1].O),
        24 => new Records.InvitationsReply((IReadOnlyList<Records.Invitation>)v[0].O!, v[1].Bool, v[2].OptN),
        25 => new Records.IntroductionsReply((IReadOnlyList<Records.Introduction>)v[0].O!, v[1].Bool, v[2].OptN),
        26 => new Records.IntroductionAcceptReply((string?)v[0].O, (byte[]?)v[1].O),
        27 => new Records.GroupsReply((IReadOnlyList<Records.Group>)v[0].O!, (IReadOnlyList<Records.Offer>)v[1].O!, v[2].Bool, v[3].OptN, (IReadOnlyList<Records.Rejoin>?)v[4].O),
        28 => new Records.GroupCreateReply((byte[])v[0].O!, (string)v[1].O!),
        29 => new Records.GroupJoinReply((byte[]?)v[0].O, (string?)v[1].O, v[2].OptBool, v[3].OptBool),
        30 => new Records.GroupLeaveReply((IReadOnlyList<string>)v[0].O!),
        31 => new Records.GroupReachReply(v[0].OptBool, v[1].OptBool, v[2].OptBool),
        32 => new Records.GroupRemoveReply((byte[])v[0].O!, (IReadOnlyList<byte[]>)v[1].O!, (byte[])v[2].O!),
        33 => new Records.GroupMembersReply((byte[])v[0].O!, (IReadOnlyList<Records.Member>)v[1].O!, (string)v[2].O!, v[3].Bool, v[4].OptN),
        34 => new Records.GroupConnectReply(v[0].OptBool),
        35 => new Records.GroupRoleReply((byte[])v[0].O!, (byte[]?)v[1].O),
        36 => new Records.GroupPostAgainReply(v[0].N),
        37 => new Records.GroupConfirmMoveReply(v[0].N),
        38 => new Records.GroupLeavingReply((IReadOnlyList<string>)v[0].O!, v[1].Bool, (byte[])v[2].O!, (string)v[3].O!, (IReadOnlyList<Records.RelayedFor>)v[4].O!),
        39 => new Records.GroupRejoinReply((byte[])v[0].O!, (string)v[1].O!),
        40 => new Records.CallReply((Records.Call?)v[0].O, (Records.CallEnded?)v[1].O),
        41 => new Records.ClipCopyReply(v[0].N),
        42 => new Records.ClipReply((string?)v[0].O, v[1].OptBool, v[2].OptN, (string?)v[3].O),
        43 => new Records.FilesReply((IReadOnlyList<Records.File>)v[0].O!, (string)v[1].O!, (Records.Place)v[2].O!, v[3].Bool, v[4].OptN),
        44 => new Records.MkdirReply((string)v[0].O!),
        45 => new Records.MoveReply((string)v[0].O!),
        46 => new Records.RemoveReply((string)v[0].O!),
        47 => new Records.CopyReply((string)v[0].O!),
        48 => new Records.PutReply((string)v[0].O!),
        49 => new Records.SaveReply((string)v[0].O!, v[1].N),
        50 => new Records.WriteReply((string)v[0].O!),
        51 => new Records.ShareReply(v[0].Bool, (string)v[1].O!),
        52 => new Records.MountReply((string)v[0].O!),
        53 => new Records.FlushReply(v[0].N),
        54 => new Records.ConflictsReply((IReadOnlyList<Records.Conflict>)v[0].O!, v[1].Bool, v[2].OptN),
        55 => new Records.HistoryReply((string)v[0].O!, (IReadOnlyList<Records.Version>)v[1].O!, v[2].Bool, v[3].OptN),
        56 => new Records.RestoreReply((string)v[0].O!, v[1].N),
        57 => new Records.PinReply(v[0].Bool, (string)v[1].O!),
        58 => new Records.UnpinReply(v[0].Bool, (string)v[1].O!),
        59 => new Records.RetentionReply((string)v[0].O!),
        60 => new Records.KeepOldReply((string)v[0].O!),
        61 => new Records.FreeSpaceReply(v[0].N, v[1].OptBool, v[2].OptN, v[3].N, (Records.OnlyHere?)v[4].O, v[5].OptBool, (IReadOnlyList<string>?)v[6].O),
        62 => new Records.SpaceUsageReply((IReadOnlyList<Records.SpaceUsage>)v[0].O!, v[1].Bool, v[2].OptN),
        63 => new Records.HistoryEmptyReply(v[0].N, v[1].N, v[2].N),
        64 => new Records.GuardiansReply((IReadOnlyList<string>)v[0].O!, (IReadOnlyList<Records.GuardianChange>)v[1].O!, (IReadOnlyList<string>)v[2].O!, v[3].Bool, v[4].N, (string)v[5].O!, v[6].Bool, v[7].N, (IReadOnlyList<string>)v[8].O!, (IReadOnlyList<string>)v[9].O!, (IReadOnlyList<Records.Recovery>)v[10].O!, v[11].N),
        65 => new Records.GuardiansSetReply(v[0].N, (string)v[1].O!, (IReadOnlyList<string>)v[2].O!, v[3].Bool, v[4].N),
        66 => new Records.GuardiansAskReply((string)v[0].O!),
        67 => new Records.GuardingReply((IReadOnlyList<string>)v[0].O!, (IReadOnlyList<string>)v[1].O!, (IReadOnlyList<Records.Guarded>)v[2].O!, (IReadOnlyList<string>)v[3].O!, v[4].N, (IReadOnlyList<Records.NoLongerNeeded>)v[5].O!),
        68 => new Records.GuardingInviteReply((string)v[0].O!, (string)v[1].O!),
        69 => new Records.GuardingAcceptReply(v[0].Bool, (string)v[1].O!, (byte[])v[2].O!),
        70 => new Records.GuardingConfirmChangeReply((IReadOnlyList<string>)v[0].O!, (IReadOnlyList<string>)v[1].O!, (IReadOnlyList<Records.Guarded>)v[2].O!, (IReadOnlyList<string>)v[3].O!, v[4].N, (IReadOnlyList<Records.NoLongerNeeded>)v[5].O!),
        71 => new Records.GuardingNeverReply((IReadOnlyList<string>)v[0].O!, (IReadOnlyList<string>)v[1].O!, (IReadOnlyList<Records.Guarded>)v[2].O!, (IReadOnlyList<string>)v[3].O!, v[4].N, (IReadOnlyList<Records.NoLongerNeeded>)v[5].O!),
        72 => new Records.GuardingCautionReply((string)v[0].O!, (string)v[1].O!),
        73 => new Records.GuardingEndorseReply((IReadOnlyList<string>)v[0].O!, (IReadOnlyList<string>)v[1].O!, (IReadOnlyList<Records.Guarded>)v[2].O!, (IReadOnlyList<string>)v[3].O!, v[4].N, (IReadOnlyList<Records.NoLongerNeeded>)v[5].O!),
        74 => new Records.GuardingConfirmReply((IReadOnlyList<string>)v[0].O!, (IReadOnlyList<string>)v[1].O!, (IReadOnlyList<Records.Guarded>)v[2].O!, (IReadOnlyList<string>)v[3].O!, v[4].N, (IReadOnlyList<Records.NoLongerNeeded>)v[5].O!),
        75 => new Records.RecoverReply(v[0].OptBool, v[1].OptN, v[2].OptN, (string?)v[3].O, v[4].OptN, v[5].OptN, v[6].OptBool, (byte[]?)v[7].O, v[8].OptBool, v[9].OptN, (IReadOnlyList<Records.LostDevice>?)v[10].O, (IReadOnlyList<Records.PairAgain>?)v[11].O, v[12].OptN, v[13].OptN, v[14].Bool, v[15].OptBool, (string?)v[16].O, (IReadOnlyList<Records.KeptChange>?)v[17].O, (IReadOnlyList<string>?)v[18].O),
        76 => new Records.RecoverStartReply((string)v[0].O!, (byte[]?)v[1].O),
        77 => new Records.RecoverInviteReply((string)v[0].O!, (string)v[1].O!),
        78 => new Records.RecoverLostAtReply((IReadOnlyList<Records.LostDevice>)v[0].O!),
        79 => new Records.RecoverCancelReply((string?)v[0].O),
        80 => new Records.RecoverFinishReply(v[0].Bool, (IReadOnlyList<Records.LostDevice>)v[1].O!, (IReadOnlyList<Records.PairAgain>)v[2].O!, (string)v[3].O!, (IReadOnlyList<string>?)v[4].O),
        81 => new Records.KeepWorkReply(v[0].N, (IReadOnlyList<Records.SetAside>)v[1].O!),
        82 => new Records.RecoverySheetReply((IReadOnlyList<Records.Host>)v[0].O!),
        83 => new Records.RestoreFromHostReply((string)v[0].O!),
        84 => new Records.RecoverUndoReply((byte[])v[0].O!, (IReadOnlyList<Records.KeptChange>)v[1].O!),
        85 => new Records.RecoverKeptSeenReply((IReadOnlyList<Records.KeptChange>)v[0].O!),
        86 => new Records.RecoverStopWaitingReply((IReadOnlyList<string>)v[0].O!, (IReadOnlyList<string>)v[1].O!),
        87 => new Records.RouterReply((string?)v[0].O, v[1].Bool, (string?)v[2].O, (IReadOnlyList<string>)v[3].O!, (Records.Network)v[4].O!, v[5].Bool, (string?)v[6].O, v[7].OptN, v[8].Bool),
        88 => new Records.BluetoothReply(v[0].OptBool, v[1].N, (string?)v[2].O, (string)v[3].O!, v[4].Bool, v[5].OptN, (string?)v[6].O, v[7].N, v[8].N, (string?)v[9].O, v[10].N, v[11].OptBool),
        89 => new Records.NetworkReply(v[0].OptBool, v[1].Bool, v[2].Bool, v[3].Bool, (string?)v[4].O, (string?)v[5].O, v[6].Bool),
        90 => new Records.HostReply((IReadOnlyList<Records.Host>)v[0].O!, (IReadOnlyList<string>)v[1].O!),
        91 => new Records.HostOffReply((IReadOnlyList<Records.Host>)v[0].O!),
        92 => new Records.PeerAddReply((string)v[0].O!),
        93 => new Records.PeerListReply((IReadOnlyList<Records.Peer>)v[0].O!, v[1].Bool, v[2].OptN),
        94 => new Records.HostOfferReply((IReadOnlyList<string>)v[0].O!, (string)v[1].O!, (IReadOnlyList<Records.Hostable>)v[2].O!),
        95 => new Records.HostAcceptReply((string)v[0].O!),
        96 => new Records.HostEndReply(v[0].Bool),
        97 => new Records.HostingReply((IReadOnlyList<string>)v[0].O!, (IReadOnlyList<Records.Hosting>)v[1].O!, (string?)v[2].O, (IReadOnlyList<Records.Hostable>)v[3].O!),
        98 => new Records.AppQuestionsReply((IReadOnlyList<Records.AppQuestion>)v[0].O!, v[1].Bool, v[2].OptN),
        99 => new Records.ApprovalsReply((IReadOnlyList<Records.Approval>)v[0].O!, v[1].Bool, v[2].OptN),
        100 => new Records.AppOffersReply((IReadOnlyList<Records.AppOffer>)v[0].O!, v[1].Bool, v[2].OptN),
        101 => new Records.AppJoinReply((byte[])v[0].O!, (string)v[1].O!),
        102 => new Records.WakeReply(v[0].N),
        103 => new Records.DeletedReply((IReadOnlyList<Records.DeletedFile>)v[0].O!, (string)v[1].O!, v[2].Bool, v[3].OptN),
        104 => new Records.UndeleteReply((byte[])v[0].O!, (string)v[1].O!),
        105 => new Records.Program.Store((Records.DataHeld)v[0].O!, (string?)v[1].O, (string)v[2].O!, (string?)v[3].O),
        106 => new Records.Program.Clear(),
        _ => throw new InvalidOperationException($"no record {id}"),
    };
}

internal sealed class ArgsMaker : Maker
{
    internal static readonly ArgsMaker One = new();

    internal override WireRecord Make(int id, Slot[] v) => id switch
    {
        0 => new Asks.Hello(),
        1 => new Asks.Status(after: v[0].OptN, limit: v[1].OptN),
        2 => new Asks.Watch(window: v[0].OptBool),
        3 => new Asks.Stop(),
        4 => new Asks.Reload(),
        5 => new Asks.Conditions(pluggedIn: v[0].OptBool, metered: v[1].OptBool),
        6 => new Asks.NetworkChanged(why: (string?)v[0].O),
        7 => new Asks.SetupBegin(),
        8 => new Asks.SetupFinish(name: (string?)v[0].O, answers: (IReadOnlyList<string>?)v[1].O, device: (string?)v[2].O),
        9 => new Asks.Me(name: (string?)v[0].O),
        10 => new Asks.Devices(after: v[0].OptN, limit: v[1].OptN),
        11 => new Asks.DeviceRename(device: (Ref?)v[0].O, name: (string?)v[1].O),
        12 => new Asks.RemoveDevice(who: (Ref?)v[0].O, lost: v[1].OptBool, words: (string?)v[2].O),
        13 => new Asks.PairShow(device: (string?)v[0].O),
        14 => new Asks.PairStatus(),
        15 => new Asks.PairType(code: (string?)v[0].O, at: (string?)v[1].O, admin: v[2].OptBool, words: (string?)v[3].O, device: (string?)v[4].O),
        16 => new Asks.Contacts(all: v[0].OptBool, after: v[1].OptN, limit: v[2].OptN),
        17 => new Asks.Contact(who: (Ref?)v[0].O, setting: (string?)v[1].O, name: (string?)v[2].O, picture: (string?)v[3].O, category: (string?)v[4].O, host: (string?)v[5].O),
        18 => new Asks.ContactStatus(who: (Ref?)v[0].O, look: v[1].OptBool, at: (string?)v[2].O, after: v[3].OptN, limit: v[4].OptN),
        19 => new Asks.Conversations(after: v[0].OptN, limit: v[1].OptN),
        20 => new Asks.Messages(who: (Ref?)v[0].O, group: (Ref?)v[1].O, before: (Ref?)v[2].O, limit: v[3].OptN),
        21 => new Asks.Say(who: (Ref?)v[0].O, text: (string?)v[1].O, replyTo: (Ref?)v[2].O, attach: (IReadOnlyList<string>?)v[3].O, group: (Ref?)v[4].O),
        22 => new Asks.SaveAttachment(who: (Ref?)v[0].O, id: (Ref?)v[1].O, index: v[2].OptN, to: (string?)v[3].O, group: (Ref?)v[4].O),
        23 => new Asks.EditMessage(who: (Ref?)v[0].O, id: (Ref?)v[1].O, text: (string?)v[2].O, group: (Ref?)v[3].O),
        24 => new Asks.DeleteMessage(who: (Ref?)v[0].O, id: (Ref?)v[1].O, group: (Ref?)v[2].O),
        25 => new Asks.React(who: (Ref?)v[0].O, id: (Ref?)v[1].O, text: (string?)v[2].O, group: (Ref?)v[3].O),
        26 => new Asks.MarkRead(who: (Ref?)v[0].O, group: (Ref?)v[1].O),
        27 => new Asks.ReadMarkers(on: v[0].OptBool),
        28 => new Asks.Invite(address: (string?)v[0].O, name: (string?)v[1].O, hostsOnly: v[2].OptBool, noIntroductions: v[3].OptBool),
        29 => new Asks.Accept(code: (string?)v[0].O, name: (string?)v[1].O, via: (string?)v[2].O, hostsOnly: v[3].OptBool, noIntroductions: v[4].OptBool, @for: (Ref?)v[5].O),
        30 => new Asks.Invitations(after: v[0].OptN, limit: v[1].OptN),
        31 => new Asks.CancelInvitation(id: (Ref?)v[0].O),
        32 => new Asks.Introductions(after: v[0].OptN, limit: v[1].OptN),
        33 => new Asks.Introduce(who: (Ref?)v[0].O, to: (Ref?)v[1].O, note: (string?)v[2].O),
        34 => new Asks.IntroductionAccept(id: (Ref?)v[0].O),
        35 => new Asks.IntroductionDecline(id: (Ref?)v[0].O),
        36 => new Asks.Groups(after: v[0].OptN, limit: v[1].OptN),
        37 => new Asks.GroupCreate(name: (string?)v[0].O, people: (IReadOnlyList<Ref>?)v[1].O, forCall: v[2].OptBool, history: v[3].OptBool),
        38 => new Asks.GroupJoin(group: (Ref?)v[0].O, reach: v[1].OptBool),
        39 => new Asks.GroupDecline(group: (Ref?)v[0].O),
        40 => new Asks.GroupLeave(group: (Ref?)v[0].O, admins: (IReadOnlyList<Ref>?)v[1].O, anyway: v[2].OptBool),
        41 => new Asks.GroupReach(group: (Ref?)v[0].O, share: v[1].OptBool, host: (string?)v[2].O),
        42 => new Asks.GroupAdd(group: (Ref?)v[0].O, people: (IReadOnlyList<Ref>?)v[1].O, shown: (string?)v[2].O),
        43 => new Asks.GroupRemove(group: (Ref?)v[0].O, who: (Ref?)v[1].O),
        44 => new Asks.GroupMembers(group: (Ref?)v[0].O, after: v[1].OptN, limit: v[2].OptN),
        45 => new Asks.GroupSet(group: (Ref?)v[0].O, name: (string?)v[1].O, introductions: v[2].OptBool, forCall: v[3].OptBool),
        46 => new Asks.GroupMember(group: (Ref?)v[0].O, who: (Ref?)v[1].O, shown: (string?)v[2].O, introduce: v[3].OptBool),
        47 => new Asks.GroupConnect(group: (Ref?)v[0].O, who: (Ref?)v[1].O, note: (string?)v[2].O),
        48 => new Asks.GroupRole(group: (Ref?)v[0].O, who: (Ref?)v[1].O, role: (string?)v[2].O),
        49 => new Asks.GroupPostAgain(group: (Ref?)v[0].O),
        50 => new Asks.GroupMovedSeen(group: (Ref?)v[0].O),
        51 => new Asks.GroupConfirmMove(group: (Ref?)v[0].O, moves: (IReadOnlyList<byte[]>?)v[1].O, to: (IReadOnlyList<byte[]>?)v[2].O),
        52 => new Asks.GroupLeaving(group: (Ref?)v[0].O),
        53 => new Asks.GroupRejoin(group: (Ref?)v[0].O),
        54 => new Asks.Call(),
        55 => new Asks.CallStart(who: (Ref?)v[0].O, group: (Ref?)v[1].O, formats: (IReadOnlyList<byte[]>?)v[2].O, formatNames: (IReadOnlyList<string>?)v[3].O, ring: (IReadOnlyList<Ref>?)v[4].O),
        56 => new Asks.CallAnswer(formats: (IReadOnlyList<byte[]>?)v[0].O, formatNames: (IReadOnlyList<string>?)v[1].O, reach: v[2].OptBool, join: v[3].OptBool),
        57 => new Asks.CallEnd(),
        58 => new Asks.CallMedia(),
        59 => new Asks.ClipCopy(text: (string?)v[0].O),
        60 => new Asks.Clip(),
        61 => new Asks.Files(path: (string?)v[0].O, after: v[1].OptN, limit: v[2].OptN),
        62 => new Asks.Mkdir(path: (string?)v[0].O),
        63 => new Asks.Move(from: (string?)v[0].O, to: (string?)v[1].O),
        64 => new Asks.Remove(path: (string?)v[0].O),
        65 => new Asks.Copy(from: (string?)v[0].O, to: (string?)v[1].O),
        66 => new Asks.Put(from: (string?)v[0].O, to: (string?)v[1].O),
        67 => new Asks.Save(path: (string?)v[0].O, to: (string?)v[1].O, version: v[2].OptN),
        68 => new Asks.Write(from: (string?)v[0].O, path: (string?)v[1].O),
        69 => new Asks.Share(who: (Ref?)v[0].O, paths: (IReadOnlyList<string>?)v[1].O, text: (string?)v[2].O, group: (Ref?)v[3].O),
        70 => new Asks.Mount(path: (string?)v[0].O),
        71 => new Asks.Unmount(),
        72 => new Asks.Flush(),
        73 => new Asks.Conflicts(after: v[0].OptN, limit: v[1].OptN),
        74 => new Asks.History(path: (string?)v[0].O, after: v[1].OptN, limit: v[2].OptN),
        75 => new Asks.Restore(path: (string?)v[0].O, version: v[1].OptN),
        76 => new Asks.Pin(path: (string?)v[0].O),
        77 => new Asks.Unpin(path: (string?)v[0].O),
        78 => new Asks.Retention(mode: (string?)v[0].O),
        79 => new Asks.KeepOld(keep: (string?)v[0].O, space: (Ref?)v[1].O),
        80 => new Asks.FreeSpace(dryRun: v[0].OptBool, unnamed: v[1].OptBool, delete: v[2].OptBool),
        81 => new Asks.SpaceUsage(after: v[0].OptN, limit: v[1].OptN),
        82 => new Asks.HistoryEmpty(space: (Ref?)v[0].O),
        83 => new Asks.Guardians(),
        84 => new Asks.GuardiansSet(who: (IReadOnlyList<Ref>?)v[0].O, threshold: v[1].OptN, delay: v[2].OptN, words: (string?)v[3].O),
        85 => new Asks.GuardiansObject(fingerprint: (string?)v[0].O),
        86 => new Asks.GuardiansAsk(who: (Ref?)v[0].O),
        87 => new Asks.Guarding(),
        88 => new Asks.GuardingInvite(who: (Ref?)v[0].O, at: (string?)v[1].O),
        89 => new Asks.GuardingAccept(who: (Ref?)v[0].O),
        90 => new Asks.GuardingConfirmChange(who: (Ref?)v[0].O, fingerprint: (string?)v[1].O, understood: v[2].OptBool),
        91 => new Asks.GuardingNever(who: (Ref?)v[0].O, fingerprint: (string?)v[1].O),
        92 => new Asks.GuardingCaution(who: (Ref?)v[0].O),
        93 => new Asks.GuardingEndorse(who: (Ref?)v[0].O, fingerprint: (string?)v[1].O, understood: v[2].OptBool),
        94 => new Asks.GuardingConfirm(who: (Ref?)v[0].O, fingerprint: (string?)v[1].O, understood: v[2].OptBool),
        95 => new Asks.Recover(),
        96 => new Asks.RecoverStart(code: (string?)v[0].O, identity: (Ref?)v[1].O),
        97 => new Asks.RecoverInvite(at: (string?)v[0].O),
        98 => new Asks.RecoverLostAt(lostAt: v[0].OptN),
        99 => new Asks.RecoverCancel(),
        100 => new Asks.RecoverFinish(withoutAccount: v[0].OptBool, lostAt: v[1].OptN),
        101 => new Asks.KeepWork(name: (string?)v[0].O, upTo: (string?)v[1].O),
        102 => new Asks.RecoveryCheck(words: (string?)v[0].O),
        103 => new Asks.RecoverySheet(),
        104 => new Asks.RestoreFromHost(words: (string?)v[0].O, at: (string?)v[1].O, key: (byte[]?)v[2].O),
        105 => new Asks.RecoverUndo(to: (byte[]?)v[0].O),
        106 => new Asks.RecoverKeptSeen(to: (IReadOnlyList<byte[]>?)v[0].O),
        107 => new Asks.RecoverStopWaiting(all: v[0].OptBool, who: (Ref?)v[1].O),
        108 => new Asks.Router(on: v[0].OptBool, thisDevice: v[1].OptBool),
        109 => new Asks.Bluetooth(mode: (string?)v[0].O),
        110 => new Asks.Network(mine: v[0].OptBool, name: (string?)v[1].O),
        111 => new Asks.Host(addresses: (IReadOnlyList<string>?)v[0].O),
        112 => new Asks.HostOff(),
        113 => new Asks.PeerAdd(addr: (string?)v[0].O),
        114 => new Asks.PeerRemove(addr: (string?)v[0].O),
        115 => new Asks.PeerList(after: v[0].OptN, limit: v[1].OptN),
        116 => new Asks.HostOffer(who: (Ref?)v[0].O, devices: (IReadOnlyList<string>?)v[1].O, envelopes: v[2].OptN, relayMb: v[3].OptN),
        117 => new Asks.HostAccept(who: (Ref?)v[0].O),
        118 => new Asks.HostEnd(who: (Ref?)v[0].O),
        119 => new Asks.Hosting(),
        120 => new Asks.AppQuestions(after: v[0].OptN, limit: v[1].OptN),
        121 => new Asks.AppAnswer(id: v[0].OptN, yes: v[1].OptBool, people: (IReadOnlyList<Ref>?)v[2].O, role: (string?)v[3].O),
        122 => new Asks.Approvals(after: v[0].OptN, limit: v[1].OptN),
        123 => new Asks.ApprovalRevoke(id: (Ref?)v[0].O),
        124 => new Asks.AppOffers(after: v[0].OptN, limit: v[1].OptN),
        125 => new Asks.AppJoin(space: (Ref?)v[0].O),
        126 => new Asks.Wake(),
        127 => new Asks.Deleted(path: (string?)v[0].O, after: v[1].OptN, limit: v[2].OptN, hidden: v[3].OptBool),
        128 => new Asks.Undelete(path: (string?)v[0].O, id: (Ref?)v[1].O),
        _ => throw new InvalidOperationException($"no record {id}"),
    };
}

internal sealed class MessageMaker : Maker
{
    internal static readonly MessageMaker One = new();

    internal override WireRecord Make(int id, Slot[] v) => id switch
    {
        0 => new Records.CallMedia.Audio((byte[])v[0].O!, (byte[]?)v[1].O),
        1 => new Records.CallMedia.Frame((byte[])v[0].O!, (byte[])v[1].O!, (byte[]?)v[2].O, v[3].OptN),
        2 => new Records.CallMedia.Viewport(v[0].N, v[1].N, (byte[]?)v[2].O),
        3 => new Records.CallMedia.Level(v[0].N, (byte[]?)v[1].O),
        4 => new Records.CallMedia.Asked(v[0].Bool, v[1].Bool),
        5 => new Records.CallMedia.Key((byte[]?)v[0].O, v[1].N),
        6 => new Records.CallMedia.Camera(v[0].Bool),
        7 => new Records.Watch.Changed(v[0].N),
        _ => throw new InvalidOperationException($"no record {id}"),
    };
}

// glossary:technical-end
