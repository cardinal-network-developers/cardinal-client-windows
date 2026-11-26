# Typed records

What the window says to the service and reads from it, as records
declared once, in the node (`crates/interface`), and generated here. No
tree by name and no hex between the pipe and the record: bytes stay bytes.

- `interface/interface.bin` (repo root) is the node's export of its
  tables; `interface/FROM` names the node commit it is from (now main
  4ded0c3). `interface.txt` beside it is its text rendering, for reading
  and diffs.
- `dotnet run --project generator -- write .` writes `Records.cs` (every
  record, every reply as `<Request>Reply`, the `call-media` frames, the
  `watch` events, what the program writes) and `Asks.cs` (every request's
  arguments) from it, reading it with the window's own `Base.cs`. Every
  build of Cardinal.Core runs the generator's `check` first
  (`CheckGenerated` in `Cardinal.Core.csproj`), which fails the build while
  they are not what the export and `FROM` give. To move to a newer node:
  copy its `crates/interface/interface.bin` and `interface.txt`, say its
  commit in `FROM`, write, build. The export is read by its numbers; a key
  it gains is passed over.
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
`voice.Voice_`, the frame `audio.Audio_`). A request's arguments are all
optional, so each is a field the window sets:
`service.AskAsync(new Asks.Files { Path = p })` gives a
`Records.FilesReply`. Values are laid out in `Slot`s (a number, or an
object), so a number read is never boxed, and one buffer of them per depth
is used again for every record read there.

Reading is strict: not the base encoding is `Malformed`; the base encoding
but not as declared (a field always sent missing, another type, bytes of
another length) is `NotAsDeclared`, naming the record and field.
`Connection.AskAsync(Args)` turns both into a `ServiceError` ("The answer
to files could not be read: file: name is always sent, and is not
there."), never into "not running". In `call-media` such a frame is let
go, as a broken one always was. A reply that says no is the
`ServiceError` it was by name, with `ItemId` (error 4's item, as bytes)
beside `Item`. The window requires a service of 0.1.27 or newer (whose
replies the records read: every field added since is optional) and says
plainly to update an older one (`ServiceLink.NewEnough`,
`Words.UpdateTheService`).

## Converting a request

1. Ask it typed: `service.AskAsync(new Asks.X { ... })`; an id from the
   window's model goes as `Interface.IdOf(hex)` (its bytes), a name a
   person typed as `Interface.AsRef(text)`.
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

The window's model (Person, Group, Message, FileEntry, Member, Answer)
still keys by hex ids: the records' ids are turned into it in one place
each (`Interface.Hex`), and a call's voices once each (`CallLine.VoiceOf`).
That goes last, with the tree.

## What is typed, and what is left

Typed (13 requests): `hello`, `conversations`, `contacts`, `groups`,
`messages`, `say`, `mark-read`, `call`, `call-start`, `call-answer`,
`call-end`, `call-media` and all its frames both ways, `files`.

Left by name (2026-11-26, branch `typed-records`): 71 requests, asked at
107 places: AppModel.cs 90, AppModel.CallGroups.cs 7, Guardians.cs 3,
Recovery.cs 3, Model.cs 2, ServiceLink.cs 2 (`watch`); and 10 answers kept
as requests by name in `Answer` (Model.cs). Reads by name (`["field"]`),
526 in all: Model.cs 142, Guardians.cs 79, AppModel.cs 72, Hosting.cs 40,
Recovery.cs 23, Notify.cs 20, CallGroups.cs 18, FileHistory.cs 14,
Leaving.cs 12, HistoryCost.cs 11, Network.cs 10, Succession.cs 10,
Faces.cs 6, and 9 more; about 110 of them are the by-name converters kept
beside the typed ones (Model.cs mostly) for the tests. In order:

1. The requests that only write, whose answer is done or ignored
   (edit-message, react, delete-message, save-attachment, the group
   writes, put, move, copy, remove, mkdir, share, device-rename,
   read-markers, …): little to read, bytes to compare.
2. `status` (the largest reply: sync, copies, holders, network, routers,
   Bluetooth, pairing; most of Model.cs's and Network.cs's reads), with
   `me`, `devices`, `recovery-sheet`, `conditions`, `clip`, `watch`.
3. `group-members` (Member.From), `contact-status`, `contact`,
   `invitations`, `introductions`, `hosting` and its kin (Hosting.cs),
   `history`, `conflicts`, `space-usage`, `deleted` (FileHistory.cs,
   HistoryCost.cs).
4. `Answer` (Model.cs: group-join, -decline, -reach, introduction-accept,
   -decline, kept as JSON text and parsed back) holding typed arguments
   (`IReadOnlyList<WireRecord>`) and asked through a non-generic
   `AskAsync`; then guardians and recovery (Guardians.cs, Recovery.cs,
   GuardianWindows.cs). The riskiest: answers compared by what they say
   (Asking.Equals), `answer.Cmd` read by the window, the words added to a
   request (`guardians-set`), error 5 and 6 (needs words, needs for), and
   flows the drives reach only in `guardians` and `recovering`.
5. The model's ids as bytes (or a small value type), hex only where shown;
   voices too (CallVideo, Faces, Viewports, Sound.cs).
6. Then the tree goes: `Interface.cs`'s converter, `LocalInterface.txt`
   (35 KB carried in the DLL), `Request.Make`, the `From(JsonNode)`
   converters and the paging by name move to the tests (as `ByName.cs`)
   until the typed window has been through one release's full drive, and
   then go; `scripts/wire.py` (the drives) reads `interface/interface.bin`
   instead of `LocalInterface.txt`. System.Text.Json stays only for the
   window's own files (`Told`, host cards).

Until then the old tree lives beside the new path: every request not yet
converted still goes through `Interface.Encode`/`Decode`, so both are in
the DLL.

## What it costs, and gives

Measured 2026-11-26 (`TypedTest.Bench`, `CARDINAL_BENCH=1`, Release, on
Saint Joseph; the window's own reading, no pipe): a folder of 5,000 in five
pages, read, put together and made into FileEntry, 20.3 ms and 23.0 MB
allocated by name, 3.2 ms and 3.3 MB typed (the reading alone 5.5 ms,
12.3 MB against 0.42 ms, 0.88 MB); 300 conversations made into Person,
1.19 ms and 3.2 MB by name, 0.14 ms and 0.31 MB typed.

Size: Cardinal.Core.dll 693,248 bytes on main, 992,256 with the records
(+43%: metadata +191 KB, IL +107 KB, for about 370 generated classes and
2,000 fields; the records alone, before any request was converted, were
+280 KB). The published window: 234,513,297 bytes, 234,875,953 (+0.15%);
its zip +108 KB. To come back: `LocalInterface.txt` (35 KB) and the
converter by name when the tree goes; the layouts as UTF-8 rather than
.NET's UTF-16 strings (about 24 KB); the arguments' maker, which only the
tests' services and paging use (about 9 KB of IL).
