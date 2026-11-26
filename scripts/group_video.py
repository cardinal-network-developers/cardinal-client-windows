#!/usr/bin/env python3
"""A group video call (basics/video.md, "Groups") between the window on the
Windows VM ("Wren") and three services on this machine, Ana, Bo and Cy,
each with no window but the service's own interface (call-media), as
video.py's Sam. Each sends GStreamer's test pictures, a pattern of its own,
at both sizes (320x180 small, 960x540 large, VP8 in RTP) and a test tone as
its voice, Opus, only while it "speaks": no camera and no microphone is
opened anywhere. The window's camera is its test picture
(CARDINAL_UI_CAMERA=test).

Seeing video is the person's choice: answered, the window shows the three by
name and initial and asks nobody for any picture. Nobody is asked until a
camera is on (basics/video.md, "Cameras"): with every camera off nothing
asks; Ana's side saying its camera is on (call-media `{0: 7, 1: 1}`), the
quiet line asks "Ana is sharing video. Show?", and Show answers it. Then, everyone speaking alike, the window shows the three in a grid, each named
as its service names the voice (`call`'s `voices`). Bo and Cy fall silent:
Ana is large and asked for large, Bo and Cy small along the bottom, asked
for small, as each one's service says to it (`asked`). The window's camera
goes on, Ana asking it for large and Bo for small, each keeping a shape of
their own (4:3 and 9:16): each gets that size, of the whole 16:9 picture
whatever their shapes, and the window's self-view sits on the
corner of Ana's face with the yellow reticle around what both see. Cy,
clicked, is pinned: large though silent, and the self-view moves to her
corner. Let go, everyone speaking, a grid again. Bo's camera off: his face
says so and shows no picture, and nothing asks. Hide video: nobody is asked
for anything again, and with the window's own camera on nothing asks; its
camera off, the line asks; on again, the faces show by themselves. Throughout, a face's name tag is never under the call's
buttons, which are one compact row on the bottom of the faces.

    scripts/group_video.py [Cardinal.msi | cardinal-win.zip]

Needs gst-launch-1.0 here, and CARDINAL_BIN a service with group pictures
and voices (node c847ea6 or later).
"""
import re
import shutil
import socket
import subprocess
import sys
import tempfile
import threading
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import drive
import wire
from drive import Person, act, check, click, ps, results, screen, shot, until, win_ask
from video import VIDEO, setup

FMT = bytes.fromhex(VIDEO)
PICTURE = ("videotestsrc is-live=true pattern={pattern} ! video/x-raw,width={w},height={h},framerate=15/1 ! "
           "vp8enc deadline=1 cpu-used=8 target-bitrate={rate} keyframe-max-dist=15 ! "
           "rtpvp8pay mtu=1000 pt=96 ! rtpstreampay ! fdsink fd=1")
TONE = ("audiotestsrc is-live=true wave=sine freq={hz} volume=0.4 ! audio/x-raw,rate=48000,channels=1 ! "
        "opusenc frame-size=20 bitrate=32000 ! rtpopuspay pt=111 ! rtpstreampay ! fdsink fd=1")


def vp8_key_size(packet):
    """The width and height a VP8 key picture says, from the first packet of
    one (RFC 7741 descriptor, then RFC 6386's frame header); None otherwise."""
    p = rtp_payload(packet)
    if not p:
        return None
    d, at = p[0], 1
    if d & 0x80:
        x, at = p[1], 2
        if x & 0x80:
            at += 2 if p[at] & 0x80 else 1
        if x & 0x40:
            at += 1
        if x & 0x30:
            at += 1
    if not d & 0x10 or (d & 0x07) != 0:
        return None
    v = p[at:]
    if len(v) < 10 or v[0] & 1 or v[3:6] != b"\x9d\x01\x2a":
        return None
    return int.from_bytes(v[6:8], "little") & 0x3fff, int.from_bytes(v[8:10], "little") & 0x3fff


def rtp_payload(p):
    """An RTP packet's payload: past its header, CSRCs and extension."""
    at = 12 + 4 * (p[0] & 0x0F)
    if p[0] & 0x10:
        at += 4 + 4 * int.from_bytes(p[at + 2:at + 4], "big")
    end = len(p) - (p[-1] if p[0] & 0x20 else 0)
    return p[at:end]


class Media:
    """One person's call-media connection, as a window on a group call: their
    pictures at both sizes, their voice while they speak, their viewport, and
    the level they ask of the window's person; and what comes back."""

    def __init__(self, person, pattern, hz):
        self.name = person.name
        self.s = socket.socket(socket.AF_UNIX, socket.SOCK_SEQPACKET)
        self.s.connect(str(person.home / "control.sock"))
        self.s.send(wire.encode_request({"cmd": "call-media"}))
        said = wire.decode_reply("call-media", self.s.recv(wire.MAX + 1))
        if not said["ok"]:
            raise RuntimeError(f"{self.name} call-media: {said['error']}")
        self.lock = threading.Lock()
        self.stop = False
        self.speaking = True
        self.seq = 0
        self.asked = None
        self.keys = 0
        self.view = None
        self.levels = {}
        self.got = {1: 0, 2: 0}
        # The sizes of the key pictures that came of the window's, by size.
        self.shapes = {1: set(), 2: set()}
        self.voices = set()
        self.procs = []
        threading.Thread(target=self.listen, daemon=True).start()
        for size, (w, h, rate) in ((1, (320, 180, 150000)), (2, (960, 540, 900000))):
            self.pipe(PICTURE.format(pattern=pattern, w=w, h=h, rate=rate),
                      lambda p, size=size: self.send({0: 2, 1: p, 2: FMT, 4: size}))
        self.pipe(TONE.format(hz=hz), self.voice)
        threading.Thread(target=self.again, daemon=True).start()

    def send(self, frame):
        with self.lock:
            try:
                self.s.send(wire.encode(frame))
            except OSError:
                pass

    def voice(self, p):
        """A frame of their voice, numbered only as frames go, while they speak."""
        if not self.speaking:
            return
        opus = rtp_payload(p)
        self.send({0: 1, 1: self.seq.to_bytes(4, "big") + opus})
        self.seq += 1

    def pipe(self, line, each):
        g = subprocess.Popen(["gst-launch-1.0", "-q", *line.split()], stdout=subprocess.PIPE,
                             stderr=subprocess.DEVNULL)
        self.procs.append(g)

        def read():
            out = g.stdout
            while not self.stop:
                head = out.read(2)
                if len(head) < 2:
                    return
                each(out.read(int.from_bytes(head, "big")))
        threading.Thread(target=read, daemon=True).start()

    def again(self):
        """Their viewport and their levels, said again while the call lasts."""
        while not self.stop:
            if self.view:
                self.send({0: 3, 1: self.view[0], 2: self.view[1]})
            for voice, level in list(self.levels.items()):
                self.send({0: 4, 1: level, 3: voice})
            time.sleep(2)

    def camera(self, on):
        """Their camera on or off, as a window says it (basics/video.md, "Cameras")."""
        self.send({0: 7, 1: 1 if on else 0})

    def ask_level(self, voice, level, view):
        self.view = view
        self.levels[voice] = level
        self.send({0: 3, 1: view[0], 2: view[1]})
        self.send({0: 4, 1: level, 3: voice})

    def listen(self):
        while True:
            try:
                msg = self.s.recv(wire.MAX + 1)
            except OSError:
                return
            if not msg:
                return
            try:
                v = wire.decode(msg)
            except wire.Malformed:
                continue
            kind = v.get(0)
            if kind == 5:
                self.asked = (v.get(1) == 1, v.get(2) == 1)
            elif kind == 6:
                self.keys += 1
            elif kind in (1, 2, 3) and isinstance(v.get(3), bytes):
                self.voices.add(v[3])
                if kind == 2 and v.get(2) == FMT and v.get(4) in (1, 2):
                    self.got[v[4]] += 1
                    if isinstance(v.get(1), bytes) and (k := vp8_key_size(v[1])):
                        self.shapes[v[4]].add(k)

    def close(self):
        self.stop = True
        for g in self.procs:
            g.kill()
            g.wait()
        self.s.close()


def faces():
    """The faces the window shows: by name, (what a screen reader hears, box)."""
    out = {}
    for kind, name, _, box in screen(boxes=True):
        m = re.match(r"(.+): camera(?:, (large|small|not shown)| off)(, pinned)?$", name)
        if kind == "Image" and m:
            out[m[1]] = (name, box)
    return out


def level(f, who):
    """How large a face is asked for, or "off" while their camera is."""
    if who not in f:
        return None
    said = f[who][0]
    return "off" if ": camera off" in said else said.split(": camera, ")[1].split(",")[0]


def mine():
    return next((b for k, n, _, b in screen(boxes=True) if n == "Your camera" and b[2] > 0), None)


def tags_under_buttons():
    """The faces whose name tags a button of the call's row covers: their names."""
    s = screen(boxes=True)
    names = {n for n in faces()}
    tags = [(n, b) for k, n, _, b in s if k == "Text" and n in names and b[2] > 0]
    buttons = [b for k, n, _, b in s if k == "Button" and n in ("Mute", "Camera", "Hide video", "Show video",
                                                                "Who is in it", "Leave call") and b[2] > 0]
    meet = lambda a, b: a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]
    return [n for n, t in tags if any(meet(t, b) for b in buttons)]


def on_corner(face_box, own):
    """The self-view on the face's lower right corner, 14 in from its edges."""
    x, y, w, h = face_box
    return abs(own[0] + own[2] + 14 - (x + w)) <= 3 and abs(own[1] + own[3] + 14 - (y + h)) <= 3


def yellow(png, box):
    """How many pixels of `box` in a screenshot are the reticle's yellow."""
    from PIL import Image
    im = Image.open(png).convert("RGB")
    x, y, w, h = box
    n = 0
    for j in range(y, y + h):
        for i in range(x, x + w):
            r, g, b = im.getpixel((i, j))
            n += r > 190 and 150 < g < 240 and b < 120
    return n


def main():
    build = sys.argv[1] if len(sys.argv) > 1 else None
    root = tempfile.mkdtemp(prefix="cwg")
    people, media = [], []
    capture = None
    try:
        drive.fresh(build)
        # With DRIVE_CAPTURE, the replies the typed records read are kept (drive.Capture).
        capture = drive.Capture()
        q = "[char]34"
        ps(rf"Set-Content C:\Users\cardinal\camera-test.cmd -Encoding ascii -Value "
           rf"('@set CARDINAL_UI_CAMERA=test', ('@start ' + {q} + {q} + ' ' + {q} + '{drive.APP}' + {q}))")
        ps(r"powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 C:\Users\cardinal\camera-test.cmd")
        until(lambda: drive.says("Welcome to Cardinal"), "the welcome page", 60)
        setup()
        ana, bo, cy = people = [Person(root, n) for n in ("Ana", "Bo", "Cy")]
        for p in people:
            p.cli("init", "--yes", "--name", p.name)
            # Each invites the window's person; connections start from the VM.
            win_ask({"cmd": "accept", "code": p.cli("invite", "--address", f"10.0.2.2:{p.port}", "--name", p.name)
                     .stdout.strip()})
        for i, a in enumerate(people):
            for b in people[i + 1:]:
                code = a.cli("invite", "--address", f"127.0.0.1:{a.port}", "--name", a.name).stdout.strip()
                b.cli("accept", code, "--name", a.name)
        until(lambda: all(sum(c["connected"] for c in p.ask({"cmd": "contacts"})["contacts"]) == 3 for p in people),
              "everyone meets everyone", 90)
        names = {c["name"].lower(): c["name"] for c in win_ask({"cmd": "contacts"})["contacts"]}
        g = win_ask({"cmd": "group-create", "name": "Family", "people": [names["ana"], names["bo"], names["cy"]]})["group"]
        for p in people:
            until(lambda: any(o["group"] == g for o in p.ask({"cmd": "groups"})["offers"]), f"{p.name} offered", 60)
            p.ask({"cmd": "group-join", "group": g})
        until(lambda: all(len(p.ask({"cmd": "group-members", "group": g})["members"]) == 4 for p in people),
              "everyone sees everyone in Family", 60)
        check("the window's person and three on this machine are in Family", True)

        ana.ask({"cmd": "call-start", "group": g})
        until(lambda: drive.says("Answer"), "the window rings", 30)
        act("invoke", "Answer")
        for p in (bo, cy):
            until(lambda: (p.ask({"cmd": "call"})["call"] or {}).get("state") == "ringing", f"{p.name} rung", 20)
            p.ask({"cmd": "call-answer"})
        until(lambda: all((p.ask({"cmd": "call"})["call"] or {}).get("state") == "live" for p in people),
              "four are live", 30)
        until(lambda: drive.says("Camera"), "the Camera button", 20)
        check("a group's call in the window shows a Camera button, Show video and room for faces",
              bool(drive.says("Camera")) and bool(drive.says("Show video")))
        media = [Media(ana, 0, 440), Media(bo, 18, 550), Media(cy, 24, 660)]
        ma, mb, mc = media

        # Before yes: faces by name, none shown, nobody asked for a picture.
        f = until(lambda: (lambda f: f if {"Ana", "Bo", "Cy"} <= set(f) else None)(faces()),
                  "three faces, named, before yes", 60)
        time.sleep(5)
        f = faces()
        check(f"before yes, each face is named, its camera off, and not shown ({sorted(v[0] for v in f.values())})",
              all(level(f, n) == "off" for n in ("Ana", "Bo", "Cy")))
        check(f"before yes, nobody is asked for a picture ({[m.asked for m in media]})",
              all(m.asked in (None, (False, False)) for m in media))
        check("every camera off: no quiet line at the start of the call",
              not drive.says("is sharing video") and not drive.says("is not shown. Show?"))
        shot("gv-0-before-yes")
        # Ana's camera comes on: the window asks.
        ma.camera(True)
        until(lambda: drive.says("Ana is sharing video. Show?"), "the quiet line once Ana's camera is on", 30)
        check("Ana's camera on: the window asks 'Ana is sharing video. Show?'", True)
        shot("gv-0b-ana-sharing")
        act("invoke", "Show")
        mb.camera(True)
        mc.camera(True)

        # Everyone speaking alike: a grid of three, each named from `voices`.
        f = until(lambda: (lambda f: f if {"Ana", "Bo", "Cy"} <= set(f) else None)(faces()),
                  "three faces, named", 60)
        voices = (win_ask({"cmd": "call"}).get("call") or {}).get("voices") or []
        print("voices:", [(v.get("name"), v.get("voice")) for v in voices], flush=True)
        check(f"the window names each face as its service names the voice ({sorted(f)})",
              {"Ana", "Bo", "Cy"} <= {v.get("name") for v in voices})
        time.sleep(4)
        f = faces()
        print("grid:", f, flush=True)
        boxes = [f[n][1] for n in ("Ana", "Bo", "Cy")]
        check("all speaking alike, the three are a grid, alike in size",
              len({(b[2], b[3]) for b in boxes}) == 1)
        until(lambda: all(m.asked and any(m.asked) for m in media), "each asked for a size", 20)
        check(f"Show video, and each of them is asked for a picture by the window ({[m.asked for m in media]})", True)
        check("no quiet line once shown", not drive.says("is sharing video") and not drive.says("is not shown. Show?"))
        f = faces()
        drive.move(f["Ana"][1][0] + 20, f["Ana"][1][1] + 20)
        time.sleep(1)
        # Looked at once, while the buttons are out: faded, they cover nothing.
        under = tags_under_buttons()
        shot("gv-1-grid")
        check(f"the call's buttons cover no face's name tag ({under})", not under)
        # Who is in it is in the compact row, which fits over the faces, and
        # nothing is stacked below them; its list opens over the call.
        s_ = screen(boxes=True)
        row = {n: b for k, n, _, b in s_ if k == "Button" and b[2] > 0
               and n in ("Mute", "Camera", "Hide video", "Who is in it", "Leave call")}
        room = [b for _, b in faces().values()]
        left, right = min(b[0] for b in room), max(b[0] + b[2] for b in room)
        who = row.get("Who is in it")
        check(f"Who is in it is in the compact row ({who}, {row.get('Mute')})",
              who is not None and "Mute" in row and abs(who[1] - row["Mute"][1]) < 12)
        check(f"and the row fits within the faces ({left}..{right}: {sorted(b[0] for b in row.values())})",
              min(b[0] for b in row.values()) >= left - 2 and max(b[0] + b[2] for b in row.values()) <= right + 2)
        check("nothing is stacked below the faces: no Add people button, no list of people",
              not [n for k, n, _, b in s_ if k == "Button" and n == "Add people"] and not drive.says("On the call"))
        act("invoke", "Who is in it")
        until(lambda: len(drive.says("On the call")) >= 3, "who is in it, over the call", 20)
        check("Who is in it opens over the call, each of the three on it, with Add people",
              bool(drive.says("Add people")))
        shot("gv-who-is-in-it")
        act("invoke", "Close")
        time.sleep(1)

        # Bo and Cy fall silent: Ana has the floor.
        mb.speaking = mc.speaking = False
        f = until(lambda: (lambda f: f if level(f, "Ana") == "large" and level(f, "Bo") == "small"
                           and level(f, "Cy") == "small" else None)(faces()), "Ana large", 30)
        a, b = f["Ana"][1], f["Bo"][1]
        check(f"speaking, Ana is large in the window ({a[2]}x{a[3]}), Bo and Cy small ({b[2]}x{b[3]})",
              a[2] > 3 * b[2] and b[1] >= a[1] + a[3])
        until(lambda: ma.asked == (True, True) or ma.asked == (False, True), "Ana asked for large", 15)
        until(lambda: mb.asked == (True, False) and mc.asked == (True, False), "Bo and Cy asked for small", 15)
        check(f"Ana's service is asked for large ({ma.asked}), Bo's and Cy's for small only ({mb.asked}, {mc.asked})",
              True)

        # The window's camera on: Ana asks it for large, keeping a 4:3 shape;
        # Bo for small, keeping a phone's. Their union is 4:3, not the whole.
        act("invoke", "Camera")
        own = until(lambda: mine(), "the self-view", 20)
        # The window's voice, as Ana's service passes on its viewport: none of the others'.
        others = {bytes.fromhex(v["voice"]) for v in voices if v.get("name") in ("Bo", "Cy")}
        wren = until(lambda: next(iter(ma.voices - others), None), "the window's voice at Ana's", 30)
        ma.ask_level(wren, 2, (4, 3))
        mb.ask_level(wren, 1, (9, 16))
        until(lambda: ma.got[2] > 40, "the window's large pictures at Ana's", 40)
        until(lambda: mb.got[1] > 40, "the window's small pictures at Bo's", 40)
        check(f"the window sends large to Ana ({ma.got[2]} packets) and small to Bo ({mb.got[1]})",
              ma.got[1] == 0 or ma.got[2] > ma.got[1])
        check(f"Bo is given no large of it ({mb.got[2]})", mb.got[2] == 0)
        until(lambda: ma.shapes[2] and mb.shapes[1], "key pictures of the window's at Ana's and Bo's", 20)
        every = ma.shapes[2] | mb.shapes[1]
        check(f"each gets the whole 16:9 picture whatever its shape: large 960 by 540 to Ana's 4:3, "
              f"small 320 by 180 to Bo's 9:16 ({sorted(ma.shapes[2])}, {sorted(mb.shapes[1])})",
              ma.shapes[2] == {(960, 540)} and mb.shapes[1] == {(320, 180)}
              and all(abs(w / h - 16 / 9) < 0.02 for w, h in every))
        time.sleep(4)
        f, own = faces(), mine()
        print("speaker:", f, "self-view", own, flush=True)
        check(f"the self-view sits on the lower right corner of Ana's face ({own} on {f['Ana'][1]})",
              on_corner(f["Ana"][1], own))
        shot("gv-2-ana-speaking")
        n = yellow(drive.OUT / "gv-2-ana-speaking.png", own)
        check(f"Ana and Bo keep different shapes: the reticle shows in the self-view ({n} yellow pixels)", n > 20)
        check(f"key pictures were asked of the senders as their sizes started ({[m.keys for m in media]})",
              all(m.keys > 0 for m in media))

        # Cy pinned: large though silent; the self-view goes to her corner.
        x, y, w, h = f["Cy"][1]
        click(x + w // 2, y + h // 2)
        f = until(lambda: (lambda f: f if f.get("Cy") and f["Cy"][0].endswith(", pinned")
                           and level(f, "Cy") == "large" else None)(faces()), "Cy pinned", 15)
        check("clicked, Cy is pinned and large, though Ana speaks", level(f, "Ana") == "small")
        until(lambda: mc.asked and mc.asked[1], "Cy asked for large", 15)
        check(f"Cy's service is now asked for large ({mc.asked})", True)
        time.sleep(3)
        f, own = faces(), mine()
        check(f"the self-view moved to Cy's corner ({own} on {f['Cy'][1]})", on_corner(f["Cy"][1], own))
        shot("gv-3-cy-pinned")

        # Let go, where her face is now, everyone speaking: a grid again, the
        # self-view on its lowest right face.
        x, y, w, h = f["Cy"][1]
        click(x + w // 2, y + h // 2)
        until(lambda: not any(v[0].endswith(", pinned") for v in faces().values()), "Cy let go", 15)
        mb.speaking = mc.speaking = True
        f = until(lambda: (lambda f: f if len({(v[1][2], v[1][3]) for v in f.values()}) == 1 and len(f) == 3
                           and not any(v[0].endswith("pinned") for v in f.values()) else None)(faces()),
                  "a grid again", 40)
        time.sleep(3)
        f, own = faces(), mine()
        low = max(f.values(), key=lambda v: (v[1][1] + v[1][3], v[1][0] + v[1][2]))[1]
        check(f"let go, a grid again, the self-view on its lowest right face ({own} on {low})", on_corner(low, own))
        shot("gv-4-grid-camera")

        drive.move(low[0] + 20, low[1] + 20)
        time.sleep(1)
        under = tags_under_buttons()
        check(f"in the grid too, the buttons cover no name tag ({under})", not under)
        # Bo's camera off: his face says so and shows nothing of his; nothing asks.
        mb.camera(False)
        f = until(lambda: (lambda f: f if level(f, "Bo") == "off" else None)(faces()), "Bo's camera off", 20)
        time.sleep(1)
        shot("gv-5-bo-camera-off")
        check(f"Bo's camera off: his face says so ({f['Bo'][0]}), and nothing asks",
              not drive.says("is sharing video"))
        act("invoke", "Hide video")
        until(lambda: all(m.asked in (None, (False, False)) for m in media), "nobody asked after Hide", 20)
        f = faces()
        check(f"Hide video: nobody is asked for a picture, no face is shown ({[m.asked for m in media]})",
              all(level(f, n) in ("not shown", "off") for n in ("Ana", "Bo", "Cy")))
        time.sleep(2)
        check("hidden, the window's own camera on: nothing asks, though Ana's and Cy's are on",
              not drive.says("is sharing video"))
        act("invoke", "Camera")
        until(lambda: drive.says("Ana and Cy are sharing video. Show?"), "the line, own camera off", 20)
        check("the window's camera off: it asks 'Ana and Cy are sharing video. Show?'", True)
        shot("gv-6-asked-own-camera-off")
        act("invoke", "Camera")
        until(lambda: all(m.asked and any(m.asked) for m in (ma, mc)), "Ana and Cy asked again by themselves", 20)
        f = faces()
        check(f"its camera on again: the faces show by themselves, nothing asks ({sorted(v[0] for v in f.values())})",
              not drive.says("is sharing video") and level(f, "Ana") in ("large", "small"))
        shot("gv-7-own-camera-shows")

        sound = (win_ask({"cmd": "call"}).get("call") or {}).get("frames") or {}
        check(f"the call's frames came on beside it ({sound})", (sound.get("in") or 0) > 0)
        act("invoke", "Leave call")
        for p in people:
            p.ask({"cmd": "call-end"})
        until(lambda: not drive.says("Camera"), "the call gone", 30)
        check("the call ends", True)
    except (TimeoutError, RuntimeError, KeyError) as e:
        check(f"stopped: {e!r}", False)
        shot("gv-stopped")
    finally:
        if capture:
            capture.end()
        for m in media:
            m.close()
        for p in people:
            p.stop()
        ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force")
        shutil.rmtree(root, ignore_errors=True)
    failed = [w for w, ok in results if not ok]
    print(f"{len(results) - len(failed)} passed, {len(failed)} failed")
    return 1 if failed or not results else 0


if __name__ == "__main__":
    sys.exit(main())
