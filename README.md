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
tell, it offers nothing to clear.

- `src/Cardinal.Core`: everything that is not drawing. It runs on any machine.
- `src/Cardinal.Windows`: the window, the microphone and the speakers.
- `tests`: the words, and the whole of `AppModel` against real daemons.

WPF, not the WinUI 3 first proposed: WinUI's XAML compiler runs only on Windows,
so it could not have been built, let alone checked, from Linux.

## Building

    cp ../node/target/x86_64-pc-windows-gnu/release/cardinald.exe src/Cardinal.Windows/
    dotnet publish src/Cardinal.Windows -c Release -r win-x64 --self-contained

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
later; and data another version wrote, refused in words and cleared only on
the person's word. The window itself has never been run: it compiles here, and
needs a Windows machine for the rest.

There is no file mount on Windows yet, so Files lists what is there and no more.
