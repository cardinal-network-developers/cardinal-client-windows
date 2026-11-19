#!/usr/bin/env python3
"""Types text into the VM through its virtual keyboard: vmtype.py 'text' [--enter]
Also: vmtype.py --keys KEY_LEFTMETA KEY_R   (one chord)."""
import subprocess, sys, time
DOM = "cardinal-win"
SHIFTED = {'~':'GRAVE','!':'1','@':'2','#':'3','$':'4','%':'5','^':'6','&':'7','*':'8','(':'9',')':'0',
           '_':'MINUS','+':'EQUAL','{':'LEFTBRACE','}':'RIGHTBRACE','|':'BACKSLASH',':':'SEMICOLON',
           '"':'APOSTROPHE','<':'COMMA','>':'DOT','?':'SLASH'}
PLAIN = {'`':'GRAVE','-':'MINUS','=':'EQUAL','[':'LEFTBRACE',']':'RIGHTBRACE','\\':'BACKSLASH',
         ';':'SEMICOLON',"'":'APOSTROPHE',',':'COMMA','.':'DOT','/':'SLASH',' ':'SPACE','\n':'ENTER','\t':'TAB'}
def send(*keys):
    subprocess.run(["virsh", "-c", "qemu:///session", "send-key", DOM, *keys],
                   stdout=subprocess.DEVNULL, check=True, timeout=10)
def key_of(c):
    if c.isalpha():
        return (["KEY_LEFTSHIFT"] if c.isupper() else []) + ["KEY_" + c.upper()]
    if c.isdigit():
        return ["KEY_" + c]
    if c in SHIFTED:
        return ["KEY_LEFTSHIFT", "KEY_" + SHIFTED[c]]
    return ["KEY_" + PLAIN[c]]
args = sys.argv[1:]
if args and args[0] == "--keys":
    send(*args[1:])
    sys.exit()
for c in args[0]:
    send(*key_of(c))
    time.sleep(0.02)
if "--enter" in args:
    send("KEY_ENTER")
