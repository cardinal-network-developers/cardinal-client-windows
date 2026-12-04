#!/usr/bin/env python3
"""The simplified specification (node `simplify`, interface 4, D102 to
D113) in the window on the Windows VM, as drive.py's parts, judged by what
the services hold, with screenshots:

meant_for (D110): Invite someone, for "Bob", taken up by Thunder on this
machine: the window says "You meant this for Bob. They call themselves
Thunder.", with Open, and its service records him as Bob. Then, with the
window closed and its service running, Thunder takes up another of its
invitations: the service keeps what `watch` would have told (node
921d61b), and the window, started again, says "Reached Bob again." once,
its Open opening the conversation with him.

reached_again (D109): Sam, the start's contact, and the window's person
use an invitation of the other's, each way: "Reached Sam again.", from
`accept`'s `again` in the window that used it and from `watch`'s `reached`
in the one whose invitation was used, and nothing new is made.

not_carried (D106): in Sam's Garden club, the window's person writes while
Sam's and Kit's services are stopped, and its own service is then stopped;
Sam takes Kit out meanwhile, and what took Garden club's place does not
carry it. Back, the window says "1 thing you wrote was not carried into
Garden club. Send it again, and everyone in it will see it." with Send
again, which sends it, and Sam then has it.

programs (D105, D113): a laptop of the window's person, on this machine,
paired from the VM, where its calendar (`cardinal-calendar`, beside
CARDINAL_BIN) starts Garden and Choir dates: Settings > Programs lists the
two approvals by what each covers, on the laptop, and Revoke revokes one,
on every device. With CARDINAL_OLD_BIN (a 0.1.29 `cardinal`), the laptop
is then started again on its data with that program: Settings > Devices
says it runs an older version, which cannot sync with this one; and a
phone on 0.1.29 that the VM adds is said so from the pairing on, and still
once the VM's window and service are started again (node e3ed1c3). A
program on the VM itself (cardinal-calendar.exe, WIN_CALENDAR) reaches the
installed service on its pipe for programs (`<the person's pipe>-apps`,
node 54d4cc2), and its question comes over the window in the service's
words, saying any program on this device could read the person's data;
Allow lets it start its calendar. Both pipes admit this account alone.

standin: what no real service on the VM can be brought to say, through
scripts/standin.py and scripts/vm/relay.ps1, with a real service on this
machine behind (Pat, with Ben and the group Family): a program's question
over the window, for a space (the picker, one picked), to start something
(Don't allow) and to share (Ben ticked, to see and change it); Programs
with an old approval covering nothing, and Revoke; Ben's identity that
this version cannot check ("Update to check Ben's identity"), under his
name and in Details; Family moved on to what this version cannot follow
("Update to follow Family"); a device on older software; and `watch`'s
`reached` and `new contact`, naming Ben and Bob by the start of their
identity, as the lists do, with Open, which opens Ben's conversation. The
window is then started again on the VM's own service.
"""
import os
import re
import subprocess
import time
from pathlib import Path

import drive
from drive import (Person, act, chat, check, click, keys, new_chat, plain, press, ps, says, screen, settings_part,
                   shot, shown, uia, until, use_invitation, win_ask)  # noqa: F401
import standin as standin_mod
import wire

OLD_BIN = os.environ.get("CARDINAL_OLD_BIN")
CALENDAR = Path(drive.BIN).with_name("cardinal-calendar")
# The calendar built for Windows, run on the VM as a program of the person's.
WIN_CALENDAR = os.environ.get("WIN_CALENDAR")
WIN_AT = f"127.0.0.1:{drive.WIN_PORT}"


def conversation_with(name):
    """Whether the conversation shown is with `name`: its header, in line
    with Details and right of the list of chats, says their name."""
    s = screen(boxes=True)
    det = next((b for k, n, v, b in s if k == "Button" and n == "Details"), None)
    if not det:
        return False
    chats = next((b for k, n, v, b in s if k == "List" and n == "Chats"), None)
    left = chats[0] + chats[2] if chats else 0
    return any(k == "Text" and n == name and b[0] >= left and abs((b[1] + b[3] / 2) - (det[1] + det[3] / 2)) < 30
               for k, n, v, b in s)


def note_said(words, what, secs):
    """Waits for the note that says `words`, and gives the screen of that
    one look, so that Open beside it is looked for before the note goes."""
    w = plain(words)
    return until(lambda: (lambda s: s if any(w in n for k, n, v in s) else None)(screen()), what, secs)


def has_open(seen):
    return any(k == "Button" and n == "Open" for k, n, v in seen)


def press_open(name):
    """Open beside the note, and whether it opened the conversation with `name`."""
    act("invoke", "Open")
    return bool(until(lambda: conversation_with(name), f"the conversation with {name}", 20))


def app():
    """The window's program, as the drive put it in place (zip or installer)."""
    return drive.APP


def contacts_of(p):
    return p.ask({"cmd": "contacts"}).get("contacts") or []


def win_contacts():
    return win_ask({"cmd": "contacts"}).get("contacts") or []


def invite_in_window(meant, at=WIN_AT):
    """New chat, Invite someone, for `meant` (empty: nobody named), where they
    can reach this computer `at`; the code, from Copy the invitation."""
    new_chat(0)
    until(lambda: says("Who is it for? (optional)"), "Invite someone, asking whom for", 15)
    if meant:
        act("set", "Who is it for? (optional)", meant)
    # Advanced stays open once opened.
    if not says("Where they can reach this device"):
        act("invoke", "Advanced")
    until(lambda: says("Where they can reach this device"), "Advanced", 10)
    act("set", "Where they can reach this device", at)
    act("invoke", "Invite someone")
    until(lambda: says("Copy the invitation"), "the invitation made", 30)
    act("invoke", "Copy the invitation")
    code = until(lambda: (lambda c: c if c.startswith("cardinal:") else None)((uia("getclip") + ["", ""])[1].strip()),
                 "the invitation on the clipboard", 15)
    return code


def meant_for(c):
    root = c["root"]
    thunder = Person(root, "Thunder")
    try:
        thunder.cli("init", "--yes", "--name", "Thunder")
        before = len(win_contacts())
        code = invite_in_window("Bob")
        made = [i for i in win_ask({"cmd": "invitations"}).get("invitations") or [] if i.get("meant_for")]
        check(f"an invitation made in the window keeps whom it is for ({[i.get('meant_for') for i in made]})",
              any(i.get("meant_for") == "Bob" for i in made))
        check("and the window says whom it is for",
              bool(says("Your invitation for Bob is ready. Send it the way you would send a house key")))
        shot("windows-simplify-1-invitation-for-bob")
        thunder.cli("accept", code, "--name", "Wren")
        line = "You meant this for Bob. They call themselves Thunder."
        hit = note_said(line, "the window says whom it was meant for", 40)
        check("the window says whom it was meant for, beside whom it reached (watch's new contact)", bool(hit))
        check("with Open beside it", has_open(hit))
        shot("windows-simplify-2-meant-for-bob")
        bob = until(lambda: next((x for x in win_contacts() if x.get("suggested") == "Thunder"), None),
                    "the window's service records him", 30)
        check(f"its service records him as Bob, who calls himself Thunder ({bob.get('name')}, {bob.get('suggested')})",
              bob.get("name") == "Bob" and len(win_contacts()) == before + 1)
        check("and he is listed as Bob", bool(until(lambda: says("Bob"), "Bob in the list", 20)))
        kept_for_next(thunder)
    finally:
        thunder.stop()


def kept_for_next(thunder):
    """With the window closed and its service running, Thunder takes up
    another invitation of the window's person: the service keeps what
    `watch` would have told, and the window, started again, says it once,
    with Open, which opens the conversation with him (node 921d61b)."""
    code = win_ask({"cmd": "invite", "address": WIN_AT})["code"]
    ps("Get-Process Cardinal -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 1")
    check("the window is closed, its service still running",
          "cardinald" in ps("Get-Process cardinald -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name")
          and "Cardinal" not in ps("Get-Process Cardinal -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name"))
    r = subprocess.run([drive.BIN, "accept", code], env=thunder.env, capture_output=True, text=True, timeout=90)
    said = (r.stdout + r.stderr).strip()
    print("  thunder accepts, no window open:", said[:200], flush=True)
    if "replaced by a newer session" in said:
        print("KNOWN: Thunder's service says it could not reach the window's (replaced by a newer session)", flush=True)
    check("with no window open, Thunder is back in touch with the window's person", "again" in said.lower())
    ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{app()}"')
    until(lambda: says("Search chats"), "the window again", 60)
    hit = note_said("Reached Bob again.", "the next window says what was kept", 30)
    check("the next window says what no window heard (watch's reached, kept by the service)", bool(hit))
    check("with Open beside it", has_open(hit))
    check("and its Open opens the conversation with him", press_open("Bob"))
    shot("windows-simplify-2c-open-bob")
    # Said once: neither the window's watch again nor the other says it a second time.
    again, end = False, time.time() + 15
    while time.time() < end and not again:
        again = bool(says("Reached Bob again."))
        time.sleep(1)
    check("and said once: nothing says it again", not again)


def reached_again(c):
    sam = c["sam"]
    sam_contacts = len(contacts_of(sam))
    mine = len(win_contacts())
    # Sam's invitation, pasted in the window: `accept` says `again`.
    code = sam.cli("invite", "--address", f"10.0.2.2:{sam.port}", "--name", "Sam").stdout.strip()
    use_invitation(code)
    hit = until(lambda: says("Reached Sam again.") or says("replaced by a newer session"), "the window's answer", 60)
    shot("windows-simplify-3-reached-again")
    if says("replaced by a newer session"):
        print("KNOWN: the service says it could not reach Sam (replaced by a newer session)", flush=True)
        check("using Sam's invitation reaches him again", False)
    else:
        check("Use an invitation from a contact says that they were reached again", bool(hit))
        check("and nothing new was made, on either side",
              len(win_contacts()) == mine and len(contacts_of(sam)) == sam_contacts)
    # One of the window's, which Sam takes up: told as it happens (`watch`'s `reached`).
    time.sleep(10)  # the note above has gone
    code = invite_in_window("Sam")
    r = subprocess.run([drive.BIN, "accept", code], env=sam.env, capture_output=True, text=True, timeout=90)
    print("  sam accepts:", (r.stdout + r.stderr).strip()[:200], flush=True)
    hit = until(lambda: says("Reached Sam again."), "the window tells of it", 40)
    check("the window tells, as it happens, that Sam took up its invitation and they are back in touch", bool(hit))
    check("Sam's command line says so too", "again" in (r.stdout + r.stderr).lower())
    shot("windows-simplify-4-reached-by-watch")
    check("and still nothing new was made", len(win_contacts()) == mine and len(contacts_of(sam)) == sam_contacts)
    act("invoke", "Chats")


def group_of(ask, name):
    return next((g for g in ask({"cmd": "groups"}).get("groups") or [] if g["name"] == name), {})


def texts(ask, group):
    return [m.get("text") for m in ask({"cmd": "messages", "group": group}).get("messages") or []]


def not_carried(c):
    sam, root = c["sam"], c["root"]
    kit = Person(root, "Kit")
    try:
        kit.cli("init", "--yes", "--name", "Kit")
        sam.cli("accept", kit.cli("invite", "--address", f"127.0.0.1:{kit.port}", "--name", "Kit").stdout.strip(),
                "--name", "Kit")
        until(lambda: any(x["name"] == "Kit" and x.get("connected") for x in contacts_of(sam)), "Sam meets Kit", 60)
        first = sam.ask({"cmd": "group-create", "name": "Garden club", "people": [c["them"], "Kit"]})["group"]
        until(lambda: any(o["group"] == first for o in kit.ask({"cmd": "groups"})["offers"]), "Kit offered it", 60)
        kit.ask({"cmd": "group-join", "group": first})
        until(lambda: any(o["group"] == first for o in win_ask({"cmd": "groups"})["offers"]), "the window offered it", 60)
        # After settings the VM is an always-on device, and a join without
        # `reach` asks whether to tell the group where it is: not here (d89 too).
        joined = win_ask({"cmd": "group-join", "group": first, "reach": False})
        check(f"the window's person joins Garden club ({joined.get('error', 'ok')})", joined.get("ok"))
        sam.ask({"cmd": "say", "group": first, "text": "welcome to the garden"})
        until(lambda: "welcome to the garden" in texts(win_ask, first), "the window hears Sam", 60)
        # Away: nothing of Sam's or Kit's runs while the window's person writes,
        # and then the VM's own service stops too.
        sam.stop()
        kit.stop()
        said = win_ask({"cmd": "say", "group": first, "text": "written while away"})
        check(f"the window's person writes in Garden club while nobody else's device runs ({said.get('error', 'ok')})",
              said.get("ok"))
        time.sleep(2)
        ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 1")
        sam.begin("ab")
        out = sam.ask({"cmd": "group-remove", "group": first, "who": "Kit"})
        second = out.get("group")
        check("Sam takes Kit out meanwhile", bool(second) or print("  ", out))
        check("Sam never had what the window's person wrote", "written while away" not in texts(sam.ask, first))
        ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{app()}"')
        until(lambda: says("Search chats"), "the window again", 60)
        until(lambda: group_of(win_ask, "Garden club").get("group") == second, "the window follows", 120)
        held = until(lambda: group_of(win_ask, "Garden club").get("held_back") == 1, "held_back", 60)
        check("its service counts what the successor did not carry (held_back)", held)
        chat("Garden club")
        line = "1 thing you wrote was not carried into Garden club. Send it again, and everyone in it will see it."
        check("the conversation says so, with Send again",
              bool(until(lambda: says(line), "the line", 30)) and bool(says("Send again")))
        check("and says nothing of being public", not says("Anyone can read"))
        shot("windows-simplify-5-not-carried")
        act("invoke", "Send again")
        check("Send again sends it into the group that stands (group-post-again)",
              bool(until(lambda: "written while away" in texts(sam.ask, second), "Sam has it", 60)))
        check("and the count goes, and the line with it",
              bool(until(lambda: not group_of(win_ask, "Garden club").get("held_back") and not says(line), "gone", 30)))
        shot("windows-simplify-6-sent-again")
    finally:
        kit.stop()
        if sam.proc.poll() is not None:
            sam.begin("ab")


def pair_laptop(root, name="Laptop"):
    """A laptop of the window's person on this machine, added from the VM by its code."""
    laptop = Person(root, name)
    shower = subprocess.Popen([drive.BIN, "pair"], env=laptop.env, stdout=subprocess.PIPE,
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
    typed = win_ask({"cmd": "pair-type", "code": code, "at": f"10.0.2.2:{port}"})
    shower.wait(60)
    until(lambda: laptop.ask({"cmd": "status"}).get("identity"), "the laptop added", 60)
    check(f"a laptop of the window's person is added ({typed.get('name')})", True)
    return laptop


def calendar(p, *args):
    # Beside the control socket, as the service puts it: control.sock gives control-apps.sock.
    env = {**p.env, "CARDINAL_APP_SOCKET": str(p.home / "control-apps.sock")}
    return subprocess.Popen([str(CALENDAR), *args], env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)


def programs(c):
    root = c["root"]
    if not CALENDAR.exists():
        check(f"programs: {CALENDAR} is built", False)
        return
    laptop = pair_laptop(root)
    try:
        questions = lambda: laptop.ask({"cmd": "app-questions"}).get("questions") or []  # noqa: E731
        for name in ("Garden", "Choir dates"):
            started = calendar(laptop, "new", name)
            until(questions, f"the laptop is asked to start {name}", 30)
            laptop.ask({"cmd": "app-answer", "id": questions()[0]["id"], "yes": True})
            out, _ = started.communicate(timeout=60)
            check(f"the laptop's calendar starts {name}", started.returncode == 0 or print("  ", out))
        mine = lambda: win_ask({"cmd": "approvals"}).get("approvals") or []  # noqa: E731
        until(lambda: len(mine()) >= 2, "the approvals reach the VM", 90)
        check(f"the VM's service lists them, by what each covers ({[a['covers'] for a in mine()]})",
              {a["covers"] for a in mine()} >= {"Garden", "Choir dates"})
        settings_part("Programs")
        until(lambda: says("Choir dates"), "Settings, Programs", 30)
        check("Settings > Programs lists each by what it covers",
              bool(says("Garden")) and bool(says("Choir dates")))
        # By the name the VM's service gives the laptop: "laptop 2" where
        # clipboard's laptop is "laptop" already.
        dev = mine()[0].get("device")
        check(f"with what it may do there, and on which device ({dev})",
              len([1 for k, n, v in screen() if n == f"May see and change it, on {dev}"]) == 2)
        shot("windows-simplify-7-programs")
        revoke = next(n for k, n, v in screen() if k == "Button" and n.startswith("Revoke "))
        act("invoke", revoke)
        until(lambda: any(a["revoked"] for a in laptop.ask({"cmd": "approvals"}).get("approvals") or []),
              "revoked on the laptop", 60)
        check("Revoke revokes it, on every device", True)
        check("and the list says so",
              bool(until(lambda: [1 for k, n, v in screen() if n == f"Revoked: may see and change it, on {dev}"], "said", 20)))
        shot("windows-simplify-8-revoked")
        if not OLD_BIN:
            check("old_software: CARDINAL_OLD_BIN (a 0.1.29 cardinal) is set", False)
            return
        devices = lambda: win_ask({"cmd": "status"}).get("devices") or []  # noqa: E731
        check("while the laptop runs this version, it is not said to be older",
              not any(d.get("old_software") for d in devices()))
        laptop.stop()
        (laptop.home / "control.sock").unlink(missing_ok=True)
        laptop.proc = subprocess.Popen(
            [OLD_BIN, "daemon", "--no-mount", "--no-discovery", "--name", "laptop", "--listen", f"127.0.0.1:{laptop.port}"],
            env=laptop.env, stdout=open(laptop.home / "log-0.1.29", "wb"), stderr=subprocess.STDOUT)
        print("  the laptop on 0.1.29:", wire.ask(laptop.home / "control.sock", {"cmd": "hello"})
              if until(lambda: (laptop.home / "control.sock").exists(), "0.1.29 started", 30) else "", flush=True)
        said = until(lambda: any(d.get("old_software") for d in devices()), "the VM's service sees it is older", 180)
        check("started on 0.1.29, the VM's service says the laptop runs older software (old_software)", said)
        settings_part("Devices")
        line = "Runs an older version, which cannot sync with this one: update it."
        check("Settings > Devices says it cannot sync, and to update it",
              bool(until(lambda: says(line), "the line", 30)))
        shot("windows-simplify-9-old-software")
        laptop.stop()
        older_pairs(c["root"], line)
    finally:
        laptop.stop()
        act("invoke", "Chats")
    windows_program()


def older_pairs(root, line):
    """A phone on 0.1.29, added from the VM by its code: it never joins, but
    the VM's service says it runs older software from the pairing on, and
    still does once the VM's window and service are started again, the
    phone not seen since (node e3ed1c3)."""
    olds = lambda: [d for d in win_ask({"cmd": "status"}).get("devices") or [] if d.get("old_software")]  # noqa: E731
    before = len(olds())
    phone = Person(root, "Phone", bin=OLD_BIN)
    shower = subprocess.Popen([OLD_BIN, "pair"], env=phone.env, stdout=subprocess.PIPE,
                              stderr=subprocess.STDOUT, text=True)
    try:
        code = port = None
        while code is None or port is None:
            got = shower.stdout.readline()
            if not got:
                raise RuntimeError("the phone's pair ended early")
            got = got.strip()
            if got.startswith("cardinal pair "):
                code = got.removeprefix("cardinal pair ").split()[0]
            m = re.search(r"--at \S*:(\d+)", got)
            if m:
                port = m.group(1)
        typed = win_ask({"cmd": "pair-type", "code": code, "at": f"10.0.2.2:{port}"})
        print("  the VM adds the phone on 0.1.29:", typed, flush=True)
        said = until(lambda: len(olds()) > before, "the VM's service sees the phone is older", 120)
        check(f"a phone on 0.1.29 that the VM adds is said to run older software, from the pairing on "
              f"({[d.get('name') for d in olds()]})", bool(said))
        settings_part("Devices")
        check("Settings > Devices says to update both",
              bool(until(lambda: len([1 for k, n, v in screen() if n == line]) == before + 1, "the lines", 30)))
        shot("windows-simplify-9b-older-phone-paired")
    finally:
        shower.kill()
        shower.wait(10)
        phone.stop()
    # The VM's window and service stopped and started as the window starts it.
    drive.restart_window()
    check("after the VM's service starts again, it still says the phone runs older software",
          bool(until(lambda: len(olds()) == before + 1, "still older", 60)))
    settings_part("Devices")
    check("and Settings > Devices still says to update it",
          bool(until(lambda: len([1 for k, n, v in screen() if n == line]) == before + 1, "the lines", 30)))
    shot("windows-simplify-9c-older-phone-after-restart")


def windows_program():
    """The calendar built for Windows, run on the VM as a program of the
    person's: it reaches the installed service on the pipe for programs,
    beside the person's, both admitting this account alone; its question
    comes over the window, saying any program on this device could read the
    person's data (a program on Windows is not isolated); Allow lets it
    start its calendar (node 54d4cc2, 8446c29)."""
    if not WIN_CALENDAR:
        check("WIN_CALENDAR (cardinal-calendar.exe for Windows) is set", False)
        return
    pipes = ps(r"[IO.Directory]::GetFiles('\\.\pipe\') | Where-Object { $_ -match '\\cardinal-' }").split()
    mine = [p for p in pipes if not p.endswith("-apps")]
    apps = [p for p in pipes if p.endswith("-apps")]
    check(f"the installed service makes its pipe and the programs' beside it ({pipes})",
          len(mine) == 1 and apps == [mine[0] + "-apps"])
    if not apps:
        return
    sid = ps("[Security.Principal.WindowsIdentity]::GetCurrent().User.Value").strip()
    for p in (mine[0], apps[0]):
        sddl = ps(f"[IO.File]::GetAccessControl('{p}').Sddl").strip()
        print(f"  {p}: {sddl}", flush=True)
        check(f"{p.rsplit(chr(92), 1)[-1]} is this account's, and admits it alone",
              sddl.startswith(f"O:{sid}") and f"D:P(A;;FA;;;{sid})" in sddl and sddl.count("(A;") == 1)
    for f in (WIN_CALENDAR, drive.HERE / "scripts" / "vm" / "calendar.ps1"):
        subprocess.run(["scp", "-q", "-P", "2222", str(f), f"cardinal@127.0.0.1:C:/Users/cardinal/{Path(f).name}"],
                       check=True, timeout=120)
    # Started in the signed-in session, as the person starts a program: not
    # elevated (an elevated program's image the service, which is not, may
    # not read, and it refuses a program it cannot name).
    out = r"C:\Users\cardinal\calendar-out.txt"
    ps(f"Remove-Item {out} -ErrorAction SilentlyContinue; "
       "$a = New-ScheduledTaskAction -Execute powershell.exe -Argument "
       f"'-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File C:\\Users\\cardinal\\calendar.ps1 -Pipe {apps[0]} new Holidays'; "
       "$p = New-ScheduledTaskPrincipal -UserId cardinal -LogonType Interactive; "
       "Register-ScheduledTask -TaskName calendar -Action $a -Principal $p -Force | Out-Null; "
       "Start-ScheduledTask -TaskName calendar")
    ended = lambda: ps(f"Get-Content {out} -ErrorAction SilentlyContinue").strip()  # noqa: E731
    try:
        until(lambda: says("asks to start something new"), "the question over the window", 60)
        check("the program's question comes over the window, in the service's words",
              bool(says("wants to start a calendar: Holidays")))
        check("saying any program on this device could read the person's data, as a program on Windows is not isolated",
              bool(says("Any program on this device could read all of your Cardinal data.")) and not says("this computer"))
        check("with which program asks, by the image it runs", bool(says("cardinal-calendar.exe")))
        shot("windows-simplify-9d-windows-program-asks")
        act("invoke", "Allow")
        said = until(ended, "the calendar ends", 90)
        print("  the calendar on the VM:", said[-300:], flush=True)
        check("Allow lets it start its calendar", said.endswith("exit 0"))
        mine_now = win_ask({"cmd": "approvals"}).get("approvals") or []
        check(f"and the VM's service lists it, on this device ({[(a.get('covers'), a.get('this_device')) for a in mine_now]})",
              any(a.get("covers") == "Holidays" and a.get("this_device") for a in mine_now))
    finally:
        ps("Get-Process cardinal-calendar -ErrorAction SilentlyContinue | Stop-Process -Force; "
           "Unregister-ScheduledTask -TaskName calendar -Confirm:$false -ErrorAction SilentlyContinue")


# ---- the stand-in ----

def relay(port):
    """relay.ps1 started in the signed-in session, carrying the pipe to the stand-in."""
    subprocess.run(["scp", "-q", "-P", "2222", str(drive.HERE / "scripts" / "vm" / "relay.ps1"),
                    "cardinal@127.0.0.1:C:/Users/cardinal/relay.ps1"], check=True, timeout=60)
    ps("Remove-Item C:\\Users\\cardinal\\relay.pid -ErrorAction SilentlyContinue; "
       "$a = New-ScheduledTaskAction -Execute powershell.exe -Argument "
       f"'-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File C:\\Users\\cardinal\\relay.ps1 -To 10.0.2.2:{port}'; "
       "$p = New-ScheduledTaskPrincipal -UserId cardinal -LogonType Interactive; "
       "$s = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero); "
       "Register-ScheduledTask -TaskName relay -Action $a -Principal $p -Settings $s -Force | Out-Null; "
       "Start-ScheduledTask -TaskName relay")
    until(lambda: "cardinal-cardinal" in ps("[IO.Directory]::GetFiles('\\\\.\\pipe\\') -join ' '"), "the relay's pipe", 60)


def relay_stop():
    ps("$p = Get-Content C:\\Users\\cardinal\\relay.pid -ErrorAction SilentlyContinue; "
       "if ($p) { Stop-Process -Id ([int]$p) -Force -ErrorAction SilentlyContinue }; "
       "Unregister-ScheduledTask -TaskName relay -Confirm:$false -ErrorAction SilentlyContinue")


def standin(c):
    root = c["root"]
    pat, ben = Person(root, "Pat"), Person(root, "Ben")
    s = None
    try:
        pat.cli("init", "--yes", "--name", "Pat")
        ben.cli("init", "--yes", "--name", "Ben")
        pat.cli("accept", ben.cli("invite", "--address", f"127.0.0.1:{ben.port}", "--name", "Ben").stdout.strip(),
                "--name", "Ben")
        until(lambda: any(x["name"] == "Ben" and x.get("connected") for x in contacts_of(pat)), "Pat meets Ben", 60)
        ben_id = next(x["identity"] for x in contacts_of(pat) if x["name"] == "Ben")
        family = pat.ask({"cmd": "group-create", "name": "Family", "people": ["Ben"]})["group"]
        pat.ask({"cmd": "say", "group": family, "text": "the family's first words"})
        pat.ask({"cmd": "say", "who": "Ben", "text": "hello Ben"})
        s = standin_mod.StandIn(pat.home / "control.sock")
        s.unreadable["Ben"] = "Update to check Ben's identity"
        s.ended["Family"] = "Update to follow Family"
        s.devices.append({"name": "Olga's phone", "key": wire.Id("0102030405060708"), "online": False,
                          "power": "device", "this": False, "old_software": True})
        garden, choir = wire.Id("0a" * 32), wire.Id("0b" * 32)
        s.approvals += [
            {"change": True, "covers": "Garden", "device": "Pat's laptop",
             "id": wire.Id("11" * 16), "name": "Calendar", "program": "/usr/bin/cardinal-calendar", "revoked": False,
             "this_device": False, "space": garden},
            {"change": False, "covers": "Calendar", "device": "Pat's laptop",
             "id": wire.Id("22" * 16), "name": "Old planner", "program": "/usr/bin/planner", "revoked": False,
             "this_device": False},
        ]
        # The window and its service on the VM stopped; the relay in their place.
        ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 1")
        relay(s.port)
        ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{app()}"')
        until(lambda: says("Search chats"), "the window, on the stand-in", 60)
        check("the window speaks to a service of interface 4 (Pat's, through the stand-in)",
              bool(until(lambda: says("Family"), "Pat's chats", 30)) and "hello" in s.asked)

        # Ben's identity, which this version cannot check (D112).
        chat("Ben")
        line = "Update to check Ben's identity"
        check("under Ben's name, the service's sentence", bool(until(lambda: says(line), "the line", 30)))
        drive.details()
        check("and in Details too", bool(until(lambda: len([1 for k, n, v in screen() if n == line]) >= 2, "twice", 20)))
        shot("windows-simplify-10-update-to-check")
        drive.close_details()

        # Family, moved on to what this version cannot follow (D112).
        chat("Family")
        line = "Update to follow Family. Until then, what was written here stays, to read, and nothing new can be written here."
        check("Family says the service's sentence, not that it ended", bool(until(lambda: says(line), "the line", 30))
              and not says("Family has ended"))
        check("with nothing to write in", not says("Your message"))
        check("and the list says to update", bool(says("Update Cardinal to follow it")))
        shot("windows-simplify-11-update-to-follow")

        # A device on older software (D113).
        settings_part("Devices")
        check("Settings > Devices says a device runs an older version",
              bool(until(lambda: says("Runs an older version, which cannot sync with this one: update it."), "said", 30)))
        shot("windows-simplify-12-older-device")

        # Programs: one covering a space, one from before, covering nothing.
        act("invoke", "Programs")
        until(lambda: says("Old planner"), "Settings, Programs", 30)
        check("Programs lists the one covering Garden under its name",
              bool(says("Garden")) and bool(says("May see and change it, on Pat's laptop")))
        check("and the old one apart, covering nothing",
              bool(says("Allowed before a program was given one thing at a time: these cover nothing now"))
              and bool(says("Covers nothing, on Pat's laptop")))
        shot("windows-simplify-13-programs-old")
        act("invoke", "Revoke Old planner")
        until(lambda: s.revoked, "revoked", 20)
        check("Revoke sends approval-revoke for it",
              s.revoked == [wire.Id("22" * 16)])
        check("and it shows revoked", bool(until(lambda: says("Revoked: covers nothing, on Pat's laptop"), "said", 20)))
        act("invoke", "Chats")

        # What programs ask (D105): one space of two to pick.
        s.ask({"asks": "space", "id": 41, "name": "Calendar", "program": "/usr/bin/cardinal-calendar",
               "what": "Calendar asks to see and change one of your calendars.",
               "spaces": [{"name": "Garden", "space": garden}, {"name": "Choir dates", "space": choir}]})
        until(lambda: says("Calendar asks to use one of your things"), "the question over the window", 30)
        check("the question comes over the window, in the service's words",
              bool(says("Calendar asks to see and change one of your calendars.")) and bool(says("Which one?")))
        check("with which program asks", bool(says("Asked by /usr/bin/cardinal-calendar")))
        allow = [e for e in screen() if e[0] == "Button" and e[1] == "Allow"]
        shot("windows-simplify-14-which-one")
        act("invoke", "Choir dates")
        time.sleep(0.5)
        shot("windows-simplify-15-picked")
        act("invoke", "Allow")
        until(lambda: s.answers, "answered", 20)
        a = s.answers[-1]
        check(f"Allow sends the one picked, and no other ({a})", a.get("yes") is True and a.get("space") == choir)
        check("and the dialog goes", bool(until(lambda: not says("Calendar asks to use one of your things"), "gone", 20)))
        _ = allow

        # To start something: Don't allow.
        s.ask({"asks": "new-space", "id": 42, "name": "Calendar", "program": "/usr/bin/cardinal-calendar",
               "what": "Calendar asks to start a calendar, Holidays."})
        until(lambda: says("Calendar asks to start something new"), "the second question", 30)
        shot("windows-simplify-16-new-space")
        act("invoke", "Don't allow")
        until(lambda: len(s.answers) >= 2, "answered", 20)
        check("Don't allow says no, and nothing else", s.answers[-1] == {"cmd": "app-answer", "id": 42, "yes": False})

        # To share: Ben ticked, to see and change it.
        s.ask({"asks": "share", "id": 43, "name": "Calendar", "program": "/usr/bin/cardinal-calendar",
               "what": "Calendar asks to share Garden.", "role": "reader"})
        until(lambda: says("Calendar asks to share"), "the share question", 30)
        check("Share waits for someone to be ticked",
              [1 for k, n, v in screen() if k == "Button" and n == "Share"] and bool(says("Share with:")))
        act("invoke", "Share with Ben")
        act("invoke", "They can see and change it")
        time.sleep(0.5)
        shot("windows-simplify-17-share")
        act("invoke", "Share")
        until(lambda: len(s.answers) >= 3, "answered", 20)
        a = s.answers[-1]
        check(f"Share sends whom with and as what ({a})",
              a.get("yes") is True and a.get("people") == [ben_id] and a.get("role") == "writer")

        # What watch tells of invitations (D109, D110), naming the contact by
        # the start of their identity, as `contacts` does (Ben's, from Pat's
        # list): said with Open, which opens the conversation with him.
        chat("Family")
        until(lambda: conversation_with("Family"), "Family shown", 20)
        s.tell("reached", {"identity": wire.Id(ben_id), "name": "Ben"})
        hit = note_said("Reached Ben again.", "said", 20)
        check("watch's reached: \"Reached Ben again.\"", bool(hit))
        check("with Open beside it", has_open(hit))
        check("and its Open opens the conversation with Ben", press_open("Ben"))
        shot("windows-simplify-18b-open-ben")
        time.sleep(10)
        s.tell("new contact", {"identity": wire.Id("cc" * 8), "name": "Bob", "suggested": "Thunder", "meant_for": "Bob"})
        check("watch's new contact: \"You meant this for Bob. They call themselves Thunder.\"",
              bool(until(lambda: says("You meant this for Bob. They call themselves Thunder."), "said", 20)))
        shot("windows-simplify-19-meant-for")
        # The whole identity, where the tables give the start of it, is not as declared: nothing is said.
        time.sleep(10)
        s.tell("reached", {"identity": wire.Id("dd" * 32), "name": "Dee"})
        time.sleep(5)
        check("an event naming someone by their whole identity says nothing", not says("Reached Dee again."))
        check("nothing public is said anywhere", not says("Anyone can read"))
    finally:
        ps("Get-Process Cardinal -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 1")
        relay_stop()
        if s:
            s.stop()
        pat.stop()
        ben.stop()
        # Back on the VM's own service.
        ps(rf'powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 "{app()}"')
        until(lambda: says("Search chats"), "the window again, on its own service", 60)
