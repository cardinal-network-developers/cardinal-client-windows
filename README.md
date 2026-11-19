# Cardinal for Windows

A WPF window on the Cardinal service, with Windows 11's own look (the Fluent
theme in .NET 9) and its dark mode. It speaks the same JSON interface as every
other client (`apps.md#the-local-interface`), over a named pipe, and starts
`cardinald.exe` if it is not running. There is no `cardinal` command on such a
machine, so before starting it the window asks the program what data it would
start on (`cardinald --store`). Where another version wrote it, nothing is
started or changed, and the window says so in words. Of an earlier version's
data it offers to start again, which says what will be removed, asks first,
and clears it (`cardinald --clear`); of a later version's, or one it cannot
tell, or data whose marker cannot be read at all, it offers nothing to clear.
Where clearing is refused because a service holds the data, the window says
Cardinal is already running. A second service that stops for the same reason
says so only on its own error output, which the window does not read: it goes
on saying Starting Cardinal. So does one that cannot lock its data; clearing
says why in the service's words. Your devices is asked again every few
seconds while shown, since the service sends no news when a check of a copy
comes back.

The service says nothing when an always-on device is new, and shares it with
no group by itself. So the window notes the always-on devices it has seen, in
`Cardinal window` under the local application data, and asks once about one
that is new which groups to share it with. Opened for the first time, it notes
what is there and asks about none of it.

Closed, the window goes on in the notification area, whose menu has Open at
login and Share from Send to (both off until chosen). The latter puts a
Cardinal shortcut in the person's Send to folder: files sent to it reach the
window already running, which asks who to share them with. With a message
they are sent in it, which also puts them in the shared folder; without,
they are copied into that person's folder and the conversation shows
nothing. A pipe by the service's name that another account made is refused
before anything is sent over it, and the window says so.

- `src/Cardinal.Core`: everything that is not drawing. It runs on any machine.
- `src/Cardinal.Windows`: the window, the microphone and the speakers.
- `tests`: the words, and the whole of `AppModel` against real daemons.

WPF, not the WinUI 3 first proposed: WinUI's XAML compiler runs only on Windows,
so it could not have been built, let alone checked, from Linux.

## Building

    cp ../node/target/x86_64-pc-windows-gnu/release/cardinald.exe src/Cardinal.Windows/
    dotnet publish src/Cardinal.Windows -c Release -r win-x64 --self-contained

The installer, on Windows with WiX 5 (`dotnet tool install --global wix
--version 5.0.2`), from that published folder:

    installer/build.ps1 -Publish <publish folder> -Version 0.1.18

`Cardinal.msi` installs for everyone on the computer: the window and the
service in Program Files, a Start menu entry, and a firewall rule for the
service, so that Windows does not stop to ask whether it may be reached.
Removing it leaves each person's data where it is. The VM in `scripts/vm`
builds it (it has the SDK and WiX at `C:\dotnet`).

## Testing

    CARDINAL_BIN=$PWD/../node/target/debug/cardinal dotnet test tests/Cardinal.Core.Tests

The path must be absolute: the tests run from their own build directory, and
skip the live test if they cannot find the daemon. The test of data another
version wrote starts the service as the window does, from `cardinald` beside
that `cardinal`, and is skipped if it is not there. The daemons' homes are made
under `TMPDIR`.

This runs on Linux, and covers setup, an invitation, a conversation, read
markers and a call with real Opus sound; with three people, a group made,
joined and talked in, an introduction, and a group call in which every voice
reaches everyone apart; what a group is told of a person's always-on device,
asked before joining, kept or stopped when someone new comes, and chosen again
later; an always-on device that is new, offered to the groups once, and what
is asked on refusing someone who still sees it; and data another version wrote, refused in words and cleared only on
the person's word. The window runs on Windows 11, driven by `scripts/drive.py`.

On Windows itself, `scripts/drive.py` drives the window in a VM
(`scripts/vm/README.md`), from nothing, as a screen reader sees it and with
real clicks and keys: setup, an invitation, messages, writing, names and
pictures, and notifications with their buttons. Given `Cardinal.msi`, it
installs that and drives the installed one.

There is no file mount on Windows yet, so Files lists what is there and no more.
