#!/usr/bin/env python3
"""Replies of real services on this machine to what the typed records'
first piece reads, kept for the tests that read them both ways
(tests/Cardinal.Core.Tests/replies), where a drive of the window does not
reach: replies with what is said in reply, reactions, an edit, a picture,
a group's messages from others, a contact introduced, a call ringing, live
and ended, between two and in a group. Three services (Ana, Bo, Cy) of
CARDINAL_BIN, on loopback, with homes of their own; nothing else is
touched.

    CARDINAL_BIN=<cardinal> scripts/capture_replies.py <file>

Each line: the request's name, its message and the reply, in hex; each
different one once.
"""
import os
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import drive  # noqa: E402
import wire  # noqa: E402

OUT = Path(sys.argv[1])
seen = set(tuple(l.split("\t")[1:3]) for l in OUT.read_text().splitlines()) if OUT.exists() else set()


def raw(p, req):
    """One request, one page, as its bytes went and came; kept."""
    msg = wire.encode_request(req)
    s = socket.socket(socket.AF_UNIX, socket.SOCK_SEQPACKET)
    try:
        s.connect(str(p.home / "control.sock"))
        s.send(msg)
        got = s.recv(wire.MAX + 1)
    finally:
        s.close()
    key = (msg.hex(), got.hex())
    if key not in seen:
        seen.add(key)
        with open(OUT, "a") as f:
            f.write(f"{req['cmd']}\t{key[0]}\t{key[1]}\n")
    return wire.decode_reply(req["cmd"], got)


def look(p):
    """Everything the slice reads, of one service, as it is now."""
    raw(p, {"cmd": "hello"})
    raw(p, {"cmd": "call"})
    them = raw(p, {"cmd": "conversations"})
    for c in them.get("conversations") or []:
        raw(p, {"cmd": "messages", "who": c["id"]})
    groups = raw(p, {"cmd": "groups"})
    for g in groups.get("groups") or []:
        raw(p, {"cmd": "messages", "group": g["group"]})
    raw(p, {"cmd": "contacts"})
    top = raw(p, {"cmd": "files", "path": ""})
    for f in top.get("files") or []:
        if f.get("folder"):
            inside = raw(p, {"cmd": "files", "path": f["name"]})
            for g in inside.get("files") or []:
                if g.get("folder"):
                    raw(p, {"cmd": "files", "path": f"{f['name']}/{g['name']}"})


def until(f, what, secs=30):
    return drive.until(f, what, secs)


def ask(p, req):
    """A request that must be done, by name, as the drives ask."""
    r = p.ask(req)
    if not r.get("ok", True):
        raise RuntimeError(f"{p.name}: {req['cmd']}: {r.get('error')}")
    return r


def main():
    root = tempfile.mkdtemp(prefix="cwr")
    people = []
    try:
        ana, bo, cy = people = [drive.Person(root, n) for n in ("Ana", "Bo", "Cy")]
        for p in people:
            p.cli("init", "--yes", "--name", p.name)
        look(ana)
        # Ana uses Bo's invitation and Cy's; Bo and Cy are introduced later.
        for p in (bo, cy):
            code = p.cli("invite", "--address", f"127.0.0.1:{p.port}", "--name", p.name).stdout.strip()
            ask(ana, {"cmd": "accept", "code": code})
        def contact(a, name):
            return until(lambda: next((c for c in a.ask({"cmd": "conversations"}).get("conversations") or []
                                       if c["name"] == name and c.get("connected")), None), f"{a.name} meets {name}", 60)
        anas_bo, anas_cy = contact(ana, "Bo"), contact(ana, "Cy")
        bos_ana = contact(bo, "Ana")
        look(ana)
        # Said, said back in reply, reacted to, edited, with a picture.
        ask(bo, {"cmd": "say", "who": bos_ana["id"], "text": "Hello from Bo"})
        first = until(lambda: next((m for m in ana.ask({"cmd": "messages", "who": anas_bo["id"]}).get("messages") or []
                                    if m["text"] == "Hello from Bo"), None), "Bo's message at Ana's")
        look(ana)
        picture = Path(root) / "dot.png"
        picture.write_bytes(bytes.fromhex(
            "89504e470d0a1a0a0000000d4948445200000001000000010806000000"
            "1f15c4890000000d49444154789c6360f8cf00000301010018dd8db00000000049454e44ae426082"))
        ask(ana, {"cmd": "say", "who": anas_bo["id"], "text": "And back, in reply", "reply_to": first["id"]})
        ask(ana, {"cmd": "say", "who": anas_bo["id"], "text": "", "attach": [str(picture)]})
        ask(ana, {"cmd": "react", "who": anas_bo["id"], "id": first["id"], "text": "👍"})
        mine = until(lambda: next((m for m in ana.ask({"cmd": "messages", "who": anas_bo["id"]}).get("messages") or []
                                   if m["text"] == "And back, in reply"), None), "Ana's reply")
        ask(ana, {"cmd": "edit-message", "who": anas_bo["id"], "id": mine["id"], "text": "And back, in reply (edited)"})
        until(lambda: any(m["text"].endswith("(edited)") for m in bo.ask({"cmd": "messages", "who": bos_ana["id"]})
                          .get("messages") or []), "the edit at Bo's")
        ask(bo, {"cmd": "mark-read", "who": bos_ana["id"]})
        time.sleep(2)
        for p in people:
            look(p)
        # A group of the three: offered, joined, and spoken in by the others.
        made = ask(ana, {"cmd": "group-create", "name": "Walk", "people": [anas_bo["id"], anas_cy["id"]]})
        for p in (bo, cy):
            offer = until(lambda: next(iter(p.ask({"cmd": "groups"}).get("offers") or []), None), f"the offer at {p.name}'s", 60)
            look(p)
            ask(p, {"cmd": "group-join", "group": offer["group"], "reach": False})
        def in_walk(p):
            return until(lambda: next((g for g in p.ask({"cmd": "groups"}).get("groups") or [] if g["name"] == "Walk"), None),
                         f"Walk at {p.name}'s", 60)
        walks = {p.name: in_walk(p) for p in people}
        ask(bo, {"cmd": "say", "group": walks["Bo"]["group"], "text": "Bo in Walk"})
        ask(cy, {"cmd": "say", "group": walks["Cy"]["group"], "text": "Cy in Walk"})
        until(lambda: len(ana.ask({"cmd": "messages", "group": made["group"]}).get("messages") or []) >= 2,
              "the group's messages at Ana's", 60)
        for p in people:
            look(p)
        # Files: one shared with Bo, one in the group's folder.
        note = Path(root) / "note.txt"
        note.write_text("a note\n")
        ask(ana, {"cmd": "put", "from": str(note), "to": "People/Bo"})
        ask(ana, {"cmd": "put", "from": str(note), "to": "Groups/Walk"})
        time.sleep(2)
        look(ana)
        # A call between two: ringing, live, ended.
        ask(ana, {"cmd": "call-start", "who": anas_bo["id"], "format_names": ["voice 1"]})
        until(lambda: (bo.ask({"cmd": "call"}).get("call") or {}).get("state") == "ringing", "the ring at Bo's")
        look(ana)
        look(bo)
        ask(bo, {"cmd": "call-answer", "format_names": ["voice 1"]})
        until(lambda: (ana.ask({"cmd": "call"}).get("call") or {}).get("state") == "live", "the call live")
        time.sleep(2)
        raw(ana, {"cmd": "call"})
        raw(bo, {"cmd": "call"})
        ask(ana, {"cmd": "call-end"})
        until(lambda: not bo.ask({"cmd": "call"}).get("call"), "the call over at Bo's")
        raw(ana, {"cmd": "call"})
        raw(bo, {"cmd": "call"})
        # And in the group: rung, answered by one, missed by the other.
        ask(ana, {"cmd": "call-start", "group": made["group"]})
        until(lambda: (bo.ask({"cmd": "call"}).get("call") or {}).get("state") == "ringing", "the group's ring at Bo's", 60)
        raw(bo, {"cmd": "call"})
        raw(cy, {"cmd": "call"})
        ask(bo, {"cmd": "call-answer"})
        until(lambda: (bo.ask({"cmd": "call"}).get("call") or {}).get("state") == "live", "Bo on the group's call", 60)
        time.sleep(3)
        for p in people:
            raw(p, {"cmd": "call"})
        ask(ana, {"cmd": "call-end"})
        bo.ask({"cmd": "call-end"})
        time.sleep(3)
        for p in people:
            look(p)
        print(f"{len(seen)} replies kept in {OUT}")
    finally:
        for p in people:
            p.stop()
        subprocess.run(["rm", "-rf", root])


if __name__ == "__main__":
    main()
