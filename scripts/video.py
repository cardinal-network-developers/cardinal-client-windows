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

    scripts/video.py [cardinal-win.zip | Cardinal.msi]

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
SEND = ("videotestsrc is-live=true pattern=smpte ! video/x-raw,width=640,height=360,framerate=15/1 ! "
        "vp8enc deadline=1 cpu-used=8 target-bitrate=500000 keyframe-max-dist=30 ! "
        "rtpvp8pay mtu=1000 pt=96 ! rtpstreampay ! fdsink fd=1")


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

    def send_video(self):
        self.gst = subprocess.Popen(["gst-launch-1.0", "-q", *SEND.split()], stdout=subprocess.PIPE)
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


def pictures(rtp_file):
    """How many pictures GStreamer decodes from the packets kept."""
    out = subprocess.run(
        ["gst-launch-1.0", "-q", "filesrc", f"location={rtp_file}", "!",
         "application/x-rtp-stream,media=video,clock-rate=90000,encoding-name=VP8,payload=96", "!",
         "rtpstreamdepay", "!", "rtpvp8depay", "!", "vp8dec", "!",
         "video/x-raw,format=I420,width=640,height=360", "!", "fdsink", "fd=1"],
        capture_output=True, timeout=120)
    return len(out.stdout) // (640 * 360 * 3 // 2)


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
    until(lambda: says("Add someone"), "the main window", 30)


def main():
    build = sys.argv[1] if len(sys.argv) > 1 else None
    root = tempfile.mkdtemp(prefix="cwv")
    sam = media = None
    try:
        drive.fresh(build)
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
        act("invoke", "Add someone")
        until(lambda: says("Use an invitation"), "add someone", 15)
        act("set", "The invitation they sent you", code)
        act("invoke", "Connect")
        until(lambda: "connected" in sam.cli("contacts").stdout, "connected", 60)
        them = sam.cli("contacts").stdout.split()[0]

        sam.ask({"cmd": "call-start", "who": them, "format_names": ["voice 1", "video vp8 1"]})
        until(lambda: says("Answer"), "the window rings", 30)
        act("invoke", "Answer")
        call = lambda: sam.ask({"cmd": "call"}).get("call") or {}
        until(lambda: call().get("state") == "live", "live at Sam's", 30)
        c = call()
        check(f"the window's answer takes voice and video ({len(c.get('taken') or [])})",
              c.get("taken") == c.get("offered") and VIDEO in (c.get("taken") or []))
        until(lambda: says("Camera"), "the Camera button", 15)
        check("the call shows a Camera button, and room for their picture",
              bool(says("Camera")) and bool(says("Their camera is off")))
        shot("video-1-live")

        keep = Path(root) / "from-windows.rtp"
        media = Media(sam, keep)
        media.send_video()
        until(lambda: not says("Their camera is off"), "their picture shown", 30)
        check(f"Sam's GStreamer picture is shown in the window ({media.sent} packets sent)", True)
        time.sleep(3)
        shot("video-2-sams-picture")
        check("no video comes from the window while its camera is off", media.got == 0)
        vp = until(lambda: media.viewports, "the window's viewport at Sam's", 20)[-1]
        box = [e[3] for e in screen(boxes=True) if e[1] == "Their camera"][0]
        check(f"the window says the shape of its room for Sam's picture ({vp[0]}:{vp[1]})",
              vp[0] > 0 and vp[1] > 0)
        # Filled, cropped: Sam's 16:9 picture shown at the room's shape, not inside it with bars.
        check(f"Sam's picture fills the room at its shape ({box[2]}x{box[3]}, said {vp[0]}:{vp[1]})",
              abs(box[2] / box[3] - vp[0] / vp[1]) < 0.03 and abs(box[2] / box[3] - 16 / 9) > 0.05)

        act("invoke", "Camera")
        until(lambda: media.got > 50, "the window's camera at Sam's", 30)
        check("the window's camera goes out once turned on", True)
        until(lambda: says("Your camera"), "the preview", 10)
        check("the window shows what it sends, in a corner", True)
        mine = lambda: [e[3] for e in screen(boxes=True) if e[1] == "Your camera"][0]
        wide = mine()
        check(f"with no viewport from Sam, the corner shows the whole picture ({wide[2]}x{wide[3]})",
              abs(wide[2] / wide[3] - 16 / 9) < 0.05)
        media.viewport(9, 16)
        tall = until(lambda: [b for b in [mine()] if b[3] > b[2]], "the corner cut to Sam's 9:16", 15)[0]
        check(f"told Sam's 9:16, the corner shows what Sam keeps ({tall[2]}x{tall[3]})",
              abs(tall[2] / tall[3] - 9 / 16) < 0.05)
        time.sleep(4)
        shot("video-3-both")
        theirs = lambda: [e[3] for e in screen(boxes=True) if e[1] == "Their camera"][0]
        on_corner = lambda pic, own: (abs(own[0] + own[2] + 14 - (pic[0] + pic[2])) <= 3
                                      and abs(own[1] + own[3] + 14 - (pic[1] + pic[3])) <= 3)
        check(f"the corner sits on the lower right corner of Sam's picture ({mine()} on {theirs()})",
              on_corner(theirs(), mine()))
        # Shown whole, Sam's picture has bars beside it: the corner moves onto the picture's own corner.
        room = theirs()
        drive.click(room[0] + room[2] // 2, room[1] + room[3] // 2)
        whole = until(lambda: [b for b in [theirs()] if abs(b[2] / b[3] - 16 / 9) < 0.03 and b != room],
                      "Sam's picture shown whole", 15)[0]
        time.sleep(1)
        check(f"shown whole, the corner sits on the picture's corner, inside the bars ({mine()} on {whole})",
              on_corner(whole, mine()))
        shot("video-4-whole")
        drive.click(room[0] + room[2] // 2, room[1] + room[3] // 2)
        until(lambda: theirs() == room, "Sam's picture filling the room again", 15)
        got = media.got
        act("invoke", "Camera")
        time.sleep(2)
        after = media.got
        time.sleep(3)
        check(f"turning the camera off stops it ({got} packets, then {media.got - after} more)",
              media.got - after == 0)
        n = pictures(keep)
        check(f"GStreamer decodes the window's pictures ({n})", n > 80)

        sam.ask({"cmd": "call-end"})
        until(lambda: not says("Camera"), "the call gone", 20)
        check("the call ends", True)
    except (TimeoutError, RuntimeError) as e:
        check(f"stopped: {e}", False)
        shot("video-stopped")
    finally:
        if media:
            media.close()
        if sam:
            sam.stop()
        ps("Get-Process Cardinal,cardinald -ErrorAction SilentlyContinue | Stop-Process -Force")
        shutil.rmtree(root, ignore_errors=True)
    failed = [w for w, ok in results if not ok]
    print(f"{len(results) - len(failed)} passed, {len(failed)} failed")
    return 1 if failed or not results else 0


if __name__ == "__main__":
    sys.exit(main())
