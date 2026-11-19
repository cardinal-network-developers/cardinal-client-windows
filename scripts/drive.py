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


def screen(boxes=False):
    """What the window shows: (type, name, value) of each element with a name,
    and with `boxes`, where it is: (x, y, width, height)."""
    lines = uia("dump")
    if not lines or lines[0].strip() != "OK":
        return []
    out = []
    for l in lines[1:]:
        parts = l.split("|")
        if len(parts) >= 4:
            box = tuple(int(v) for v in parts[-1].split(","))
            e = (parts[0], "|".join(parts[1:-2]), parts[-2])
            out.append(e + (box,) if boxes else e)
    return out


def says(words):
    return [e for e in screen() if words in e[1] or words in e[2]]


def act(*args):
    r = uia(*args)
    if not r or r[0].strip() != "OK":
        raise RuntimeError(f"{args}: {r}")


def keys(*names):
    """Keys pressed together on the VM's keyboard: keys("KEY_LEFTSHIFT", "KEY_ENTER")."""
    subprocess.run(["virsh", "-c", "qemu:///session", "send-key", DOMAIN, *names],
                   capture_output=True, timeout=10, check=True)


def type_keys(text):
    """Letters and spaces, typed on the VM's keyboard."""
    for c in text:
        keys("KEY_SPACE") if c == " " else keys("KEY_" + c.upper())
        time.sleep(0.03)


def box_and_lowest():
    """The box written in, and the lowest of the numbered lines wholly above it."""
    s = screen(boxes=True)
    box = next((b for kind, name, _, b in s if kind == "Edit" and name == "Your message"), None)
    if box is None:
        return None, None
    lines = [(name, b) for kind, name, _, b in s
             if kind == "DataItem" and re.match(r"line \d+,", name) and b[1] + b[3] <= box[1]]
    low = max(lines, key=lambda l: l[1][1] + l[1][3], default=(None,))[0]
    return box, low and low.split(",")[0]


def writing(sam, them):
    """The box written in wraps and grows to six lines, then scrolls; the
    message at the bottom of the conversation stays there as it grows, at the
    end or scrolled back; Enter sends and Shift+Enter starts a line."""
    for i in range(1, 31):
        sam.cli("say", them, f"line {i}")
    until(lambda: box_and_lowest()[1] == "line 30", "the last line at the bottom", 60)
    check("at the end of a conversation, its last message is just above the box", True)
    one, _ = box_and_lowest()
    act("focus", "Your message")
    type_keys("one")
    for word in ["two", "three", "four"]:
        keys("KEY_LEFTSHIFT", "KEY_ENTER")
        type_keys(word)
    time.sleep(1)
    four, low = box_and_lowest()
    check(f"Shift+Enter starts a line, and the box grows ({one[3]} -> {four[3]})", four[3] > one[3] + 30)
    check(f"and the last message stays just above it ({low})", low == "line 30")
    for word in ["five", "six", "seven", "eight", "nine"]:
        keys("KEY_LEFTSHIFT", "KEY_ENTER")
        type_keys(word)
        if word == "six":
            time.sleep(1)
            six, _ = box_and_lowest()
    time.sleep(1)
    nine, low = box_and_lowest()
    check(f"past six lines the box grows no more ({six[3]} -> {nine[3]})", nine[3] == six[3] and six[3] > four[3])
    check(f"and the last message is still just above it ({low})", low == "line 30")
    shot("windows-4-writing")
    keys("KEY_ENTER")
    want = "one\ntwo\nthree\nfour\nfive\nsix\nseven\neight\nnine"
    until(lambda: want in sam.said(them), "the lines at Sam's", 20)
    check("Enter sends it, every line, each ending as on every other device", True)
    time.sleep(1)
    after, _ = box_and_lowest()
    check(f"and the box is one line again ({after[3]})", after[3] == one[3])

    # Back to an earlier part: that place is kept.
    act("scroll", "line 30", "up40")
    time.sleep(1)
    _, low = box_and_lowest()
    check(f"scrolling back puts an earlier message at the bottom ({low})", low not in (None, "line 30"))
    act("focus", "Your message")
    type_keys("a")
    for word in ["b", "c"]:
        keys("KEY_LEFTSHIFT", "KEY_ENTER")
        type_keys(word)
    time.sleep(1)
    grown, kept = box_and_lowest()
    shot("windows-5-earlier")
    check(f"the box growing keeps that message at the bottom ({low} -> {kept})", kept == low and grown[3] > one[3])
    sam.cli("say", them, "line 31")
    time.sleep(3)
    _, kept = box_and_lowest()
    check(f"a message arriving while reading further up leaves the place alone ({kept})", kept == low)
    keys("KEY_ENTER")
    until(lambda: "a\nb\nc" in sam.said(them), "the second message", 20)
    time.sleep(1.5)
    s = screen()
    check("sending shows the end, with what came while reading",
          any(n.startswith("You: a") for _, n, _ in s) and any(n.startswith("line 31,") for _, n, _ in s))
    shot("windows-6-sent")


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
        env = {**os.environ, "CARDINAL_HOME": str(self.home),
               "CARDINAL_SOCKET": str(self.home / "control.sock")}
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

    def ask(self, req):
        """One request on the service's own interface (apps.md), as a window asks."""
        import json
        s = socket.socket(socket.AF_UNIX)
        s.connect(str(self.home / "control.sock"))
        s.sendall((json.dumps(req) + "\n").encode())
        reply = s.makefile().readline()
        s.close()
        return json.loads(reply)

    def said(self, who):
        """What was said in the conversation with `who`, as written."""
        return [m["text"] for m in self.ask({"cmd": "messages", "who": who}).get("messages", [])]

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
        # Each question is said twice: above its field, and as the field's name.
        asks = until(lambda: list(dict.fromkeys(int(m) for _, n, _ in screen()
                                                for m in re.findall(r"Word number (\d+)", n))),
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
        act("invoke", "Sam, 1 new: Hello from the other machine")
        until(lambda: says("Your message"), "the conversation", 15)
        act("set", "Your message", "Hello from Windows")
        act("invoke", "Send")
        until(lambda: "Hello from Windows" in sam.cli("messages", them).stdout, "the reply at Sam's", 30)
        check("a message written in the window reaches the other person", True)
        shot("windows-3-chat")
        writing(sam, them)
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
