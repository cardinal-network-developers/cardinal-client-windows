#!/usr/bin/env python3
"""Calls with several people (D92 to D94) in the window on the Windows VM,
as drive.py's parts call_groups and call_add, judged by what the services
hold. The window's person is Wren; the others are services on this machine,
each with no window but the service's own interface, in homes of their own
beside the start's Sam. No microphone, camera or radio is opened: the
window's sound is the VM's, the others send nothing.

call_groups: Wren calls Bo, whom she calls "Bobby", for New group call,
Bobby and Cy: Call waits for two, and then the service holds a group made
for the call named by the names they suggest, Wren's first ("Wren, Bo,
Cy"), never "Bobby". Bo, only offered, is rung by Wren, and answers with
`join`. Cy has an always-on device and Bo is not her contact: her answer
without `reach` fails with the question and the call rings on; with it
false, she joins. Then Ana, a contact of Wren's, rings Wren in a group made
for the call with Dee, whom Wren does not know: the window's ringing screen
is headed by Ana and says "Group call with Dee", "Looked after by Ana" and
"Answering adds you to this group.", with no "Is calling you", and the toast
says a group call and who; Decline says no to the call and the offer stays.
With Wren's VM an always-on device, Ana rings again: the hosts question is
on the ringing screen with Answer and share it and Answer without sharing
it, no plain Answer, and the second joins without sharing. Under Calls, the
most recent first: a call Ana rang and gave up (offered and missed, "Missed
group call from Ana", with Join and Decline), Ana's and Dee's, Bobby and
Cy's, and one never called ("No calls on this device"). Keep this group on
that last one asks for a name, says it cannot be undone, and lists it with
the chats. Make admin… beside Cy says what an admin can do, makes her one,
and Bo sees it; each member's role is beside their name. Remove from calls…
asks as leaving does, and leaves.

call_add (with Eli, Fay and Gus, so that no name is the call_groups part's):
Eli calls Wren. Add people on the call, Fay: one sheet says a group call
with Eli and Fay is started, this call ends, and everyone, Eli included, is
rung and joins by answering; on yes the call ends and both are rung in a
group made for the call. Who is in it lists them with "On the call" and Add
people; Gus added there is told of first ("Gus can read what …") and rung
alone into the call under way. Fay leaves the call: Ring Fay rings her
alone. In Eli's group call, Wren being no admin, Who is in it greys Add
people and says "Only Eli can add people."
"""
import os
import re
import shutil
import time
from pathlib import Path

import drive
from drive import Person, act, check, click_on, keys, says, screen, shot, until, win_ask  # noqa: F401

KEEP = os.environ.get("CALL_GROUPS_SHOTS")


def keep_shot(name):
    shot(name)
    if KEEP:
        Path(KEEP).mkdir(parents=True, exist_ok=True)
        shutil.copy(drive.OUT / f"{name}.png", Path(KEEP) / f"{name}.png")


def people(root, sub, names):
    """Services for `names` in a folder of this part's own, each set up."""
    home = Path(root) / sub
    home.mkdir(exist_ok=True)
    out = [Person(home, n) for n in names]
    for p in out:
        p.cli("init", "--yes", "--name", p.name)
    return out


def window_meets(p):
    """`p` invites the window's person, who accepts in the service; their contact in the window."""
    win_ask({"cmd": "accept", "code": p.cli("invite", "--address", f"10.0.2.2:{p.port}", "--name", p.name)
             .stdout.strip()})
    until(lambda: any(c.get("connected") for c in p.ask({"cmd": "contacts"})["contacts"]), f"{p.name} meets Wren", 60)


def meet(a, b):
    """`a` invites `b`, on this machine."""
    code = a.cli("invite", "--address", f"127.0.0.1:{a.port}", "--name", a.name).stdout.strip()
    b.cli("accept", code, "--name", a.name)
    until(lambda: any(c.get("connected") and c["name"] == a.name for c in b.ask({"cmd": "contacts"})["contacts"]),
          f"{a.name} meets {b.name}", 60)


def contact_id(p, name):
    """The identity of the contact `p` calls `name`, or whose own name it is."""
    return next(c["identity"] for c in p.ask({"cmd": "contacts"})["contacts"]
                if name in (c.get("name"), c.get("suggested")))


def the_call(p):
    return (p.ask({"cmd": "call"}) or {}).get("call") or {}


def win_call():
    return win_ask({"cmd": "call"}).get("call") or {}


def groups(ask):
    return ask({"cmd": "groups"})


def group(ask, gid):
    return next((g for g in groups(ask)["groups"] if g["group"] == gid), None)


def offer(ask, gid):
    return next((o for o in groups(ask).get("offers") or [] if o["group"] == gid), None)


def answer(p, **more):
    """Answers the call ringing for `p`, saying it joins the group where it does."""
    req = {"cmd": "call-answer", **more}
    if the_call(p).get("joins"):
        req["join"] = True
    return p.ask(req)


def shown_as(gid):
    """How the window shows a group made for a call: its other people, as
    Wren names them, in the order group-members gives them."""
    ms = win_ask({"cmd": "group-members", "group": gid}).get("members") or []
    others = [m["name"] for m in ms if not m.get("you") and not m.get("left") and not m.get("taken_out")]
    return ", ".join(others[:2]) + f" and {len(others) - 2} others" if len(others) > 3 else ", ".join(others)


def roles(ask, gid):
    return {m["name"]: m["role"] for m in ask({"cmd": "group-members", "group": gid}).get("members") or []
            if not m.get("left")}


def y_of(name):
    """Where the row under Calls whose name starts with `name` is, from the top."""
    hit = [b for k, n, _, b in screen(boxes=True) if k == "Button" and n.startswith(name + ": ") and b[2] > 0]
    return hit[0][1] if hit else None


def end_window_call():
    """The window leaves the call it is on, as a person does."""
    if win_call().get("state") == "live":
        for name in ("Leave call", "End call"):
            if [1 for k, n, v in screen() if k == "Button" and n == name]:
                act("invoke", name)
                break
    if win_call():
        win_ask({"cmd": "call-end"})
    until(lambda: not win_call(), "the window's call over", 30)


def call_groups(c):
    root = c["root"]
    bo, cy, dee, ana = everyone = people(root, "cg", ("Bo", "Cy", "Dee", "Ana"))
    try:
        check("the service on the VM says api 3", win_ask({"cmd": "hello"}).get("api", 0) >= 3)
        # The VM no always-on device, whatever a part before made it
        # (settings does, for hosting): it is made one below, where the
        # hosts question is to be asked, and not before.
        if win_ask({"cmd": "recovery-sheet"}).get("hosts"):
            win_ask({"cmd": "host-off"})
            until(lambda: not win_ask({"cmd": "recovery-sheet"}).get("hosts"), "the VM no always-on device", 30)
        for p in (bo, cy, ana):
            window_meets(p)
        meet(ana, dee)
        win_ask({"cmd": "contact", "who": "Bo", "name": "Bobby"})
        # Cy has an always-on device, and Bo is not her contact.
        cy.ask({"cmd": "host", "addresses": [f"127.0.0.1:{cy.port}"]})
        until(lambda: says("Bobby"), "Bobby in the window", 30)

        # New group call, from New chat.
        drive.new_chat(3)
        until(lambda: says("New group call"), "the New group call dialog", 20)
        act("invoke", "Bobby")
        time.sleep(0.5)
        try:
            act("invoke", "Call")
            waited = False
        except RuntimeError:
            waited = True
        check("New group call: Call waits for two people", waited and bool(says("New group call")))
        act("invoke", "Cy")
        time.sleep(0.5)
        before = {g["group"] for g in groups(win_ask)["groups"]}
        act("invoke", "Call")
        made = lambda: [g for g in groups(win_ask)["groups"] if g.get("for_call") and g["group"] not in before]
        until(made, "a group made for the call", 30)
        g = made()[0]
        gid = g["group"]
        check(f"it makes a group made for the call, named by what each suggests, Wren first, never 'Bobby' "
              f"({g['name']})", g["name"] in ("Wren, Bo, Cy", "Wren, Cy, Bo") and "Bobby" not in g["name"])
        until(lambda: win_call().get("group") == gid, "the window calls it", 20)
        check("and calls it", win_call().get("state") in ("calling", "live"))

        # Bo, only offered, is rung by Wren, and answering joins him.
        until(lambda: the_call(bo).get("state") == "ringing", "Bo rung", 60)
        rb = the_call(bo)
        check("Bo, only offered, is rung in the group, by Wren, and answering joins it",
              rb.get("group") == gid and rb.get("joins") is True
              and (rb.get("caller") or {}).get("name") == "Wren" and rb.get("for_call") is True)
        check(f"who looks after it is Wren ({[m.get('name') for m in rb.get('admins') or []]})",
              [m.get("name") for m in rb.get("admins") or []] == ["Wren"])
        r = bo.ask({"cmd": "call-answer"})
        check("an answer without join is refused, and the call rings on",
              r.get("ok") is False and the_call(bo).get("state") == "ringing")
        answer(bo)
        until(lambda: group(bo.ask, gid), "Bo joins", 30)
        check("answering with join joins Bo to the group", True)

        # Cy: the hosts question.
        until(lambda: the_call(cy).get("state") == "ringing", "Cy rung", 60)
        check("Cy must be asked about her always-on device", (the_call(cy).get("reach") or {}).get("ask") is True)
        r = cy.ask({"cmd": "call-answer", "join": True})
        check(f"answered without the answer about it, it fails with the question, still ringing ({r.get('error')})",
              r.get("ok") is False and the_call(cy).get("state") == "ringing" and group(cy.ask, gid) is None)
        answer(cy, reach=False)
        until(lambda: group(cy.ask, gid), "Cy joins", 30)
        check("with reach false she joins, not sharing it",
              (group(cy.ask, gid).get("reach") or {}).get("shared") is False)
        until(lambda: the_call(cy).get("state") == "live", "Cy on the call", 30)
        shown = shown_as(gid)
        until(lambda: says(shown), "the call named as shown", 20)
        check(f"the window shows the group by Wren's names for its people ({shown})",
              sorted(shown.split(", ")) == ["Bobby", "Cy"])
        shot("windows-cg-1-live")
        for p in (bo, cy):
            p.ask({"cmd": "call-end"})
        end_window_call()

        # Ana rings Wren, in a group made for a call with Dee.
        g1 = ana.ask({"cmd": "group-create", "name": "Ana, Wren, Dee", "people": ["Wren", "Dee"],
                      "for_call": True})["group"]
        until(lambda: offer(win_ask, g1), "Wren offered Ana's group", 60)
        drive.uia("toasts-clear")
        ana.ask({"cmd": "call-start", "group": g1})
        until(lambda: win_call().get("state") == "ringing", "the window rings", 60)
        want = ["Group call with Dee", "Looked after by Ana", "Answering adds you to this group."]
        ok = until(lambda: all(says(w) for w in want) and says("Ana"), "the ringing screen's lines", 20)
        check("the ringing screen is headed by Ana and says a group call with Dee, who looks after it, and that "
              "answering adds Wren to it", bool(ok))
        check("and not 'Is calling you', nor who calls twice",
              not says("Is calling you") and not says("Ana is calling"))
        check("with Answer, and no question to ask", bool(says("Answer")) and not says("Answer and share it"))
        keep_shot("windows-cg-ringing")
        rings = until(lambda: [t for t in drive.toasts() if t[0] == "calls"], "the ring's toast", 30)
        check(f"its toast says a group call and who is calling ({rings[0][2]})",
              "Ana is calling" in rings[0][2] and any(l.startswith("Group call") for l in rings[0][2]))
        keep_shot("windows-cg-ringing-toast")
        # Decline on the toast: the list's offered rows have a Decline of their own.
        drive.press_on_banner("Decline")
        until(lambda: not win_call(), "declined", 30)
        time.sleep(2)
        check("Decline says no to the call, and the offer stays", offer(win_ask, g1) is not None)
        ana.ask({"cmd": "call-end"})

        # The window an always-on device: the question, on the ringing screen.
        win_ask({"cmd": "host", "addresses": [f"10.0.2.15:{drive.WIN_PORT}"]})
        until(lambda: (offer(win_ask, g1).get("reach") or {}).get("ask"), "the offer asks", 30)
        time.sleep(2)
        ana.ask({"cmd": "call-start", "group": g1})
        until(lambda: win_call().get("state") == "ringing", "the window rings again", 60)
        until(lambda: says("Answer and share it"), "the question's answers", 20)
        check("the hosts question is on the ringing screen, with its two answers and no plain Answer",
              bool(says("You have not connected with Dee")) and bool(says("Answer without sharing it"))
              and not [n for k, n, v in screen() if k == "Button" and n == "Answer"])
        keep_shot("windows-cg-ringing-asks")
        act("invoke", "Answer without sharing it")
        # The new always-on device's question, answered: not now.
        if says("with your groups?"):
            act("invoke", "Not now")
        until(lambda: group(win_ask, g1), "the window joins", 30)
        check("Answer without sharing it joins Wren, not sharing it",
              (group(win_ask, g1).get("reach") or {}).get("shared") is False)
        until(lambda: win_call().get("state") == "live", "the window on Ana's call", 30)
        check("and Wren is on the call", True)
        ana.ask({"cmd": "call-end"})
        end_window_call()

        # One never called here, and one Ana rings and gives up: missed.
        never = win_ask({"cmd": "group-create", "name": "Wren, Cy, Ana", "people": ["Cy", "Ana"],
                         "for_call": True})["group"]
        g2 = ana.ask({"cmd": "group-create", "name": "Ana, Wren, Bo", "people": ["Wren"],
                      "for_call": True})["group"]
        until(lambda: offer(win_ask, g2), "Wren offered Ana's second group", 60)
        ana.ask({"cmd": "call-start", "group": g2})
        until(lambda: win_call().get("state") == "ringing", "Ana's second group rings", 60)
        time.sleep(2)
        ana.ask({"cmd": "call-end"})
        until(lambda: not win_call(), "the ringing stops", 90)
        until(lambda: ((offer(win_ask, g2) or {}).get("last_call") or {}).get("how") == "missed", "missed", 30)
        check("a call given up before Wren answered is missed", True)
        act("invoke", "Chats")
        missed_row = until(lambda: says("Missed group call from Ana"), "the missed row under Calls", 30)
        check("Calls lists it, missed from Ana, with Join and Decline",
              bool(missed_row) and bool(says("Join")) and bool(says(drive.plain("Decline"))))
        names = [shown_as(g1), shown, shown_as(never)]
        time.sleep(1)
        missed_at = [b[1] for k, n, _, b in screen(boxes=True) if k == "Button" and "Missed group call from Ana" in n
                     and b[2] > 0]
        at = missed_at[:1] + [y_of(n) for n in names]
        names = ["missed"] + names
        print("calls:", list(zip(names, at)), flush=True)
        check(f"most recent call first, the one never called here last ({at})",
              None not in at and at == sorted(at) and len(set(at)) == 4)
        check("none of them among the chats", not [n for k, n, v in screen() if k == "ListItem" and n.startswith(shown)])
        # The list's foot in sight, for the picture.
        drive.wheel(10, x=320, y=500)
        keep_shot("windows-cg-calls-list")

        # Keep this group, on the one never called.
        nv = shown_as(never)
        act("invoke", f"{nv}: No calls on this device")
        drive.details()
        drive.press("Keep this group")
        until(lambda: says("Keep this group?"), "the Keep dialog", 15)
        name_field = [v for k, n, v in screen() if k == "Edit" and n == "Name"]
        check(f"Keep this group asks for a name, the one it was made with to start with ({name_field})",
              name_field == ["Wren, Cy, Ana"])
        check("and says that it cannot be undone", bool(says("This cannot be undone.")))
        shot("windows-cg-keep")
        act("set", "Name", "Book club")
        act("invoke", "Keep")
        until(lambda: (group(win_ask, never) or {}).get("for_call") is False, "kept", 30)
        kept = group(win_ask, never)
        check("Keep makes it an ordinary group, with the name given", kept["name"] == "Book club")
        until(lambda: [1 for k, n, v in screen() if k == "ListItem" and n.startswith("Book club")], "listed", 20)
        check("and it is listed with the chats, not under Calls", not says(f"{nv}: "))
        drive.close_details()

        # Make admin, in Bobby, Cy.
        act("invoke", "Chats")
        act("invoke", f"{shown}: ")
        drive.details()
        until(lambda: says("Owner"), "the roles", 20)
        check("each member's role is beside their name: Wren is the owner", bool(says("Owner")))
        drive.press("Make Cy an admin")
        until(lambda: says("Make Cy an admin?"), "the Make admin dialog", 15)
        check("Make admin says what an admin can do, and that it is not taken back",
              bool(says(f"An admin can add people to {shown}")) and bool(says("cannot be taken back")))
        act("invoke", "Make admin")
        until(lambda: roles(win_ask, gid).get("Cy") == "admin", "Cy an admin", 30)
        check("Make admin makes Cy an admin", True)
        until(lambda: roles(bo.ask, gid).get("Cy") == "admin", "Bo sees it", 60)
        check("and Bo sees it", True)
        until(lambda: says("Admin"), "her role shown", 20)
        check("her role is beside her name", not says("Make Cy an admin"))
        keep_shot("windows-cg-member-roles")
        drive.close_details()

        # Remove from calls: leaving, asked first.
        act("invoke", "Chats")
        time.sleep(0.5)
        click_on("Button", f"More about {shown}")
        time.sleep(0.8)
        keys("KEY_ENTER")
        until(lambda: says(f"Leave {shown}?"), "the leave question", 30)
        check("Remove from calls asks first, as leaving does", True)
        shot("windows-cg-remove")
        act("invoke", "Leave the group")
        until(lambda: group(win_ask, gid) is None, "left", 30)
        check("and leaves the group", not says(f"{shown}: "))
    finally:
        try:
            end_window_call()
        except Exception as e:
            print("after call_groups:", e, flush=True)
        for p in everyone:
            p.stop()


def call_add(c):
    root = c["root"]
    eli, fay, gus = everyone = people(root, "ca", ("Eli", "Fay", "Gus"))
    try:
        for p in everyone:
            window_meets(p)
        until(lambda: says("Gus"), "Gus in the window", 30)

        # A call between two.
        eli.ask({"cmd": "call-start", "who": "Wren"})
        until(lambda: win_call().get("state") == "ringing", "Eli rings the window", 60)
        first = win_call()["id"]
        act("invoke", "Answer")
        until(lambda: the_call(eli).get("state") == "live", "live", 30)
        until(lambda: says("Add people"), "Add people on the call", 20)
        check("a call between two has Add people among its buttons", not says("Who is in it"))
        act("invoke", "Add people")
        until(lambda: says("Add people to this call"), "the picker", 20)
        act("invoke", "Fay")
        time.sleep(0.5)
        act("invoke", "Add people")
        sheet = ("A group call with Eli and Fay is started, and this call ends. Everyone, Eli included, is rung and "
                 "joins by answering.")
        until(lambda: says("Start a group call?"), "the sheet", 20)
        check("one sheet says what happens, before anything is done",
              bool(says(sheet)) and win_call().get("group") is None and win_call().get("state") == "live")
        keep_shot("windows-cg-add-people")
        before = {g["group"] for g in groups(win_ask)["groups"]}
        act("invoke", "Start group call")
        made = lambda: [g for g in groups(win_ask)["groups"] if g.get("for_call") and g["group"] not in before]
        until(made, "a group made for the call", 30)
        gid = made()[0]["group"]
        check(f"on yes, a group made for the call holds the three ({made()[0]['name']})",
              made()[0]["members"] == 3 and made()[0]["name"] == "Wren, Eli, Fay")
        until(lambda: win_call().get("group") == gid, "the window calls the group", 30)
        check("the call between two ends, and the group's starts", win_call().get("id") != first)
        for p in (eli, fay):
            until(lambda: the_call(p).get("state") == "ringing" and the_call(p).get("group") == gid,
                  f"{p.name} rung in the group", 60)
        check("Eli, who was on the call, is rung in the group, and so is Fay; each joins by answering",
              the_call(eli).get("joins") is True and the_call(fay).get("joins") is True)
        for p in (eli, fay):
            answer(p)
            until(lambda: the_call(p).get("state") == "live", f"{p.name} on the group call", 30)
        call_id = win_call()["id"]
        shown = shown_as(gid)

        # Who is in it, and Add people there.
        until(lambda: says("Who is in it"), "Who is in it", 20)
        check("on a group call the button is Who is in it, and there is no Add people beside it",
              not [n for k, n, v in screen() if k == "Button" and n == "Add people"])
        act("invoke", "Who is in it")
        until(lambda: len(says("On the call")) >= 2, "who is on the call", 30)
        check("Who is in it lists Eli and Fay, each on the call", bool(says("Eli")) and bool(says("Fay")))
        keep_shot("windows-cg-who-is-in-it")
        act("invoke", "Add people")
        until(lambda: says(f"Add people to {shown}"), "the picker", 20)
        act("invoke", "Gus")
        time.sleep(0.5)
        act("invoke", "Add people")
        until(lambda: says(f"Add people to {shown}?"), "the sheet", 20)
        check("adding says that whoever is added can read what the group holds",
              bool(says(f"Gus can read what {shown} already holds, its messages and files.")))
        keep_shot("windows-cg-add-to-group")
        act("invoke", "Add and ring")
        until(lambda: the_call(gus).get("state") == "ringing", "Gus rung", 90)
        rd = the_call(gus)
        check("Gus is added and rung into the call under way, by Wren",
              rd.get("group") == gid and rd.get("joins") is True and rd.get("id") == call_id
              and (rd.get("caller") or {}).get("name") == "Wren")
        check("nobody else is rung again", all(the_call(p).get("state") == "live" for p in (eli, fay)))
        answer(gus)
        until(lambda: the_call(gus).get("state") == "live", "Gus on the call", 30)

        # Fay leaves the call: Ring rings her alone.
        fay.ask({"cmd": "call-end"})
        until(lambda: not the_call(fay), "Fay off the call", 30)
        act("invoke", "Who is in it")
        until(lambda: says("Ring Fay"), "Ring beside Fay", 60)
        check("Ring is beside Fay once she is off the call", True)
        keep_shot("windows-cg-ring")
        act("invoke", "Ring Fay")
        until(lambda: the_call(fay).get("state") == "ringing", "Fay rung again", 60)
        check("Ring rings her into the call under way",
              the_call(fay).get("id") == call_id and the_call(fay).get("group") == gid)
        check("and nobody else", all(the_call(p).get("state") == "live" for p in (eli, gus)))
        act("invoke", "Close")
        answer(fay)
        until(lambda: the_call(fay).get("state") == "live", "Fay back", 30)
        for p in (eli, fay, gus):
            p.ask({"cmd": "call-end"})
        end_window_call()

        # Eli's group call: Wren looks after nothing there.
        # Eli knows Fay too, so that the group he makes holds the three.
        meet(fay, eli)
        made_by_eli = eli.ask({"cmd": "group-create", "name": "Eli, Wren, Fay", "people": ["Wren", "Fay"],
                               "for_call": True})
        if "group" not in made_by_eli:
            raise RuntimeError(f"Eli's group-create: {made_by_eli}")
        bg = made_by_eli["group"]
        until(lambda: offer(win_ask, bg), "Wren offered Eli's group", 60)
        eli.ask({"cmd": "call-start", "group": bg})
        until(lambda: win_call().get("state") == "ringing", "Eli's group rings", 60)
        until(lambda: says("Answer"), "Answer", 20)
        act("invoke", "Answer")
        until(lambda: win_call().get("state") == "live", "Wren on Eli's call", 30)
        until(lambda: says("Who is in it"), "Who is in it", 30)
        act("invoke", "Who is in it")
        until(lambda: says("Only Eli can add people."), "who can add", 30)
        check("Wren, no admin there, is told who can add people", True)
        try:
            act("invoke", "Add people")
            greyed = False
        except RuntimeError:
            greyed = True
        check("and Add people cannot be pressed", greyed)
        keep_shot("windows-cg-not-an-admin")
        act("invoke", "Close")
        eli.ask({"cmd": "call-end"})
        end_window_call()
    finally:
        try:
            end_window_call()
        except Exception as e:
            print("after call_add:", e, flush=True)
        for p in everyone:
            p.stop()
