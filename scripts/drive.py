#!/usr/bin/env python3
"""The window on a Windows VM, driven as a screen reader sees it, against a
real service on the machine that runs the VM. Results are judged by what the
window shows and by the other person's service.

Needs the VM `scripts/vm/make-vm.sh` makes (see its README): reachable with
`ssh -p 2222 cardinal@127.0.0.1`, with `uia.ps1`, `insession.ps1` and
`gui.ps1` in C:\\Users\\cardinal. Usage, on the machine running the VM:

    scripts/drive.py [cardinal-win.zip]

With a zip, the window and service in it are put in C:\\Cardinal first; with
Cardinal.msi, it is installed, and the installed one is driven. Each
run starts from nothing: the window, the service and their data on the VM are
removed. The other person ("Sam") gets a home under a temporary directory.
"""
import json
import os
import re
import shutil
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import wire  # noqa: E402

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


def plain(words):
    """Words as they cross to the VM and back: an ellipsis or curly quotes
    do not survive the console's code page, so they are left out, and what
    is left is looked for within the name."""
    for c in "…“”":
        words = words.replace(c, "")
    return words


def says(words):
    words = plain(words)
    return [e for e in screen() if words in e[1] or words in e[2]]


def act(*args):
    args = tuple(plain(a) for a in args)
    r = uia(*args)
    if not r or r[0].strip() != "OK":
        raise RuntimeError(f"{args}: {r}")


SCREEN = (1280, 800)


def click(x, y, button="left"):
    """A click at a point of the VM's screen, through its tablet: a real one,
    which gives the window clicked the foreground and the keyboard, as
    nothing done through UI Automation can."""
    def event(*events):
        cmd = {"execute": "input-send-event", "arguments": {"events": list(events)}}
        subprocess.run(["virsh", "-c", "qemu:///session", "qemu-monitor-command", DOMAIN, json.dumps(cmd)],
                       capture_output=True, timeout=10, check=True)
    event({"type": "abs", "data": {"axis": "x", "value": x * 32767 // SCREEN[0]}},
          {"type": "abs", "data": {"axis": "y", "value": y * 32767 // SCREEN[1]}})
    time.sleep(0.2)
    event({"type": "btn", "data": {"down": True, "button": button}})
    time.sleep(0.1)
    event({"type": "btn", "data": {"down": False, "button": button}})
    time.sleep(0.3)


def move(x, y):
    """The pointer moved to a point of the VM's screen, through its tablet, with no click."""
    cmd = {"execute": "input-send-event", "arguments": {"events": [
        {"type": "abs", "data": {"axis": "x", "value": x * 32767 // SCREEN[0]}},
        {"type": "abs", "data": {"axis": "y", "value": y * 32767 // SCREEN[1]}}]}}
    subprocess.run(["virsh", "-c", "qemu:///session", "qemu-monitor-command", DOMAIN, json.dumps(cmd)],
                   capture_output=True, timeout=10, check=True)
    time.sleep(0.2)


def click_on(kind, name):
    """Clicks the middle of the first element of that kind whose name is, or
    starts with, `name`."""
    s = screen(boxes=True)
    b = next((b for k, n, _, b in s if k == kind and n == name), None) or \
        next(b for k, n, _, b in s if k == kind and n.startswith(name))
    click(b[0] + b[2] // 2, b[1] + b[3] // 2)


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


def box_holds(text):
    """Waits until the box written in holds `text` (lines joined by \\n, as
    the dump writes them), and its height has settled; then where it is."""
    want = text.replace("\n", "\\n")
    until(lambda: [v for k, n, v in screen() if k == "Edit" and n == "Your message" and v.replace("\\r", "") == want],
          f"the box to hold {text!r}", 20)
    last = None
    for _ in range(10):
        box, low = box_and_lowest()
        if last and box == last[0]:
            return box, low
        last = (box, low)
        time.sleep(0.4)
    return last


def writing(sam, them):
    """The box written in wraps and grows to six lines, then scrolls; the
    message at the bottom of the conversation stays there as it grows, at the
    end or scrolled back; Enter sends and Shift+Enter starts a line."""
    for i in range(1, 31):
        sam.cli("say", them, f"line {i}")
    try:
        until(lambda: box_and_lowest()[1] == "line 30", "the last line at the bottom", 60)
    except TimeoutError:
        print("items:", [e for e in screen(boxes=True) if e[0] in ("DataItem", "Edit")][-12:], flush=True)
        raise
    check("at the end of a conversation, its last message is just above the box", True)
    one, _ = box_and_lowest()
    click_on("Edit", "Your message")
    type_keys("one")
    for word in ["two", "three", "four"]:
        keys("KEY_LEFTSHIFT", "KEY_ENTER")
        type_keys(word)
    four, low = box_holds("one\ntwo\nthree\nfour")
    check(f"Shift+Enter starts a line, and the box grows ({one[3]} -> {four[3]})", four[3] > one[3] + 30)
    check(f"and the last message stays just above it ({low})", low == "line 30")
    for word in ["five", "six", "seven", "eight", "nine"]:
        keys("KEY_LEFTSHIFT", "KEY_ENTER")
        type_keys(word)
        if word == "six":
            six, _ = box_holds("one\ntwo\nthree\nfour\nfive\nsix")
    nine, low = box_holds("one\ntwo\nthree\nfour\nfive\nsix\nseven\neight\nnine")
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
    click_on("Edit", "Your message")
    type_keys("a")
    for word in ["b", "c"]:
        keys("KEY_LEFTSHIFT", "KEY_ENTER")
        type_keys(word)
    grown, kept = box_holds("a\nb\nc")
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


def names(sam, them, root):
    """D71: the person's own name, the same on all their devices; a device
    renamed; what this person calls someone, and the name they gave
    themselves; the picture this person sees for them, from a file or from a
    picture in the conversation, and cleared."""
    act("invoke", "Your devices")
    until(lambda: [v for k, n, v in screen() if k == "Edit" and n == "Your name" and v == "Wren"],
          "the person's name", 20)
    check("Your devices shows the name the person gave at setup", True)
    act("set", "Your name", "Wren Tester")
    act("invoke", "Save")
    until(lambda: says("Your name is changed"), "the name saved", 20)
    until(lambda: not says("Your name is changed"), "the note gone", 15)
    check("a note says its piece, then gets out of the way", True)
    act("invoke", "Files")
    time.sleep(1)
    act("invoke", "Your devices")
    until(lambda: [v for k, n, v in screen() if k == "Edit" and n == "Your name" and v == "Wren Tester"],
          "the new name kept", 20)
    check("the person's name is changed, and kept", True)
    machine = next(n for k, n, v in screen() if k == "Button" and n.startswith("Rename "))[len("Rename "):]
    act("invoke", f"Rename {machine}")
    until(lambda: says("Rename " + machine) and [1 for k, n, v in screen() if k == "Edit" and v == machine],
          "the rename dialog", 15)
    edits = [i for i, (k, n, v) in enumerate([e for e in screen() if e[0] == "Edit"]) if v == machine]
    act("edit", str(edits[0]), "Wren's laptop")
    act("invoke", "Rename")
    until(lambda: says("Wren's laptop"), "the device renamed", 20)
    check(f"a device is renamed ({machine} -> Wren's laptop)", True)
    shot("windows-7-devices")

    act("invoke", "Sam")
    until(lambda: says("Your message"), "the conversation", 15)
    act("invoke", "About")
    until(lambda: says("What you call them"), "about Sam", 15)
    act("set", "What you call them", "Samuel")
    act("invoke", "Rename")
    until(lambda: says("Their name: Sam"), "their own name shown", 20)
    check("renamed, the name they gave themselves is shown under it", True)
    act("invoke", "Clear name")
    until(lambda: says("This is the name they gave themselves."), "back to their name", 20)
    check("Clear name goes back to the name they gave themselves", True)

    picture = Path(root) / "face.png"
    subprocess.run(["convert", "-size", "200x200", "gradient:#d03030-#3050d0", str(picture)], check=True, timeout=20)
    subprocess.run(["scp", "-q", "-P", "2222", str(picture), "cardinal@127.0.0.1:C:/Users/cardinal/face.png"],
                   check=True, timeout=60)
    sam.ask({"cmd": "say", "who": them, "text": "a picture", "attach": [str(picture)]})
    until(lambda: says("Use as their picture"), "the picture in the conversation", 40)
    act("invoke", "Use as their picture")
    until(lambda: says("Clear picture"), "the picture set", 30)
    check("a picture in the conversation becomes theirs", True)
    time.sleep(1)
    shot("windows-8-picture")
    # Where an initial stands without one, the picture: strong colour there.
    face = pixel(OUT / "windows-8-picture.png", "Sam")
    check(f"and it shows where their initial was ({face})", face is not None and max(face) - min(face) > 60)
    act("invoke", "Clear picture")
    until(lambda: not says("Clear picture"), "the picture cleared", 20)
    check("Clear picture takes it away", True)


def pixel(picture, name):
    """The colour at the middle of the picture beside the first row named `name`
    in the list of people, from a screenshot: (r, g, b)."""
    row = next((b for kind, n, _, b in screen(boxes=True) if kind == "ListItem" and n.startswith(name)), None)
    if row is None:
        return None
    # The picture is the row's first 40 pixels, after a small margin.
    x, y = row[0] + 8 + 20, row[1] + row[3] // 2
    out = subprocess.run(["convert", str(picture), "-format",
                          f"%[fx:int(255*p{{{x},{y}}}.r)],%[fx:int(255*p{{{x},{y}}}.g)],%[fx:int(255*p{{{x},{y}}}.b)]",
                          "info:"], capture_output=True, text=True, timeout=20).stdout
    return tuple(int(v) for v in out.strip().split(",")) if out.strip() else None


def toasts():
    """Cardinal's notifications in the notification centre: (group, tag, lines)."""
    lines = uia("toasts")
    if not lines or lines[0].strip() != "OK":
        return []
    return [(p[0], p[1], p[2:]) for p in (l.split("|") for l in lines[1:]) if len(p) >= 2]


# Where the buttons of a notification's banner are on a 1280x800 screen, at
# 100%, for a banner of a title and one line: what UI Automation in the
# signed-in session cannot see, since the shell draws it.
BANNER = {"Mark as read": (996, 707), "Open": (1166, 707), "Answer": (1101, 659), "Decline": (1101, 706),
          "Copy here": (1080, 707)}


def press_on_banner(name):
    """Clicks a button on the banner of Cardinal's newest notification while
    it shows, as a person does."""
    click(*BANNER[name])


def notifications(sam, them):
    """New messages and calls as Windows toasts, and their buttons pressed: a
    message told of with who and what, marked read from it, and gone once
    its conversation is open; a call ringing as a call, declined or answered
    from it, and missed once given up."""
    messages = lambda: [x for x in toasts() if x[0] == "messages"]
    calls = lambda: [x for x in toasts() if x[0] == "calls"]
    missed = lambda: [x for x in toasts() if x[0] == "missed"]
    call_at_sams = lambda: (sam.ask({"cmd": "call"}).get("call") or {}).get("state")

    click_on("ListItem", "Your devices")
    time.sleep(1)
    sam.cli("say", them, "Is the map in the car?")
    until(lambda: messages(), "a first notification", 40)
    shot("windows-9-toast")
    click_on("ListItem", "Sam")
    until(lambda: not messages(), "it gone", 20)
    click_on("ListItem", "Your devices")
    time.sleep(1)
    sam.cli("say", them, "Are you coming tonight?")
    up = until(lambda: [x for x in messages() if "Are you coming tonight?" in x[2]], "the message's notification", 40)
    check(f"a message is told of, with who sent it and what it says ({up[0][2]})", up[0][2][0] == "Sam")
    press_on_banner("Mark as read")
    until(lambda: sam.ask({"cmd": "messages", "who": them})["messages"][-1].get("state") == "read",
          "read, at Sam's", 30)
    until(lambda: not messages(), "the notification gone", 20)
    check("Mark as read on it marks the conversation read, and it goes", True)

    sam.cli("say", them, "Bring the map")
    until(lambda: messages(), "the next notification", 40)
    click_on("ListItem", "Sam")
    until(lambda: not messages(), "the notification gone", 20)
    check("opening the conversation takes its notification away", True)

    click_on("ListItem", "Your devices")
    time.sleep(1)
    sam.ask({"cmd": "call-start", "who": them})
    ring = until(calls, "the ring", 30)
    check(f"a call rings as a call ({ring[0][2]})", "Sam is calling" in ring[0][2])
    shot("windows-10-ringing")
    press_on_banner("Decline")
    until(lambda: call_at_sams() is None, "Sam hears no", 30)
    time.sleep(3)
    check("Decline on it says no, and it is not missed", not missed() and not calls())

    sam.ask({"cmd": "call-start", "who": them})
    until(calls, "the second ring", 30)
    press_on_banner("Answer")
    until(lambda: call_at_sams() == "live", "the call live at Sam's", 30)
    check("Answer on it takes the call", True)
    shot("windows-11-answered")
    sam.ask({"cmd": "call-end"})
    until(lambda: not calls(), "the ring gone", 20)

    sam.ask({"cmd": "call-start", "who": them})
    until(calls, "the third ring", 30)
    sam.ask({"cmd": "call-end"})
    m = until(missed, "the missed call", 30)
    check(f"a call given up is missed ({m[0][2]})", "Missed call from Sam" in m[0][2] and not calls())
    click_on("ListItem", "Sam")
    until(lambda: not missed(), "the missed call read", 20)
    check("and that goes once the conversation is open", True)


def words_of(said):
    """The 24 words `cardinal init` shows, in order."""
    numbered = {int(n): w for n, w in re.findall(r"\b(\d+)\.\s+([a-z]+)", said)}
    return " ".join(numbered[i] for i in range(1, 25)) if len(numbered) >= 24 else ""


def wheel(clicks, x=760, y=450):
    """The mouse wheel over the page, through QEMU's tablet: down for
    positive `clicks`, up for negative."""
    button = "wheel-down" if clicks > 0 else "wheel-up"
    for _ in range(abs(clicks)):
        cmd = {"execute": "input-send-event", "arguments": {"events": [
            {"type": "abs", "data": {"axis": "x", "value": x * 32767 // SCREEN[0]}},
            {"type": "abs", "data": {"axis": "y", "value": y * 32767 // SCREEN[1]}}]}}
        subprocess.run(["virsh", "-c", "qemu:///session", "qemu-monitor-command", DOMAIN, json.dumps(cmd)],
                       capture_output=True, timeout=10, check=True)
        for down in (True, False):
            cmd = {"execute": "input-send-event", "arguments": {"events": [
                {"type": "btn", "data": {"down": down, "button": button}}]}}
            subprocess.run(["virsh", "-c", "qemu:///session", "qemu-monitor-command", DOMAIN, json.dumps(cmd)],
                           capture_output=True, timeout=10, check=True)
        time.sleep(0.05)
    time.sleep(0.5)


def shown(words, secs=30, scroll=True):
    """Waits until something says `words`, scrolling the page to it if need
    be (what is out of sight is not seen): down, then back up."""
    end = time.time() + secs
    n = 0
    while time.time() < end:
        hit = says(words)
        if hit:
            return hit
        if scroll:
            wheel(10 if n % 8 < 5 else -10)
            n += 1
        time.sleep(0.5)
    print("buttons:", [e[1] for e in screen() if e[0] == "Button"], flush=True)
    raise TimeoutError(f"nothing says {words!r}")


def press(name, secs=20):
    """Presses the button of that name, scrolling to it if it is out of
    sight; again, if the list it is in was drawn anew under it."""
    for attempt in range(4):
        shown(name, secs)
        try:
            act("invoke", name)
            return
        except RuntimeError:
            if attempt == 3:
                print("seen:", [e for e in screen(boxes=True) if plain(name) in e[1]], flush=True)
                raise
            time.sleep(1)


def inside_port(person):
    """The UDP port of the service inside `person`'s, which answers their
    recovery invitations: a recovering device's helper, or a guardian's
    persona. No request says it, and an invitation given an address
    (`at`) takes its port as given, so it is read off the process here."""
    out = subprocess.run(["ss", "-H", "-u", "-l", "-n", "-p"], capture_output=True, text=True, timeout=10).stdout
    ports = set()
    for line in out.splitlines():
        if f"pid={person.proc.pid}," in line:
            ports.add(int(line.split()[3].rsplit(":", 1)[1]))
    ports.discard(person.port)
    if len(ports) != 1:
        raise RuntimeError(f"{person.name}'s inside service: ports {sorted(ports)}")
    return ports.pop()


def heed(title, words=None, wrong=None):
    """The warning dialog: the service's words, the button held back until
    "I understand" is ticked (and five words typed); `wrong` words first,
    refused in the service's words."""
    until(lambda: says(title), f"the dialog {title}", 20)
    go = title.split(" ")[0] if not title.endswith("change of guardians") else "Confirm the change"
    try:
        act("invoke", go)
        held = False
    except RuntimeError:
        held = True
    act("invoke", "I understand")
    if words is not None:
        if wrong:
            act("set", "The five words they read you", wrong)
            time.sleep(0.5)
            act("invoke", go)
            said = until(lambda: [v for k, n, v in screen() if n == "What the service said" and v], "refused", 20)
            check(f"other words are refused, in the service's words ({said[0][:60]}…)", True)
        act("set", "The five words they read you", words.upper().replace(" ", "-"))
    time.sleep(0.5)
    shot("windows-guardians-" + re.sub(r"[^a-z]+", "-", title.lower()).strip("-"))
    act("invoke", go)
    return held


def succession(sam, root):
    """Groups that move on, in the window. The window's person owns Choir,
    with Sam and Ute: Take Ute out of the group…, after the dialog that says
    what it does, moves it on without her; the window follows it, lists her
    as taken out, and Sam's service follows. Change Sam's role… to a reader
    moves it on again. Then in Sam's Band the window's person is lowered to
    a reader: the window has no field and says they can read, with a quiet
    line saying how it moved on and OK; then taken out, Band has ended, kept
    to read, with no call."""
    ute = Person(root, "Ute")
    try:
        ute.cli("init", "--yes", "--name", "Ute")
        win_ask({"cmd": "accept", "code": ute.cli("invite", "--address", f"10.0.2.2:{ute.port}", "--name", "Ute")
                 .stdout.strip()})
        code = ute.cli("invite", "--address", f"127.0.0.1:{ute.port}", "--name", "Ute").stdout.strip()
        sam.cli("accept", code, "--name", "Ute")
        until(lambda: sum(c["connected"] for c in ute.ask({"cmd": "contacts"})["contacts"]) == 2, "Ute meets them", 60)
        names = {c["name"].lower(): c["name"] for c in win_ask({"cmd": "contacts"})["contacts"]}
        choir = win_ask({"cmd": "group-create", "name": "Choir", "people": [names["sam"], names["ute"]]})["group"]
        for p in (sam, ute):
            until(lambda: any(o["group"] == choir for o in p.ask({"cmd": "groups"})["offers"]), f"{p.name} offered", 60)
            p.ask({"cmd": "group-join", "group": choir})
        ute.ask({"cmd": "say", "group": choir, "text": "ute was here"})
        # The list's row: once the VM is an always-on device, the question
        # which groups to share it with names Choir too.
        click_on("ListItem", "Choir")
        until(lambda: says("ute was here"), "Choir open", 60)
        act("invoke", "Members")
        press("Take Ute out of the group", 30)
        until(lambda: says("Take Ute out of Choir?"), "the dialog", 15)
        shot("windows-succession-1-take-out")
        check("Take out of the group… asks first, saying what it does",
              bool(says("Choir carries on without Ute, for everyone else.")))
        act("invoke", "Take out")
        mine = lambda p: next((g for g in p.ask({"cmd": "groups"})["groups"] if g["name"] == "Choir"), {})
        until(lambda: (lambda g: g.get("was") == choir)(next((g for g in win_ask({"cmd": "groups"})["groups"]
                                                               if g["name"] == "Choir"), {})), "Choir moves on", 60)
        check("taken out in the window, the group moves on without her", True)
        shown("Taken out: Ute", 30, scroll=False)
        check("the window follows it, and lists her as taken out", True)
        shot("windows-succession-2-taken-out")
        check("Sam's device follows by itself", bool(until(lambda: mine(sam).get("was") == choir, "Sam follows", 60)))
        check("Ute's Choir has ended", bool(until(lambda: mine(ute).get("ended"), "ended for Ute", 60)))
        second = mine(sam)["group"]
        # Reached as a screen reader reaches it, after the list was drawn anew.
        press("Change the role of Sam", 30)
        until(lambda: says("Sam's role in Choir"), "the roles", 15)
        act("invoke", "Reader: Can read, and cannot write")
        shot("windows-succession-3-role")
        act("invoke", "Change")
        until(lambda: mine(sam).get("was") == second, "it moves on again", 60)
        role = lambda: next((m["role"] for m in sam.ask({"cmd": "group-members", "group": mine(sam)["group"]})["members"]
                             if m.get("you")), "")
        check("Change role… to a reader moves it on, and Sam is a reader",
              bool(until(lambda: role() == "reader", "Sam a reader", 60)))

        # Sam's Band: the window's person lowered, then taken out.
        them = next(c["name"] for c in sam.ask({"cmd": "contacts"})["contacts"] if c["name"].lower() != "ute")
        band = sam.ask({"cmd": "group-create", "name": "Band", "people": [them]})["group"]
        until(lambda: any(o["group"] == band for o in win_ask({"cmd": "groups"})["offers"]), "the window offered Band", 60)
        win_ask({"cmd": "group-join", "group": band})
        me = next(m["name"] for m in sam.ask({"cmd": "group-members", "group": band})["members"] if not m.get("you"))
        sam.ask({"cmd": "say", "group": band, "text": "band starts"})
        # The list's row: once the VM is an always-on device, the question
        # which groups to share it with names Band too.
        click_on("ListItem", "Band")
        until(lambda: says("band starts"), "Band open", 60)
        until(lambda: sam.ask({"cmd": "group-role", "group": band, "who": me, "role": "reader"}).get("ok"), "lowered", 60)
        shown("You can read Band, and not write in it.", 90, scroll=False)
        check("lowered to a reader, the window has no field and says so", not says("Your message"))
        line = shown("moved Band on", 30, scroll=False)
        check(f"and says quietly how it moved on ({line[0][1][:70]}…)", "you are now a reader" in line[0][1])
        shot("windows-succession-4-reader")
        act("invoke", "OK, seen that it moved on")
        until(lambda: not says("moved Band on"), "the note seen", 30)
        check("OK clears the note, for all this person's devices",
              next(g for g in win_ask({"cmd": "groups"})["groups"] if g["name"] == "Band").get("moved") is None)
        now = next(g for g in sam.ask({"cmd": "groups"})["groups"] if g["name"] == "Band")["group"]
        until(lambda: sam.ask({"cmd": "group-remove", "group": now, "who": me}).get("ok"), "taken out", 60)
        shown("Band has ended", 90, scroll=False)
        check("taken out, Band has ended in the window, kept to read, with no field and no call",
              not says("Your message") and not says("Call everyone") and bool(says("band starts")))
        shot("windows-succession-5-ended")
    finally:
        ute.stop()


def guardians(sam, sam_words, root):
    """Guardians on Your devices, from what the service says (D77-D80): the
    page with none; asking Sam in the window; Sam asks the window's person,
    who accepts there; Sam names them, and People you guard shows him, with
    his recovery invitation as text and QR code. A new device of Sam's on
    this machine starts a recovery: the window shows its five words and
    Agree…, whose warning is the service's, held back until "I understand"
    and the five words, other words refused. Sam's own device objects; after
    the doubled wait, Confirm…, and Sam is back; under his name, that his
    guardians recovered him. The new device's invitation is taken up in the
    window, which asks whom it is for. Tess names the window's person, then changes
    her guardians: the window says she named them in a change, and after the
    wait Confirm the change…, after the warning."""
    click_on("ListItem", "Your devices")
    shown("Ask a few of them, and once they accept")
    check("Your devices says what guardians are, with Ask and Choose",
          bool(says("Ask someone to be a guardian…")) and bool(says("Choose guardians…")))
    # What Sam calls the window's person (Ute, from the groups part, is not them).
    me = next(c["name"] for c in sam.ask({"cmd": "contacts"})["contacts"] if c["name"].lower() != "ute")
    press("Ask someone to be a guardian…")
    until(lambda: says("Ask Sam"), "the asking dialog", 20)
    shot("windows-guardians-1-ask")
    act("invoke", "Ask Sam")
    check("asked in the window, Sam's service says so",
          bool(until(lambda: me in sam.ask({"cmd": "guarding"}).get("asked", []), "Sam asked", 30)))
    act("invoke", "Done")
    time.sleep(1)

    sam.ask({"cmd": "guardians-ask", "who": me})
    shown("Sam asked you to be their guardian", 60)
    shot("windows-guardians-2-asked")
    press("Accept guarding Sam")
    check("accepted in the window, Sam can choose them",
          bool(until(lambda: me in sam.ask({"cmd": "guardians"}).get("ready", []), "ready at Sam's", 60)))
    r = until(lambda: (lambda r: r if r.get("ok") else None)(
        sam.ask({"cmd": "guardians-set", "who": [me], "threshold": 1, "delay": 6, "words": sam_words})),
        "Sam names them", 60)
    line = shown("Sam: one of 1 guardians", 60)
    check(f"People you guard shows Sam ({line[0][1]})", "any 1 of them after 6 seconds." in line[0][1])
    # In touch as contacts, the guardian takes his account, sealed.
    until(lambda: (sam.cli("say", me, "you guard me now"),
                   any(g.get("account_copy") for g in win_ask({"cmd": "guarding"}).get("guarding", [])))[1],
          "the window's service holds Sam's account", 120)
    shown("You hold a sealed copy of Sam's account", 30)
    check("and says it holds his account, sealed", True)
    press("A recovery invitation for Sam")
    until(lambda: says("The invitation as a QR code"), "the invitation", 20)
    code = [v for k, n, v in screen() if n == "The invitation" and v.startswith("cardinal:")]
    check("Recovery invitation… shows it as text and as a QR code", bool(code))
    shot("windows-guardians-3-invitation")
    act("invoke", "Done")
    time.sleep(1)

    # Sam's new device, on this machine, beside his guardian: its invitation,
    # made before it knows whom it recovers, is taken up in the window
    # under Add someone, which asks whom it is for. (The VM can reach this
    # machine; QEMU's network lets nothing reach the VM.)
    new = Person(root, "SamNew")
    try:
        new.ask({"cmd": "recover-start"})
        invitation = new.ask({"cmd": "recover-invite", "at": f"10.0.2.2:{inside_port(new)}"})["code"]
        act("invoke", "Add someone")
        until(lambda: says("Use an invitation"), "add someone", 15)
        act("set", "The invitation they sent you", invitation)
        act("invoke", "Connect")
        until(lambda: says("Whom is this for?"), "the window asks whom it is for", 60)
        shot("windows-guardians-4-whom")
        act("invoke", "Sam")
        until(lambda: (new.ask({"cmd": "recover"}).get("identity") or "")
              == sam.ask({"cmd": "status"})["identity_id"], "taken up for Sam", 60)
        check("a new device's invitation, taken up in the window, asks whom it is for, and is Sam's", True)
        fp = until(lambda: (lambda v: v.get("asked") and v.get("fingerprint"))(new.ask({"cmd": "recover"})),
                   "the window's device proposes it", 60)
        click_on("ListItem", "Your devices")
        shown(fp, 90)
        check("a recovery of Sam shows the five words his new device shows", True)
        shot("windows-guardians-5-recovery")
        caution = win_ask({"cmd": "guarding-caution", "who": "Sam"})["caution"]
        press("Agree…")
        until(lambda: says(caution[:40]), "the warning", 20)
        check("Agree… shows the service's warning, word for word", bool(says(caution)))
        held = heed("Agree to Sam's recovery", fp, wrong="abandon ability able about above")
        check("Agree cannot be pressed before I understand and the five words", held)
        mine = lambda: (next(g for g in win_ask({"cmd": "guarding"})["guarding"] if g["name"] == "Sam")
                        ["recoveries"] or [{}])[0]
        check("agreed in the window, with the words typed as heard",
              bool(until(lambda: mine().get("endorsed_by_me"), "endorsed", 30)))
        until(lambda: any(x["fingerprint"] == fp for x in sam.ask({"cmd": "guardians"})["recoveries"]),
              "Sam's device sees it", 60)
        sam.ask({"cmd": "guardians-object", "fingerprint": fp})
        shown("said it is not them, so the wait is twice as long", 60)
        check("one of Sam's own devices objected: the window says the wait doubles", True)
        press("Confirm…", 60)
        heed("Confirm Sam's recovery", fp)
        check("confirmed in the window after the wait",
              bool(until(lambda: mine().get("confirmed_by_me"), "confirmed", 30)))
        check("the recovery is in effect",
              bool(until(lambda: new.ask({"cmd": "recover"}).get("in_effect"), "in effect", 60)))
        shown("Sam is back, on their new device.", 30)
        shot("windows-guardians-6-back")
        new.ask({"cmd": "recover-finish"})
        act("invoke", "Sam")
        line = shown("Sam was recovered by guardians", 90, scroll=False)
        check("under his name, quietly: his guardians recovered him", True)
        # The window's device saw Sam choose it as a guardian before the
        # recovery came: the day they were chosen by, not the warning.
        check(f"by guardians he had chosen by a day, not new to this device ({line[0][1][:90]}…)",
              " they had chosen by " in line[0][1] and "were new to this device" not in line[0][1])
        check(f"with the guardians' wait from its own field ({line[0][1][:120]}…)", ", after " in line[0][1])
        shot("windows-guardians-7-recovered")
    finally:
        new.stop()

    # Tess names the window's person, then changes her guardians.
    tess = Person(root, "Tess")
    try:
        words = words_of(tess.cli("init", "--yes", "--name", "Tess").stdout)
        invite = tess.cli("invite", "--address", f"10.0.2.2:{tess.port}", "--name", "Tess").stdout.strip()
        act("invoke", "Add someone")
        until(lambda: says("Use an invitation"), "add someone", 15)
        act("set", "The invitation they sent you", invite)
        act("invoke", "Connect")
        until(lambda: "connected" in tess.cli("contacts").stdout, "Tess meets them", 60)
        them = tess.ask({"cmd": "contacts"})["contacts"][0]["name"]
        tess.ask({"cmd": "guardians-ask", "who": them})
        click_on("ListItem", "Your devices")
        press("Accept guarding Tess", 60)
        until(lambda: (lambda r: r if r.get("ok") else None)(
            tess.ask({"cmd": "guardians-set", "who": [them], "threshold": 1, "delay": 6, "words": words})),
            "Tess names them", 60)
        shown("Tess: one of 1 guardians", 60)
        win_ask({"cmd": "guarding-accept", "who": "Tess"})
        until(lambda: (lambda r: r if r.get("ok") else None)(
            tess.ask({"cmd": "guardians-set", "who": [them], "threshold": 1, "delay": 86400})),
            "Tess asks for a change", 60)
        shown("they named you in a change of their guardians", 60)
        check("the window says Tess named them in a change waiting for confirmation", True)
        shown("Tess asked to change their guardians", 60)
        press("Confirm the change…", 60)
        check("Confirm the change cannot be pressed before I understand",
              heed("Confirm Tess's change of guardians"))
        check("the change is confirmed in the window, after the warning",
              bool(until(lambda: not tess.ask({"cmd": "guardians"}).get("changes"), "the change in effect", 60)))
        shot("windows-guardians-8-change")
    finally:
        tess.stop()


def recovering(root):
    """The VM as a new device: from the welcome page, "I lost my devices, and
    my guardians can help", through Bo and Cy, who are strangers, with no
    host. "A guardian is here with me" makes an invitation before it knows
    whom it recovers, shown as text and QR code; Cy's and Bo's invitations
    are added in the window; they agree and confirm; the window
    shows how far it has come, asks when the devices were lost, and Finish
    makes it Ana's: new words, then the device she lost to pair again."""
    ana, bo, cy = Person(root, "Ana"), Person(root, "Bo"), Person(root, "Cy")
    try:
        words = words_of(ana.cli("init", "--yes", "--name", "Ana").stdout)
        for g in (bo, cy):
            g.cli("init", "--yes", "--name", g.name)
            code = ana.cli("invite", "--address", f"127.0.0.1:{ana.port}", "--name", "Ana").stdout.strip()
            g.cli("accept", code, "--name", "Ana")
        until(lambda: sum(c["connected"] for c in ana.ask({"cmd": "contacts"})["contacts"]) == 2, "Ana meets them", 60)
        names = [c["name"] for c in ana.ask({"cmd": "contacts"})["contacts"]]
        for g in (bo, cy):
            ana.ask({"cmd": "guardians-ask", "who": next(n for n in names if n.lower() == g.name.lower())})
            until(lambda: "Ana" in g.ask({"cmd": "guarding"})["asked"], f"{g.name} is asked", 30)
            g.ask({"cmd": "guarding-accept", "who": "Ana"})
        until(lambda: ana.ask({"cmd": "guardians-set", "who": names, "threshold": 2, "delay": 6,
                               "words": words}).get("ok"), "Ana names Bo and Cy", 60)
        for g in (bo, cy):
            until(lambda: (ana.cli("say", next(n for n in names if n.lower() == g.name.lower()), "hi"),
                           any(x["account_copy"] for x in g.ask({"cmd": "guarding"})["guarding"]))[1],
                  f"{g.name} holds her account", 90)
        ana_id = ana.ask({"cmd": "status"})["identity_id"]
        lost = next(d["name"] for d in ana.ask({"cmd": "status"})["devices"] if d.get("this"))
        ana.stop()

        fresh(None)
        ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}"')
        until(lambda: says("Welcome to Cardinal"), "the welcome page", 60)
        act("invoke", "I lost my devices, and my guardians can help")
        until(lambda: says("Back with your guardians' help"), "the recovery page", 20)
        shot("windows-recovering-1-asking")
        act("invoke", "A guardian is here with me…")
        until(lambda: says("For a guardian here with you"), "the invitation for a guardian here", 30)
        here = [v for k, n, v in screen() if n == "The invitation" and v.startswith("cardinal:")]
        check("a guardian here: the window makes an invitation before it knows whom", bool(here))
        shot("windows-recovering-2-here")
        act("invoke", "Done")
        # Cy, beside it, could take that up; QEMU's network lets nothing
        # reach the VM, so here each guardian's own invitation is added.
        for g in (cy, bo):
            g.ask({"cmd": "guarding-invite", "who": "Ana"})
            code = g.ask({"cmd": "guarding-invite", "who": "Ana", "at": f"10.0.2.2:{inside_port(g)}"})["code"]
            act("set", "Another guardian's recovery invitation", code)
            act("invoke", "Add")
            until(lambda: says("That guardian has your recovery too."), f"{g.name}'s invitation taken", 60)
            act("set", "Another guardian's recovery invitation", "")
            if g is cy:
                until(lambda: (win_ask({"cmd": "recover"}).get("identity") or "") == ana_id,
                      "the VM learns it is Ana", 60)
                fp = until(lambda: says("Asked: a guardian's device proposed your recovery.") and
                           win_ask({"cmd": "recover"})["fingerprint"], "Cy's device proposes it", 60)
                check(f"the five words are shown to read out ({fp})", bool(says(fp)))
                shot("windows-recovering-3-read")
        until(lambda: says("2 guardians are in touch."), "both in touch", 60)
        check("their invitations, added in the window, put it in touch with both", True)
        for g in (bo, cy):
            until(lambda: g.ask({"cmd": "guarding-endorse", "who": "Ana", "fingerprint": fp,
                                 "understood": True}).get("ok"), f"{g.name} agrees", 60)
        until(lambda: says("Agreed: 2 of the 2 needed."), "agreed shown", 60)
        for g in (bo, cy):
            until(lambda: g.ask({"cmd": "guarding-confirm", "who": "Ana", "fingerprint": fp,
                                 "understood": True}).get("ok"), f"{g.name} confirms", 60)
        until(lambda: says("Finish") and says("Your guardians gave back what they hold of yours"),
              "in effect, the account back", 90)
        check("the window says it is in effect and the account is back, and offers Finish", True)
        shot("windows-recovering-4-in-effect")
        # Its list opened by a click, then the next choice by the keyboard.
        click_on("ComboBox", "When did you lose your devices?")
        time.sleep(1)
        keys("KEY_DOWN")
        time.sleep(0.3)
        keys("KEY_ENTER")
        time.sleep(1)
        shot("windows-recovering-4b-lost-when")
        # A list that cannot be typed in says its choice to no one but the
        # eye: the screenshot shows it.
        check("it asks when the devices were lost", bool(says("When did you lose your devices?")))
        act("invoke", "Finish")
        until(lambda: says("You are back. Write down your new words"), "the new words", 60)
        check("Finish makes the VM Ana's", win_ask({"cmd": "status"}).get("identity_id") == ana_id)
        new_words = {n for k, n, v in screen() if re.match(r"\d+\. \w+$", n)}
        check(f"and shows her 24 new words ({len(new_words)})", len(new_words) == 24)
        shot("windows-recovering-5-words")
        act("invoke", "I have written them down")
        until(lambda: says("Pair your other devices again"), "pair again", 20)
        check(f"then the device she lost, to pair again ({lost})", bool(says(lost)))
        shot("windows-recovering-6-pair-again")
        act("invoke", "Done")
        until(lambda: says("Add someone"), "the main window", 30)
        until(lambda: says("Bo") and says("Cy"), "her contacts back", 60)
        check("her contacts are back, from what her guardians held", True)
        # Nothing of hers was moved on before the loss: no change is listed
        # to undo (D84), and the window says nothing of one.
        kept = win_ask({"cmd": "recover"}).get("kept_changes")
        check(f"no kept change to undo, as the service says ({kept})",
              not kept and not says("These changes were confirmed by your old devices"))
        shot("windows-recovering-7-back")
    finally:
        for p in (ana, bo, cy):
            p.stop()


def win_ask(req):
    """One request to the service on the VM, over its pipe, as the window asks:
    each message crosses to ask.ps1 and back in base64."""
    import base64

    def round_trip(msg):
        out = ps(r"powershell -NoProfile -ExecutionPolicy Bypass -File C:\Users\cardinal\ask.ps1 -B64 "
                 + base64.b64encode(msg).decode())
        said = next((l.strip() for l in reversed(out.lstrip("\ufeff").splitlines()) if l.strip()), "")
        return base64.b64decode(said)
    return wire.ask_with(round_trip, req)


def toggled(name, kind="CheckBox"):
    """Whether the check box (or toggle button) of that name is on, as a
    screen reader hears it: On, Off, or None where there is none."""
    return next((v for k, n, v in screen() if k == kind and n == name), None)


# A router for the service on the VM to see, for the network question; one
# asked is on loopback, where nothing answers.
TEST_ROUTER = {"CARDINAL_TEST_ROUTER_MAC": "02:00:00:00:00:76", "CARDINAL_TEST_GATEWAY": "127.0.0.1:9"}


def test_router(on):
    """Names the test router in the person's environment on the VM, which the
    window's service is started with, or takes it away."""
    for k, v in TEST_ROUTER.items():
        value = f"'{v}'" if on else "$null"
        ps(f"[Environment]::SetEnvironmentVariable('{k}', {value}, 'User')")


def restart_window():
    """Cardinal and its service stopped, and the window started again on the same data."""
    ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 1")
    ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}"')
    until(lambda: says("Search people"), "the window again", 60)


def settings(sam, them):
    """D74, D75 and D76 in the window, judged by the service: Settings as the
    service says the network; with a router seen, "Is this your network?"
    above the page, answered No, then marked in Settings; routers off and on
    for all devices and this one; read markers off (Sam does not see the
    window read) and on; how Sam is reached; and, once this computer is an
    always-on device, About Sam says whether he is told where it is, with
    Take out."""
    net = win_ask({"cmd": "network"})
    check(f"the service on Windows says what it can tell of its network ({net})", "known" in net)
    act("invoke", "Settings")
    until(lambda: says("This network"), "Settings", 20)
    if not net.get("known"):
        check("where it cannot tell, Settings says so, and offers nothing to mark",
              bool(says("This computer cannot tell which network it is on, so it never asks a router."))
              and toggled("This is my network") is None)
    check("and nothing asks whether this is the person's network", not says("Is this your network?"))
    status = win_ask({"cmd": "status"})
    check(f"read markers are on unless turned off, as the service says ({status.get('read_markers')})",
          status.get("read_markers") is True and toggled("Let others see when I've read their messages") == "On")
    shot("windows-settings-1")

    test_router(True)
    try:
        restart_window()
        until(lambda: win_ask({"cmd": "network"}).get("known"), "the test router seen", 30)
        until(lambda: says("Is this your network?"), "the question", 30)
        check("with a router seen, the window asks, quietly, whether this is the person's network",
              win_ask({"cmd": "network"}).get("ask") is True)
        shot("windows-settings-2-asked")
        act("invoke", "No, this is not my network")
        until(lambda: win_ask({"cmd": "network"}).get("answered"), "the no at the service", 20)
        until(lambda: not says("Is this your network?"), "the question gone", 20)
        check("No is kept by the service as not mine, and the question goes",
              win_ask({"cmd": "network"}).get("mine") is False)

        act("invoke", "Settings")
        until(lambda: toggled("This is my network") == "Off", "the network, not mine, in Settings", 20)
        check("Settings says it is not the person's",
              bool(says("The network this computer is on is not yours.")) and bool(says("Its router: 02:00:00:00:00:76")))
        act("invoke", "This is my network")
        until(lambda: win_ask({"cmd": "network"}).get("mine"), "marked mine at the service", 20)
        until(lambda: says("The network this computer is on is yours."), "said as mine", 20)
        check("marked in Settings, it is the person's, as the service says", toggled("This is my network") == "On")

        router = lambda: win_ask({"cmd": "router"})
        check("asking routers is on for all devices and this one", router().get("everywhere") and router().get("this_device"))
        act("invoke", "Ask routers on my networks")
        until(lambda: router().get("everywhere") is False, "routers off for all devices", 20)
        until(lambda: toggled("Ask routers on my networks") == "Off", "the switch off", 20)
        check("Ask routers on my networks turns it off for all devices", router().get("on") is False)
        act("invoke", "Ask routers on my networks")
        until(lambda: router().get("everywhere") is True, "routers on again", 20)
        act("invoke", "This device asks too")
        until(lambda: router().get("this_device") is False, "this device off", 20)
        until(lambda: toggled("This device asks too") == "Off", "its switch off", 20)
        check("This device asks too turns it off here alone",
              router().get("everywhere") is True and router().get("on") is False)
        act("invoke", "This device asks too")
        until(lambda: router().get("this_device") is True, "this device on again", 20)
        check("and both on again", router().get("on") is True)
        shot("windows-settings-3")

        # Read markers off: Sam does not see the window read what he sends.
        act("invoke", "Let others see when I've read their messages")
        until(lambda: win_ask({"cmd": "status"}).get("read_markers") is False, "read markers off", 20)
        check("read markers turned off, as the service says",
              toggled("Let others see when I've read their messages") == "Off")
        sam.cli("say", them, "Did you see this one?")
        until(lambda: says("Did you see this one?"), "the message in the list", 30)
        click_on("ListItem", "Sam")
        until(lambda: win_ask({"cmd": "conversations"})["conversations"][0].get("unread") == 0, "read here", 30)
        time.sleep(4)
        last = lambda: sam.ask({"cmd": "messages", "who": them})["messages"][-1]
        check(f"read here, Sam is not told ({last().get('state')})", last().get("state") != "read")
        act("invoke", "Settings")
        until(lambda: toggled("Let others see when I've read their messages") == "Off", "Settings again", 20)
        act("invoke", "Let others see when I've read their messages")
        until(lambda: win_ask({"cmd": "status"}).get("read_markers") is True, "read markers on", 20)
        sam.cli("say", them, "And this one?")
        until(lambda: says("And this one?"), "the next message in the list", 30)
        click_on("ListItem", "Sam")
        until(lambda: last().get("text") == "And this one?" and last().get("state") == "read", "read at Sam's", 30)
        check("on again, Sam sees it read", True)

        # How Sam is reached, as the service says it.
        person = win_ask({"cmd": "conversations"})["conversations"][0]
        header = "Connected nearby, on this network" if person.get("nearby") and person.get("connected") \
            and not person.get("relayed") else None
        check(f"how Sam is reached is said as the service says it (nearby: {person.get('nearby')})",
              bool(says(header)) if header else not says("Connected nearby"))

        # This computer made an always-on device: About Sam says whether he is told where it is.
        made = win_ask({"cmd": "host", "addresses": ["10.0.2.15:7171"]})
        check(f"this computer is made an always-on device ({made.get('error', 'ok')})", made.get("ok"))
        reach = lambda: win_ask({"cmd": "conversations"})["conversations"][0].get("reach") or {}
        if toggled("About", "Button") != "On":
            act("invoke", "About")
        until(lambda: says("Your always-on devices"), "the always-on part of About Sam", 40)
        tell = "Tell Sam where your always-on devices are"
        told = lambda r: "On" if (r.get("shared") or r.get("waiting") or r.get("named")) and not r.get("said_no") else "Off"
        until(lambda: toggled(tell) == told(reach()), "the tick as the service says", 30)
        check(f"About Sam ends with whether he is told where they are ({reach()})", True)
        named = until(lambda: reach().get("named"), "the always-on device named to Sam", 60)
        until(lambda: says(f"Take {named[0]} out"), "Take out", 20)
        shot("windows-settings-4-about")
        act("invoke", f"Take {named[0]} out")
        until(lambda: named[0] not in (reach().get("named") or []), "taken out at the service", 30)
        check(f"Take out takes {named[0]} out for Sam", not says(f"Take {named[0]} out"))
        # Taken out, the box says what is left, as the service says it.
        until(lambda: toggled(tell) == told(reach()), "the tick after Take out", 30)
        if toggled(tell) == "Off":
            act("invoke", tell)
            until(lambda: reach().get("named") and toggled(tell) == "On", "named again on a yes", 60)
            check(f"ticked, {named[0]} is named to Sam again", True)
        act("invoke", tell)
        until(lambda: reach().get("said_no"), "the no at the service", 30)
        until(lambda: says("You said no. Your always-on devices stay out until you tick this again."), "the no said", 20)
        check("unticked, he is told nothing, and the window says the no", toggled(tell) == "Off")
        act("invoke", tell)
        until(lambda: not reach().get("said_no") and (reach().get("shared") or reach().get("waiting")
                                                        or reach().get("named")), "the yes at the service", 60)
        until(lambda: toggled(tell) == "On", "ticked again", 20)
        check("ticked again, he is told again", True)
    finally:
        test_router(False)


def hosting(sam, them):
    """Hosting a trusted contact (D87) in the window, judged by the services.
    Sam's service can be reached (`cardinal host`) and offers to host the
    window's person; the window shows the offer with what his devices see,
    and Accept there makes it stand. About Sam says he hosts them, and End,
    asked first, ends it for both. Each device hosting them is shown with
    what it gives: Sam's, reachable from outside, a mailbox, introductions
    and relay. Then, where the VM's own device can host (Settings made it an
    always-on device; reachable from outside or only through its own
    sessions, as its service says),
    Host Sam… shows it with how it is reached, what it gives and sees, and
    offers him its device with a quota typed in, which his service hears, and
    the window says what Sam is told it sees; where it cannot, the page says
    why in the service's words. How Sam is reached now (D86) is said plainly
    on his page."""
    sam.ask({"cmd": "conditions", "plugged_in": True, "metered": False})
    sam.cli("host", "--address", f"10.0.2.2:{sam.port}")
    until(lambda: sam.ask({"cmd": "hosting"}).get("devices"), "Sam's device can host", 30)
    sams = sam.ask({"cmd": "hosting"})["devices"]
    check("Sam's device can be reached from outside, with a mailbox, introductions and relay",
          [(d.get("outside"), d.get("services")) for d in sams] == [(True, ["mailbox", "rendezvous", "relay"])])
    standing = lambda p: [h for h in (p.get("hosting") or []) if not h.get("ended")]
    # The offer comes while the conversation with Sam is open: a card there, where it came.
    click_on("ListItem", "Sam")
    until(lambda: says("Your message"), "the conversation with Sam", 20)
    hosting_toasts = lambda: [x for x in toasts() if x[0] == "hosting"]
    offered = sam.ask({"cmd": "host-offer", "who": them})
    check(f"Sam's service offers to host the window's person ({offered.get('devices')})", offered.get("ok"))
    until(lambda: standing(win_ask({"cmd": "hosting"})), "the offer at the VM's service", 60)
    sees = standing(win_ask({"cmd": "hosting"}))[0]["sees"]
    card = "Sam offers to keep your mail on their always-on devices."
    shown(card, 40)
    check("the conversation shows Sam's offer as a card",
          all(says(n) for n in ("Accept Sam's offer to keep your mail", "Decline Sam's offer to keep your mail",
                                "More info about hosting with Sam")))
    check("with Accept, Decline and More info on it", True)
    told = until(lambda: [x for x in hosting_toasts() if any("Sam offers to keep your mail" in l for l in x[2])],
                 "the offer's notification", 40)
    check(f"and a notification says so ({told[0][2]})", True)
    check("the window shows Sam's offer above the list too, with what his devices see",
          bool(says("Sam offers to host you")) and bool(says(sees)))
    shot("windows-hosting-1-card")
    act("invoke", "More info about hosting with Sam")
    until(lambda: says("Hosting with Sam"), "More info's window", 15)
    check("More info shows what his devices see, in the service's words", bool(says(sees)))
    check("and his device, reachable from outside, giving a mailbox, introductions and relay",
          bool(says(": reachable from outside; gives a mailbox, introductions and relay.")))
    shot("windows-hosting-2-more-info")
    act("invoke", "Close")
    until(lambda: not says("Hosting with Sam"), "More info closed", 15)
    act("invoke", "Accept Sam's offer to keep your mail")
    until(lambda: [h.get("accepted") for h in standing(sam.ask({"cmd": "hosting"}))] == [True],
          "accepted at Sam's", 60)
    check("Accept on the card: Sam hosts them", True)
    shown("Sam keeps your mail", 30)
    check("the card reads that Sam keeps their mail, with no Accept or Decline left",
          not says("Accept Sam's offer to keep your mail") and not says("Decline Sam's offer to keep your mail"))
    check("and More info still there", bool(says("More info about hosting with Sam")))
    shot("windows-hosting-3-accepted")
    if toggled("About", "Button") != "On":
        act("invoke", "About")
    shown("Sam hosts you.", 30)
    check("About Sam says he hosts them", True)
    check("with his device, reachable from outside, giving a mailbox, introductions and relay",
          bool(says(": reachable from outside; gives a mailbox, introductions and relay.")))
    reach = ("Reachable now", "Looking for them now", "Last seen", "Not reachable now", "Not reached yet")
    check("and says plainly whether he can be reached now",
          any(any(n.startswith(r) for r in reach) for _, n, _ in screen()))
    shot("windows-hosting-2-about")
    press("End hosting with Sam")
    until(lambda: says("Stop being hosted by Sam?"), "End asks first", 15)
    act("invoke", "End")
    until(lambda: not standing(sam.ask({"cmd": "hosting"})) and not standing(win_ask({"cmd": "hosting"})),
          "ended at both", 60)
    check("End, asked first, ends it for both", True)
    shown("Hosting ended", 30)
    check("and the card reads Hosting ended", True)

    mine = win_ask({"cmd": "hosting"})
    if mine.get("devices"):
        here = mine["devices"][0]
        press("Host Sam")
        until(lambda: says("Which of your devices host Sam:"), "the offer dialog", 15)
        check("Host Sam… names this device as one that can host",
              bool(says(here["name"])) and bool(says("Sam's trusted contacts will learn where these devices are.")))
        about = ("Reachable from outside. Gives a mailbox, introductions and relay." if here.get("outside")
                 else "Only through its own sessions. Gives introductions and relay.")
        check(f"with how it is reached and what it gives ({about})", bool(says(about)))
        check("and what it sees, in the service's words", bool(says(here["sees"])))
        act("set", "Envelopes waiting, at most", "120")
        shot("windows-hosting-4-host")
        act("invoke", "Offer")
        # The note says it for a few seconds: read at once, judged once the offer stands.
        end = time.time() + 10
        note = []
        while not note and time.time() < end:
            note = [n for _, n, _ in says("Sam is told: ")]
            time.sleep(0.3)
        until(lambda: [(h.get("mine"), h.get("envelopes")) for h in standing(sam.ask({"cmd": "hosting"}))]
              == [(False, 120)], "the offer at Sam's", 60)
        check("Offer offers Sam this device, with the quota typed", True)
        told = [h for h in standing(win_ask({"cmd": "hosting"})) if h.get("mine")]
        check("and the window says what Sam is told the device sees",
              bool(told) and any(f"Sam is told: {plain(told[0]['sees'])}" in n for n in note))
        shown("You offered to host Sam", 30)
        check("and About Sam says it is offered", True)
        mail = "mailbox" in (here.get("services") or [])
        offered_line = "You offered to keep Sam's mail" if mail else "You offered to pass Sam's messages on"
        shown(offered_line, 30)
        check(f"and a card in the conversation says so ({offered_line})", True)
        sam.ask({"cmd": "host-end", "who": them})
        until(lambda: not standing(win_ask({"cmd": "hosting"})), "declined at the VM", 60)
        shown("Sam declined", 30)
        check("Sam's no: the card reads Sam declined", True)
    else:
        shown(mine.get("why_not") or "None of your devices", 30)
        check("none of this computer's devices can host: the page says why, in the service's words", True)
    # Offered again, and declined on the card.
    sam.ask({"cmd": "host-offer", "who": them})
    until(lambda: [h for h in standing(win_ask({"cmd": "hosting"})) if not h.get("mine")], "the second offer", 60)
    shown("Decline Sam's offer to keep your mail", 40)
    act("invoke", "Decline Sam's offer to keep your mail")
    until(lambda: not [h for h in standing(sam.ask({"cmd": "hosting"})) if h.get("mine")], "declined at Sam's", 60)
    shown("You declined Sam's offer", 30)
    check("Decline on the card ends the offer, and the card says so", True)
    time.sleep(4)
    shot("windows-hosting-5-declined")


def running():
    """How many Cardinal windows' programs run, and whether a window of theirs
    is on the desktop (1) or not (0), as UI Automation sees it: a hidden one
    is not there."""
    count = ps("@(Get-Process Cardinal -ErrorAction SilentlyContinue).Count").strip()
    shown = uia("dump")
    return (int(count or 0), 1 if shown and shown[0].strip() == "OK" else 0)


def closed(sam, them):
    """Closed, the window goes on in the notification area and tells of what
    comes; started again it shows the one running; started at login it
    shows nothing and still tells."""
    act("close")
    until(lambda: running() == (1, 0), "the window gone, Cardinal still running", 15)
    check("closing the window leaves Cardinal running, with no window", True)
    sam.cli("say", them, "Still there?")
    until(lambda: [x for x in toasts() if x[0] == "messages" and "Still there?" in x[2]],
          "the message told of with the window closed", 40)
    check("a message is told of with the window closed", True)
    ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}"')
    until(lambda: running() == (1, 1), "the window shown again", 20)
    check("started again, Cardinal shows its window, and there is still one", True)

    ps("Get-Process Cardinal -ErrorAction SilentlyContinue | Stop-Process -Force")
    uia("toasts-clear")
    ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}" -Arguments "--background"')
    time.sleep(6)
    check(f"started at login, it shows no window ({running()})", running() == (1, 0))
    sam.cli("say", them, "Good morning")
    until(lambda: [x for x in toasts() if x[0] == "messages" and "Good morning" in x[2]],
          "the message told of with no window", 40)
    check("and tells of what comes", True)


def send_to(sam):
    """Explorer's Send to hands files to a second start: the one running shows
    its window and asks who to share them with. Without a message they are
    copied into the folder shared with that person; with one they are sent
    in it."""
    ps(r'Set-Content C:\Users\cardinal\report.txt "the report"; Set-Content C:\Users\cardinal\letter.txt "a letter"')
    folder = lambda: "People/" + sam.ask({"cmd": "files", "path": "People"})["files"][0]["name"]
    seen = lambda name: name in [f["name"] for f in sam.ask({"cmd": "files", "path": folder()})["files"]]

    ps(rf"""powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}" -Arguments '"C:\Users\cardinal\report.txt"'""")
    until(lambda: says("Share report.txt"), "the share dialog", 30)
    check(f"a file sent to Cardinal is asked about in the one running ({running()[0]} running)", running()[0] == 1)
    act("invoke", "Sam")
    act("invoke", "Share")
    until(lambda: seen("report.txt"), "the report at Sam's", 30)
    check("without a message it is in the folder shared with them", True)

    ps(rf"""powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}" -Arguments '"C:\Users\cardinal\letter.txt"'""")
    until(lambda: says("Share letter.txt"), "the share dialog again", 30)
    act("invoke", "Sam")
    act("set", "A message, if you like", "for you")
    shot("windows-send-to")
    act("invoke", "Share")
    them = sam.cli("contacts").stdout.split()[0]
    until(lambda: "for you" in sam.cli("messages", them).stdout, "the letter's message at Sam's", 30)
    until(lambda: seen("letter.txt"), "the letter in the folder", 30)
    check("with a message it is sent in it, and is in the folder too", True)


def where(name, kind=""):
    """The middle of the first element of that name (and kind, such as
    Button) anywhere on the desktop."""
    r = uia("where", name, kind)
    if not r or r[0].strip() != "OK":
        return None
    x, y, w, h = (int(v) for v in r[1].split(","))
    return (x + w // 2, y + h // 2)


def tray_send_to():
    """The notification area's Share from Send to (its third item), by a
    real right-click and its keyboard: on, a
    Cardinal shortcut is in Send to, leading to the window; off, it is gone."""
    lnk = r"(Join-Path ([Environment]::GetFolderPath('SendTo')) Cardinal.lnk)"
    ps(f"Remove-Item {lnk} -ErrorAction SilentlyContinue")

    toggle = lambda: tray_item(3)
    toggle()
    target = ps(f"$l = {lnk}; if (Test-Path $l) {{ (New-Object -ComObject WScript.Shell).CreateShortcut($l).TargetPath }}").strip()
    check(f"Share from Send to in the notification area puts Cardinal in Send to ({target})",
          target.lower() == APP.lower())
    toggle()
    check("and again takes it away", ps(f"Test-Path {lnk}").strip() == "False")


def tray_at_login():
    """Open at login, turned off in Windows' own Settings (the Run entry
    stays; StartupApproved says no): the menu says off, and choosing it
    turns it on again for real."""
    run = r"HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
    approved = r"HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"
    ps(f"Set-ItemProperty '{run}' Cardinal '\"{APP}\" --background'; "
       f"New-Item -Force '{approved}' | Out-Null; "
       f"Set-ItemProperty '{approved}' Cardinal ([byte[]](3,0,0,0,0,0,0,0,0,0,0,0)) -Type Binary")
    tray_item(2)
    left = ps(f"(Get-ItemProperty '{approved}' -ErrorAction SilentlyContinue).Cardinal -ne $null; "
              f"(Get-ItemProperty '{run}' -ErrorAction SilentlyContinue).Cardinal -ne $null").split()
    check(f"Open at login turned off in Settings is off in the menu, and on again when chosen ({left})",
          left == ["False", "True"])
    ps(f"Remove-ItemProperty '{run}' Cardinal -ErrorAction SilentlyContinue")


def tray_item(n):
    """The notification-area menu's nth item, by a real right-click on
    Cardinal's icon and the menu's keyboard (the menu closes as soon as
    anything starts on the desktop, so UI Automation cannot look at it)."""
    # The hidden icons, shown; a click on an open flyout closes it, so a
    # second if the first did that.
    icon = None
    for _ in range(2):
        hidden = where("Show Hidden Icons", "Button")
        if hidden:
            click(*hidden)
            time.sleep(1.5)
        icon = where("Cardinal", "Button")
        if icon:
            break
    if not icon:
        raise TimeoutError("Cardinal's icon in the notification area")
    click(*icon, button="right")
    time.sleep(1.5)
    shot(f"windows-tray-menu-{len(results)}")
    for _ in range(n):
        keys("KEY_DOWN")
        time.sleep(0.2)
    keys("KEY_ENTER")
    time.sleep(1.5)


def clipboard(root):
    """The clipboard shared by the person's devices: another device of
    theirs, added from the window, copies; the window tells of it, and
    Copy here puts it on this computer's clipboard; Ctrl+Shift+C sends
    this computer's clipboard back."""
    # Started at login just before, it has no window: started again, it shows it.
    ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}"')
    until(lambda: running() == (1, 1), "the window", 20)
    laptop = Person(root, "Laptop")
    try:
        shower = subprocess.Popen([BIN, "pair"], env=laptop.env, stdout=subprocess.PIPE,
                                  stderr=subprocess.STDOUT, text=True)
        code = port = None
        while code is None or port is None:
            line = shower.stdout.readline()
            if not line:
                raise RuntimeError("pair ended early")
            line = line.strip()
            if line.startswith("cardinal pair "):
                code = line.removeprefix("cardinal pair ").split()[0]
            m = re.search(r"--at \S*:(\d+)", line)
            if m:
                port = m.group(1)
        click_on("ListItem", "Your devices")
        until(lambda: says("The code shown on the new device"), "Your devices", 15)
        act("set", "The code shown on the new device", code)
        act("set", "Where the new device is", f"10.0.2.2:{port}")
        # The typing side chooses the power: the laptop joins as an admin.
        act("invoke", "Let it manage your other devices")
        check("Let it manage your other devices is ticked before Add",
              toggled("Let it manage your other devices") == "On")
        act("invoke", "Add")
        shower.wait(60)
        until(lambda: laptop.ask({"cmd": "status"}).get("identity"), "the laptop added", 60)
        check("a device is added from the window, by its code and where it is", True)
        own = next((d for d in laptop.ask({"cmd": "status"}).get("devices", []) if d.get("this")), {})
        check(f"ticked, it joins as an admin ({own.get('power')})", own.get("power") == "admin")
        check("and the choice is clear again", toggled("Let it manage your other devices") == "Off")

        uia("toasts-clear")
        laptop.cli("clip", "copy", "the result: 42\nand more")
        copied = lambda: [x for x in toasts() if x[0] == "clip"]
        up = until(copied, "the copy told of", 30)
        check(f"a copy on another device is told of ({up[0][2]})",
              up[0][2][0].startswith("Copied on") and up[0][2][1] == "the result: 42…")
        click(*BANNER["Copy here"])
        held = lambda: (uia("getclip") + ["", ""])[1]
        until(lambda: held() == "the result: 42\\nand more", "on this computer's clipboard", 20)
        check("Copy here puts it on this computer's clipboard", True)

        uia("setclip", "from Windows")
        click_on("Edit", "Search people")
        keys("KEY_LEFTCTRL", "KEY_LEFTSHIFT", "KEY_C")
        until(lambda: laptop.ask({"cmd": "clip"}).get("text") == "from Windows", "the laptop has it", 20)
        check("Ctrl+Shift+C sends this computer's clipboard to the other devices", True)
    finally:
        laptop.stop()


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
        return wire.ask(self.home / "control.sock", req)

    def said(self, who):
        """What was said in the conversation with `who`, as written."""
        return [m["text"] for m in self.ask({"cmd": "messages", "who": who}).get("messages", [])]

    def stop(self):
        self.cli("stop", check=False)
        try:
            self.proc.wait(15)
        except subprocess.TimeoutExpired:
            self.proc.kill()


APP = r"C:\Cardinal\Cardinal.exe"


def fresh(build):
    r"""Nothing of Cardinal left running or kept on the VM; the build in place:
    a zip of the published window, unpacked in C:\Cardinal, or the installer,
    installed as a person would (in Program Files, with its firewall rule)."""
    global APP
    # Other windows too: Windows will not let the window take the keyboard
    # from one in front, and what is typed would go there.
    ps("Get-Process Cardinal,cardinald,WindowsTerminal,notepad -ErrorAction SilentlyContinue | Stop-Process -Force; "
       "Start-Sleep 1; "
       "Remove-Item -Recurse -Force \"$env:LOCALAPPDATA\\cardinal\",\"$env:LOCALAPPDATA\\Cardinal window\","
       "\"$env:APPDATA\\cardinal\",\"$env:USERPROFILE\\.config\\cardinal\" -ErrorAction SilentlyContinue")
    uia("toasts-clear")
    # The drive asks the VM's service, and looks at the window, through these, whatever copies were there.
    for script in ("ask.ps1", "uia.ps1"):
        subprocess.run(["scp", "-q", "-P", "2222", str(HERE / "scripts" / "vm" / script),
                        f"cardinal@127.0.0.1:C:/Users/cardinal/{script}"], check=True, timeout=60)
    if build and build.endswith(".msi"):
        subprocess.run(["scp", "-q", "-P", "2222", build, "cardinal@127.0.0.1:C:/Users/cardinal/Cardinal.msi"],
                       check=True, timeout=300)
        ps(r"Remove-NetFirewallRule -Name CardinalTest -ErrorAction SilentlyContinue; "
           r"Start-Process msiexec -ArgumentList '/i C:\Users\cardinal\Cardinal.msi /qn' -Wait", timeout=600)
        APP = r"C:\Program Files\Cardinal\Cardinal.exe"
        return
    if build:
        subprocess.run(["scp", "-q", "-P", "2222", build, "cardinal@127.0.0.1:C:/Users/cardinal/cardinal-win.zip"],
                       check=True, timeout=300)
        ps(r"Remove-Item -Recurse -Force C:\Cardinal -ErrorAction SilentlyContinue; "
           r"Expand-Archive -Force C:\Users\cardinal\cardinal-win.zip C:\Cardinal", timeout=300)
    # The service listens: Windows would ask the person, as the installer says yes for them.
    ps(r"if (-not (Get-NetFirewallRule -Name CardinalTest -ErrorAction SilentlyContinue)) { "
       r"New-NetFirewallRule -Name CardinalTest -DisplayName 'Cardinal (test)' -Program C:\Cardinal\cardinald.exe "
       r"-Action Allow -Direction Inbound -Profile Any | Out-Null }")


def size(n):
    """Bytes as the window says them (Words.Size)."""
    if n < 1000:
        return f"{n} bytes"
    v, unit = n / 1000.0, 0
    units = ["kB", "MB", "GB", "TB"]
    while v >= 1000 and unit < len(units) - 1:
        v /= 1000
        unit += 1
    return f"{v:.1f} {units[unit]}"


def history():
    """D85 in Settings, judged by the service: each space's files, history
    and log as `space-usage` counts them; Keep history for N days and Keep
    all history, as `status` `old` says; and Empty now, asked first in place,
    on this device only."""
    usage = win_ask({"cmd": "space-usage"})["spaces"]
    check(f"the service on Windows counts what each space costs ({len(usage)} spaces)", len(usage) > 0)
    act("invoke", "Settings")
    until(lambda: says("Space used on this device"), "Space used on this device", 20)
    lines = until(lambda: [n for k, n, v in screen() if re.match(r"Files .+, history .+, log .+$", n)],
                  "the figures", 20)
    check(f"each space says its files, history and log ({len(lines)} of {len(usage)})", len(lines) == len(usage))
    # The figures as the service gave them, where nothing changed since.
    biggest = usage[0]
    said = f"Files {size(biggest['live_bytes'])}, history {size(biggest['history_bytes'])}"
    check(f"in the service's figures ({said})", any(l.startswith(said) for l in lines))
    keep = lambda: win_ask({"cmd": "status"}).get("old", {}).get("keep")
    act("set", "Days to keep history for", "7")
    act("invoke", "Keep history for these days")
    until(lambda: keep() == "7 days", "kept for 7 days at the service", 20)
    until(lambda: says("Now: old versions are kept 7 days."), "said as 7 days", 20)
    check("Keep history for 7 days is the service's period, and said", True)
    until(lambda: [u for u in win_ask({"cmd": "space-usage"})["spaces"] if u.get("history_days") == 7],
          "the period in space-usage", 20)
    act("invoke", "Keep all history")
    until(lambda: keep() == "forever", "kept forever at the service", 20)
    check("Keep all history keeps it forever", bool(until(lambda: says("All history is kept on this device."), "said", 20)))
    act("set", "Days to keep history for", "30")
    act("invoke", "Keep history for these days")
    until(lambda: keep() == "30 days", "30 days again", 20)
    # One space's own period, in place of the device's (`keep-old` `space`, node a935a2c).
    one = usage[0]
    one_name = one.get("name") or "A space"
    days = lambda: {u["space"]: u.get("history_days") for u in win_ask({"cmd": "space-usage"})["spaces"]}
    act("invoke", f"Keep history for {one_name}")
    act("set", "Days to keep history for", "5")
    act("invoke", "Keep history for these days")
    until(lambda: days().get(one["space"]) == 5, f"{one_name} kept for 5 days at the service", 20)
    until(lambda: says(f"History of {one_name} is kept for 5 days on this device."), "said for that space", 20)
    until(lambda: says("History kept for 5 days"), "the space's own line", 20)
    others = [d for s, d in days().items() if s != one["space"] and d is not None]
    check(f"one space keeps its own period ({one_name}, 5 days); the device's stays 30 days ({others})",
          keep() == "30 days" and all(d == 30 for d in others))
    act("invoke", "Keep history for every space")
    shot("windows-history-1")
    act("invoke", "Empty now, on this device")
    until(lambda: says("Empty all history on this device now? It cannot be undone."), "asked first", 20)
    check("Empty now asks first, and says it is for this device", True)
    act("invoke", "Do not empty it")
    # (Its words under the button say "It cannot be undone." too: the question is looked for whole.)
    until(lambda: not says("Empty all history on this device now?"), "the question gone", 20)
    act("invoke", "Empty now, on this device")
    until(lambda: says("Empty all history on this device now?"), "asked again", 20)
    shot("windows-history-2-asked")
    act("invoke", "Yes, empty it")
    done = until(lambda: [n for k, n, v in screen() if "on this device." in n and n.startswith(("Dropped", "Nothing"))],
                 "what it emptied", 60)
    check(f"Yes empties it here, and says what it dropped ({done[0]})", True)
    name = usage[0].get("name") or "A space"
    act("invoke", f"Empty the history of {name} now")
    until(lambda: says(f"Empty the history of {name} on this device now?"), "one space asked", 20)
    act("invoke", "Yes, empty it")
    until(lambda: [n for k, n, v in screen() if f"from {name} on this device." in n or
                   n == f"Nothing to drop from {name} on this device."], "one space emptied", 60)
    check(f"one space's history emptied alone ({name})", True)


def main():
    zip_path = sys.argv[1] if len(sys.argv) > 1 else None
    root = tempfile.mkdtemp(prefix="cw")
    sam = None
    try:
        fresh(zip_path)
        ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}"')
        until(lambda: says("Welcome to Cardinal"), "the welcome page", 60)
        check("the window starts its service and asks for setup", True)
        log = ps("Get-Content (Join-Path $env:LOCALAPPDATA 'Cardinal window\\service.log') -ErrorAction SilentlyContinue")
        check("the service keeps a log, where nothing else would", "daemon started" in log)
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
        sam_words = words_of(sam.cli("init", "--yes", "--name", "Sam").stdout)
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
        # DRIVE_ONLY=guardians drives the guardians and a recovery alone;
        # DRIVE_ONLY=recovering, the recovery alone; DRIVE_ONLY=succession,
        # groups that move on alone.
        only = os.environ.get("DRIVE_ONLY")
        if only == "writing":
            writing(sam, them)
        if only == "history":
            history()
        if only == "hosting":
            hosting(sam, them)
        if not only:
            writing(sam, them)
            names(sam, them, root)
            notifications(sam, them)
            closed(sam, them)
            send_to(sam)
            tray_send_to()
            tray_at_login()
            settings(sam, them)
            hosting(sam, them)
            history()
            # Pairing needs the new device to reach this one afterwards, which
            # QEMU's own network does not allow: only with DRIVE_PAIRING set,
            # on a VM whose network is bridged to the machine's.
            if os.environ.get("DRIVE_PAIRING"):
                clipboard(root)
        if only in (None, "", "succession"):
            succession(sam, root)
        # After the rest: Sam is recovered on another device here.
        if only in (None, "", "guardians"):
            guardians(sam, sam_words, root)
        # Last, as it starts the VM's Cardinal again from nothing.
        if only in (None, "", "guardians", "recovering"):
            recovering(root)
    except (TimeoutError, RuntimeError) as e:
        check(f"stopped: {e}", False)
        shot("windows-stopped")
    finally:
        test_router(False)
        if sam:
            sam.stop()
        ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force")
        shutil.rmtree(root, ignore_errors=True)
    failed = [w for w, ok in results if not ok]
    print(f"{len(results) - len(failed)} passed, {len(failed)} failed")
    return 1 if failed or not results else 0


if __name__ == "__main__":
    sys.exit(main())
