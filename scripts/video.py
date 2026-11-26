#!/usr/bin/env python3
"""A video call between the window on the Windows VM and a service on this
machine ("Sam"), as drive.py runs: Sam's side is no window but the service's
own interface (call-media), sending GStreamer's test picture as VP8 in RTP
(videotestsrc ! vp8enc ! rtpvp8pay mtu=1000 pt=96, as the GTK client does)
and keeping what comes back, which GStreamer then decodes. The window's
camera is its test picture (CARDINAL_UI_CAMERA=test): no camera is opened.
Viewports (basics/video.md): the window says the shape of the room it shows
Sam's picture in, and fills it, cropped, with no bars; told Sam's (a phone
held upright, 9:16), its corner picture is cut to it.

Seeing video is the person's choice each call (basics/video.md, "Turning it
off"): the call rings as video, and Answer takes voice alone, so Sam's
service sends the window none of Sam's video, which is measured on both
services (contact-status bytes, Sam's sent and the window's received) before
Show. Nobody is asked until a camera is on (basics/video.md, "Cameras"):
with Sam's camera off nothing asks at the start of the call; Sam's side
saying its camera is on (call-media `{0: 7, 1: 1}`), the quiet line asks
"Sam is sharing video. Show?"; Show answers again taking video, and it
comes; Hide video answers again with voice, and it stops, the line asking
again. Sam's camera on, Sam's service takes the window's video itself, so
the window's camera, turned on, goes to Sam at once. With the window's own
camera on nothing asks: hidden by hand, the camera turned off asks again,
and turned on shows Sam by itself. Sam's camera going off takes his picture
away at once, though packets still come, and asks nothing. The buttons are
one compact row on the picture, fading after four seconds.

The aspect check: Sam sends a white circle on a picture 208x360, as a phone
cropping its camera does, and the circle is measured on the VM's screen, in
a wide window and a tall one, filled and shown whole; and the window's own
test circle as Sam's GStreamer decodes it. Round is a ratio near 1.

    scripts/video.py [cardinal-win.zip | Cardinal.msi] [--circle-only]

With --circle-only, only the circle as it is drawn, with whatever window is
installed (one from before consent too): the ratios before a change.

Needs gst-launch-1.0 here, and CARDINAL_BIN a service with formats (node
branch video).
"""
import os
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
from drive import Person, act, check, ps, results, says, screen, shot, until

VIDEO = "5f9a87a001479485126e0c7c2b6dd8f2efbd5ffafb72960cdd48f021f9142df4"
# Noise, for the consent check: as many bytes as the rate allows.
SNOW = ("videotestsrc is-live=true pattern=snow ! video/x-raw,width=640,height=360,framerate=15/1 ! "
        "vp8enc deadline=1 cpu-used=8 target-bitrate=500000 keyframe-max-dist=30 ! "
        "rtpvp8pay mtu=1000 pt=96 ! rtpstreampay ! fdsink fd=1")
# A black and a white picture, for the row's readability over either.
PLAIN = ("videotestsrc is-live=true pattern={pattern} ! video/x-raw,width=640,height=360,framerate=15/1 ! "
         "vp8enc deadline=1 cpu-used=8 target-bitrate=300000 keyframe-max-dist=15 ! "
         "rtpvp8pay mtu=1000 pt=96 ! rtpstreampay ! fdsink fd=1")
SEND = ("videotestsrc is-live=true pattern=smpte ! video/x-raw,width=640,height=360,framerate=15/1 ! "
        "vp8enc deadline=1 cpu-used=8 target-bitrate=500000 keyframe-max-dist=30 ! "
        "rtpvp8pay mtu=1000 pt=96 ! rtpstreampay ! fdsink fd=1")


# Sam's picture for the aspect check: what a phone sends, cropped to 208x360,
# a white circle in the middle (drawn here, then frozen into a live picture).
CIRCLE = ("filesrc location={png} ! pngdec ! imagefreeze is-live=true ! videoconvert ! "
          "video/x-raw,format=I420,framerate=15/1 ! "
          "vp8enc deadline=1 cpu-used=8 target-bitrate=500000 keyframe-max-dist=30 ! "
          "rtpvp8pay mtu=1000 pt=96 ! rtpstreampay ! fdsink fd=1")


def circle_png(path, w=208, h=360, r=36):
    from PIL import Image, ImageDraw
    im = Image.new("RGB", (w, h), (20, 20, 60))
    ImageDraw.Draw(im).ellipse((w // 2 - r, h // 2 - r, w // 2 + r, h // 2 + r), fill=(255, 255, 255))
    im.save(path)


def blob(png, box, inside, skip=None, inset=10):
    """The width over the height of the pixels of `box` in a screenshot for
    which `inside(r, g, b)` holds, leaving out `skip` and `inset` pixels round
    the edge (the room's rounded corners show the window behind); None if
    there are none or they reach that edge (cut off, so not measurable)."""
    from PIL import Image
    im = Image.open(png).convert("RGB")
    x, y, w, h = box
    x, y, w, h = x + inset, y + inset, w - 2 * inset, h - 2 * inset
    px = im.load()
    xs, ys = [], []
    for j in range(y + 1, y + h - 1):
        for i in range(x + 1, x + w - 1):
            if skip and skip[0] <= i < skip[0] + skip[2] and skip[1] <= j < skip[1] + skip[3]:
                continue
            if inside(*px[i, j]):
                xs.append(i)
                ys.append(j)
    if len(xs) < 50 or min(xs) <= x + 2 or max(xs) >= x + w - 3 or min(ys) <= y + 2 or max(ys) >= y + h - 3:
        return None
    return (max(xs) - min(xs) + 1) / (max(ys) - min(ys) + 1)


def white(r, g, b):
    return r > 200 and g > 200 and b > 200


def orange(r, g, b):
    """The window's test circle (TestCamera.IsCircle)."""
    return r > 200 and 90 < g < 190 and b < 80


def brightness(png, box):
    from PIL import Image
    im = Image.open(png).convert("L")
    x, y, w, h = box
    vals = [im.getpixel((i, j)) for j in range(y + 2, y + h - 2) for i in range(x + 2, x + w - 2)]
    return sum(vals) / max(1, len(vals))


def element(name, kind=None):
    return next((b for k, n, _, b in screen(boxes=True) if n == name and (kind is None or k == kind) and b[2] > 0), None)


class Media:
    """Sam's call-media connection: GStreamer's packets out, the window's kept."""

    def __init__(self, sam, keep):
        self.s = socket.socket(socket.AF_UNIX, socket.SOCK_SEQPACKET)
        self.s.connect(str(sam.home / "control.sock"))
        self.s.send(wire.encode_request({"cmd": "call-media"}))
        said = wire.decode_reply("call-media", self.s.recv(wire.MAX + 1))
        if not said["ok"]:
            raise RuntimeError(f"call-media: {said['error']}")
        self.keep = open(keep, "wb")
        self.got = self.audio = self.sent = 0
        self.viewports = []
        self.stop = False
        self.lock = threading.Lock()
        threading.Thread(target=self.listen, daemon=True).start()
        self.gst = None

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
            # {0: 2, 1: frame, 2: format}, or {0: 1, 1: audio}
            if v.get(0) == 2 and v.get(2) == bytes.fromhex(VIDEO):
                p = v[1]
                self.keep.write(len(p).to_bytes(2, "big") + p)
                self.got += 1
            elif v.get(0) == 1:
                self.audio += 1
            elif v.get(0) == 3:
                # {0: 3, 1: width, 2: height}: the window's viewport, as its service passes it on
                self.viewports.append((v.get(1), v.get(2)))

    def send_video(self, line=SEND):
        if self.gst:
            self.gst.kill()
            self.gst.wait()
        self.gst = subprocess.Popen(["gst-launch-1.0", "-q", *line.split()], stdout=subprocess.PIPE)
        threading.Thread(target=self._send, daemon=True).start()

    def _send(self):
        out = self.gst.stdout
        while not self.stop:
            head = out.read(2)
            if len(head) < 2:
                return
            p = out.read(int.from_bytes(head, "big"))
            with self.lock:
                try:
                    self.s.send(wire.frame(2, p, bytes.fromhex(VIDEO)))
                except OSError:
                    return
            self.sent += 1

    def camera(self, on):
        """Sam's camera on or off, as a window says it (basics/video.md, "Cameras")."""
        with self.lock:
            self.s.send(wire.encode({0: 7, 1: 1 if on else 0}))

    def viewport(self, w, h):
        """Sam's own viewport, as a window showing the window's picture says it."""
        with self.lock:
            self.s.send(wire.encode({0: 3, 1: w, 2: h}))

    def close(self):
        self.stop = True
        if self.gst:
            self.gst.kill()
            self.gst.wait()
        self.s.close()
        self.keep.close()


def decoded(rtp_file):
    """The pictures GStreamer decodes from the packets kept, 640x360 RGB each."""
    out = subprocess.run(
        ["gst-launch-1.0", "-q", "filesrc", f"location={rtp_file}", "!",
         "application/x-rtp-stream,media=video,clock-rate=90000,encoding-name=VP8,payload=96", "!",
         "rtpstreamdepay", "!", "rtpvp8depay", "!", "vp8dec", "!", "videoconvert", "!",
         "video/x-raw,format=RGB,width=640,height=360", "!", "fdsink", "fd=1"],
        capture_output=True, timeout=180)
    n = 640 * 360 * 3
    return [out.stdout[i:i + n] for i in range(0, len(out.stdout) - n + 1, n)]


def circle_in(frame, w=640, h=360):
    """The window's orange test circle in a decoded picture: width over height, or None."""
    xs, ys = [], []
    for j in range(h):
        row = j * w * 3
        for i in range(w):
            o = row + i * 3
            if orange(frame[o], frame[o + 1], frame[o + 2]):
                xs.append(i)
                ys.append(j)
    if len(xs) < 50:
        return None
    return (max(xs) - min(xs) + 1) / (max(ys) - min(ys) + 1)


def setup():
    """The window set up from nothing, as drive.py does."""
    act("set", "Your name", "Wren")
    act("invoke", "This is my first device")
    until(lambda: says("Write these 24 words down"), "the words", 20)
    words = {}
    for _, name, _ in screen():
        m = re.match(r"(\d+)\. (\w+)$", name)
        if m:
            words[int(m[1])] = m[2]
    act("invoke", "I have written them down")
    asks = until(lambda: list(dict.fromkeys(int(m) for _, n, _ in screen()
                                            for m in re.findall(r"Word number (\d+)", n))),
                 "the check", 20)
    act("edit", "0", words[asks[0]])
    act("edit", "1", words[asks[1]])
    act("invoke", "Finish")
    until(lambda: says("New chat"), "the main window", 30)


def circle_on_screen(name, what, skip_mine=True):
    """Sam's circle as the window draws it now, measured on a screenshot of the
    VM, the buttons faded first (the pointer still for five seconds), and the
    pointer, and any tooltip of it, off the window."""
    drive.move(*AWAY)
    time.sleep(5.5)
    for attempt in range(4):
        shot(name)
        box = element("Their camera", "Image")
        own = element("Your camera") if skip_mine else None
        r = box and blob(drive.OUT / f"{name}.png", box, white, own)
        if r:
            ok = abs(r - 1) < 0.05
            check(f"Sam's 208x360 circle is round {what} ({r:.3f}, in {box[2]}x{box[3]})", ok)
            RATIOS.append((what, round(r, 3)))
            return r
        time.sleep(1)
    check(f"Sam's circle measured {what} (none found in {box})", False)
    return None


RATIOS = []
CONSENT = {}
# A point of the desktop off the window, wide or tall.
AWAY = (1255, 420)
WIDE, TALL = ("1120x720", "80,20"), ("720x750", "280,0")


def show_if_asked():
    """Show on the quiet line, where the window asks (a window from before consent shows at once)."""
    if drive.says("Show video") or drive.says("is sharing video") or drive.says("is hidden"):
        until(lambda: drive.says("is sharing video") or drive.says("is hidden"), "the quiet line", 20)
        act("invoke", "Show")


def session_bytes(ask, who, key):
    """What a service's sessions with `who` carried, `bytes_sent` or `bytes_received`, all devices together."""
    return sum(d.get(key) or 0 for d in ask({"cmd": "contact-status", "who": who}).get("devices") or [])


def rates(sam, them, me, secs=6):
    """Bytes a second, measured on the services: what Sam's sends the window,
    and what the window's receives from Sam."""
    t0, a0, b0 = time.time(), session_bytes(sam.ask, them, "bytes_sent"), session_bytes(drive.win_ask, me, "bytes_received")
    time.sleep(secs)
    t1, a1, b1 = time.time(), session_bytes(sam.ask, them, "bytes_sent"), session_bytes(drive.win_ask, me, "bytes_received")
    return (a1 - a0) / (t1 - t0), (b1 - b0) / (t1 - t0)


def circle_round():
    """Sam's circle, as Sam sends it now, wide and tall, filled and whole."""
    until(lambda: element("Their camera", "Image"), "Sam's circle shown", 30)
    act("resize", *WIDE)
    time.sleep(2)
    circle_on_screen("aspect-1-wide-filled", "in a wide window, filled")
    room = element("Their camera", "Image")
    drive.click(room[0] + room[2] // 2, room[1] + 20)
    circle_on_screen("aspect-2-wide-whole", "in a wide window, shown whole")
    drive.click(room[0] + room[2] // 2, room[1] + 20)
    act("resize", *TALL)
    time.sleep(2)
    circle_on_screen("aspect-3-tall-filled", "in a tall window, filled")
    room = element("Their camera", "Image")
    drive.click(room[0] + room[2] // 2, room[1] + 20)
    circle_on_screen("aspect-4-tall-whole", "in a tall window, shown whole")
    drive.click(room[0] + room[2] // 2, room[1] + 20)
    act("resize", *WIDE)
    time.sleep(2)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    circle_only = "--circle-only" in sys.argv
    build = args[0] if args else None
    root = tempfile.mkdtemp(prefix="cwv")
    png = Path(root) / "circle.png"
    circle_png(png)
    sam = media = None
    capture = None
    try:
        if build and build.endswith(".msi"):
            # The window given, whatever was installed: an installer of the same version may leave it.
            ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force; "
               "Get-CimInstance Win32_Product -Filter \"Name='Cardinal'\" | Invoke-CimMethod -MethodName Uninstall | Out-Null",
               timeout=600)
        drive.fresh(build)
        # With DRIVE_CAPTURE, the replies the typed records read are kept (drive.Capture).
        capture = drive.Capture()
        # The test picture for a camera: the window started with it set.
        # A .cmd that sets it and starts the window (quotes as [char]34: SSH mangles them).
        q = "[char]34"
        ps(rf"Set-Content C:\Users\cardinal\camera-test.cmd -Encoding ascii -Value "
           rf"('@set CARDINAL_UI_CAMERA=test', ('@start ' + {q} + {q} + ' ' + {q} + '{drive.APP}' + {q}))")
        ps(r"powershell -ExecutionPolicy Bypass -File C:\Users\cardinal\gui.ps1 C:\Users\cardinal\camera-test.cmd")
        until(lambda: says("Welcome to Cardinal"), "the welcome page", 60)
        setup()
        sam = Person(root, "Sam")
        sam.cli("init", "--yes", "--name", "Sam")
        code = sam.cli("invite", "--address", f"10.0.2.2:{sam.port}", "--name", "Sam").stdout.strip()
        drive.use_invitation(code)
        until(lambda: "connected" in sam.cli("contacts").stdout, "connected", 60)
        them = sam.cli("contacts").stdout.split()[0]
        call = lambda: sam.ask({"cmd": "call"}).get("call") or {}

        if circle_only:
            sam.ask({"cmd": "call-start", "who": them, "format_names": ["voice 1", "video vp8 1"]})
            until(lambda: says("Answer"), "the window rings", 30)
            act("invoke", "Answer")
            until(lambda: call().get("state") == "live", "live at Sam's", 30)
            until(lambda: says("Camera"), "the Camera button", 15)
            media = Media(sam, Path(root) / "from-windows.rtp")
            media.send_video(CIRCLE.format(png=png))
            media.camera(True)
            time.sleep(2)
            show_if_asked()
            circle_round()
            print("ratios:", RATIOS, flush=True)
            return finish()

        # Strict consent: Answer takes voice alone, so none of Sam's video is sent to the window.
        sam.ask({"cmd": "call-start", "who": them, "format_names": ["voice 1", "video vp8 1"]})
        until(lambda: says("Is calling you"), "the window rings", 30)
        check("a ring offering video says only 'Is calling you', with Answer and no Answer with voice",
              bool(says("Is calling you")) and not says("Is calling you with video")
              and bool(says("Answer")) and not says("Answer with voice"))
        act("invoke", "Answer")
        until(lambda: call().get("state") == "live", "live at Sam's", 30)
        c = call()
        check(f"answered, the window takes voice only (Sam's they_take {len(c.get('they_take') or [])} of "
              f"{len(c.get('offered') or [])}, taken {len(c.get('taken') or [])})",
              c.get("they_take") and VIDEO not in c["they_take"] and VIDEO not in (c.get("taken") or []))
        until(lambda: says("Camera"), "the Camera button", 15)
        check("the call shows a Camera button, Show video, and room for their picture",
              bool(says("Camera")) and bool(says("Show video")) and bool(says("Video is not shown")))
        cam = next((v for k, n, v in screen() if n == "Camera" and k == "Button"), None)
        check(f"answered, the window's own camera is off ({cam})", cam == "Off")
        me = next(c["name"] for c in drive.win_ask({"cmd": "contacts"})["contacts"])

        keep = Path(root) / "from-windows.rtp"
        media = Media(sam, keep)
        media.send_video(SNOW)
        # Both cameras off: nothing asks at the start of the call.
        time.sleep(6)
        shot("video-0-nobody-asked")
        check("the window's service says whose camera is on: Sam's is off",
              drive.win_ask({"cmd": "call"}).get("call", {}).get("camera") is False)
        check("cameras off: no quiet line at the start of the call",
              not says("is sharing video") and not says("is hidden"))
        # Sam's camera comes on: the window asks.
        media.camera(True)
        line = until(lambda: says("Sam is sharing video. Show?"), "the quiet line once Sam's camera is on", 30)
        check("Sam's camera on: the window asks 'Sam is sharing video. Show?'", bool(line))
        time.sleep(3)
        shot("video-1-live")
        before = rates(sam, them, me)
        print(f"consent: before Show video, Sam's service sends {before[0]:.0f} B/s, the window's receives "
              f"{before[1]:.0f} B/s; Sam's camera {media.sent} packets", flush=True)
        check(f"before Show video, no video goes: Sam's service sends {before[0]:.0f} B/s and the window's "
              f"receives {before[1]:.0f} B/s of Sam's {media.sent} packets",
              media.sent > 100 and before[0] < 8000 and before[1] < 8000)
        check(f"the window asks quietly and shows nothing ({line[0][1]})",
              not element("Their camera", "Image") and bool(says("Video is not shown")))
        check(f"nor does it say a viewport before yes ({media.viewports})", not media.viewports)
        shot("video-2-asked")
        act("invoke", "Show")
        until(lambda: VIDEO in (call().get("they_take") or []), "Sam's side told the window takes video", 20)
        check("Show answers again: Sam's side is told the window takes video", True)
        until(lambda: element("Their camera", "Image"), "their picture shown", 30)
        after = rates(sam, them, me)
        print(f"consent: after Show video, Sam's service sends {after[0]:.0f} B/s, the window's receives "
              f"{after[1]:.0f} B/s", flush=True)
        check(f"after Show video it comes: {after[0]:.0f} B/s sent, {after[1]:.0f} B/s received",
              after[0] > 25000 and after[1] > 25000 and after[0] > 5 * before[0] and after[1] > 5 * before[1])
        CONSENT.update(before=[round(x) for x in before], after=[round(x) for x in after])
        check(f"Show, and Sam's picture is shown ({media.sent} packets sent)",
              not says("is hidden") and bool(says("Hide video")))
        # Sam's picture: a phone's, cropped to 208x360, a white circle on dark blue.
        media.send_video(CIRCLE.format(png=png))
        time.sleep(5)
        shot("video-3-sams-picture")
        check("no video comes from the window while its camera is off", media.got == 0)
        vp = until(lambda: media.viewports, "the window's viewport at Sam's", 20)[-1]
        box = element("Their camera", "Image")
        check(f"the window says the shape of its room for Sam's picture ({vp[0]}:{vp[1]})",
              vp[0] > 0 and vp[1] > 0)
        # Filled, cropped: Sam's tall picture shown at the room's shape, not inside it with bars.
        check(f"Sam's picture fills the room at its shape ({box[2]}x{box[3]}, said {vp[0]}:{vp[1]})",
              abs(box[2] / box[3] - vp[0] / vp[1]) < 0.03 and abs(box[2] / box[3] - 208 / 360) > 0.05)

        # The buttons: one compact row on the bottom of the picture, fading
        # without the pointer, back when it moves.
        bar = [element(n, "Button") for n in ("Mute", "Camera", "Hide video", "End call")]
        drive.move(box[0] + box[2] // 2, box[1] + box[3] // 3)
        time.sleep(0.5)
        shot("video-4-compact-controls")
        # Round buttons with their words under them: smaller than off the picture, at most 72 tall.
        check(f"on the picture, the call's buttons are one compact row at its bottom ({bar})",
              all(bar) and len({b[1] for b in bar}) == 1 and all(b[3] <= 72 for b in bar)
              and all(box[1] + box[3] * 0.6 < b[1] and b[1] + b[3] <= box[1] + box[3] for b in bar))
        # Add people is in the row too ("Add" under its icon), and every button fits on the picture.
        add = element("Add people", "Button")
        check(f"Add people is in the compact row, on the picture ({add})",
              add is not None and abs((add[1] + add[3] / 2) - (bar[0][1] + bar[0][3] / 2)) < 12
              and bool(says("Add")))
        row = [b for b in bar + [add] if b]
        check(f"and the row fits within the picture ({box}, from {min(b[0] for b in row)} to "
              f"{max(b[0] + b[2] for b in row)})",
              min(b[0] for b in row) >= box[0] and max(b[0] + b[2] for b in row) <= box[0] + box[2])
        check("nothing is stacked below the picture: no list of people, no line saying who may add",
              not says("Who is in the group") and not says("can add people"))
        # Readable over any picture: its backdrop dark and translucent, its words light, over black and white.
        for i, (name, pattern) in enumerate((("dark", 2), ("light", 3))):
            media.send_video(PLAIN.format(pattern=pattern))
            time.sleep(3)
            # A pointer that moves brings the row back; one put where it was does not.
            drive.move(box[0] + box[2] // 2 + 40 * (i + 1), box[1] + box[3] // 3 + 10 * (i + 1))
            time.sleep(0.5)
            shot(f"video-row-over-{name}")
            # Beside Mute's circle, inside the row: the backdrop, whatever the picture.
            back = brightness(drive.OUT / f"video-row-over-{name}.png", (bar[0][0] + 1, bar[0][1] + 4, 12, 22))
            check(f"over a {name} picture the row's backdrop is dark, under light words ({back:.0f})", back < 110)
        # Sam's circle again, as it was.
        media.send_video(CIRCLE.format(png=png))
        time.sleep(3)
        drive.move(box[0] + box[2] // 2 - 30, box[1] + box[3] // 3 - 10)
        time.sleep(0.5)
        # End call's red circle, at the top middle of its button (its word is under it).
        end = (bar[-1][0] + bar[-1][2] // 2 - 14, bar[-1][1] + 4, 28, 28)
        out = brightness(drive.OUT / "video-4-compact-controls.png", end)
        time.sleep(5.5)
        shot("video-5-faded")
        faded = brightness(drive.OUT / "video-5-faded.png", end)
        check(f"still for four seconds, the row fades ({out:.0f} out, {faded:.0f} faded)", faded < out - 40)
        drive.move(box[0] + box[2] // 2 + 30, box[1] + box[3] // 3)
        time.sleep(1)
        shot("video-6-back")
        back = brightness(drive.OUT / "video-6-back.png", end)
        check(f"the pointer moved, it is back ({back:.0f})", back > faded + 40)
        act("resize", *TALL)
        time.sleep(3)
        t = element("Their camera", "Image")
        tall = [element(n, "Button") for n in ("Mute", "Camera", "Hide video", "End call")]
        tall_add = element("Add people", "Button")
        check(f"in a tall window Add people is in the row and it fits on the picture ({tall_add}, {t})",
              tall_add is not None and all(tall) and abs(tall_add[1] - tall[0][1]) < 12
              and min(b[0] for b in tall + [tall_add]) >= t[0]
              and max(b[0] + b[2] for b in tall + [tall_add]) <= t[0] + t[2])
        drive.move(t[0] + t[2] // 2, t[1] + 60)
        time.sleep(0.5)
        shot("video-7-tall-controls")
        check(f"in a tall window, the same buttons, slimmer ({[b[2:] for b in tall]} from {[b[2:] for b in bar]})",
              all(tall) and sum(b[2] for b in tall) < sum(b[2] for b in bar) and len({b[1] for b in tall}) == 1)
        act("resize", *WIDE)
        time.sleep(2)

        # The aspect check: a phone's cropped 208x360, its circle round however drawn.
        circle_round()

        # Hidden again: nothing of Sam's shown, and the quiet line back, his camera being on.
        act("invoke", "Hide video")
        until(lambda: says("Sam is sharing video. Show?"), "the quiet line again", 15)
        until(lambda: VIDEO not in (call().get("they_take") or [VIDEO]), "Sam's side told voice only", 20)
        check("Hide video: Sam's picture is gone, the window asks again, and answers taking voice only",
              not element("Their camera", "Image") and bool(says("Show video")))
        hidden = rates(sam, them, me)
        print(f"consent: after Hide video, Sam's service sends {hidden[0]:.0f} B/s, the window's receives "
              f"{hidden[1]:.0f} B/s", flush=True)
        check(f"hidden, Sam's video stops going ({hidden[0]:.0f} B/s sent, {hidden[1]:.0f} received)",
              hidden[0] < 8000 and hidden[1] < 8000)
        CONSENT.update(hidden=[round(x) for x in hidden])
        act("invoke", "Show")
        until(lambda: element("Their camera", "Image"), "shown again", 20)

        # Sam's camera is on, so his service took the window's video itself:
        # the window's camera, turned on, goes to him at once.
        check("Sam's camera on, his side took video itself, unasked", VIDEO in (call().get("taken") or []))
        act("invoke", "Camera")
        until(lambda: says("Your camera"), "the preview", 10)
        until(lambda: media.got > 50, "the window's camera at Sam's", 30)
        check(f"turned on, the window's camera goes to Sam at once ({media.got} packets at Sam's)", True)
        mine = lambda: element("Your camera")
        wide = mine()
        check(f"with no viewport from Sam, the corner shows the whole picture ({wide[2]}x{wide[3]})",
              abs(wide[2] / wide[3] - 16 / 9) < 0.05)
        media.viewport(9, 16)
        tall = until(lambda: [b for b in [mine()] if b[3] > b[2]], "the corner cut to Sam's 9:16", 15)[0]
        check(f"told Sam's 9:16, the corner shows what Sam keeps ({tall[2]}x{tall[3]})",
              abs(tall[2] / tall[3] - 9 / 16) < 0.05)
        time.sleep(4)
        shot("video-8-both")
        theirs = lambda: element("Their camera", "Image")
        on_corner = lambda pic, own: (abs(own[0] + own[2] + 14 - (pic[0] + pic[2])) <= 3
                                      and abs(own[1] + own[3] + 14 - (pic[1] + pic[3])) <= 3)
        check(f"the corner sits on the lower right corner of Sam's picture ({mine()} on {theirs()})",
              on_corner(theirs(), mine()))
        # Shown whole, Sam's picture has bars beside it: the corner moves onto the picture's own corner.
        room = theirs()
        drive.click(room[0] + room[2] // 2, room[1] + 20)
        whole = until(lambda: [b for b in [theirs()] if b != room and abs(b[2] / b[3] - 208 / 360) < 0.03],
                      "Sam's picture shown whole", 15)[0]
        time.sleep(1)
        check(f"shown whole, the corner sits on the picture's corner, inside the bars ({mine()} on {whole})",
              on_corner(whole, mine()))
        shot("video-9-whole")
        drive.click(room[0] + room[2] // 2, room[1] + 20)
        until(lambda: theirs() == room, "Sam's picture filling the room again", 15)

        # With the window's own camera on, nothing asks: hidden by hand, no
        # line though Sam's camera is on; the camera off, the line asks; on
        # again, Sam shows by itself.
        act("invoke", "Hide video")
        until(lambda: not element("Their camera", "Image"), "hidden by hand", 15)
        time.sleep(3)
        shot("video-10-own-camera-hidden")
        check("own camera on, Sam's hidden by hand: nothing asks", not says("is sharing video"))
        act("invoke", "Camera")
        until(lambda: says("Sam is sharing video. Show?"), "the line, own camera off", 15)
        check("own camera off, Sam's on and hidden: the window asks again", True)
        act("invoke", "Camera")
        until(lambda: element("Their camera", "Image"), "Sam shown by itself", 20)
        time.sleep(2)
        shot("video-11-own-camera-shows")
        check("own camera on again: Sam's video shows by itself, and nothing asks",
              bool(element("Their camera", "Image")) and not says("is sharing video") and bool(says("Hide video")))
        # Sam's camera off: his picture goes at once, though his packets still come, and nothing asks.
        sent = media.sent
        media.camera(False)
        until(lambda: not element("Their camera", "Image"), "Sam's picture gone with his camera", 10)
        time.sleep(2)
        shot("video-12-their-camera-off")
        check(f"Sam's camera off: his picture is gone at once ({media.sent - sent} packets still sent), "
              f"and nothing asks", media.sent > sent and not says("is sharing video") and not says("is hidden"))
        media.camera(True)
        until(lambda: element("Their camera", "Image"), "Sam's picture back with his camera", 15)
        check("Sam's camera on again: his picture is back, nothing asked (the window's own camera is on)",
              not says("is sharing video"))

        got = media.got
        act("invoke", "Camera")
        time.sleep(2)
        after = media.got
        time.sleep(3)
        check(f"turning the camera off stops it ({got} packets, then {media.got - after} more)",
              media.got - after == 0)
        frames = decoded(keep)
        check(f"GStreamer decodes the window's pictures ({len(frames)})", len(frames) > 80)
        rs = [r for r in (circle_in(f) for f in frames[-30::5]) if r]
        r = sorted(rs)[len(rs) // 2] if rs else None
        check(f"the window's circle is round as Sam's GStreamer decodes it ({r and round(r, 3)})",
              r is not None and abs(r - 1) < 0.05)
        if r:
            RATIOS.append(("the window's circle at Sam's, decoded", round(r, 3)))

        sam.ask({"cmd": "call-end"})
        until(lambda: not says("Camera"), "the call gone", 20)
        check("the call ends", True)
        print("ratios:", RATIOS, flush=True)
        print("consent bytes/s (Sam's sent, the window's received):", CONSENT, flush=True)
    except (TimeoutError, RuntimeError) as e:
        check(f"stopped: {e}", False)
        shot("video-stopped")
    finally:
        if capture:
            capture.end()
        if media:
            media.close()
        if sam:
            sam.stop()
        ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force")
        shutil.rmtree(root, ignore_errors=True)
    return finish()


def finish():
    failed = [w for w, ok in results if not ok]
    print(f"{len(results) - len(failed)} passed, {len(failed)} failed")
    return 1 if failed or not results else 0


if __name__ == "__main__":
    sys.exit(main())
