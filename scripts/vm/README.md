# A Windows VM for the window

Windows 11 under KVM in an ordinary user's libvirt session (`qemu:///session`;
the user needs to be in `kvm`), installed unattended from Microsoft's
evaluation ISO, which runs 90 days:

    scripts/vm/make-vm.sh ~/vm/win11-eval.iso

It has a TPM 2.0 (swtpm), Secure Boot, a SATA disk and an e1000e card, so
Windows needs no drivers of ours. Networking is QEMU's own: the VM reaches
this machine as 10.0.2.2, and this machine reaches its SSH server at
127.0.0.1:2222 only. Setup makes a local account `cardinal` (an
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
