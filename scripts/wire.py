"""The local interface (apps.md#the-local-interface) for the scripts that
drive the window: the base encoding (encoding.md), and requests and replies
by the names in the node's export of its tables, as the window is
generated from (interface/interface.txt, the text rendering of
interface/interface.bin). A request is a dict that names
itself in "cmd"; a reply comes back as the window holds one, by name, with
bytes as their hex, and "ok", or "error" with why. Bytes come back as an
Id, which is text, and a ref given an Id goes as those bytes: an id the
service gave, and nothing else. Any other text goes as text.
"""
import re
import socket
from pathlib import Path

TABLES = Path(__file__).resolve().parent.parent / "interface" / "interface.txt"
MAX = 262144
DEPTH = 32
NEEDS_WORDS, NEEDS_FOR = 5, 6


class Malformed(ValueError):
    pass


# ---- the base encoding ----

def _varint(n):
    out = bytearray()
    while n >= 0x80:
        out.append((n & 0x7F) | 0x80)
        n >>= 7
    out.append(n)
    return bytes(out)


def encode(v):
    """int (bool as 0 or 1), bytes, str, list, or dict of int keys."""
    if isinstance(v, bool):
        v = int(v)
    if isinstance(v, int):
        return _varint(v << 3) if v >= 0 else _varint(((-1 - v) << 3) | 1)
    if isinstance(v, (bytes, bytearray)):
        return _varint(len(v) << 3 | 2) + bytes(v)
    if isinstance(v, str):
        b = v.encode()
        return _varint(len(b) << 3 | 3) + b
    if isinstance(v, list):
        return _varint(len(v) << 3 | 4) + b"".join(encode(x) for x in v)
    if isinstance(v, dict):
        return _varint(len(v) << 3 | 5) + b"".join(_varint(k) + encode(v[k]) for k in sorted(v))
    raise TypeError(f"no encoding for {type(v).__name__}")


def _read_varint(b, at):
    v = 0
    for i in range(9):
        if at >= len(b):
            raise Malformed("unexpected_end")
        x = b[at]
        at += 1
        v |= (x & 0x7F) << (7 * i)
        if not x & 0x80:
            if x == 0 and i > 0:
                raise Malformed("non_minimal_varint")
            return v, at
    raise Malformed("varint_too_long")


def _read(b, at, depth):
    h, at = _read_varint(b, at)
    t, n = h & 7, h >> 3
    left = len(b) - at
    if t == 0:
        return n, at
    if t == 1:
        return -1 - n, at
    if t in (2, 3):
        if n > left:
            raise Malformed("length_exceeds_input")
        raw = b[at:at + n]
        if t == 2:
            return bytes(raw), at + n
        try:
            return raw.decode("utf-8"), at + n
        except UnicodeDecodeError:
            raise Malformed("invalid_utf8")
    if t in (4, 5):
        if depth >= DEPTH:
            raise Malformed("too_deep")
        if n > left:
            raise Malformed("length_exceeds_input")
        if t == 4:
            items = []
            for _ in range(n):
                x, at = _read(b, at, depth + 1)
                items.append(x)
            return items, at
        r, last = {}, None
        for _ in range(n):
            k, at = _read_varint(b, at)
            if last is not None and k <= last:
                raise Malformed("duplicate_key" if k == last else "unsorted_keys")
            last = k
            r[k], at = _read(b, at, depth + 1)
        return r, at
    raise Malformed("reserved_type")


def decode(b):
    """The one value `b` holds, with nothing after it."""
    v, at = _read(b, 0, 0)
    if at != len(b):
        raise Malformed("trailing_bytes")
    return v


# ---- the tables ----

class Id(str):
    """The hex of bytes the service gave: a ref given one sends the bytes,
    which name that id and nothing else. Text made from one (a slice, a
    name) is text again."""


def _export(text):
    """The export's text rendering read: records ({key: value}), lists,
    quoted text and numbers, as the base encoding's rendering writes them."""
    at = 0

    def space():
        nonlocal at
        while at < len(text) and text[at] in " \n\t,":
            at += 1

    def value():
        nonlocal at
        space()
        c = text[at]
        if c == "{":
            at += 1
            out = {}
            while True:
                space()
                if text[at] == "}":
                    at += 1
                    return out
                key = re.match(r"[A-Za-z_][A-Za-z0-9_]*", text[at:])[0]
                at += len(key)
                space()
                assert text[at] == ":", text[at - 20:at + 20]
                at += 1
                out[key] = value()
        if c == "[":
            at += 1
            out = []
            while True:
                space()
                if text[at] == "]":
                    at += 1
                    return out
                out.append(value())
        if c == '"':
            end = text.index('"', at + 1)
            s = text[at + 1:end]
            at = end + 1
            return s
        m = re.match(r"-?[0-9]+", text[at:])
        at += len(m[0])
        return int(m[0])

    return value()


def _ty(t):
    k = t["is"]
    if k == "list":
        return ("list", _ty(t["item"]))
    if k == "record":
        return ("record", t["record"])
    return ({"int or text": "scalar"}.get(k, k),)


def _fields(fields):
    """(number, name, type) of each, a field no longer used marked "gone"."""
    return [(f["n"], f["name"], ("gone", _ty(f["type"])) if f["gone"] else _ty(f["type"])) for f in fields]


EXPORT = _export(TABLES.read_text())
REQUESTS = {r["name"]: (r["n"], _fields(r["args"]), _fields(r["reply"]), bool(r["gone"])) for r in EXPORT["requests"]}
RECORDS = {r["name"]: _fields(r["fields"]) for r in EXPORT["records"]}
PROGRAM = {p["name"]: _fields(p["reply"]) for p in EXPORT["program"]}
# What an error says after key 1.
ERROR_FIELDS = _fields(EXPORT["error"])


def _in_use(fields):
    """Fields by name, of those in use: one no longer used may have had the name."""
    return {f[1]: f for f in fields if f[2][0] != "gone"}


def _to_wire(ty, v, at):
    k = ty[0]
    if k == "list":
        return [_to_wire(ty[1], x, f"{at}[{i}]") for i, x in enumerate(v)]
    if k == "record":
        fields = _in_use(RECORDS[ty[1]])
        return {fields[n][0]: _to_wire(fields[n][2], x, f"{at}.{n}") for n, x in v.items() if x is not None}
    if k == "bytes":
        return bytes.fromhex(v)
    if k == "ref":
        return bytes.fromhex(v) if isinstance(v, Id) else v
    if k == "kind":
        return v if isinstance(v, int) else bytes.fromhex(v)
    if k == "bool":
        return int(bool(v))
    if k in ("text", "uint", "int", "scalar"):
        return v
    raise ValueError(f"{at} is no longer used")


def _from_wire(ty, v):
    k = ty[0]
    if k == "list":
        return [_from_wire(ty[1], x) for x in v]
    if k == "record":
        return _named(RECORDS.get(ty[1], []), v, 1)
    if k == "bool":
        return v == 1
    if isinstance(v, bytes):
        return Id(v.hex())
    return v


def _named(fields, r, first):
    by = {f[0]: f for f in fields}
    return {by[k][1]: _from_wire(by[k][2], v) for k, v in r.items()
            if k >= first and k in by and by[k][2][0] != "gone"}


def encode_request(req):
    n, args, _, gone = REQUESTS[req["cmd"]]
    if gone:
        raise ValueError(f"{req['cmd']} is no longer answered")
    by = _in_use(args)
    r = {0: n}
    for k, v in req.items():
        if k == "cmd" or v is None:
            continue
        if k not in by:
            raise ValueError(f"{req['cmd']} has no argument {k}")
        r[by[k][0]] = _to_wire(by[k][2], v, f"{req['cmd']}.{k}")
    return encode(r)


BY_NUMBER = {n: name for name, (n, _, _, _) in REQUESTS.items()}


def request_name(msg):
    """The name of the request a message makes, by its key 0; None for a number not in the tables."""
    return BY_NUMBER.get(decode(msg).get(0))


def decode_request(msg):
    """A request by name, as encode_request takes one: {"cmd": name, ...}."""
    r = decode(msg)
    name = BY_NUMBER[r[0]]
    out = _named(REQUESTS[name][1], r, 1)
    out["cmd"] = name
    return out


def encode_reply(name, reply):
    """A reply by name (as decode_reply gives one, "ok" true) as the service sends it."""
    by = _in_use(REQUESTS[name][2])
    r = {0: 0}
    for k, v in reply.items():
        if k in ("ok", "left_out") or v is None:
            continue
        r[by[k][0]] = _to_wire(by[k][2], v, f"{name}.{k}")
    return encode(r)


EVENTS = {e["name"]: (e["n"], _fields(e["fields"])) for e in EXPORT["events"]}


def encode_event(name, event):
    """A `watch` event by name: changed, reached, new contact."""
    n, fields = EVENTS[name]
    by = _in_use(fields)
    r = {0: n}
    for k, v in event.items():
        if v is not None:
            r[by[k][0]] = _to_wire(by[k][2], v, f"{name}.{k}")
    return encode(r)


def decode_reply(name, msg):
    """The reply by name, with "ok"; an error is {"ok": False, "error": why, ...}."""
    return _said(REQUESTS[name][2], decode(msg))


def _said(fields, r):
    status = r.get(0)
    if status != 0:
        return {"ok": False, "error": r.get(1) or f"error {status}", "status": status,
                "needs_words": status == NEEDS_WORDS, "needs_for": status == NEEDS_FOR,
                **_named(ERROR_FIELDS, r, 2)}
    out = _named(fields, r, 2)
    out["ok"] = True
    return out


def decode_program(option, said):
    """What the service's program wrote when asked `option` (--store,
    --clear): one record, by name, as a reply is."""
    return _said(PROGRAM[option], decode(said))


def _paging(name):
    args = {a[1] for a in REQUESTS[name][1]}
    return "before" if "before" in args else "after" if "after" in args else None


def ask_with(round_trip, req):
    """One request by name, through `round_trip` (bytes out, bytes back). A
    reply that comes in pages comes whole, unless the request asks for one
    page itself, as the window asks. An item too large for a message on its
    own (error 4, which says which) is left out, and counted in "left_out"."""
    name = req["cmd"]
    cursor = _paging(name)
    if not cursor or any(k in req for k in ("after", "before", "limit")):
        return decode_reply(name, round_trip(encode_request(req)))
    lists = [f[1] for f in REQUESTS[name][2] if f[2][0] == "list"]
    if cursor == "before":
        lists = lists[:1]
    reply, at = None, None
    for _ in range(10000):
        page = decode_reply(name, round_trip(encode_request({**req, cursor: at} if at is not None else req)))
        if not page["ok"]:
            # One item too large for a message on its own: past it.
            past = None
            if page.get("status") == 4 and "at" in page:
                past = page.get("id") if cursor == "before" else page["at"] + 1
            if past is None:
                return page
            at, left_out = past, (reply or {}).get("left_out", 0) + 1
            reply = reply or {"ok": True}
            reply["left_out"] = left_out
            continue
        grew = False
        if reply is None or not any(l in reply for l in lists):
            reply = {**page, **({"left_out": reply["left_out"]} if reply else {})}
            grew = True
        else:
            for l in lists:
                got = page.get(l, [])
                grew |= bool(got)
                reply[l] = got + reply.get(l, []) if cursor == "before" else reply.get(l, []) + got
        if not page.get("more") or "next" not in page or not grew:
            break
        at = page["next"]
    reply.pop("more", None)
    reply.pop("next", None)
    return reply


def ask(path, req):
    """One request to the service whose socket (SOCK_SEQPACKET) is at `path`."""
    s = socket.socket(socket.AF_UNIX, socket.SOCK_SEQPACKET)
    try:
        s.connect(str(path))

        def round_trip(msg):
            s.send(msg)
            return s.recv(MAX + 1)
        return ask_with(round_trip, req)
    finally:
        s.close()


def frame(kind, data, fmt=None):
    """A call-media frame: audio (1), or a frame (2) of the format named."""
    r = {0: kind, 1: data}
    if fmt is not None:
        r[2] = fmt
    return encode(r)
