# Cardinal for Windows

A WPF window on the Cardinal service, with Windows 11's own look (the Fluent
theme in .NET 9) and its dark mode. It speaks the local interface every
client speaks (`interface.md`, `hello` api 2, 3 with calls with several people, or 4, the simplified specification), over a named
pipe in message mode, and starts `cardinald.exe` if it is not running. There
is no `cardinal` command on such a machine, so before starting it the window
asks the program what data it would start on (`cardinald --store`). Where
another version wrote it, nothing is started or changed, and the window says
so in words. Of an earlier version's data it offers to start again, which
says what will be removed, asks first, and clears it (`cardinald --clear`);
of a later version's, or one it cannot tell, or data whose marker cannot be
read at all, it offers nothing to clear.
Where clearing is refused because a service holds the data, the window says
Cardinal is already running. A second service that stops for the same reason
says so only on its own error output, which the window does not read: it goes
on saying Starting Cardinal. So does one that cannot lock its data; clearing
says why in the service's words. Your devices is asked again every few
seconds while shown, since the service sends no news when a check of a copy
comes back.

The service says nothing when an always-on device is new, and shares it by
itself only with groups where everyone else is the person's contact (D75). So
the window notes the always-on devices it has seen, in `Cardinal window` under
the local application data, and asks once about one that is new which groups
to share it with. Opened for the first time, it notes what is there and asks
about none of it. A group it already names itself in comes ticked; unticked,
Share stops it there.

Where the service says to ask (`network`, `ask`), a quiet line above the page
asks "Is this your network?", with No and Yes; it waits, and left unanswered
it is a no, as the service takes it (D76). The answer is the service's to
keep, for all the person's devices. Settings, at the foot of the list of
people, says which network this is and whether it is the person's, with the
same question as a check box; asking routers on the person's networks, for
all their devices (`router`, `on`) and for this one (`this_device`); and
"Let others see when I've read their messages" (`read-markers`), on unless
turned off, shown only where the service can say. Where the service cannot
tell which network it is on, Settings says so, plainly, and offers nothing
to mark.

How a person is reached, under their name, says "Connected nearby, on this
network" where the service says `nearby` (D74). Where it says what they are
told of the person's always-on devices (a person's `reach`), About them ends
with whether to tell them, each one named to them with Take out, and the no
the person gave (D75); the service answers what became of it (`named`),
which the window says in words.

Under "How your devices reach them", About a person says plainly whether
they can be reached now, as `contact-status` says (D86): Reachable now (or
through an always-on device), Looking for them now, or when they were last
seen; and, where one of their devices is a neighbour of this one's, that it
keeps in touch with them so that news reaches both.

A trusted contact can be hosted on the person's devices that can host, each
for what it can give (D87, `hosting`'s `devices`). About them ends with
Hosting: Host them… asks which of those devices host them (all, at first),
each with whether it is reachable from outside or only through its own
sessions, the services it gives (a mailbox, introductions, relay) and what
it sees; the envelopes that may wait and the MB relayed a day; and says
before offering that their trusted contacts will learn where these devices
are (`host-offer`). Once offered, the window says what the person offered
is told the devices see (the reply's `sees`). Only where no device can give
anything is it greyed, with the service's `why_not` beneath it. An offer to
the person waits above the list of people, and on the host's page, with
what the host's devices see (`sees`), and Accept (`host-accept`) or
Decline. Settings ends with Hosting: whom the person hosts and who hosts
them, on which devices, each device serving with what it gives
(`serving`), the quota and what waits on this device; Change… offers again
with new numbers, and End, asked first, ends it either way (`host-end`). The service gives the quota, not
what was relayed, so the list says only the quota.

Each hosting is also a card in the conversation with the other person,
where it came: "Daniel offers to keep your mail on their always-on
devices." with Accept, Decline and More info (the devices, what each gives,
and what they see), then "Daniel keeps your mail", "You declined Daniel's
offer" or "Hosting ended"; on the host's side "You offered to keep
Grandma's mail", then "Grandma accepted" or "Grandma declined". Where none
of the host's devices gives a mailbox, the card says it passes messages on
instead. An offer new here is told of as a message is. The service lists
only what stands, with no time and nothing of how one ended, so the window
keeps the cards it has seen, when it first saw each, under "Cardinal window" in the
local application data folder: another
device of the person shows the same state, from the
relationship space, placed at the time it first saw it.

Nobody is taken out of a group in place: its owner moves it on, to one that
carries on without them, and everyone else's devices follow by themselves.
In About a group, beside each member, Take out of the group… (for its owner)
and Change role… (reader, member or admin; an admin may only give a higher
one, and a lower one is the owner's and moves the group on too). Each asks
first, says what it does, and sends `group-remove` or `group-role`; whatever
the service says against it is shown as it says it. A group open in the
window is followed to its new id (`was`). Whoever was taken out is named
beneath the members ("Taken out: …"), apart from who left.

Under a group's name, quietly: who moved it on, when, and what that changed
(`moved`), with OK (`group-moved-seen`), or, from a service that does not say
`moved`, only that it moved on; that it has ended here, with the service's
reason (`ended`), when the person was taken out, and is then kept to read,
with no field to write in, no call and no Leave; what this device held back
from it (`held_back`), with Post again (`group-post-again`); what was not
posted again since the person's role no longer allows it (`not_posted`); and
the person's own changes that did not take, each with what it would have
done (`did_not_stand_changes`). A reader (`role`) sees, in place of the
field, that they can read the group and not write in it. Where another of
the person's own devices moved it on and nothing of theirs keeps that yet
(`confirm`), the line says every such move (`to_confirm`), each with who
made it, on which device, and what it changed, and asks: "Your phone removed
Cy from Garden club. OK?". OK sends `group-confirm-move` with the moves shown
(`moves`, by the groups they left), which makes them stand, in place of
`group-moved-seen`; a move that came after the line was drawn is not
confirmed by it, and is asked again.

Leave group…, in About a group, asks the service first what leaving would
leave behind (`group-leaving`, D89), and asks in place. Where an owner would
leave others with no admin (`choose_admin`), it asks "Who looks after Garden
club?" with the others to tick, and Continue stays off until one is; where
this computer has been passing messages between two members who share no
always-on device there (`relayed_for`), it names them, says they may not
reach each other, and offers Leave anyway; otherwise it asks plainly. Then
it sends `group-leave` with those chosen (`admins`) and `anyway`, and says
who looks after it now. Beneath each member, About the group says how what
the person writes gets to them (`reach`: directly, through their always-on
device, through another member, or not at all), and the conversation says
quietly, above the entry, "You can't reach Kids right now: nobody in Garden
club connects you." of each member nothing connects this computer with
(`none`, or `reaches_you` false the other way). Groups the person left and
may come back to (`groups`' `rejoin`) are under Chats, as Groups you left,
each with Rejoin (`group-rejoin`, given the group's id as text, which node
d89 finds it by). The words are in `Leaving.cs`, tested in LeavingTest; the
drive's `d89` checks each (`DRIVE_ONLY=d89` for it alone).

Files has Versions… on every file, in the person's own files and in People
and Groups too (`history` and `restore` take any path of the one folder):
newest first, each says when, and who wrote it by name ("By Sam", the
version's `by`) or else on which of the person's devices; one known only by
an id is someone else, never the id. The one there now opens; an earlier one
has Open, which copies it out with `save` and its `version`, under the
file's own name in a folder of its own, and changes nothing in the folder,
and Restore. Recently deleted, in a folder's More menu (not in People or
Groups themselves), lists what `deleted` gives, with when, by whom and its
size, each with Restore (`undelete`); where more than one of a name was
deleted there, Restore names its id. What comes back beside another of its
name gives way to it (D90), and the note says where: "Restored as a (2).txt".
Names starting with "." are left out, as the service leaves them (D91). The
words are in `FileHistory.cs`, tested in FileHistoryTest and, against a
service, LiveTest; the drive's `file_history` part checks each
(`DRIVE_ONLY=file_history`), as the GTK window's files.py does.

Adding a device on Your devices, "Let it manage your other devices" makes it
an admin (`pair-type` `admin`); left unticked, it joins as a device. The new
device says which, under its code, before it signs: "This device will join
as an admin" (`pairing` `power`). How many devices keep a copy of the
person's files says of one not counted now that it is still copying, missing
pieces, or has not answered its last checks (`unconfirmed`, `missed` of
them): silence never loses a copy, and one that passed within a week still
counts. Settings says where this computer's Bluetooth is too old to find
people nearby (`too_old`), with nothing to turn on.

The interface is one record in the base encoding to a message, with
numbered fields. The window asks and reads it as typed records generated
from the node's export of its tables (`interface/interface.bin`; how, in
`src/Cardinal.Core/Wire/README.md`), which `scripts/wire.py` reads too, by
its text rendering. Ids stay bytes inside the window (`Id`), as the
service gives them, and go back as bytes: a `ref` goes as bytes only where
the window names an id the service gave it, since bytes name that id and
nothing else; a name goes as text, however much it looks like hex.
`Base.cs` is the encoding, checked against the node's vectors. A list that comes in pages (`conversations`, `groups`,
`messages`, `files`, `status`, …) is asked for page after page on one
connection, and shown whole, as before; `messages` pages back from the
newest. An item too large for a message on its own (error 4, which says
which by `at` and `id`) is left out, and the rest asked for past it. What
`cardinald --store` and `--clear` say is one record too, numbered as a
reply is. `watch` and `call-media` are answered before their events and
frames, so a call's sound starts only once the service says a call is under
way.

Some requests are typed already, and the rest are on their way
(`src/Cardinal.Core/Wire/README.md`): records generated from the node's
export of its tables (`interface/interface.bin`), written and read
straight from the bytes, ids as bytes from the pipe to the record. Typed so
far: `hello`, `conversations`, `contacts`, `groups`, `messages`, `say`,
`mark-read`, the calls and `call-media`'s frames, and `files`. A service
older than 0.1.27, whose replies they cannot read, is told plainly to
update.

A call with video between two people shows their picture in a room that
grows with the window, filled: the middle kept at the room's shape
(basics/video.md, viewports), with no bars. A click on it shows the whole
picture, with the window's own background either side, and again fills. The
window says the room's shape on `call-media` (`{0: 3, 1: width, 2: height}`)
when the video starts and whenever it changes; showing the whole picture,
the picture's own shape. The corner's picture of this person's camera,
rounded and shadowed, sits on the lower right corner of the picture as it is
drawn (the room, or shown whole, the picture inside its bars), and is what
those who see it keep of it, all together (the union of their crops), the
whole of it until one says. A viewport not given again for twelve seconds is
forgotten. The whole picture is still what is encoded: cutting it first
would start a new encoder, and a key picture, each time a receiver turned or
resized.

On a group's call, every window that can show video does (basics/video.md,
"Groups"). Those on the call are learned from their sound, viewports and
pictures, and each face is named as the service names its voice (`call`'s
`voices`), with their picture as a contact, or their initial, until theirs
comes; a voice the service has not named is "Someone on the call". The one
speaking most of late is large, asked for large; the others small along the
bottom, asked for small, the latest to speak first; when nobody has the
floor, a grid, each face asked for large when drawn at least 480 wide. A
click on a face pins it, always large, until clicked again. The window shows
up to six (`CARDINAL_UI_FACES` for tests); the rest, and those not heard from
for fifteen seconds, are asked for none; where the service says the link is
metered, small at most. Levels are said as they change (`{0: 4, 1: level, 3:
from}`), none to one asked before, and the viewport said is the largest
face's shape. Each size asked of this window (`{0: 5, 1: small, 2: large}`)
is encoded apart, each its own RTP stream: the camera taken at 960x540,
whole whatever the receivers' viewports (each face cuts it to fill), and
scaled to 320x180 for small and 960x540 for large; a key picture asked for (`{0: 6, 4: size}`) is made
next. Coming in, each sender's size has its own decoder; a key picture is
asked (`{0: 6, 3: from, 4: size}`) when a size starts or a packet of it is
lost, at most once a second; a smaller size shows in place of a larger only
once the larger stopped. The self-view sits on the large face's corner, or
in a grid the lowest right one, with a thin yellow line around what all its
receivers keep (the intersection) where there are two or more.

Receiving video is the person's choice, each call. A video call between two
rings as one ("Is calling you with video"); Answer takes voice alone
(`format_names` voice only), so nothing of theirs is sent here. Show video,
or Show on the quiet line "Video from Sam is hidden. Show?", answers again on the live call taking video too, and the
other side starts sending it; Hide video answers again with voice alone, and
it stops (basics/video.md, "Turning it off", node 1b27acb). The window
answers again only when the person presses one of these: software from
before ends a call on an answer it was not waiting for. A service that does
not take a second answer says so, and nothing changes. Sending is the other
side's choice in turn: this person's camera, once turned on, shows in the
corner, but is encoded and sent only while the call's `they_take` names
video. On a group's call each sender is asked for none (level 0) until Show
video, and the faces are names and initials; one Show video covers
everyone, and Hide video goes back. This person's camera is off when they
answer, and when they start a call, until they turn it on; one who starts a
video call sees the other's only after Show video too.

Nobody is asked until a camera is on (basics/video.md, "Cameras", node
401846c). The window says whether this person's camera is on, call-media
frame `{0: 7, 1: on}`, as the call's connection opens and whenever it comes
on or goes off (a camera that cannot open too), and the service says whose
is in `call`: between two the other side's `camera`, in a group each
voice's. With that, the quiet line stays away at the start of a call and
asks "Ana is sharing video. Show?" only once someone else's camera comes on
while this person's own is off; Show takes it as Show video does. With
their own camera on nobody is asked: the others' video shows by itself
(between two the service takes it itself; in a group the window asks each
sender for what it shows), unless they press Hide video, until they turn
their camera on again. A camera going off takes that person's picture away
at once, their face in its place, and asks nothing. A service that does not
say whose camera is on is asked as before.

On a live call with video the buttons (Mute, Camera, Show or Hide video, End
call) are one compact row on the bottom of the picture, slimmer in a window
taller than it is wide. They fade out after four seconds without the mouse,
the keyboard or a touch, and come back with any of those; faded, a click is
the picture's. The row moves left of the self-view where there is room, and
a face's name tag under it is lifted just clear of it, and back down when it
fades.

A picture keeps its shape: each one is drawn at the size it was decoded at,
whatever a sender cut its camera to (a phone sends 208x360 and the like),
cut to its room's shape, never stretched. The test camera's circle and
`scripts/video.py`'s circle check it.

Guardians are on Your devices (D77-D80), drawn from what the service says.
A person asks contacts they trust to be guardians (`guardians-ask`); each
accepts on their own device, under People you guard (`guarding-accept`). The
page and the choosing dialog say who was asked and who accepted (`asked`,
`ready`). The first guardians are chosen with the 24 words; a later change
asks none, and waits for the guardians in office to confirm it: each change
under way is shown as the service lists it (`changes`), with "It is not me".
So is a recovery of the person's.

For the people they guard, a guardian gives a recovery invitation, as text
and a QR code (`guarding-invite`). A recovery of someone shows the five
words its new device shows; Agree… and, after the wait, Confirm… first show
the service's warning (`caution`), word for word, and go on only with "I
understand" ticked and the five words typed as the person reads them.
"Never confirm this one…" is for a recovery the person says is not theirs,
or a new device they lost; a second recovery is warned of in the service's
words; a change of their guardians is confirmed the same way, without words,
and one that names them says so (`named_in_change`, which the service lists
apart from `accepted`). Someone whose guardians are now others is said so
there, in the service's words, until the person guards them again: "Ana no
longer needs you as a guardian" (`no_longer_needed`). Someone whose guardians
recovered them says so, quietly, under their name (`recovered`): by
guardians they had chosen by the day this device first saw them chosen
(`recovered_seen`, in the person's own time; the day in `recovered` is
UTC's), or, where they were new to this device when the recovery came
(`recovered_new_guardians`), that the person is to be checked with another
way. The guardians' wait is its own field (`recovered_delay`, in seconds),
not read from the text.

A device, the person's own or a contact's, that speaks a Cardinal this one
cannot read is said plainly, in red, in the service's sentence: under its
name in Your devices (`unreadable` `says`) and under a contact's name in the
conversation (`unreadable`), such as "alpha speaks a Cardinal this one
(0.1.19) cannot read: it runs another release. Update the older of the two
to sync." It clears by itself once they sync.

After a recovery by guardians, the group changes the person's old devices
confirmed before the loss, which stand, are listed above every page (D84,
`recover` `kept_changes`) under "These changes were confirmed by your old
devices before you lost them. Undo any you don't recognise.": each says who
moved which group on, on which device, what it changed, and, in the
service's words, what Undo does. Undo (`recover-undo` `to`) is offered where
it can put it right; a group handed on says plainly that only its new owner
can hand it back. Dismiss (`recover-kept-seen`) sends the changes shown, and
only those. OK to a move another of the person's devices made names where
each went too (`group-confirm-move` `to`).

Settings says what each space costs on this device (D85, `space-usage`):
"Files X, history Y, log Z", and how long history is kept. Keep history for
N days (30 offered) and Keep all history set `keep-old`: for every space, the
device's period, or, chosen above them, for one space in its place (`space`,
node a935a2c), so files can go after 30 days while conversations stay; each
space's line says its own, as `space-usage` gives it. Empty now (`history-empty`), for one space or all, is asked
first, in place, and says "on this device": the window reaches only its own
service.

On a new device, "I lost my devices, and my guardians can help" on the
welcome page takes a guardian's invitation, or, for a guardian who is there,
makes one at once ("A guardian is here with me…"): their window, taking it
up under Add someone, asks whom it is for, of those they guard (`accept`,
`for`, where the service answers "needs for", error 6). Then it shows the
five words to read out and how far it has come, as `recover` says: guardians in touch,
asked, agreed, confirmed, in effect, and the account given back. Another
guardian's invitation can be added, or, for one who is there, an invitation
made on this device (`recover-invite`). Once it is in effect, it asks when
the devices were lost (`lost_at`), where the recovery removes any
(`lost_devices`), and finishes; with no account given back yet, it asks
plainly before going on without it. The new 24 words come next, then "Pair
your other devices again", with the devices the account remembers. A
recovery under way is taken up again when the window opens.

While the window is on the desktop it holds a second watch that says
`window`, so that Bluetooth set to "while Cardinal is open" is on
while it is; hidden in the notification area, it lets go of it. A service
that does not know the field takes it as an ordinary watch. What an
invitation did (`reached`, `new contact`) is said from that watch alone:
the service tells it there as it happens, and keeps what happened while no
window watched (the window hidden, closed, or not yet started) for the next
watch with `window`, after the reply. So it is said once, when the window
is there to say it; the other watch takes it only as a change.

Closed, the window goes on in the notification area, whose menu has Open at
login and Share from Send to (both off until chosen). The latter puts a
Cardinal shortcut in the person's Send to folder: files sent to it reach the
window already running, which asks who to share them with. With a message
they are sent in it, which also puts them in the shared folder; without,
they are copied into that person's folder and the conversation shows
nothing. A pipe by the service's name that another account made is refused
before anything is sent over it, and the window says so.

Interface 4 (the simplified specification, D102 to D113, from node
`simplify`): nothing is said of a public group (D102). What a program asks
(`app-questions`) comes over the window in a dialog, oldest first, in the
service's words: for one of the person's spaces, the ones it lists to pick
one, sent back as `space` (D105); to start something new, Allow or Don't
allow; to share, whom with and whether they can see it or change it. Esc
or closing it is Don't allow. Settings › Programs lists the approvals in
the account by the space each covers, on which device, with Revoke; those
made before an approval was for one space are listed apart, covering
nothing. On Windows the service serves programs on a pipe of their own
beside the person's (`\\.\pipe\<the person's pipe>-apps`; both only the
person's account can open), and names a program by the image its process
runs: such a program is not isolated, so its questions end "Any program on
this device could read all of your Cardinal data." Invite someone
asks "Who is it for? (optional)" (`meant_for`, sent only to a service of
4), and each time it is opened makes a new invitation; `watch`'s `new
contact` says "You meant this for Bob. They call themselves Thunder."
where the two names differ, and `accept`'s `again` or `watch`'s `reached`
"Reached Ana again." (D109, D110). Each event names the contact by the
start of their identity, as `contacts` and `conversations` do, and its
note has Open, which opens the conversation with them; an event that gives
the whole identity is not as the tables declare it, and says nothing.
What a group's successor did not carry
says "2 things you wrote were not carried into Choir." with Send again
(`group-post-again`, D106), or that the person's role no longer lets them.
A group that moved on to one this version cannot follow says the service's
"Update to follow Garden club" rather than that it ended, and the list
says "Update Cardinal to follow it"; a contact's `unreadable` is said
under their name and in Details (D112). A device seen on software too old
to sync with this one says "Runs an older version, which cannot sync with
this one: update it." (`old_software`, D113). `group-create` sends no
`history` (D111).

- `src/Cardinal.Core`: everything that is not drawing. It runs on any machine.
- `src/Cardinal.Windows`: the window, the microphone and the speakers.
- `tests`: the words, and the whole of `AppModel` against real daemons.

WPF, not the WinUI 3 first proposed: WinUI's XAML compiler runs only on Windows,
so it could not have been built, let alone checked, from Linux.

## Building

    cp ../node/target/x86_64-pc-windows-gnu/release/cardinald.exe src/Cardinal.Windows/

`cardinald.exe` must be a node that speaks the same pairing as the devices it
pairs with: since node a1564d2 the pairing's info message carries the
sender's role, and pairing with an older node fails.
    dotnet publish src/Cardinal.Windows -c Release -r win-x64 --self-contained

Every build of Cardinal.Core first checks that the typed records
(`src/Cardinal.Core/Wire/Records.cs`, `Asks.cs`) are what
`interface/interface.bin` gives, and fails if not; after copying a newer
node's export there, write them with `dotnet run --project generator --
write .`.

The installer, on Windows with WiX 5 (`dotnet tool install --global wix
--version 5.0.2`), from that published folder:

    installer/build.ps1 -Publish <publish folder> -Version 0.1.19

`Cardinal.msi` installs for everyone on the computer: the window and the
service in Program Files, a Start menu entry, and a firewall rule for the
service, so that Windows does not stop to ask whether it may be reached.
Run by hand it shows WiX's standard screens, kept few: a welcome, the
progress, and a finish with "Open Cardinal" ticked, which opens the window;
there is no licence page. Removing it leaves each person's data where it is. The VM in `scripts/vm`
builds it (it has the SDK and WiX at `C:\dotnet`).

## Testing

    CARDINAL_BIN=$PWD/../node/target/debug/cardinal dotnet test tests/Cardinal.Core.Tests

The path must be absolute: the tests run from their own build directory, and
skip the live test if they cannot find the daemon. The test of data another
version wrote starts the service as the window does, from `cardinald` beside
that `cardinal`, and is skipped if it is not there. The daemons' homes are made
under `TMPDIR`.

The test services see no router unless a test names one
(`CARDINAL_TEST_ROUTER_MAC`), and then ask one only on loopback.

Without a daemon, the tests check the base encoding against the node's
vectors (`tests/Cardinal.Core.Tests/vectors`, a copy of the node's
`vectors/encoding.json`; `CARDINAL_VECTORS` names another directory), the
spec's tables as read, requests and replies by number, and pages followed
whole, against a service of the test's own on a Unix socket of type
SOCK_SEQPACKET, as the service listens on Linux.

This runs on Linux, and covers setup, an invitation, a conversation, read
markers and a call with real Opus sound; with three people, a group made,
joined and talked in, an introduction, and a group call in which every voice
reaches everyone apart; what a group is told of a person's always-on device,
asked before joining, kept or stopped when someone new comes, and chosen again
later; an always-on device that is new, offered to the groups once, and what
is asked on refusing someone who still sees it; data another version wrote, refused in words and cleared only on
the person's word; a whole recovery through two guardians who are strangers to each other, with no host, from asking
and accepting to the new words, the device to pair again and "was recovered" under her name; a change of
guardians confirmed after the warning, a recovery that is not hers objected to, and Never, and the guardian left
out told she no longer needs him; and a group that
moves on, with three services: the owner takes someone out, the others follow by themselves and are told who
moved it, the one taken out sees it ended, kept to read, and a role lowered to a reader leaves no field. The window runs on Windows 11, driven by `scripts/drive.py`.

On Windows itself, `scripts/drive.py` drives the window in a VM
(`scripts/vm/README.md`), from nothing, as a screen reader sees it and with
real clicks and keys: setup, an invitation, messages, writing, names and
pictures, notifications with their buttons, and Settings: the network
question (with a test router named in the person's environment), routers and
read markers, each judged by the VM's own service (`scripts/vm/ask.ps1`), and
About someone's always-on devices once the VM is made one; hosting (Sam's
offer accepted in the window with its sees sentence, About Sam saying he
hosts them and End after the dialog, then Host Sam… offering him the VM's
device with a quota typed in; `DRIVE_ONLY=hosting` alone); guardians, with the
VM's person guarding Sam, who is recovered on a new device of his (Agree… and Confirm… after the
warning, other words refused, his objection, "was recovered" under his name), and Tess's change of
guardians confirmed; and last, from nothing, the VM as Ana's new device, recovered from the welcome
page through Bo and Cy, strangers, with no host, to her new words and the device to pair again.
Before them, groups that move on: the VM's person takes Ute out of Choir and lowers Sam to a
reader by clicks, after the dialogs; lowered in Sam's Band, the window has no field and says how it
moved on, with OK; taken out, Band has ended there. `scripts/drive.py --list` prints its parts with their area words (the
node's: basics, files, groups, recovery, contacts, reach, calls, settings,
apps); `DRIVE_ONLY=writing,d89` drives those parts after the start (the
smoke: setup, an invitation, a message each way; `DRIVE_ONLY=start` alone),
and `DRIVE_AREA=groups` the parts of an area, including `video` and
`group_video`, which run their own scripts. Each part prints `TIME <part>
<seconds>` and the run ends with a table; a part that times out or stops
fails, the window starts again on its data, and the drive goes on. With
neither set it is the release run, where a part that cannot run here
fails (video and group_video, without `gst-launch-1.0`); otherwise it
is said as a skip. QEMU's network lets nothing reach the VM but one port:
the VM's service listens on 17171 (the drive's `WIN_PORT`), which the VM's
network forwards from this machine's 127.0.0.1, so a device here that the VM
reached can reach it back where it came from. That is how `clipboard` runs:
a laptop on this machine shows a pairing code, the window adds it by the
code and where it is (Add a device, Advanced), and once joined the laptop
reconnects to the VM by itself. Services here say nothing by multicast DNS but
on loopback (`CARDINAL_TEST_MDNS_INTERFACE`), and the VM's has local discovery
off. Otherwise
every connection starts from the VM: Sam's new device makes the invitation, which the window takes
up under Add someone, saying whom it is for, and Ana's guardians give theirs, added in the window;
the window's own invitation for a guardian there is checked as shown. Given `Cardinal.msi`, it installs that and drives the installed one.
`scripts/video.py` drives calls with video with Sam, whose side is his
service's `call-media` sending GStreamer pictures: answered with voice, then
with video, shown only on Show, hidden and shown again, the compact row and
its fading, wide and tall; and the aspect check, a white circle on a 208x360
picture measured on the VM's screen in a wide window and a tall one, filled
and shown whole, and the window's own circle as Sam's GStreamer decodes it
(`--circle-only` measures only Sam's, with any window, for a before and
after). `scripts/group_video.py` a group's call with Ana, Bo and Cy, each
sending test pictures at both sizes and a test tone as their voice: nobody
asked for a picture before Show video, then which faces the window asks large
or small, the self-view on the large face's corner with the reticle, a face
pinned, a grid again, no name tag under the buttons, and Hide video. Both
say their side's camera as a window does: nothing asks at the start of a
call, the quiet line asks once a camera of theirs comes on, nothing asks
while the window's own camera is on (shown by itself once it is turned on
again), and a camera going off takes that picture away (a face then reads
"Bo: camera off"). The
window's camera is its test picture (`CARDINAL_UI_CAMERA=test`): no camera
or microphone is opened.

Calls with several people (D92 to D94, `api` 3; nothing of it is offered by
a service that says 2). New chat has New group call: two or more contacts,
called in the group made for a call that holds just them and the person, or
in a new one named by the names they suggest for themselves, the person's
first, never a petname. Such groups are not among the chats: they are under
Calls, below them, the most recent call on this device first, each shown by
its people as the person names them, with how its last call ended, Call and
More (Remove from calls…, which leaves as Leave group… does, saying that its
messages and files go with it); one offered has Join and No thanks, or "Missed
group call from Ana". A group's ring is headed by who is calling, where the
service says, and says "Group call with Bo and Cy", "Looked after by Ana",
"Answering adds you to this group." where it does, and the hosts question,
whose two answers take Answer's place; answering says `join`, and the toast
only opens the window for such a ring. On a call between two, Add people
picks contacts, says in one sheet what happens, ends the call and rings
everyone in the group made for it. On a group call, Who is in it, among the
call's buttons (in the compact row over video too), lists the group with
each one's role, "On the call" or Ring, and Add people, greyed with "Only
Ana can add people." for anyone not the owner or an admin. Details of a call
group has Keep this group (a name, asked first: it cannot be undone), and
of any group Make admin… beside each member, with Owner and Admin beside
their names. The words are in `CallGroups.cs`, tested in CallGroupsTest; the
drive's `call_groups` and `call_add` check each (`DRIVE_AREA=calls`).

There is no file mount on Windows yet, so Files lists what is there and no more.
