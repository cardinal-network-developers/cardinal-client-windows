# A Windows VM for the window

Windows 11 under KVM in an ordinary user's libvirt session (`qemu:///session`;
the user needs to be in `kvm`), installed unattended from Microsoft's
evaluation ISO, which runs 90 days:

    scripts/vm/make-vm.sh ~/vm/win11-eval.iso

It has a TPM 2.0 (swtpm), Secure Boot, a SATA disk and an e1000e card, so
Windows needs no drivers of ours. Networking is QEMU's own (user
networking), so nothing is bound or sent on this machine's network cards but
what the VM itself sends out: the VM reaches this machine as 10.0.2.2, and
this machine reaches the VM at two ports of its own 127.0.0.1 only, 2222 for
its SSH server and 17171 for the port its Cardinal service listens on in the
drive (`WIN_PORT` in `scripts/drive.py`, which writes it to the service's
config.toml). A test device on this machine that the VM reached comes from
127.0.0.1 as far as the device can tell, and finds the VM again there at the
port the VM's service says it listens on: so a device added from the window
reconnects to it, as on one network. Multicast does not pass, so the VM and
this machine do not find each other by discovery. The clock is UTC, as
Windows is set up here: with libvirt's default for Windows (the host's local
time) and a Windows in UTC, Windows' clock was off by the host's offset, and
whatever two devices order by time (the shared clipboard: the later copy
wins) went wrong. Setup makes a local account `cardinal` (an
administrator, signed in at start), an SSH server that takes this user's key
and gives PowerShell, and turns off sleep and the lock screen.

- `ssh -p 2222 cardinal@127.0.0.1`: PowerShell, elevated, with no desktop.
- `gui.ps1 <exe>`: starts a program on the desktop (a scheduled task in the
  signed-in session).
- `insession.ps1 dump|invoke|set|edit|focus ...` runs `uia.ps1` there: the
  window as a screen reader sees it, and pressing, typing and choosing by name.
- `ask.ps1 -B64 <request>` asks the service on the VM one thing over its pipe
  in message mode, as the window does: the request's message in base64 in,
  the reply's out, which `scripts/wire.py` makes and reads. The drive judges
  by its answers, and puts the repository's copy on the VM each run.
- `relay.ps1 -To 10.0.2.2:<port>`, run in the signed-in session: a pipe by
  the service's name whose connections are carried to a TCP port on this
  machine and back, message for message, where the drive's stand-in
  (`scripts/standin.py`) puts a real service of this machine in the VM
  service's place (the `standin` part). Its pipe is opened for overlapped
  I/O: on a synchronous pipe, a thread waiting to read holds up another's
  write, and a reply waits for the next request.
- `calendar.ps1 -Pipe <the service's pipe>-apps new <name>`, run in the
  signed-in session (a scheduled task): `cardinal-calendar.exe` beside it,
  as a program of the person's on the pipe for programs, writing what it
  said and its exit code to `calendar-out.txt` (the `programs` part). Not
  elevated: the service, which is not, cannot read an elevated program's
  image, and refuses a program it cannot name ("it cannot be told").
- `vmtype.py 'text' [--enter]` or `--keys KEY_...`: the VM's keyboard, for
  what UI Automation cannot reach (UAC, the lock screen).
- `virsh -c qemu:///session screenshot cardinal-win --file x.ppm`.

`scripts/drive.py` uses all of these.

Learned on the way: the OpenSSH capability's firewall rule covers private
networks only, and QEMU's network is public to Windows (setup.ps1 widens it);
PowerShell opened with Win+R is not elevated (Ctrl+Shift+Enter, then Alt+Y).

`impostor.ps1` checks the window against a pipe by Cardinal's name that
another account made while no service ran: run it as a second, standard
account (a scheduled task), start the window, and C:\impostor\got.txt should
show connections but no `GOT` line, while the window says another account is
using the channel; stopping it, the service starts within seconds. Windows
PowerShell 5.1 is .NET Framework, so the pipe's security goes to
`NamedPipeServerStream`'s constructor (there is no `NamedPipeServerStreamAcl`
there; a script using it makes no pipe and counts nothing real).
