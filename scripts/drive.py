#!/usr/bin/env python3
"""The window on a Windows VM, driven as a screen reader sees it, against a
real service on the machine that runs the VM. Results are judged by what the
window shows and by the other person's service.

Needs the VM `scripts/vm/make-vm.sh` makes (see its README): reachable with
`ssh -p 2222 cardinal@127.0.0.1`, with `uia.ps1`, `insession.ps1` and
`gui.ps1` in C:\\Users\\cardinal. Usage, on the machine running the VM:

    scripts/drive.py [cardinal-win.zip]

With a zip, the window and service in it are put in C:\\Cardinal first. Each
run starts from nothing: the window, the service and their data on the VM are
removed. The other person ("Sam") gets a home under a temporary directory.
"""
import os
import re
import shutil
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent.parent
BIN = os.environ.get("CARDINAL_BIN", str(HERE.parent / "node/target/debug/cardinal"))
OUT = Path(os.environ.get("DRIVE_SHOTS", HERE / "shots"))
VM = ["ssh", "-p", "2222", "-o", "BatchMode=yes", "-o", "ConnectTimeout=5", "cardinal@127.0.0.1"]
DOMAIN = "cardinal-win"
results = []


def check(what, ok):
    results.append((what, bool(ok)))
    print(("PASS  " if ok else "FAIL  ") + what, flush=True)


def until(f, what, secs=30):
    end = time.time() + secs
    while time.time() < end:
        v = f()
        if v:
            return v
        time.sleep(0.5)
    raise TimeoutError(what)


def ps(command, timeout=60):
    """Runs PowerShell on the VM, over SSH: no desktop."""
    r = subprocess.run(VM + [command], capture_output=True, text=True, errors="replace",
                       timeout=timeout)
    return r.stdout


def uia(*args, timeout=60):
    """uia.ps1 in the signed-in session: dump, invoke, set, edit, focus."""
    quoted = " ".join("'" + a.replace("'", "''") + "'" for a in args)
    out = ps(r"powershell -NoProfile -ExecutionPolicy Bypass -File C:\Users\cardinal\insession.ps1 "
             + quoted, timeout)
    lines = out.lstrip("\ufeff").splitlines()
    return lines


def screen():
    """What the window shows: (type, name, value) of each element with a name."""
    lines = uia("dump")
    if not lines or lines[0].strip() != "OK":
        return []
    out = []
    for l in lines[1:]:
        parts = l.split("|")
        if len(parts) >= 3:
            out.append((parts[0], parts[1], parts[2]))
    return out


def says(words):
    return [e for e in screen() if words in e[1] or words in e[2]]


def act(*args):
    r = uia(*args)
    if not r or r[0].strip() != "OK":
        raise RuntimeError(f"{args}: {r}")


def shot(name):
    OUT.mkdir(parents=True, exist_ok=True)
    ppm = OUT / f"{name}.ppm"
    subprocess.run(["virsh", "-c", "qemu:///session", "screenshot", DOMAIN, "--file", str(ppm)],
                   capture_output=True, timeout=30)
    subprocess.run(["convert", str(ppm), str(OUT / f"{name}.png")], timeout=30)
    ppm.unlink(missing_ok=True)


def free_port():
    s = socket.socket()
    s.bind(("127.0.0.1", 0))
    port = s.getsockname()[1]
    s.close()
    return port


class Person:
    """A service on this machine, which the VM reaches at 10.0.2.2."""

    def __init__(self, root, name):
        self.name = name
        self.home = Path(root) / name.lower()
        self.home.mkdir()
        self.port = free_port()
        env = {**os.environ, "CARDINAL_HOME": str(self.home)}
        self.env = env
        self.proc = subprocess.Popen(
            [BIN, "daemon", "--no-mount", "--no-discovery", "--name", name.lower(),
             "--listen", f"127.0.0.1:{self.port}"],
            env=env, stdout=open(self.home / "log", "wb"), stderr=subprocess.STDOUT)
        until(lambda: self.cli("status", check=False).returncode == 0, f"{name}'s service", 20)

    def cli(self, *args, check=True):
        r = subprocess.run([BIN, *args], env=self.env, capture_output=True, text=True, timeout=60)
        if check and r.returncode != 0:
            raise RuntimeError(f"{args}: {r.stderr}")
        return r

    def stop(self):
        self.cli("stop", check=False)
        try:
            self.proc.wait(15)
        except subprocess.TimeoutExpired:
            self.proc.kill()


def fresh(zip_path):
    """Nothing of Cardinal left running or kept on the VM; the build in place."""
    ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force; "
       "Start-Sleep 1; "
       "Remove-Item -Recurse -Force \"$env:LOCALAPPDATA\\cardinal\",\"$env:LOCALAPPDATA\\Cardinal window\","
       "\"$env:USERPROFILE\\.config\\cardinal\" -ErrorAction SilentlyContinue")
    if zip_path:
        subprocess.run(["scp", "-q", "-P", "2222", zip_path, "cardinal@127.0.0.1:C:/Users/cardinal/cardinal-win.zip"],
                       check=True, timeout=300)
        ps(r"Remove-Item -Recurse -Force C:\Cardinal -ErrorAction SilentlyContinue; "
           r"Expand-Archive -Force C:\Users\cardinal\cardinal-win.zip C:\Cardinal", timeout=300)
    # The service listens: Windows would ask the person, as the installer is to say yes for them.
    ps(r"if (-not (Get-NetFirewallRule -Name CardinalTest -ErrorAction SilentlyContinue)) { "
       r"New-NetFirewallRule -Name CardinalTest -DisplayName 'Cardinal (test)' -Program C:\Cardinal\cardinald.exe "
       r"-Action Allow -Direction Inbound -Profile Any | Out-Null }")


def main():
    zip_path = sys.argv[1] if len(sys.argv) > 1 else None
    root = tempfile.mkdtemp(prefix="cw")
    sam = None
    try:
        fresh(zip_path)
        ps(r"powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 C:\Cardinal\Cardinal.exe")
        until(lambda: says("Welcome to Cardinal"), "the welcome page", 60)
        check("the window starts its service and asks for setup", True)
        shot("windows-1-welcome")

        act("set", "Your name", "Wren")
        act("invoke", "This is my first device")
        until(lambda: says("Write these 24 words down"), "the words", 20)
        words = {}
        for _, name, _ in screen():
            m = re.match(r"(\d+)\. (\w+)$", name)
            if m:
                words[int(m[1])] = m[2]
        check("the 24 words are shown", len(words) == 24)
        shot("windows-2-words")
        act("invoke", "I have written them down")
        asks = until(lambda: [int(m) for _, n, _ in screen() for m in re.findall(r"Word number (\d+)", n)],
                     "the check", 20)
        act("edit", "0", words[asks[0]])
        act("edit", "1", words[asks[1]])
        act("invoke", "Finish")
        until(lambda: says("Add someone"), "the main window", 30)
        check("setup finishes", True)

        sam = Person(root, "Sam")
        sam.cli("init", "--yes", "--name", "Sam")
        code = sam.cli("invite", "--address", f"10.0.2.2:{sam.port}", "--name", "Sam").stdout.strip()
        act("invoke", "Add someone")
        until(lambda: says("Use an invitation"), "add someone", 15)
        act("set", "The invitation they sent you", code)
        act("invoke", "Connect")
        until(lambda: "connected" in sam.cli("contacts").stdout, "Sam's service sees the window's", 60)
        check("an invitation pasted in the window connects", "trusted" in sam.cli("contacts").stdout)
        them = sam.cli("contacts").stdout.split()[0]

        sam.cli("say", them, "Hello from the other machine")
        until(lambda: says("Hello from the other machine"), "the message in the list", 30)
        check("a message arrives in the window", True)
        act("invoke", "Name = Sam")
        until(lambda: says("Your message"), "the conversation", 15)
        act("set", "Your message", "Hello from Windows")
        act("invoke", "Send")
        until(lambda: "Hello from Windows" in sam.cli("messages", them).stdout, "the reply at Sam's", 30)
        check("a message written in the window reaches the other person", True)
        shot("windows-3-chat")
    except (TimeoutError, RuntimeError) as e:
        check(f"stopped: {e}", False)
        shot("windows-stopped")
    finally:
        if sam:
            sam.stop()
        ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force")
        shutil.rmtree(root, ignore_errors=True)
    failed = [w for w, ok in results if not ok]
    print(f"{len(results) - len(failed)} passed, {len(failed)} failed")
    return 1 if failed or not results else 0


if __name__ == "__main__":
    sys.exit(main())
