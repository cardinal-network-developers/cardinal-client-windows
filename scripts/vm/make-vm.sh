#!/bin/bash
# Makes the Windows 11 VM "cardinal-win" in this user's libvirt session and
# installs it from the ISO given, unattended, with a local account `cardinal`
# (password made here, kept in ~/vm/password), an SSH server that takes this
# user's key, and no sleep or lock screen. Then: ssh -p 2222 cardinal@127.0.0.1
#
# Its network is QEMU's own (user networking): nothing is bound or sent on
# this machine's network cards but what the VM itself sends out. This
# machine's 127.0.0.1:2222 reaches the VM's SSH, and 127.0.0.1:17171 the
# port its Cardinal service listens on in the drive (scripts/drive.py,
# WIN_PORT), so that a test device here can reach it back. The clock is UTC,
# as the Windows set up here is (autounattend.xml); with libvirt's default
# for Windows, the host's local time, Windows' UTC was off by the host's
# offset from UTC.
set -euo pipefail
ISO=${1:?the Windows 11 ISO}
HERE=$(cd "$(dirname "$0")" && pwd)
mkdir -p ~/vm/iso
[ -f ~/vm/password ] || { python3 -c "import secrets;print(secrets.token_urlsafe(12))" > ~/vm/password; chmod 600 ~/vm/password; }
PW=$(cat ~/vm/password)
sed "s|@PASSWORD@|$PW|g" "$HERE/autounattend.xml" > ~/vm/iso/autounattend.xml
sed "s|@PUBKEY@|$(cat ~/.ssh/id_ed25519.pub)|" "$HERE/setup.ps1" > ~/vm/iso/setup.ps1
xorriso -as mkisofs -quiet -J -r -V UNATTEND -o ~/vm/unattend.iso ~/vm/iso/
virt-install --connect qemu:///session \
  --name cardinal-win --osinfo win11 \
  --memory 8192 --vcpus 4 --cpu host-passthrough \
  --boot uefi,loader=/usr/share/OVMF/OVMF_CODE_4M.ms.fd,loader.readonly=yes,loader.type=pflash,loader.secure=yes,nvram.template=/usr/share/OVMF/OVMF_VARS_4M.ms.fd \
  --features smm.state=on \
  --tpm emulator,model=tpm-crb,version=2.0 \
  --disk path=$HOME/vm/cardinal-win.qcow2,size=80,bus=sata,format=qcow2 \
  --cdrom "$ISO" \
  --disk path=$HOME/vm/unattend.iso,device=cdrom,bus=sata \
  --network none --clock offset=utc,rtc_tickpolicy=catchup,pit_tickpolicy=delay,hpet_present=no \
  --qemu-commandline='-netdev user,id=n0,hostfwd=tcp:127.0.0.1:2222-:22,hostfwd=tcp:127.0.0.1:17171-:17171 -device e1000e,netdev=n0,bus=pcie.0,addr=0x10' \
  --graphics vnc,listen=127.0.0.1 --video vga \
  --noautoconsole --wait 0
# UEFI asks for a key to boot from the DVD: press one for a while.
for i in $(seq 30); do
  virsh -c qemu:///session send-key cardinal-win KEY_ENTER >/dev/null 2>&1 || true
  sleep 1
done
# virt-install handed off at once, so the first restart stops the VM: start it
# again each time it stops, until Windows answers over SSH.
for i in $(seq 360); do
  if timeout 10 ssh -p 2222 -o StrictHostKeyChecking=accept-new -o BatchMode=yes -o ConnectTimeout=5 \
       cardinal@127.0.0.1 'Test-Path C:\setup-done.txt' 2>/dev/null | grep -q True; then
    scp -q -P 2222 "$HERE/uia.ps1" "$HERE/insession.ps1" "$HERE/gui.ps1" cardinal@127.0.0.1:C:/Users/cardinal/
    echo "ready"; exit 0
  fi
  virsh -c qemu:///session domstate cardinal-win | grep -q running || virsh -c qemu:///session start cardinal-win >/dev/null
  sleep 10
done
echo "not ready after an hour" >&2; exit 1
