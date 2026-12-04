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

    scripts/drive.py --list                 the parts, with their areas, running nothing
    scripts/drive.py Cardinal.msi           every part: the release run
    DRIVE_ONLY=files,d89 scripts/drive.py Cardinal.msi    just those parts
    DRIVE_AREA=groups scripts/drive.py Cardinal.msi       the parts of an area

The areas are the node's words (scripts/test-tier in the node): basics,
files, groups, recovery, contacts, reach, calls, settings, apps. The start
(setup, an invitation, a message each way) is the smoke, and comes before
the window's parts; DRIVE_ONLY=start runs it alone. video and group_video
are scripts of their own (video.py, group_video.py), each putting the build
in place again, run after the rest. Each part sets up what it needs, prints
`TIME <part> <seconds>`, and the run ends with a table. A part that times
out or stops fails, the window is started again on its data, and the drive
goes on. With neither DRIVE_ONLY nor DRIVE_AREA the run is the release
run, where a part that cannot run here fails, saying why (video and
group_video need gst-launch-1.0); otherwise it is said as a skip.

The simplified specification's parts (interface 4) are in simplified.py:
meant_for, reached_again, not_carried, programs (needs cardinal-calendar
beside CARDINAL_BIN, CARDINAL_OLD_BIN, a 0.1.29 `cardinal`, for a device
on older software, and WIN_CALENDAR, cardinal-calendar.exe built for
Windows, for a program on the VM itself) and standin, which puts the window in front of
a service on this machine through scripts/standin.py and the VM's
relay.ps1, for what the VM's own service cannot be brought to say.

The VM's service listens on WIN_PORT, which the VM's network forwards from
this machine's 127.0.0.1 (make-vm.sh), so a device here that was reached
from the VM reaches it back where it came from, as on one network: a
device added from the window (clipboard) reconnects to it.
"""
import json
import os
import re
import shutil
import signal
import socket
import subprocess
import sys
import tempfile
import threading
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import wire  # noqa: E402

# Parts in scripts of their own that `import drive` (call_groups.py) share this
# run's checks and helpers, not a second copy of them.
sys.modules.setdefault("drive", sys.modules[__name__])

HERE = Path(__file__).resolve().parent.parent
BIN = os.environ.get("CARDINAL_BIN", str(HERE.parent / "node/target/debug/cardinal"))
OUT = Path(os.environ.get("DRIVE_SHOTS", HERE / "shots"))
# The VM's service listens here, and the VM's network forwards this port of
# this machine's 127.0.0.1 to it (make-vm.sh): a service here that the VM
# reached finds it again at 127.0.0.1 and the port it says it listens on.
# Not 7171, which this machine's own service may hold.
WIN_PORT = 17171
# Where the VM's person says an always-on device of theirs is. The services
# here are told it and dial it: the VM's own address (10.0.2.15) is, from this
# machine, an address of its network; this is on loopback, where nothing
# listens.
NOWHERE = f"127.0.0.9:{WIN_PORT}"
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
    """uia.ps1 in the signed-in session: dump, invoke, set, edit, scroll, reveal, focus."""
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


def new_chat(down):
    """New chat clicked, and its menu's item `down` steps below the first
    taken by the keyboard: 0 Invite someone, 1 Use an invitation, 2 New group.
    (A look through UI Automation would close the menu: see names().)"""
    act("invoke", "Chats")
    time.sleep(0.4)
    click_on("Button", "New chat")
    time.sleep(0.8)
    for _ in range(down):
        keys("KEY_DOWN")
        time.sleep(0.2)
    keys("KEY_ENTER")


def use_invitation(code):
    """New chat, Use an invitation: the code pasted, and Connect."""
    new_chat(1)
    until(lambda: says("Paste what they sent you"), "use an invitation", 15)
    act("set", "The invitation they sent you", code)
    act("invoke", "Connect")


def chat(name):
    """A conversation opened from Chats, as a person does: Chats on the rail
    first, since Settings and Files take the list's place; its row scrolled
    into sight first, since after the earlier parts the list is longer than
    the window, and a row out of sight cannot be clicked."""
    act("invoke", "Chats")
    time.sleep(0.4)
    act("reveal", name)
    time.sleep(0.4)
    click_on("ListItem", name)


def settings_part(part, words=None):
    """Settings, then one of its categories; and waits for `words` there."""
    act("invoke", "Settings")
    time.sleep(0.5)
    act("invoke", part)
    if words:
        until(lambda: says(words), f"Settings, {part}", 20)


def close_details():
    """Details closed, so that only the conversation is looked at."""
    if toggled("Details", "Button") == "On":
        act("invoke", "Details")
        time.sleep(0.5)


def details(open_connection=False):
    """Details of the conversation shown, and Connection in it, open."""
    if toggled("Details", "Button") != "On":
        act("invoke", "Details")
    until(lambda: says("Name and picture") or says("In this group"), "Details", 15)
    if open_connection and not says("How your devices reach them"):
        act("invoke", "Connection")
        until(lambda: says("How your devices reach them"), "Details, Connection", 15)


def message_line(name):
    """A message's line as a screen reader hears it: "Sam, 10:42: line 3." gives "line 3"."""
    # The first ": " ends who and when (a clock's own colon has no space after it).
    m = re.match(r"^.*?: (.*?)\.(?: (?:Sent|Read|Waiting for .*)\.)?$", name, re.S)
    return m and m[1]


def box_and_lowest():
    """The box written in, and the lowest of the numbered lines wholly above it."""
    s = screen(boxes=True)
    box = next((b for kind, name, _, b in s if kind == "Edit" and name == "Your message"), None)
    if box is None:
        return None, None
    lines = [(message_line(name), b) for kind, name, _, b in s
             if kind == "DataItem" and re.match(r"line \d+$", message_line(name) or "") and b[1] + b[3] <= box[1]]
    low = max(lines, key=lambda l: l[1][1] + l[1][3], default=(None,))[0]
    return box, low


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
          any(re.match(r"You(, .+?)?: a", n) for _, n, _ in s) and any(message_line(n) == "line 31" for _, n, _ in s))
    shot("windows-6-sent")


def names(sam, them, root):
    """D71: the person's own name, the same on all their devices; a device
    renamed; what this person calls someone, and the name they gave
    themselves; the picture this person sees for them, from a file or from a
    picture in the conversation, and cleared."""
    settings_part("Profile")
    until(lambda: [v for k, n, v in screen() if k == "Edit" and n == "Your name" and v == "Wren"],
          "the person's name", 20)
    check("Settings, Profile shows the name the person gave at setup", True)
    act("set", "Your name", "Wren Tester")
    act("invoke", "Save")
    until(lambda: says("Your name is changed"), "the name saved", 20)
    until(lambda: not says("Your name is changed"), "the note gone", 15)
    check("a note says its piece, then gets out of the way", True)
    act("invoke", "Files")
    time.sleep(1)
    settings_part("Profile")
    until(lambda: [v for k, n, v in screen() if k == "Edit" and n == "Your name" and v == "Wren Tester"],
          "the new name kept", 20)
    check("the person's name is changed, and kept", True)
    act("invoke", "Devices")
    until(lambda: [1 for k, n, v in screen() if k == "Button" and n.startswith("Rename ")], "Settings, Devices", 20)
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

    chat("Sam")
    until(lambda: says("Your message"), "the conversation", 15)
    details()
    until(lambda: says("Name you see"), "Details of Sam", 15)
    check("Details opens beside the conversation, with Name and picture", bool(says("Name and picture")))
    act("set", "Name you see", "Samuel")
    act("invoke", "Rename")
    until(lambda: says("Their name: Sam"), "their own name shown", 20)
    check("renamed, the name they gave themselves is shown under it", True)
    act("invoke", "Use their own name")
    until(lambda: says("This is the name they gave themselves."), "back to their name", 20)
    check("Use their own name goes back to the name they gave themselves", True)

    picture = Path(root) / "face.png"
    subprocess.run(["convert", "-size", "200x200", "gradient:#d03030-#3050d0", str(picture)], check=True, timeout=20)
    subprocess.run(["scp", "-q", "-P", "2222", str(picture), "cardinal@127.0.0.1:C:/Users/cardinal/face.png"],
                   check=True, timeout=60)
    shot("windows-8a-initial")
    initial = pixel(OUT / "windows-8a-initial.png", "Sam")
    sam.ask({"cmd": "say", "who": them, "text": "a picture", "attach": [str(picture)]})
    until(lambda: [1 for k, n, v in screen() if k == "Image" and n == "face.png"], "the picture in the conversation", 40)
    # Its actions from the keyboard: the message has the keyboard, and Shift+F10 opens its menu.
    # A real click on the message, as a person does: the window comes to the front and the message has the keyboard.
    box = next(b for k, n, v, b in screen(boxes=True) if k == "DataItem" and message_line(n) == "a picture")
    click(box[0] + 40, box[1] + box[3] - 24)
    time.sleep(0.5)
    focused = uia("focused")
    # The look is itself a PowerShell task in the session, and its own
    # console window now and then has the keyboard as it looks: that is the
    # probe, not the window, so the message is clicked and asked about again.
    for _ in range(3):
        if len(focused) > 1 and "powershell.exe" in focused[1]:
            print(f"  the probe saw itself ({focused[1]}); again", flush=True)
            click(box[0] + 40, box[1] + box[3] - 24)
            time.sleep(0.5)
            focused = uia("focused")
    check(f"a message takes the keyboard, heard as who, when and what ({focused[1] if len(focused) > 1 else '?'})",
          len(focused) > 1 and focused[1].startswith("DataItem|Sam"))
    # Each look through UI Automation starts a task in the session, which takes the
    # foreground and closes an open menu: the menu is used by the keyboard alone,
    # and judged by what it did. Up from its first item wraps to its last, here
    # Use as their picture.
    click(box[0] + 40, box[1] + box[3] - 24)
    time.sleep(0.5)
    keys("KEY_LEFTSHIFT", "KEY_F10")
    time.sleep(1.2)
    shot("windows-8b-message-menu")
    keys("KEY_UP")
    time.sleep(0.3)
    keys("KEY_ENTER")
    until(lambda: says("Remove picture"), "the picture set", 30)
    check("Shift+F10 opens the message's actions, and the keyboard alone picks Use as their picture", True)
    time.sleep(1)
    shot("windows-8-picture")
    # Where their colour and initial stood, the picture: another colour there.
    face = pixel(OUT / "windows-8-picture.png", "Sam")
    check(f"and it shows where their initial was ({initial} -> {face})",
          face is not None and initial is not None and sum(abs(a - b) for a, b in zip(face, initial)) > 60)
    act("invoke", "Remove picture")
    until(lambda: not says("Remove picture"), "the picture cleared", 20)
    check("Remove picture takes it away", True)
    # The person's name back as setup gave it: the parts after this one
    # (call_groups, call_add) know her as Wren.
    settings_part("Profile")
    until(lambda: [v for k, n, v in screen() if k == "Edit" and n == "Your name" and v == "Wren Tester"],
          "the name as changed", 20)
    act("set", "Your name", "Wren")
    act("invoke", "Save")
    until(lambda: win_ask({"cmd": "me"}).get("name") == "Wren", "the name back", 20)
    check("and the person's name is back as it was", True)


def text_size(sam, them):
    """The conversation's own text size from the keyboard: Ctrl+plus a stop
    larger, with the pill that says so, and Ctrl+0 back; Settings,
    Conversations says the same."""
    sam.cli("say", them, "how big is this")
    chat("Sam")
    until(lambda: says("how big is this"), "the conversation", 20)
    click_on("Edit", "Your message")

    def tall():
        rows = [b for k, n, v, b in screen(boxes=True) if k == "DataItem" and message_line(n) == "how big is this"]
        return rows[-1][3] if rows else 0
    before = until(tall, "the message's row", 10)
    keys("KEY_LEFTCTRL", "KEY_EQUAL")
    until(lambda: says("Text size 115%"), "the text size pill", 10)
    time.sleep(1)
    after = tall()
    shot("windows-text-size-115")
    check(f"Ctrl+plus makes the conversation's text a stop larger, and says so ({before} -> {after})", after > before)
    keys("KEY_LEFTCTRL", "KEY_0")
    until(lambda: says("Text size 100%"), "back to 100%", 10)
    time.sleep(1)
    check(f"Ctrl+0 puts it back ({tall()})", abs(tall() - before) <= 2)
    settings_part("Conversations", "Text size in conversations")
    check("Settings, Conversations has its slider at 100%", bool(says("100%")))
    click_on("ListItem", "Chats")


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
# A ringing toast styles Answer and Decline, and lays them side by side.
BANNER = {"Mark as read": (996, 707), "Open": (1166, 707), "Answer": (997, 707), "Decline": (1166, 707),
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

    click_on("ListItem", "Files")
    time.sleep(1)
    sam.cli("say", them, "Is the map in the car?")
    until(lambda: messages(), "a first notification", 40)
    shot("windows-9-toast")
    chat("Sam")
    until(lambda: not messages(), "it gone", 20)
    click_on("ListItem", "Files")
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
    chat("Sam")
    until(lambda: not messages(), "the notification gone", 20)
    check("opening the conversation takes its notification away", True)

    click_on("ListItem", "Files")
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
    chat("Sam")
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
        chat("Choir")
        until(lambda: says("ute was here"), "Choir open", 60)
        act("invoke", "Details")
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
        chat("Band")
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


def guardians(sam, sam_words, root, them=None):
    """Guardians in Settings, Recovery, from what the service says (D77-D80): the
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
    settings_part("Recovery")
    shown("Ask a few of them, and once they accept")
    check("Settings, Recovery says what guardians are, with Ask and Choose",
          bool(says("Ask someone to be a guardian…")) and bool(says("Choose guardians…")))
    # What Sam calls the window's person, as the start found it: by now Sam
    # has other contacts too (Ute from the groups part, Kit from not_carried).
    me = them or next(c["name"] for c in sam.ask({"cmd": "contacts"})["contacts"] if c["name"].lower() != "ute")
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
    # under Use an invitation, which asks whom it is for. (The VM can reach this
    # machine; QEMU's network lets nothing reach the VM.)
    new = Person(root, "SamNew")
    try:
        new.ask({"cmd": "recover-start"})
        invitation = new.ask({"cmd": "recover-invite", "at": f"10.0.2.2:{inside_port(new)}"})["code"]
        use_invitation(invitation)
        until(lambda: says("Whom is this for?"), "the window asks whom it is for", 60)
        shot("windows-guardians-4-whom")
        act("invoke", "Sam")
        until(lambda: (new.ask({"cmd": "recover"}).get("identity") or "")
              == sam.ask({"cmd": "status"})["identity_id"], "taken up for Sam", 60)
        check("a new device's invitation, taken up in the window, asks whom it is for, and is Sam's", True)
        fp = until(lambda: (lambda v: v.get("asked") and v.get("fingerprint"))(new.ask({"cmd": "recover"})),
                   "the window's device proposes it", 60)
        settings_part("Recovery")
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
        chat("Sam")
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
        use_invitation(invite)
        until(lambda: "connected" in tess.cli("contacts").stdout, "Tess meets them", 60)
        them = tess.ask({"cmd": "contacts"})["contacts"][0]["name"]
        tess.ask({"cmd": "guardians-ask", "who": them})
        settings_part("Recovery")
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
        until(lambda: says("New chat"), "the main window", 30)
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


class Capture:
    """With DRIVE_CAPTURE=<file>, the VM's service's replies to what the
    window reads (`hello`, `conversations`, `groups`, `contacts`, `messages`
    and `contact-status` of each conversation, `group-members` and
    `group-leaving` of each group, `call`, `files` of the top and of each
    folder in it, `status`, `me`, `recovery-sheet`, `conditions`, `clip`,
    `introductions`, `invitations`, `hosting`, `guardians`, `guarding`,
    `space-usage`, `conflicts`, `deleted`, `router`, `bluetooth`,
    `pair-status`), asked every few seconds while the window's
    parts run, kept as they came, each different one once: a line of the
    request's name, its message and the reply, in hex
    (tests/Cardinal.Core.Tests/replies). Asking changes nothing on the VM.
    Each turn is one PowerShell on the VM (capture.ps1), `call` every turn
    and the rest every fourth."""

    def __init__(self):
        self.path = os.environ.get("DRIVE_CAPTURE")
        self.stop = threading.Event()
        self.seen = set()
        self.thread = None
        if self.path:
            if Path(self.path).exists():
                for line in Path(self.path).read_text().splitlines():
                    self.seen.add(tuple(line.split("\t")[1:3]))
            self.thread = threading.Thread(target=self.run, daemon=True)
            self.thread.start()

    def batch(self, reqs):
        """Asks each once, as one page; the replies by name, None where none came or it said no."""
        import base64
        msgs = [wire.encode_request(r) for r in reqs]
        try:
            out = ps(r"powershell -NoProfile -ExecutionPolicy Bypass -File C:\Users\cardinal\capture.ps1 -B64 "
                     + ",".join(base64.b64encode(m).decode() for m in msgs), timeout=60)
        except Exception:
            return [None] * len(reqs)
        lines = [l.strip() for l in out.lstrip("\ufeff").splitlines() if l.strip()]
        said = []
        for r, m, line in zip(reqs, msgs, lines + ["-"] * (len(msgs) - len(lines))):
            if line == "-":
                said.append(None)
                continue
            got = base64.b64decode(line)
            key = (m.hex(), got.hex())
            if key not in self.seen:
                self.seen.add(key)
                with open(self.path, "a") as f:
                    f.write(f"{r['cmd']}\t{key[0]}\t{key[1]}\n")
            try:
                reply = wire.decode_reply(r["cmd"], got)
            except Exception:
                reply = None
            said.append(reply if reply and reply.get("ok") else None)
        return said

    def run(self):
        n = 0
        while not self.stop.wait(4):
            n += 1
            if n % 4 != 1:
                self.batch([{"cmd": "call"}])
                continue
            _, them, groups, _, top, _ = self.batch([{"cmd": "hello"}, {"cmd": "conversations"}, {"cmd": "groups"},
                                                     {"cmd": "contacts"}, {"cmd": "files", "path": ""}, {"cmd": "call"}])
            # And everything else the window reads, that changes nothing asked.
            self.batch([{"cmd": c} for c in ("status", "me", "recovery-sheet", "conditions", "clip", "introductions",
                                             "invitations", "hosting", "guardians", "guarding", "space-usage",
                                             "conflicts", "router", "bluetooth", "pair-status")]
                       + [{"cmd": "deleted", "path": ""}])
            more = [{"cmd": "messages", "who": c["id"]} for c in (them or {}).get("conversations") or []]
            more += [{"cmd": "contact-status", "who": c["id"]} for c in (them or {}).get("conversations") or []]
            more += [{"cmd": "messages", "group": g["group"]} for g in (groups or {}).get("groups") or []]
            more += [{"cmd": c, "group": g["group"]} for g in (groups or {}).get("groups") or []
                     for c in ("group-members", "group-leaving")]
            more += [{"cmd": "files", "path": f["name"]} for f in ((top or {}).get("files") or [])[:12] if f.get("folder")]
            if more:
                inside = self.batch(more)
                # A folder of people's folders: each of theirs too.
                deeper = [{"cmd": "files", "path": f"{q['path']}/{f['name']}"}
                          for q, r in zip(more, inside) if q["cmd"] == "files" and r
                          for f in (r.get("files") or [])[:12] if f.get("folder")]
                if deeper:
                    self.batch(deeper)

    def end(self):
        if self.thread:
            self.stop.set()
            self.thread.join(90)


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
    until(lambda: says("Search chats"), "the window again", 60)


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
    settings_part("Network", "This network")
    if not net.get("known"):
        check("where it cannot tell, Settings says so, and offers nothing to mark",
              bool(says("This computer cannot tell which network it is on, so it never asks a router."))
              and toggled("This is my network") is None)
    check("and nothing asks whether this is the person's network", not says("Is this your network?"))
    status = win_ask({"cmd": "status"})
    settings_part("Conversations", "Text size in conversations")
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

        settings_part("Network")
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
        settings_part("Conversations")
        act("invoke", "Let others see when I've read their messages")
        until(lambda: win_ask({"cmd": "status"}).get("read_markers") is False, "read markers off", 20)
        check("read markers turned off, as the service says",
              toggled("Let others see when I've read their messages") == "Off")
        sam.cli("say", them, "Did you see this one?")
        # Settings takes the list's place: the service says when it is here.
        arrived = lambda t: any(t in ((c.get("last") or {}).get("text") or "")
                                for c in win_ask({"cmd": "conversations"})["conversations"])
        until(lambda: arrived("Did you see this one?"), "the message here", 30)
        chat("Sam")
        until(lambda: win_ask({"cmd": "conversations"})["conversations"][0].get("unread") == 0, "read here", 30)
        time.sleep(4)
        last = lambda: sam.ask({"cmd": "messages", "who": them})["messages"][-1]
        check(f"read here, Sam is not told ({last().get('state')})", last().get("state") != "read")
        settings_part("Conversations")
        until(lambda: toggled("Let others see when I've read their messages") == "Off", "Settings again", 20)
        act("invoke", "Let others see when I've read their messages")
        until(lambda: win_ask({"cmd": "status"}).get("read_markers") is True, "read markers on", 20)
        sam.cli("say", them, "And this one?")
        until(lambda: arrived("And this one?"), "the next message here", 30)
        chat("Sam")
        until(lambda: last().get("text") == "And this one?" and last().get("state") == "read", "read at Sam's", 30)
        check("on again, Sam sees it read", True)

        # How Sam is reached, as the service says it: in Details, Connection, and not under his name.
        details(open_connection=True)
        shot("windows-settings-3b-connection")
        person = win_ask({"cmd": "conversations"})["conversations"][0]
        presence = ("Online", "Last seen", "Not connected", "Connecting")
        check("under his name the header says presence only",
              any(n.startswith(presence) for k, n, v in screen() if k == "Text") and not says("Trusted"))
        header = "Connected nearby, on this network" if person.get("nearby") and person.get("connected") \
            and not person.get("relayed") else None
        check(f"how Sam is reached is said as the service says it (nearby: {person.get('nearby')})",
              bool(says(header)) if header else not says("Connected nearby"))

        # This computer made an always-on device: About Sam says whether he is told where it is.
        made = win_ask({"cmd": "host", "addresses": [NOWHERE]})
        check(f"this computer is made an always-on device ({made.get('error', 'ok')})", made.get("ok"))
        reach = lambda: win_ask({"cmd": "conversations"})["conversations"][0].get("reach") or {}
        details(open_connection=True)
        until(lambda: says("Your always-on devices"), "the always-on part of Details, Connection", 40)
        tell = "Tell Sam where your always-on devices are"
        told = lambda r: "On" if (r.get("shared") or r.get("waiting") or r.get("named")) and not r.get("said_no") else "Off"
        until(lambda: toggled(tell) == told(reach()), "the tick as the service says", 30)
        check(f"Details, Connection says whether he is told where they are ({reach()})", True)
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
        no_always_on()


def no_always_on():
    """The VM's device no always-on device any more, whatever a part made it:
    one left is asked about in every group joined after."""
    if win_ask({"cmd": "recovery-sheet"}).get("hosts"):
        win_ask({"cmd": "host-off"})
        until(lambda: not win_ask({"cmd": "recovery-sheet"}).get("hosts"), "the VM no always-on device", 30)


def hosting(sam, them):
    """Hosting a trusted contact (D87) in the window, judged by the services.
    Sam's service can be reached (`cardinal host`) and offers to host the
    window's person; the window shows the offer with what his devices see,
    and Accept there makes it stand. About Sam says he hosts them, and End,
    asked first, ends it for both. Each device hosting them is shown with
    what it gives: Sam's, reachable from outside, a mailbox, introductions
    and relay. Then, the VM's own device made an always-on device for it
    (reachable from outside or only through its own sessions, as its service
    says), Host Sam… shows it with how it is reached, what it gives and sees,
    and offers him its device with a quota typed in, which his service hears,
    and the window says what Sam is told it sees. How Sam is reached now
    (D86) is said plainly on his page."""
    sam.ask({"cmd": "conditions", "plugged_in": True, "metered": False})
    # Told to the VM and to nobody else, and dialled by it alone if it is at
    # all: a loopback address there too. They are connected already.
    sam.cli("host", "--address", f"127.0.0.9:{sam.port}")
    until(lambda: sam.ask({"cmd": "hosting"}).get("devices"), "Sam's device can host", 30)
    sams = sam.ask({"cmd": "hosting"})["devices"]
    check("Sam's device can be reached from outside, with a mailbox, introductions and relay",
          [(d.get("outside"), d.get("services")) for d in sams] == [(True, ["mailbox", "rendezvous", "relay"])])
    standing = lambda p: [h for h in (p.get("hosting") or []) if not h.get("ended")]
    # The offer comes while the conversation with Sam is open: a card there, where it came.
    chat("Sam")
    close_details()
    until(lambda: says("Your message"), "the conversation with Sam", 20)
    hosting_toasts = lambda: [x for x in toasts() if x[0] == "hosting"]
    offered = sam.ask({"cmd": "host-offer", "who": them})
    check(f"Sam's service offers to host the window's person ({offered.get('devices')})", offered.get("ok"))
    until(lambda: standing(win_ask({"cmd": "hosting"})), "the offer at the VM's service", 60)
    sees = standing(win_ask({"cmd": "hosting"}))[0]["sees"]
    card = "Sam offers to keep your messages while you're offline."
    accept, decline, more = ("Accept Sam's offer to keep your messages", "Decline Sam's offer to keep your messages",
                             "More info about Sam keeping messages")
    shown(card, 40)
    check("the conversation shows Sam's offer as a live card",
          all(says(n) for n in (accept, decline, more)))
    check("with Accept, Decline and More info on it", True)
    told = until(lambda: [x for x in hosting_toasts() if any("Sam offers to keep your messages" in l for l in x[2])],
                 "the offer's notification", 40)
    check(f"and a notification says so ({told[0][2]})", True)
    # Only the card and the notification: nothing in the list pane, no banner, nothing of what his devices see.
    check("no copy of the offer above the list or in a banner, and what his devices see only in More info",
          not says("Sam offers to host you") and not says(sees)
          and len([1 for k, n, v in screen() if k == "Button" and n == accept]) == 1)
    shot("windows-hosting-1-card")
    act("invoke", more)
    until(lambda: says("Sam keeping your messages"), "More info's window", 15)
    act("invoke", "What Sam can see")
    check("More info shows what his devices see, in the service's words, behind an expander",
          bool(until(lambda: says(sees), "what he sees", 10)))
    check("and no answers of its own: only Close",
          bool(says("Close")) and not [1 for k, n, v in screen() if k == "Button" and n in ("Accept", "Decline")])
    act("invoke", "Technical details")
    check("and his device, reachable from outside, giving a mailbox, introductions and relay, under Technical details",
          bool(until(lambda: says(": reachable from outside; gives a mailbox, introductions and relay."), "the device", 10)))
    shot("windows-hosting-2-more-info")
    act("invoke", "Close")
    until(lambda: not says("Sam keeping your messages"), "More info closed", 15)
    act("invoke", accept)
    until(lambda: [h.get("accepted") for h in standing(sam.ask({"cmd": "hosting"}))] == [True],
          "accepted at Sam's", 60)
    check("Accept on the card: Sam keeps their messages", True)
    line = shown("Sam keeps your messages", 30)
    check("accepted, the card is a quiet line with its time, with no Accept or Decline left",
          not says(accept) and not says(decline)
          and any(re.match(r"Sam keeps your messages, \S", n) for k, n, v in screen() if k == "DataItem"))
    check("and More info still there, on the line", bool(says(more)))
    shot("windows-hosting-3-accepted")
    details(open_connection=True)
    shown("Sam keeps your messages while you're offline.", 30)
    check("Details says Sam keeps their messages", True)
    check("with his device, reachable from outside, giving a mailbox, introductions and relay",
          bool(says(": reachable from outside; gives a mailbox, introductions and relay.")))
    reach = ("Reachable now", "Looking for them now", "Last seen", "Not reachable now", "Not reached yet")
    check("and says plainly whether he can be reached now",
          any(any(n.startswith(r) for r in reach) for _, n, _ in screen()))
    shot("windows-hosting-2-about")
    press("End hosting with Sam")
    until(lambda: says("Stop Sam keeping your messages?"), "End asks first", 15)
    act("invoke", "End hosting")
    until(lambda: not standing(sam.ask({"cmd": "hosting"})) and not standing(win_ask({"cmd": "hosting"})),
          "ended at both", 60)
    check("End hosting, asked first, ends it for both", True)
    shown("You ended Sam's keeping your messages", 30)
    check("and the card's line says who ended it, with its time",
          any(re.match(r"You ended Sam's keeping your messages, \S", n) for k, n, v in screen() if k == "DataItem"))

    # The window's own device made one that can host, for the rest of this part.
    win_ask({"cmd": "host", "addresses": [NOWHERE]})
    until(lambda: win_ask({"cmd": "hosting"}).get("devices"), "the VM's device can host", 30)
    mine = win_ask({"cmd": "hosting"})
    here = mine["devices"][0]
    press("Offer to keep Sam's messages")
    until(lambda: says("Which of your always-on devices keep Sam's messages:"), "the offer dialog", 15)
    check("Offer to keep Sam's messages… names this device as one that can",
          bool(says(here["name"])) and bool(says("Sam's trusted contacts will learn where these devices are.")))
    about = ("Reachable from outside. Gives a mailbox, introductions and relay." if here.get("outside")
             else "Only through its own sessions. Gives introductions and relay.")
    check(f"with how it is reached and what it gives ({about})", bool(says(about)))
    check("and what it sees, in the service's words", bool(says(here["sees"])))
    act("set", "Waiting messages, at most", "120")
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
    shown("You offered to keep Sam's messages", 30)
    check("and Details says it is offered", True)
    # Every device that can host is offered at first, not this one alone.
    mail = any("mailbox" in (d.get("services") or []) for d in mine["devices"])
    offered_line = "You offered to keep Sam's messages" if mail else "You offered to pass Sam's messages on"
    shown(offered_line, 30)
    check(f"and a card in the conversation says so ({offered_line})", True)
    sam.ask({"cmd": "host-end", "who": them})
    until(lambda: not standing(win_ask({"cmd": "hosting"})), "declined at the VM", 60)
    shown("Sam declined", 30)
    check("Sam's no: the card reads Sam declined", True)
    # Offered again, and declined on the card.
    sam.ask({"cmd": "host-offer", "who": them})
    until(lambda: [h for h in standing(win_ask({"cmd": "hosting"})) if not h.get("mine")], "the second offer", 60)
    close_details()
    shown(decline, 40)
    check("offered again: only the newest card is live, the older ones are lines with their times",
          len([1 for k, n, v in screen() if k == "Button" and n == accept]) == 1
          and any(n.startswith("You ended Sam's keeping your messages, ") for k, n, v in screen() if k == "DataItem"))
    shot("windows-hosting-4b-newest-live")
    act("invoke", decline)
    until(lambda: not [h for h in standing(sam.ask({"cmd": "hosting"})) if h.get("mine")], "declined at Sam's", 60)
    shown("You declined Sam's offer", 30)
    check("Decline on the card ends the offer, and the card is a line that says so, with no live card left",
          not says(accept) and any(n.startswith("You declined Sam's offer, ") for k, n, v in screen() if k == "DataItem"))
    time.sleep(4)
    shot("windows-hosting-5-declined")


def hosted(c):
    try:
        hosting(c["sam"], c["them"])
    finally:
        no_always_on()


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


def drag(start, end, steps=12):
    """A drag as a hand makes it, through the VM's tablet: press, move a
    little at a time, let go."""
    def event(*events):
        cmd = {"execute": "input-send-event", "arguments": {"events": list(events)}}
        subprocess.run(["virsh", "-c", "qemu:///session", "qemu-monitor-command", DOMAIN, json.dumps(cmd)],
                       capture_output=True, timeout=10, check=True)
    move(*start)
    event({"type": "btn", "data": {"down": True, "button": "left"}})
    time.sleep(0.3)
    for i in range(1, steps + 1):
        move(start[0] + (end[0] - start[0]) * i // steps, start[1] + (end[1] - start[1]) * i // steps)
    time.sleep(0.5)
    event({"type": "btn", "data": {"down": False, "button": "left"}})
    time.sleep(0.8)


def dropped_in(sam):
    """Files from outside, as Explorer drags them (drag_source.ps1 stands in
    for it): dropped on the folder shown, a picture is added as Add files
    adds it, copied and not taken from where it was, and drawn small; a
    folder dropped with it is said and left out."""
    ps(r"Remove-Item -Recurse -Force C:\Users\cardinal\outside -ErrorAction SilentlyContinue; "
       r"New-Item -ItemType Directory C:\Users\cardinal\outside\Album | Out-Null; "
       r"Add-Type -AssemblyName System.Drawing; "
       r"$b = New-Object System.Drawing.Bitmap 300, 200; $g = [System.Drawing.Graphics]::FromImage($b); "
       r"$g.Clear([System.Drawing.Color]::SeaGreen); $g.FillEllipse([System.Drawing.Brushes]::Orange, 90, 40, 120, 120); "
       r"$b.Save('C:\Users\cardinal\outside\beach.png', [System.Drawing.Imaging.ImageFormat]::Png); "
       r"Remove-Item C:\Users\cardinal\dropped.txt -ErrorAction SilentlyContinue")
    listed = lambda: [f["name"] for f in win_ask({"cmd": "files", "path": ""}).get("files", [])]
    ps(r"""powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 """
       r"""C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe """
       r"""-Arguments '-STA -ExecutionPolicy Bypass -WindowStyle Hidden -File C:\Users\cardinal\drag_source.ps1 """
       r"""C:\Users\cardinal\dropped.txt C:\Users\cardinal\outside\beach.png C:\Users\cardinal\outside\Album'""")
    try:
        time.sleep(4)
        box = next(b for k, n, _, b in screen(boxes=True) if k == "List" and n == "Files")
        drag((110, 65), (box[0] + box[2] // 2, box[1] + box[3] - 40))
        took = until(lambda: ps(r"Get-Content C:\Users\cardinal\dropped.txt -ErrorAction SilentlyContinue").strip(),
                     "the drag ended", 15)
        until(lambda: "beach.png" in listed(), "beach.png dropped in", 30)
        check(f"a picture dropped from outside is added to the folder shown ({took})", took == "Copy")
        check("and copied: it is still where it came from",
              "True" in ps(r"Test-Path C:\Users\cardinal\outside\beach.png"))
        check("a folder dropped with it is left out, and said",
              "Album" not in listed() and bool(says("Album is a folder")))
        until(lambda: says("Small picture of beach.png"), "the picture drawn small", 30)
        shot("windows-files-dropped")
        check("the picture dropped is drawn small in its row", True)
    finally:
        ps("Get-CimInstance Win32_Process -Filter \"Name='powershell.exe'\" | "
           "Where-Object { $_.CommandLine -like '*drag_source.ps1*' } | "
           "ForEach-Object { Stop-Process -Id $_.ProcessId -Force }")


def files(sam):
    """The one folder: People holds Sam's folder, and Groups a folder for
    each group (D88), each saying whom it is shared with. First, files
    dropped from outside."""
    def into(name):
        click_on("ListItem", name)
        time.sleep(0.4)
        keys("KEY_ENTER")

    act("invoke", "Files")
    until(lambda: says("People, folder of people"), "People in Files", 30)
    dropped_in(sam)
    into("People")
    until(lambda: says("A folder for each person you know, shared with them"), "the heading of People", 20)
    check("People says it holds a folder for each person", True)
    into("Sam")
    until(lambda: says("Shared with Sam: you both see what is here"), "the heading of Sam's folder", 20)
    check("a person's folder is shared with them", True)
    win_ask({"cmd": "group-create", "name": "Family", "people": ["Sam"]})
    act("invoke", "Up one folder")
    time.sleep(0.5)
    act("invoke", "Up one folder")
    until(lambda: says("Groups, folder of people"), "Groups in Files", 30)
    into("Groups")
    until(lambda: says("A folder for each group you're in"), "the heading of Groups", 20)
    check("Groups says it holds a folder for each group", True)
    until(lambda: says("Family, group's folder"), "Family's folder in Groups", 20)
    check("a group's folder is heard as one", True)
    into("Family")
    until(lambda: says("Shared with everyone in Family"), "the heading of Family's folder", 20)
    shot("windows-files-group")
    check("a group's folder is shared with everyone in it", True)


def file_history(sam):
    """Versions… and Recently deleted, as the GTK window has them, judged by
    the services: Versions of a file of the window's own says on which
    device each was written, never an id, opens an earlier one without
    bringing it back, and restores it; in the folder shared with Sam, a
    version Sam wrote says "By Sam", and its Restore reaches him. A file
    deleted is in Recently deleted, in the folder's More menu, saying when
    and by whom, and its Restore brings it back; two deleted of one name
    beside a third each come back, the first beside the other as "a (2).txt",
    which the note says."""
    home = r"C:\Users\cardinal"

    def vm_file(name, words):
        ps(f"Set-Content -NoNewline -Encoding ascii -Path '{home}\\{name}' -Value '{words}'")
        return f"{home}\\{name}"

    def saved(path, version=None):
        req = {"cmd": "save", "path": path, "to": f"{home}\\saved.txt"}
        if version:
            req["version"] = version
        try:
            win_ask(req)
        except Exception:  # noqa: BLE001 - not there (yet)
            return None
        return ps(f"Get-Content -Raw '{home}\\saved.txt'; Remove-Item '{home}\\saved.txt'").lstrip("\ufeff").strip()

    def sam_saved(path):
        to = sam.home / "saved.txt"
        try:
            sam.ask({"cmd": "save", "path": path, "to": str(to)})
            return to.read_text().strip()
        except (OSError, RuntimeError):
            return None
        finally:
            to.unlink(missing_ok=True)

    def names(path=""):
        return [f["name"] for f in win_ask({"cmd": "files", "path": path}).get("files", [])]

    def menu(opener, down):
        """A menu opened by a real click, and its item `down` steps below the
        first taken by the keyboard: a look through UI Automation would close
        it (see new_chat)."""
        until(lambda: says(opener), opener, 20)
        click_on("Button", opener)
        time.sleep(0.8)
        for _ in range(down):
            keys("KEY_DOWN")
            time.sleep(0.2)
        keys("KEY_ENTER")

    # Where Versions… is in a file's menu: after Open, Save as… and Share
    # with…, and in a shared folder Save to my files as well.
    versions_at = {False: 3, True: 4}

    def top():
        """Files, at the top of the one folder: Files on the rail again
        leaves a folder as it is, so up from wherever it is."""
        act("invoke", "Files")
        time.sleep(0.5)
        for _ in range(4):
            if not [1 for k, n, v in screen() if k == "Button" and n == "Up one folder"]:
                break
            act("invoke", "Up one folder")
            time.sleep(0.5)

    def into(name):
        click_on("ListItem", name)
        time.sleep(0.4)
        keys("KEY_ENTER")

    def opened_version(name):
        """The earlier version opened, as Windows was given it: the file's own
        name, in a folder of its own under the window's open files."""
        out = ps(f"Get-ChildItem -Recurse -Filter '{name}' (Join-Path $env:TEMP 'Cardinal\\open') -ErrorAction SilentlyContinue | "
                 "Where-Object { $_.Directory.Name -like 'version-*' } | Sort-Object LastWriteTime | "
                 "Select-Object -Last 1 | ForEach-Object { $_.FullName; Get-Content -Raw $_.FullName }")
        lines = [l for l in out.lstrip("\ufeff").splitlines() if l.strip()]
        return lines if len(lines) >= 2 else None

    def versions(file, title, by, earlier, shared=False):
        """Versions of `file`: each says who wrote it, by name, never an
        id; the earlier opens as it was, without bringing it back."""
        menu(f"What to do with {file}", versions_at[shared])
        until(lambda: [1 for k, n, v in screen() if k == "Button" and n.startswith("Restore the version of")],
              f"{title} lists the earlier one", 20)
        lines = [n for k, n, v in screen() if k == "Text"]
        check(f"{title} says who wrote each, by name, never an id ({[l for l in lines if l.startswith(by)]})",
              any(l.startswith(by) for l in lines)
              and not any(re.search(r"\b[0-9a-f]{8,}\b", l) for l in lines))
        before = opened_version(file)
        opener = next(n for k, n, v in screen() if k == "Button" and n.startswith("Open the version of"))
        act("invoke", opener)
        got = until(lambda: (o := opened_version(file)) and o != before and o, "the earlier version opened", 20)
        ps("Get-Process notepad -ErrorAction SilentlyContinue | Stop-Process -Force")
        check(f"an earlier version opens under its own name, as it was ({got[0]})",
              got[0].endswith("\\" + file) and "\\version-" in got[0] and got[1].strip() == earlier)

    # Nothing opened by an earlier run: an earlier version is judged by its file appearing.
    ps("Remove-Item -Recurse -Force (Join-Path $env:TEMP 'Cardinal\\open') -ErrorAction SilentlyContinue")
    # Ana's own files: a plan, then a second version of it.
    win_ask({"cmd": "put", "from": vm_file("plan.txt", "the plan"), "to": ""})
    win_ask({"cmd": "write", "from": vm_file("plan.txt", "a changed plan"), "path": "plan.txt"})
    top()
    until(lambda: says("plan.txt"), "plan.txt in Files", 30)
    versions("plan.txt", "Versions of plan.txt", "From ", "the plan")
    check("and opening it brings nothing back", saved("plan.txt") == "a changed plan")
    shot("windows-fh-1-versions")
    restore = next(n for k, n, v in screen() if k == "Button" and n.startswith("Restore the version of"))
    act("invoke", restore)
    until(lambda: saved("plan.txt") == "the plan", "the earlier version restored", 20)
    until(lambda: [1 for k, n, v in screen() if n == "Restored"], "said in the dialog", 10)
    count = len(win_ask({"cmd": "history", "path": "plan.txt"})["versions"])
    check(f"Restore brings it back, keeping the one there now among them ({count} versions)", count == 3)
    act("invoke", "Close")
    time.sleep(0.5)

    # In the folder shared with Sam, Sam writes a second version.
    folder = "People/" + next(n for n in names("People"))
    theirs = "People/" + sam.ask({"cmd": "files", "path": "People"})["files"][0]["name"]
    win_ask({"cmd": "put", "from": vm_file("list.txt", "eggs"), "to": folder})
    until(lambda: sam_saved(f"{theirs}/list.txt") == "eggs", "Sam has the list", 60)
    (sam.home / "list.txt").write_text("eggs, milk")
    sam.ask({"cmd": "write", "from": str(sam.home / "list.txt"), "path": f"{theirs}/list.txt"})
    until(lambda: saved(f"{folder}/list.txt") == "eggs, milk", "Sam's version arrives", 60)
    top()
    into("People")
    until(lambda: says(folder.split("/")[1]), "Sam's folder in People", 20)
    into(folder.split("/")[1])
    until(lambda: says("list.txt"), "the list in Sam's folder", 20)
    versions("list.txt", "Versions of list.txt", "By " + folder.split("/")[1], "eggs", shared=True)
    shot("windows-fh-2-shared-versions")
    restore = next(n for k, n, v in screen() if k == "Button" and n.startswith("Restore the version of"))
    act("invoke", restore)
    until(lambda: sam_saved(f"{theirs}/list.txt") == "eggs", "restored for Sam too", 60)
    check("Restore in a shared folder brings it back for both", True)
    act("invoke", "Close")
    time.sleep(0.5)

    # Deleted at the top of the files, then brought back.
    top()
    until(lambda: says("plan.txt"), "back at the top", 20)
    menu("What to do with plan.txt", 5)
    until(lambda: says("Delete plan.txt?"), "asked first", 20)
    # Windows' own message box, which has Cancel first: OK by its keyboard.
    time.sleep(0.5)
    keys("KEY_LEFTSHIFT", "KEY_TAB")
    time.sleep(0.3)
    keys("KEY_SPACE")
    until(lambda: "plan.txt" not in names(), "deleted", 20)
    menu("More for this folder", 2)
    until(lambda: [1 for k, n, v in screen() if k == "Button" and n == "Restore plan.txt"], "Recently deleted lists it", 20)
    shot("windows-fh-3-deleted")
    lines = [n for k, n, v in screen() if k == "Text"]
    check(f"Recently deleted names it, when and by whom ({[l for l in lines if l.startswith('Deleted ')][:1]})",
          "What was deleted from your files" in lines and any(l.startswith("Deleted ") and "by you" in l for l in lines))
    act("invoke", "Restore plan.txt")
    until(lambda: "plan.txt" in names(), "undeleted", 20)
    check("its Restore brings it back, as it was", saved("plan.txt") == "the plan")
    until(lambda: [1 for k, n, v in screen() if n == "Restored plan.txt"], "the note", 10)
    check("and says so", True)
    act("invoke", "Close")
    time.sleep(0.5)

    # Two deleted of one name, beside a third.
    def put_a(words):
        win_ask({"cmd": "put", "from": vm_file("a.txt", words), "to": ""})
    put_a("first")
    win_ask({"cmd": "move", "from": "a.txt", "to": "keep.txt"})
    for words in ["second", "third"]:
        put_a(words)
        win_ask({"cmd": "remove", "path": "a.txt"})
    win_ask({"cmd": "move", "from": "keep.txt", "to": "a.txt"})
    gone = [g["name"] for g in win_ask({"cmd": "deleted", "path": ""})["files"]]
    check(f"two of one name are deleted ({gone})", gone.count("a.txt") == 2)
    menu("More for this folder", 2)
    restores = lambda: [1 for k, n, v in screen() if k == "Button" and n == "Restore a.txt"]
    until(lambda: len(restores()) == 2, "both listed", 20)
    shot("windows-fh-4-two-deleted")
    check("Recently deleted lists both", True)
    a_names = lambda: [n for n in names() if n.startswith("a") and n.endswith(".txt")]
    act("invoke", "Restore a.txt")
    until(lambda: len(a_names()) == 2, "one of the two back", 20)
    back = [n for n in a_names() if n != "a.txt"]
    check(f"the most recent comes back beside the other ({a_names()})",
          back == ["a (2).txt"] and saved(back[0]) == "third")
    until(lambda: [1 for k, n, v in screen() if n == "Restored as a (2).txt"], "the note", 10)
    shot("windows-fh-5-restored-as")
    check("and the note says where it shows: Restored as a (2).txt", True)
    until(lambda: len(restores()) == 1, "one left", 20)
    act("invoke", "Restore a.txt")
    until(lambda: len(a_names()) == 3, "the other back", 20)
    check("the other comes back too, with no id asked for",
          sorted(saved(n) for n in a_names()) == ["first", "second", "third"])
    act("invoke", "Close")
    time.sleep(0.5)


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
        settings_part("Devices")
        until(lambda: says("The code shown on the new device"), "Settings, Devices", 15)
        act("set", "The code shown on the new device", code)
        act("invoke", "Advanced")
        until(lambda: says("Where the new device is"), "where it is, under Advanced", 10)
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
        win = lambda: next((d for d in laptop.ask({"cmd": "status"}).get("devices", []) if not d.get("this")), {})
        until(lambda: win().get("online"), "the laptop and the window's computer connected", 60)
        # Either may have dialled the other just now. Started again on
        # another port, the laptop can be connected only by dialling the
        # window's computer itself: where it said it listens, at the address
        # it came from (127.0.0.1), which the VM's network forwards (WIN_PORT).
        laptop.restart_elsewhere()
        until(lambda: win().get("online"), "the laptop connected again", 60)
        log = (laptop.home / "log").read_text(errors="replace")
        check(f"started again elsewhere, the laptop reaches the window's computer itself, at 127.0.0.1:{WIN_PORT}",
              f"127.0.0.1:{WIN_PORT}), outgoing" in log.split("stopped")[-1])

        uia("toasts-clear")
        laptop.cli("clip", "copy", "the result: 42\nand more")
        copied = lambda: [x for x in toasts() if x[0] == "clip"]
        up = until(copied, "the copy told of", 30)
        check(f"a copy on another device is told of ({up[0][2]})",
              up[0][2][0].startswith("Copied on") and plain(up[0][2][1]).rstrip(".?") == "the result: 42")
        click(*BANNER["Copy here"])
        held = lambda: (uia("getclip") + ["", ""])[1]
        until(lambda: held() == "the result: 42\\nand more", "on this computer's clipboard", 20)
        check("Copy here puts it on this computer's clipboard", True)

        uia("setclip", "from Windows")
        act("invoke", "Chats")
        until(lambda: says("Search chats"), "the window, on Chats", 20)
        click_on("Edit", "Search chats")
        time.sleep(0.5)
        keys("KEY_LEFTCTRL", "KEY_LEFTSHIFT", "KEY_C")
        until(lambda: says("Copied to your other device."), "the window says it copied it", 20)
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


# Every service started for a person, so that the drive's end stops what a
# part that stopped half-way left running.
LIVE = []


class Person:
    """A service on this machine, which the VM reaches at 10.0.2.2."""

    def __init__(self, root, name, env=None, bin=None):
        LIVE.append(self)
        self.name = name
        # The service's program: this build's, or another's (CARDINAL_OLD_BIN).
        self.bin = bin or BIN
        # A home of its own, where another part already made one by that name
        # (clipboard's laptop and programs' both are "Laptop").
        self.home, n = Path(root) / name.lower(), 2
        while self.home.exists():
            self.home, n = Path(root) / f"{name.lower()}-{n}", n + 1
        self.home.mkdir()
        self.port = free_port()
        env = {**os.environ, "CARDINAL_HOME": str(self.home),
               "CARDINAL_SOCKET": str(self.home / "control.sock"),
               # Nothing is asked of a real router, nor said on this machine's
               # networks (a service up to 0.1.28 advertises a pairing code by
               # multicast DNS even with --no-discovery), nor are releases
               # looked for on the internet: what is asked goes to loopback,
               # where nothing answers.
               "CARDINAL_TEST_ROUTER_MAC": "none", "CARDINAL_TEST_GATEWAY": "127.0.0.1:9",
               "CARDINAL_TEST_MDNS_INTERFACE": "127.0.0.1", "ALL_PROXY": "http://127.0.0.1:9",
               **(env or {})}
        self.env = env
        self.begin("wb")

    def begin(self, mode):
        self.proc = subprocess.Popen(
            [self.bin, "daemon", "--no-mount", "--no-discovery", "--name", self.name.lower(),
             "--listen", f"127.0.0.1:{self.port}"],
            env=self.env, stdout=open(self.home / "log", mode), stderr=subprocess.STDOUT)
        until(lambda: self.cli("status", check=False).returncode == 0, f"{self.name}'s service", 20)

    def restart_elsewhere(self):
        """Stopped and started again on its data, listening on another port:
        where the VM knew it is gone, so only this service's own dialling
        can connect it to the VM again."""
        self.stop()
        self.port = free_port()
        self.begin("ab")

    def cli(self, *args, check=True):
        r = subprocess.run([self.bin, *args], env=self.env, capture_output=True, text=True, timeout=60)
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
    # Where the service listens: the port the VM's network forwards (WIN_PORT).
    # No local discovery: QEMU's network may send the VM's multicast out on
    # this machine's own. No looking for releases either.
    ps(r"New-Item -Force -ItemType Directory (Join-Path $env:APPDATA cardinal) | Out-Null; "
       r"[IO.File]::WriteAllLines((Join-Path $env:APPDATA 'cardinal\config.toml'), "
       f"[string[]]('[daemon]', 'listen = ''0.0.0.0:{WIN_PORT}''', 'discovery = false', "
       r"'[update]', 'auto_check = false'))")
    uia("toasts-clear")
    # The drive asks the VM's service, and looks at the window, through these, whatever copies were there.
    for script in ("ask.ps1", "uia.ps1", "drag_source.ps1", "capture.ps1"):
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
    settings_part("Storage", "Space used on this device")
    # Each chat by its name; the service's own spaces (the account, files) only under Technical details.
    chats = {c.get("name") for c in win_ask({"cmd": "conversations"}).get("conversations", [])}
    inner = [u for u in usage if u.get("name") not in chats]
    check(f"Storage says no space by the service's own word ({[u.get('name') for u in inner]})",
          not [1 for k, n, v in screen() if n in ("account", "files")])
    if inner:
        act("invoke", "Technical details")
    shot("windows-history-0")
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
    # One chat's own period, in place of the device's (`keep-old` `space`, node a935a2c).
    one = next((u for u in usage if u.get("name") in chats), None)
    check(f"a chat is in Storage by its name ({one and one.get('name')})", one is not None)
    one_name = one.get("name")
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
    act("invoke", "Keep history for everything")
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
    name = one_name
    act("invoke", f"Empty the history of {name} now")
    until(lambda: says(f"Empty the history of {name} on this device now?"), "one space asked", 20)
    act("invoke", "Yes, empty it")
    until(lambda: [n for k, n, v in screen() if f"from {name} on this device." in n or
                   n == f"Nothing to drop from {name} on this device."], "one space emptied", 60)
    check(f"one space's history emptied alone ({name})", True)


def d89(sam, root):
    """D89, with the window's person as the owner of a Test Group with Sam
    and Lea, their contacts and not each other's, who name no always-on
    device there, so what either writes reaches the other through the
    window. About the group says in words how each member is reached. Leave
    group… asks who looks after it, and needs someone chosen; then says the
    window has been passing messages between them, with Leave anyway; Lea is
    its admin after. Groups you left, under Chats, has Rejoin, which brings
    the window back. Then Lea leaves a Grove she owns, with the window and
    Ivy, whom the window does not know: the conversation says quietly, above
    the entry, that it can't reach Ivy, and About the group says so of Ivy."""
    lea = Person(root, "Lea")
    ivy = Person(root, "Ivy")
    try:
        lea.cli("init", "--yes", "--name", "Lea")
        win_ask({"cmd": "accept", "code": lea.cli("invite", "--address", f"10.0.2.2:{lea.port}", "--name", "Lea")
                 .stdout.strip()})
        until(lambda: any(c["connected"] for c in lea.ask({"cmd": "contacts"})["contacts"]), "Lea meets the window", 60)
        names = {c["name"].lower(): c["name"] for c in win_ask({"cmd": "contacts"})["contacts"]}
        sam_here = next(v for k, v in names.items() if k.startswith("sam"))
        g = win_ask({"cmd": "group-create", "name": "Test Group", "people": [sam_here, names["lea"]]})["group"]
        for p in (sam, lea):
            until(lambda: any(o["group"] == g for o in p.ask({"cmd": "groups"})["offers"]), f"{p.name} offered Test Group", 60)
            p.ask({"cmd": "group-join", "group": g, "reach": False})
        texts = lambda p: [m.get("text") for m in p.ask({"cmd": "messages", "group": g}).get("messages", [])]
        sam.ask({"cmd": "say", "group": g, "text": "hi lea"})
        until(lambda: "hi lea" in texts(lea), "sam's message reaches lea through the window", 90)
        lea.ask({"cmd": "say", "group": g, "text": "hi sam"})
        until(lambda: "hi sam" in texts(sam), "and lea's reaches sam", 90)
        check("Sam and Lea, not each other's contacts, talk in Test Group through the window", True)

        chat("Test Group")
        until(lambda: says("hi sam"), "Test Group open", 60)
        details()
        until(lambda: len([1 for k, n, v in screen() if n == "Reached directly"]) == 2, "how each member is reached", 30)
        check("About the group says in words how each member is reached", True)
        shot("windows-d89-1-reached")

        press("Leave group")
        until(lambda: says("Who looks after Test Group?"), "who looks after it", 20)
        check("an owner leaving is asked who looks after the group first", True)
        shot("windows-d89-2-who-looks-after")
        try:
            act("invoke", "Continue")
            held = False
        except RuntimeError:
            held = True
        warned = lambda: [n for k, n, v in screen() if n.startswith("Your devices have been passing messages between")]
        check("and cannot go on before choosing someone", held and not warned())
        act("invoke", names["lea"])
        act("invoke", "Continue")
        said = until(warned, "the warning of whom the window passed messages between", 20)[0]
        check(f"then is warned, naming the two, that they may not reach each other ({said[:70]}...)",
              said in [f"Your devices have been passing messages between {a} and {b}, and neither has shared an always-on "
                       "device with Test Group. They may not reach each other once you leave."
                       for a, b in ((sam_here, names["lea"]), (names["lea"], sam_here))])
        check("with Leave anyway", bool([1 for k, n, v in screen() if k == "Button" and n == "Leave anyway"]))
        shot("windows-d89-3-warning")
        act("invoke", "Leave anyway")
        rejoin = lambda: win_ask({"cmd": "groups"}).get("rejoin", [])
        until(lambda: any(r["group"] == g for r in rejoin()), "the window has left", 30)
        role = lambda: next((m["role"] for m in lea.ask({"cmd": "group-members", "group": g})["members"] if m.get("you")), "")
        until(lambda: role() == "admin", "lea is its admin", 60)
        check("Leave anyway leaves, and the one chosen looks after it", True)

        act("invoke", "Chats")
        shown("Groups you left", 30)
        check("Groups you left lists Test Group, with Rejoin",
              bool([1 for k, n, v in screen() if k == "Button" and n == "Rejoin Test Group"]))
        shot("windows-d89-4-groups-you-left")
        press("Rejoin Test Group")
        until(lambda: not any(r["group"] == g for r in rejoin()), "the window back in it", 40)
        owner_back = lambda: not next((m for m in sam.ask({"cmd": "group-members", "group": g})["members"]
                                       if m["role"] == "owner"), {"left": True}).get("left")
        until(owner_back, "sam sees the window back", 60)
        until(lambda: not says("Groups you left"), "Groups you left gone", 20)
        check("Rejoin brings the window back, its owner still", True)

        ivy.cli("init", "--yes", "--name", "Ivy")
        code = lea.ask({"cmd": "invite", "address": f"127.0.0.1:{lea.port}", "name": "Lea"})["code"]
        ivy.cli("accept", code, "--name", "Lea")
        until(lambda: any(c["name"] == "Ivy" and c.get("connected") for c in lea.ask({"cmd": "contacts"})["contacts"]),
              "lea knows ivy", 60)
        window = next(c["name"] for c in lea.ask({"cmd": "contacts"})["contacts"] if c["name"] != "Ivy")
        grove = lea.ask({"cmd": "group-create", "name": "Grove", "people": [window, "Ivy"]})["group"]
        until(lambda: any(o["group"] == grove for o in win_ask({"cmd": "groups"}).get("offers", [])), "the window offered Grove", 60)
        win_ask({"cmd": "group-join", "group": grove, "reach": False})
        until(lambda: any(o["group"] == grove for o in ivy.ask({"cmd": "groups"})["offers"]), "ivy offered Grove", 60)
        ivy.ask({"cmd": "group-join", "group": grove, "reach": False})
        until(lambda: len([m for m in lea.ask({"cmd": "group-members", "group": grove})["members"]]) == 3, "three in Grove", 60)
        left = lea.ask({"cmd": "group-leave", "group": grove, "admins": [window], "anyway": True})
        if left.get("ok") is False:
            raise RuntimeError(f"lea to leave Grove: {left}")
        reach = lambda: next((m.get("reach") for m in win_ask({"cmd": "group-members", "group": grove}).get("members", [])
                              if m["name"] == "Ivy"), None)
        until(lambda: reach() == "none", "the window sees nothing connects it with ivy", 90)
        chat("Grove")
        line = "You can't reach Ivy right now: nobody in Grove connects you."
        until(lambda: says(line), "the line above the entry", 60)
        boxes = screen(boxes=True)
        quiet = next(e for e in boxes if line in e[1])
        entry = next((e for e in boxes if e[0] == "Edit" and e[1] == "Your message"), None)
        check("the conversation says quietly, above the entry, whom nothing connects the window with",
              entry is not None and quiet[3][1] < entry[3][1])
        shot("windows-d89-5-cannot-reach")
        details()
        shown("Can't be reached: nobody in the group connects you", 30)
        check("and About the group says so of them", True)
        shot("windows-d89-6-not-reachable")
        close_details()
    finally:
        ivy.stop()
        lea.stop()


def start(build, root):
    """The smoke: Cardinal put in place afresh, its window set up with the
    24 words, an invitation from Sam (a bad one first), and a message each
    way. What it leaves is the conversation with Sam."""
    fresh(build)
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
    until(lambda: says("New chat"), "the main window", 30)
    check("setup finishes", True)

    sam = Person(root, "Sam")
    sam_words = words_of(sam.cli("init", "--yes", "--name", "Sam").stdout)
    code = sam.cli("invite", "--address", f"10.0.2.2:{sam.port}", "--name", "Sam").stdout.strip()
    # No chats yet: the empty list says so, with Invite someone.
    check("with no chats, the list says so and offers Invite someone",
          bool(says("No chats yet")) and bool(says("Invite someone")))
    shot("windows-2b-empty")
    # A bad invitation: said under the field, which keeps what was pasted.
    use_invitation("this is not an invitation")
    until(lambda: says("This isn't a Cardinal invitation. Ask them to send it again."), "the error, inline", 30)
    check("a bad invitation says so under the field, and the field keeps it",
          [v for k, n, v in screen() if k == "Edit" and n == "The invitation they sent you"] == ["this is not an invitation"])
    check("and only that sentence says it: no second note in other words",
          not [n for k, n, v in screen() if "not an invitation" in n.lower()])
    use_invitation(code)
    until(lambda: "connected" in sam.cli("contacts").stdout, "Sam's service sees the window's", 60)
    check("an invitation pasted in the window connects", "trusted" in sam.cli("contacts").stdout)
    them = sam.cli("contacts").stdout.split()[0]

    sam.cli("say", them, "Hello from the other machine")
    until(lambda: says("Hello from the other machine"), "the message in the list", 30)
    check("a message arrives in the window", True)
    act("invoke", "Sam, 1 unread: Hello from the other machine")
    until(lambda: says("Your message"), "the conversation", 15)
    act("set", "Your message", "Hello from Windows")
    act("invoke", "Send")
    until(lambda: "Hello from Windows" in sam.cli("messages", them).stdout, "the reply at Sam's", 30)
    check("a message written in the window reaches the other person", True)
    shot("windows-3-chat")
    return {"sam": sam, "them": them, "sam_words": sam_words, "root": root}


def window_shown():
    """The window, on the desktop, with Chats: where a part that stopped,
    or one that closed the window, left it."""
    if running() != (1, 1):
        ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{APP}"')
        until(lambda: running() == (1, 1), "the window shown", 30)
    # Files and Settings take the list's place: Chats on the rail brings it back.
    act("invoke", "Chats")
    until(lambda: says("Search chats"), "the window, on Chats", 30)


def in_chat(f):
    """A part that starts in the conversation with Sam, as the start leaves it."""
    def run(c):
        window_shown()
        chat("Sam")
        until(lambda: says("Your message"), "the conversation with Sam", 20)
        close_details()
        f(c)
    return run


def shown_first(f):
    def run(c):
        window_shown()
        f(c)
    return run


def other_script(name):
    """A part that is a script of its own, which puts the build in place and
    sets the window up itself."""
    def run(c):
        script = HERE / "scripts" / f"{name}.py"
        cmd = [sys.executable, str(script)] + ([c["build"]] if c["build"] else [])
        print("running", " ".join(cmd), flush=True)
        p = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True,
                             errors="replace", start_new_session=True)
        timer = threading.Timer(OTHER_SECS, lambda: os.killpg(p.pid, signal.SIGKILL))
        timer.start()
        passed = failed = None
        for line in p.stdout:
            print("  " + line, end="", flush=True)
            m = re.match(r"^(\d+) passed, (\d+) failed\s*$", line)
            if m:
                passed, failed = int(m[1]), int(m[2])
        code = p.wait()
        hit = not timer.is_alive()
        timer.cancel()
        if hit:
            raise TimeoutError(f"{name}.py took more than {OTHER_SECS} s")
        if passed is None:
            raise RuntimeError(f"{name}.py exited {code} with no summary line")
        # Its checks, counted as this drive's.
        results.extend([(f"{name}.py: a check", True)] * passed + [(f"{name}.py: a check failed", False)] * failed)
        if code != 0 and not failed:
            check(f"{name}.py exited {code}", False)
    return run


class Part:
    def __init__(self, name, areas, run, script=False, needs=()):
        self.name, self.areas, self.run, self.script, self.needs = name, areas, run, script, needs


OTHER_SECS = 1500
# Every part, in the order a release run drives them, after the start (the
# smoke). Each sets up what it needs, so that any runs alone. The areas are
# the node's words (scripts/test-tier in the node). The `script` parts are
# scripts of their own, run after this drive's window is done with.
PARTS = [
    Part("writing", ("basics",), in_chat(lambda c: writing(c["sam"], c["them"]))),
    Part("names", ("basics", "contacts"), in_chat(lambda c: names(c["sam"], c["them"], c["root"]))),
    Part("text_size", ("basics",), in_chat(lambda c: text_size(c["sam"], c["them"]))),
    Part("notifications", ("basics",), in_chat(lambda c: notifications(c["sam"], c["them"]))),
    Part("closed", ("basics",), in_chat(lambda c: closed(c["sam"], c["them"]))),
    # Not shown first: Send to shows the window of the one running.
    Part("send_to", ("files",), lambda c: send_to(c["sam"])),
    Part("files", ("files",), shown_first(lambda c: files(c["sam"]))),
    Part("file_history", ("files",), shown_first(lambda c: file_history(c["sam"]))),
    Part("tray_send_to", ("files",), shown_first(lambda c: tray_send_to())),
    Part("tray_at_login", ("basics",), shown_first(lambda c: tray_at_login())),
    Part("clipboard", ("basics",), lambda c: clipboard(c["root"])),
    Part("settings", ("settings", "reach"), in_chat(lambda c: settings(c["sam"], c["them"]))),
    Part("hosting", ("reach",), in_chat(hosted)),
    Part("history", ("settings",), shown_first(lambda c: history())),
    Part("d89", ("groups",), shown_first(lambda c: d89(c["sam"], c["root"]))),
    Part("succession", ("groups",), shown_first(lambda c: succession(c["sam"], c["root"]))),
    # Calls with several people (D92 to D94), in call_groups.py.
    Part("call_groups", ("calls", "groups"), shown_first(lambda c: __import__("call_groups").call_groups(c))),
    Part("call_add", ("calls", "groups"), shown_first(lambda c: __import__("call_groups").call_add(c))),
    # The simplified specification (interface 4), in simplified.py.
    Part("meant_for", ("contacts",), shown_first(lambda c: __import__("simplified").meant_for(c))),
    Part("reached_again", ("contacts",), shown_first(lambda c: __import__("simplified").reached_again(c))),
    Part("not_carried", ("groups",), shown_first(lambda c: __import__("simplified").not_carried(c))),
    Part("programs", ("apps", "settings"), shown_first(lambda c: __import__("simplified").programs(c)),
         needs=("calendar", "old")),
    Part("standin", ("apps", "contacts", "groups", "settings"), shown_first(lambda c: __import__("simplified").standin(c))),
    # After the rest: Sam is recovered on another device here.
    Part("guardians", ("recovery",), shown_first(lambda c: guardians(c["sam"], c["sam_words"], c["root"], c["them"]))),
    # Last of the window's, as it starts the VM's Cardinal again from nothing.
    Part("recovering", ("recovery",), lambda c: recovering(c["root"])),
    Part("video", ("calls",), other_script("video"), script=True, needs=("gst",)),
    Part("group_video", ("calls", "groups"), other_script("group_video"), script=True, needs=("gst",)),
]
AREAS = ("basics", "files", "groups", "recovery", "contacts", "reach", "calls", "settings", "apps")
ROWS = []


def chosen():
    """The parts asked for, and whether this is a release run (every part)."""
    words = lambda var: [w.strip() for w in os.environ.get(var, "").split(",") if w.strip()]
    only, areas = words("DRIVE_ONLY"), words("DRIVE_AREA")
    names_ = ["start"] + [p.name for p in PARTS]
    for n in only:
        if n not in names_:
            raise SystemExit(f"DRIVE_ONLY: no part {n!r} (parts: {', '.join(names_)})")
    for a in areas:
        if a not in AREAS:
            raise SystemExit(f"DRIVE_AREA: no area {a!r} (areas: {', '.join(AREAS)})")
    if not only and not areas:
        return PARTS, True
    return [p for p in PARTS if p.name in only or set(p.areas) & set(areas)], False


def cannot_run(p):
    """Why a part cannot run here, or None."""
    if "gst" in p.needs and not shutil.which("gst-launch-1.0"):
        return "no gst-launch-1.0 on this computer"
    if "calendar" in p.needs and not Path(BIN).with_name("cardinal-calendar").exists():
        return "no cardinal-calendar beside CARDINAL_BIN"
    if "old" in p.needs and not os.environ.get("CARDINAL_OLD_BIN"):
        return "CARDINAL_OLD_BIN (a 0.1.29 cardinal) is not set"
    return None


def row(name, secs, passed, failed, state, why=""):
    ROWS.append((name, secs, passed, failed, state, why))
    print(f"TIME {name} {secs:.0f}", flush=True)
    if state != "ok":
        print(f"{state} {name}: {why}", flush=True)


def run_part(p, ctx):
    """One part. One that times out or stops fails, the window is started
    again on its data, and the drive goes on to the next."""
    print(f"=== {p.name} ({','.join(p.areas)})", flush=True)
    before, t0, why = len(results), time.monotonic(), ""
    try:
        p.run(ctx)
    except (Exception, SystemExit) as e:
        why = f"{'timed out' if isinstance(e, TimeoutError) else 'stopped'}: {type(e).__name__}: {e}"
        check(f"{why} in {p.name}", False)
        shot(f"windows-stopped-{p.name}")
        if not p.script:
            try:
                test_router(False)
                restart_window()
            except Exception as again:
                print(f"after {p.name}: {again}", flush=True)
    mine = results[before:]
    failed = [w for w, ok in mine if not ok]
    if failed and not why:
        why = f"{len(failed)} failed, the first: {failed[0]}"
    if not mine:
        why = "no checks made"
    row(p.name, time.monotonic() - t0, len(mine) - len(failed), len(failed), "FAIL" if why else "ok", why)


def main():
    parts, release = chosen()
    if "--list" in sys.argv[1:]:
        print(f"{'start':<14} {'basics':<18} the smoke, before every part of this drive; DRIVE_ONLY=start alone")
        for p in parts:
            print(f"{p.name:<14} {','.join(p.areas):<18}" + (" (a script of its own)" if p.script else "")
                  + (f" needs {', '.join(p.needs)}" if p.needs else ""))
        return 0
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    build = args[0] if args else None
    print(f"drive: {len(parts)} parts{' (release run)' if release else ''}: {', '.join(p.name for p in parts)}",
          flush=True)
    print(f"uptime: {subprocess.run(['uptime'], capture_output=True, text=True).stdout.strip()}", flush=True)
    began = time.monotonic()
    runnable = []
    for p in parts:
        why = cannot_run(p)
        if why:
            row(p.name, 0, 0, 0, "FAIL" if release else "SKIP", f"cannot run here: {why}")
        else:
            runnable.append(p)
    mine = [p for p in runnable if not p.script]
    want_start = mine or "start" in os.environ.get("DRIVE_ONLY", "").split(",")
    root = tempfile.mkdtemp(prefix="cw")
    ctx = {"build": build, "root": root}
    try:
        if want_start:
            t0, before = time.monotonic(), len(results)
            try:
                ctx.update(start(build, root))
                ok = True
            except (Exception, SystemExit) as e:
                ok = False
                check(f"the start stopped: {type(e).__name__}: {e}", False)
                shot("windows-stopped")
            done = results[before:]
            row("start", time.monotonic() - t0, sum(k for _, k in done), sum(not k for _, k in done),
                "ok" if ok and all(k for _, k in done) else "FAIL", "" if ok else "the start stopped")
            capture = Capture()
            try:
                for p in mine:
                    if ok:
                        run_part(p, ctx)
                    else:
                        row(p.name, 0, 0, 0, "FAIL", "not run: the start failed")
            finally:
                capture.end()
    finally:
        test_router(False)
        for p in LIVE:
            if p.proc.poll() is None:
                p.stop()
        ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force")
        shutil.rmtree(root, ignore_errors=True)
    for p in runnable:
        if p.script:
            run_part(p, ctx)
    print("\npart              s   checks   result")
    for name, secs, passed, failed, state, why in ROWS:
        print(f"{name:<14} {secs:>5.0f}  {passed:>4}/{failed:<3}  {state}" + (f"  {why}" if why else ""))
    listed = [r for r in ROWS if r[0] != "start"]
    print(f"\n{len([r for r in listed if r[4] == 'ok'])} parts passed, {len([r for r in listed if r[4] == 'FAIL'])} "
          f"failed, {len([r for r in listed if r[4] == 'SKIP'])} skipped; {time.monotonic() - began:.0f} s")
    print(f"uptime: {subprocess.run(['uptime'], capture_output=True, text=True).stdout.strip()}", flush=True)
    failed = [w for w, ok in results if not ok]
    print(f"{len(results) - len(failed)} passed, {len(failed)} failed")
    return 1 if failed or not results or [r for r in ROWS if r[4] == "FAIL"] else 0


if __name__ == "__main__":
    sys.exit(main())
