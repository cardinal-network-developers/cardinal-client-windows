"""A stand-in for the service on the VM, for what no real service there can
be brought to say: the window is put in front of a real service on this
machine, through a pipe of the service's name that scripts/vm/relay.ps1
makes on the VM and carries over TCP to here. Everything is the real
service's, but for what the drive adds:

- what programs ask (`app-questions`), answered here (`app-answer`), since
  the service on Windows serves no application interface;
- approvals beside the real ones, one of them made before an approval was
  for one space, revoked here (`approval-revoke`);
- a contact's `unreadable` and a group's `ended` as a service says them of
  something this version cannot check or follow (D112);
- a device of the person's on older software (`old_software`, D113);
- `watch`'s events `reached` and `new contact` (D109, D110), sent when the
  drive says.

Each message on the TCP connection is its length (4 bytes, big-endian),
then the message.
"""
import socket
import struct
import threading

import wire


def _recv_exactly(s, n):
    out = b""
    while len(out) < n:
        got = s.recv(n - len(out))
        if not got:
            return None
        out += got
    return out


def recv_frame(s):
    head = _recv_exactly(s, 4)
    if head is None:
        return None
    return _recv_exactly(s, struct.unpack(">I", head)[0])


def send_frame(s, msg):
    s.sendall(struct.pack(">I", len(msg)) + msg)


class StandIn:
    def __init__(self, sock_path):
        self.sock_path = str(sock_path)
        self.srv = socket.socket()
        self.srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        self.srv.bind(("127.0.0.1", 0))
        self.srv.listen(16)
        self.port = self.srv.getsockname()[1]
        self.lock = threading.Lock()
        self.questions = []
        self.answers = []
        self.approvals = []
        self.revoked = []
        self.unreadable = {}
        self.ended = {}
        self.devices = []
        self.watchers = []
        self.asked = []
        self.seq = 1000
        self.stopped = False
        threading.Thread(target=self._accept, daemon=True).start()

    # ---- what the drive changes ----

    def changed(self):
        """Every window watching is told something changed."""
        with self.lock:
            self.seq += 1
            msg = wire.encode_event("changed", {"seq": self.seq})
        self.tell_raw(msg)

    def tell(self, name, event):
        """A `watch` event, by name, to every window watching."""
        self.tell_raw(wire.encode_event(name, event))

    def tell_raw(self, msg):
        with self.lock:
            watchers = list(self.watchers)
        for conn, lock in watchers:
            try:
                with lock:
                    send_frame(conn, msg)
            except OSError:
                pass

    def ask(self, question):
        with self.lock:
            self.questions.append(question)
        self.changed()

    def stop(self):
        self.stopped = True
        try:
            self.srv.close()
        except OSError:
            pass
        with self.lock:
            watchers = list(self.watchers)
        for conn, _ in watchers:
            try:
                conn.close()
            except OSError:
                pass

    # ---- serving ----

    def _accept(self):
        while not self.stopped:
            try:
                conn, _ = self.srv.accept()
            except OSError:
                return
            threading.Thread(target=self._serve, args=(conn,), daemon=True).start()

    def _backend(self):
        b = socket.socket(socket.AF_UNIX, socket.SOCK_SEQPACKET)
        b.connect(self.sock_path)
        return b

    def _serve(self, conn):
        lock = threading.Lock()
        backend = None
        try:
            while True:
                msg = recv_frame(conn)
                if msg is None:
                    return
                try:
                    name = wire.request_name(msg)
                except Exception:
                    name = None
                with self.lock:
                    self.asked.append(name)
                if name == "watch":
                    backend = self._backend()
                    backend.send(msg)
                    reply = backend.recv(wire.MAX + 1)
                    with lock:
                        send_frame(conn, reply)
                    with self.lock:
                        self.watchers.append((conn, lock))
                    threading.Thread(target=self._events, args=(backend, conn, lock), daemon=True).start()
                    continue
                reply = self._answer(name, msg)
                with lock:
                    send_frame(conn, reply)
        except OSError:
            return
        finally:
            with self.lock:
                self.watchers = [w for w in self.watchers if w[0] is not conn]
            for s in (conn, backend):
                try:
                    if s:
                        s.close()
                except OSError:
                    pass

    def _events(self, backend, conn, lock):
        try:
            while True:
                got = backend.recv(wire.MAX + 1)
                if not got:
                    return
                with lock:
                    send_frame(conn, got)
        except OSError:
            return

    def _forward(self, msg):
        b = self._backend()
        try:
            b.send(msg)
            return b.recv(wire.MAX + 1)
        finally:
            b.close()

    def _answer(self, name, msg):
        if name == "app-questions":
            with self.lock:
                return wire.encode_reply(name, {"questions": list(self.questions), "more": False})
        if name == "app-answer":
            req = wire.decode_request(msg)
            with self.lock:
                mine = [q for q in self.questions if q["id"] == req.get("id")]
                if mine:
                    self.questions.remove(mine[0])
                    self.answers.append(req)
            if mine:
                self.changed()
                return wire.encode({0: 0})
        if name == "approval-revoke":
            req = wire.decode_request(msg)
            with self.lock:
                mine = [a for a in self.approvals if a["id"] == req.get("id")]
                for a in mine:
                    a["revoked"] = True
                    self.revoked.append(a["id"])
            if mine:
                self.changed()
                return wire.encode({0: 0})
        got = self._forward(msg)
        if name not in ("approvals", "contacts", "groups", "status"):
            return got
        reply = wire.decode_reply(name, got)
        if not reply.get("ok"):
            return got
        first = "after" not in wire.decode_request(msg)
        with self.lock:
            if name == "approvals" and first:
                reply["approvals"] = (reply.get("approvals") or []) + [dict(a) for a in self.approvals]
            if name == "contacts":
                for c in reply.get("contacts") or []:
                    if c.get("name") in self.unreadable:
                        c["unreadable"] = self.unreadable[c["name"]]
            if name == "groups":
                for g in reply.get("groups") or []:
                    if g.get("name") in self.ended:
                        g["ended"] = self.ended[g["name"]]
            if name == "status" and first:
                reply["devices"] = (reply.get("devices") or []) + [dict(d) for d in self.devices]
        return wire.encode_reply(name, reply)
