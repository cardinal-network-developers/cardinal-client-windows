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
- `vmtype.py 'text' [--enter]` or `--keys KEY_...`: the VM's keyboard, for
  what UI Automation cannot reach (UAC, the lock screen).
- `virsh -c qemu:///session screenshot cardinal-win --file x.ppm`.

`scripts/drive.py` uses all of these.

Learned on the way: the OpenSSH capability's firewall rule covers private
networks only, and QEMU's network is public to Windows (setup.ps1 widens it);
PowerShell opened with Win+R is not elevated (Ctrl+Shift+Enter, then Alt+Y).
