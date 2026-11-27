# Typed records

What the window says to the service and reads from it, as records
declared once, in the node (`crates/interface`), and generated here. No
tree by name and no hex between the pipe and the record: bytes stay bytes.

- `interface/interface.bin` (repo root) is the node's export of its
  tables; `interface/FROM` names the node commit it is from (now
  f03582c, branch `interface-followups`, the same wire as main 4320b4e).
  `interface.txt` beside it is its text rendering, for reading and diffs.
- `dotnet run --project generator -- write .` writes `Records.cs` (every
  record, every reply as `<Request>Reply`, the `call-media` frames, the
  `watch` events, what the program writes) and `Asks.cs` (every request's
  arguments) from it, reading it with the window's own `Base.cs`. Every
  build of Cardinal.Core runs the generator's `check` first
  (`CheckGenerated` in `Cardinal.Core.csproj`), which fails the build while
  they are not what the export and `FROM` give. To move to a newer node:
  copy its `crates/interface/interface.bin` and `interface.txt`, say its
  commit in `FROM`, write, build. The export is read by its numbers; a key
  it gains is passed over. The generator refuses an export of another
  `schema` than the one it reads (1), one whose `layout` of a message is
  not what `Wire.cs` reads (a request's number and a reply's status at key
  0, why at 1, a reply's fields from 2, a stream's from 1), and one whose
  `why` is not always-sent text. The node's `tooling` requests (inspection
  and measuring, which no window asks) are left out, with the records only
  they hold. From the export besides the records: `Wire.MaxMessage`, the
  statuses (`Statuses.TooLarge`, `Descs.StatusName`), `Descs.MinService`,
  `Descs.UnnamedStatus`, and each paged request's `one_page`.
- `Wire.cs` is everything else, written once: measuring and writing a
  message into one array of exactly its size, reading strictly straight
  from the bytes, the text rendering with names (`ToString`), sameness by
  value (`Equals`), and paging by the request's declared `page` and
  `lists` (`ServiceLink.AskAsync(Args)`). A generated record is only its
  readonly fields, one constructor, and `WireValues`, which lays its values
  out in the order of its fields; its list of fields is one string (its
  layout, read once when first used), and how one is made from what was
  read is one case of a maker's switch.

## How they read in C#

text `string`; bytes `byte[]`, of exactly its length where the export
gives one (checked when written and read); uint and int `long`; bool
`bool`; ref `Ref` (`Ref.Typed` text, `Ref.Id` an id's bytes); kind `Kind`;
int or text `Scalar`; a list `IReadOnlyList<T>` (an array underneath); a
record its class in `Records`. A field a message may leave out is nullable
(`long?`, `string?`, `Records.Call?`); one always sent is not. A number no
longer used has no field: never sent, passed over when read, as any
number not declared is; the class says it in a comment. A field named as
its class ends in `_` (C# allows no member so named: `group.Group_`,
`voice.Voice_`, the frame `audio.Audio_`); its constructor's parameter
does not (`audio:`). Values are laid out in `Slot`s (a number, or an
object), so a number read is never boxed, and one buffer of them per depth
is used again for every record read there.

## Asking

A request's arguments are all optional, and each is given by name where
the request is made: `service.AskAsync(new Asks.Files(path: p))` gives a
`Records.FilesReply`. A request is made whole and never changed after:
its fields are readonly, so nothing can set one later, nor change a
request kept to be asked again. An argument given by its place alone,
where two of one type could swap places and compile, fails
`RulesTest.EveryRequestIsMadeWithItsArgumentsNamed`, which reads every
`new Asks.X(…)` in the window and its tests, and every `new Records.X(…)`
the window writes (`call-media`'s frames). A request built in steps
chooses each argument where it is named: `new Asks.CallAnswer(formatNames:
FormatNames(group, video: false), join: CallJoins ? true : null, reach:
reach)`.

## Reading

Reading is strict, as the reference (the node's crate) reads:

- Not the base encoding is `Malformed`; the base encoding but not as
  declared (a field always sent missing, another type, bytes of another
  length, a reply whose key 0 is not its status) is `NotAsDeclared`,
  naming the record and field. `Connection.AskAsync(Args)` turns both
  into a `ServiceError` ("The answer to files could not be read: file:
  name is always sent, and is not there."), never into "not running". In
  `call-media` such a frame is let go, as a broken one always was.
- A refusal's why is always there and text, and its `at` and `id` of
  their types, or the reply is not as declared (the export's `why` and
  `error`). It is the `ServiceError` it was by name, with `ItemId` (error
  4's item, as bytes) beside `Item`. A why that is empty is said as its
  status's name, or for a status with none the export's `unnamed_status`
  ("failed"), as the crate's `Failed::words` says it (`Wire.Words`).
- A list's header makes room for 256 items at most before they are read
  (the reference's `MOST_RESERVED`), grown as they come.
- A stream's message of a kind this window does not know is read to its
  end before it is passed over.
- The window requires a service of the export's `min_service` (0.1.27) or
  newer, whose replies the records read (every field added since is
  optional), and says plainly to update an older one
  (`ServiceLink.NewEnough`, `Words.UpdateTheService`). `hello`'s `version`
  is read as the crate's `new_enough` reads it (`Wire.NewEnough`): three
  decimal numbers apart by dots, with no leading zeros and no `v`, then
  nothing or a pre-release, which comes before the release of the same
  numbers (`0.1.27-rc1` is older than `0.1.27`).

## Paging

`ServiceLink.AskAsync(Args)`, as the crate's client pages (`client::Pages`,
going past what is too large, as `ask_past`):

- Arguments giving any of their request's `one_page` (its cursor and
  `limit`: `after limit`, or `before limit` back from the newest) ask for
  that page alone, as it comes, `more` and `next` as it says them.
- Otherwise page after page on one connection, after the last one's
  `next`, or back from the newest before the oldest given, until one says
  no more comes; a page that adds nothing ends the asking. The pages'
  lists are joined (oldest first back from the newest), with no `more` or
  `next`.
- An item too large for a message on its own (error 4) is left out
  (`LeftOut` counts it), and the page from past it asked: from one more
  than its place, if that is no earlier than where the page began, or
  before its id, if not the one it was asked before; otherwise that error
  is the answer. A listing whose every item is too large is answered
  empty, by the page past the last of them, as any page past the last is.
- No more than 10,000 asks for one answer.

## Converting a request

1. Ask it typed: `service.AskAsync(new Asks.X(name: value, …))`; an id from the
   window's model goes as `id.Ref` (its bytes), a name a person typed as
   `Named(text, at)`.
2. Read the reply's fields, and give each converter a typed overload
   beside the one by name (`Person.From(Records.Conversation)`). Where a
   test calls the one by name with `null`, give the typed one its own name
   (`Words.MetOf`), so that `null` stays the by-name one's.
3. Prove it in `TypedTest`: the request's bytes both ways for each way the
   window asks it, against `Interface.Encode`; its replies, captured from a
   real service (`DRIVE_CAPTURE=<file> scripts/drive.py`, kept in
   `tests/Cardinal.Core.Tests/replies`), read both ways and compared on
   what the window makes of them. Code the typed way replaced, which the
   window no longer has, is kept whole in `tests/.../ByName.cs`. Then the
   unit tests and the drive parts of the screens it touches.

The window's model holds ids as their bytes (`Id`, Id.cs: a value over the
record's own `byte[]`, not copied, with equality, hashing and an order by
its bytes): Person, Group, Member, Message and what comes with it, Asking,
the files' who and group, devices' keys, spaces, deleted files, a group's
moves and what was kept after a recovery, a hosting's who, the members
reached through, and a call's voices (CallVideo, Faces, Viewports,
CallSound, the window's faces), each made once from the record's bytes
(`new Id(bytes)`) and sent as them (`id.Ref`, `id.Bytes`). Its text is the
hex, made only where an id is shown (a device to pair again, one set
aside), names a file (the pictures kept, this person's files of always-on
devices seen and of host cards), is kept in one of the window's own files
(host cards, the always-on devices seen, the notifications told of, which
also name Windows' toasts), or goes as text on purpose (`group-rejoin`);
`ToString` is that hex, so words and file names read as before.

## What is typed, and what is left

Typed (13 requests): `hello`, `conversations`, `contacts`, `groups`,
`messages`, `say`, `mark-read`, `call`, `call-start`, `call-answer`,
`call-end`, `call-media` and all its frames both ways, `files`.

The first family (2026-11-27), the requests that only write, each made in
one place (`Asked.cs`) and held by TypedWritesTest to the bytes main made
(its constructions kept whole in the tests' `ByName.cs`): `save` (a file,
a version, the small pictures' copies), `save-attachment`, `copy`,
`share`, `move`, `remove`, `restore`, `undelete`, `mkdir`, `put`,
`edit-message`, `react`, `delete-message`, `contact` (a name, a picture, a
setting), `introduce`, `me` (the person's name), `device-rename`,
`network`, `read-markers` (both ways), `setup-finish`, `group-create`,
`group-add`, `group-remove`, `group-role`, `group-set` (Keep this group),
`group-post-again`, `group-moved-seen`, `group-confirm-move`,
`group-connect`.

The second: `status` (sync, what was not saved, copies and their
holders, the network, devices, routers, history kept, Bluetooth, the
joining device's power, this device's name), `me`, `recovery-sheet` (the
always-on devices new to the window), `conditions`, `clip` and
`clip-copy`, `router`, `watch` (the news, and the window's own), and
setting up and pairing (`setup-begin`, `pair-show`, `pair-type`). The
window does not ask `devices`: `status` lists them.

The third: `group-members` (About the group, a call's group, the lines
beneath its members), `contact-status` (whether someone can be reached
now, presence), `contact` with its answer (telling someone where the
always-on devices are, taking one out, refusing someone and the groups
that still see the address), `introductions`, `hosting` (and the cards
in the conversation), `host-offer`, `host-accept`, `host-end`, `history`,
`deleted`, `conflicts`, `space-usage`, `keep-old`, `history-empty`,
`group-leaving`, `group-leave`, `group-rejoin` (the id as text, as by
name), `group-reach` (a new device's groups, About the group), `invite`,
`accept`, and the group made for a call. The window does not ask
`invitations`.

The fourth: `Answer` holds typed requests (`IReadOnlyList<WireRecord>`,
made whole when the answer is, by `Asked`), compared by what they hold,
and asked through `ServiceLink.AskAnyAsync`: `group-join`,
`group-decline`, `group-reach`, `introduction-accept`, `-decline`; then
guardians and recovery: `guardians` and `guarding` (Your devices, the
dialogs that ask and choose), `guardians-ask`, `-set`, `-object`,
`guarding-accept`, `-invite`, `-caution`, `-endorse`, `-confirm`,
`-confirm-change`, `-never`, `accept` for someone guarded, `recover`,
`recover-start`, `-invite`, `-finish`, `-undo`, `-kept-seen`. Nothing is
held as JSON text any more. A name marked as an id (a NUL, then hex) that
is not the hex of bytes is `Ref.NotHex`: refused when the request is sent,
in the words the way by name refused it then, so that an answer can be
made before it is given. (Since step 5 an id the window holds is bytes,
and cannot be other.)

And what the service's program writes (`--store`, `--clear`,
`Wire.Said`), read as strictly: a `--store` without what it is declared
always to say is taken as nothing to refuse, as one that cannot be read
is. With that, every request the window asks is typed, and no reply is
read by name anywhere in the window.

The way by name is out of the window (2026-11-27, step 6): no request is
asked by name and no reply read by name anywhere in it, and nothing of the
way by name is in Cardinal.Core. It is kept, whole, in the tests
(`tests/Cardinal.Core.Tests/ByName/`), which hold the typed way to it,
until the typed window has been through one release's full drive; then it
goes:

- `Interface.cs`: the spec's tables as text (`LocalInterface.txt`, now
  carried by the test assembly), `Encode`, `Decode`, `DecodeProgram`, the
  converter by name, and the helpers of the way by name (`Hex`, `IdOf`,
  `AsRef`, `BytesOf`, `Same`, `IdIn`, the statuses and frames' numbers).
- `Link.cs`: asking by name as extensions (`Connection.AskAsync(JsonObject)`,
  `ServiceLink.AskAsync(JsonObject)` with its pager, `StreamAsync(JsonObject)`,
  `AppModel.WithFormats`), `ServiceError.ItemHex()`, and `Request.Make`.
- `Readers.cs`: every reader by name main had beside the typed one
  (`From(JsonNode)` and its kin, and the builders `Guardians.Set`,
  `Heeded`, `Recovery.UndoKept`, `KeptSeen`, `Finish`, `CallLine.CameraFrame`),
  each in `<Type>ByName` (`PersonByName.From(json)`), with the JSON helpers
  in `Json`; and `ByName.cs` beside them, as before.

The window gives the tests only what they need to ask by name on the
service's own connection (`ServiceLink.Channel`, `LeftOut`'s setter) and
the shared helpers the readers by name call (internal: `Asking.Offer`,
`CallGroups.RowOf`, `Words.SyncOf`, …). A test made with a JSON fixture
reads it through the moved readers; `scripts/wire.py` (the drives) reads
the node's export (`interface/interface.txt`, the text rendering of
`interface.bin`) in place of the tables: the same numbers, and what the
tables lacked (`not_heard`, `recover-stop-waiting`).

System.Text.Json is left in Cardinal.Core for the window's own two files
alone: the notifications told of (`Told`, Notify.cs) and the host cards
(`HostCard.Read`, `Write`, Hosting.cs). The window project has none.

## What it costs, and gives

Measured 2026-11-26 (`TypedTest.Bench`, `CARDINAL_BENCH=1`, Release, on
Saint Joseph; the window's own reading, no pipe): a folder of 5,000 in five
pages, read, put together and made into FileEntry, 20.3 ms and 23.0 MB
allocated by name, 3.2 ms and 3.3 MB typed (the reading alone 5.5 ms,
12.3 MB against 0.42 ms, 0.88 MB); 300 conversations made into Person,
1.19 ms and 3.2 MB by name, 0.14 ms and 0.31 MB typed.

Size, 2026-11-27, Release, against main b5c5280: Cardinal.Core.dll
693,248 bytes on main, 963,072 now (+269,824, +39%; 981,504 before the
layouts went into one UTF-8 string). What it is: metadata +164 KB (types
493 -> 871, methods 3,733 -> 4,859, fields 2,635 -> 4,312, for the
generated records, replies, requests and frames; #US 57 -> 66 KB, #Strings
57 -> 71 KB, #Blob 67 -> 89 KB) and IL +92 KB (the generated code 79 KB:
constructors and `WireValues` 26 KB, the descriptions' set-up 14 KB, the
makers 17 KB, the requests 8 KB, Wire.cs 7 KB; and the typed readers and
`Asked` beside the ones by name, +14 KB). The published window
234,493,995 -> 234,827,955 bytes (+333,960, +0.14%): Cardinal.Core.dll and
its pdb (+64 KB); its zip 91,377,515 -> 91,483,695 (+106 KB). Reading,
measured again (`TypedTest.Bench`, Saint Joseph, Release): a folder of
5,000 21.2 -> 3.2 ms and 23.0 -> 3.3 MB allocated; 300 conversations 1.17
-> 0.12 ms. To come back when the tree goes
(step 6): `LocalInterface.txt` (35 KB), the converter by name, and the
readers by name kept beside the typed ones.

After steps 5 and 6 (2026-11-27, `typed-records` bb745dd; Release,
published on Saint Joseph beside main b5c5280, each with the same
`cardinald.exe` of node main 4320b4e and `cardinal_vpx.dll`):
Cardinal.Core.dll 693,248 on main, 870,400 now (+177,152, +25.6%; 963,072
before the tree went). What is left of the growth is the generated code
alone: metadata 394,016 -> 528,544 (+134,528: types 493 -> 844, methods
3,733 -> 4,571, fields 2,635 -> 4,142; #US 57 -> 60 KB, #Strings 57 -> 69
KB, #Blob 67 -> 86 KB) and IL 259,415 -> 323,968 (+64,553: the typed code
79,328, of it the records' constructors and `WireValues` 26,883, the
descriptions' set-up 13,930, the requests 8,459, Wire.cs 7,322 and the rest
of Wire/ 22,734; the window's own code 258,663 -> 243,888, −14,775, with
the converter and the readers by name out of it), less the tables carried
as text (35,368 of resources, now none). The published window 234,493,675
-> 234,724,319 bytes (+230,644, +0.10%): Cardinal.Core.dll (+177,152), its
pdb (+52,424) and Cardinal.dll (+1,024); its zip 91,376,519 -> 91,450,262
(+73,743).
