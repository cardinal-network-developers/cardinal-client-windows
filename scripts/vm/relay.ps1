# A pipe of the service's name (\\.\pipe\cardinal-<user>) whose every
# connection is carried to a TCP address and back, message for message: the
# drive's stand-in (scripts/standin.py) on the machine running the VM, so
# that the window here speaks to a service there. Each message crosses as
# its length (4 bytes, big-endian) and then itself. Run in the signed-in
# session, as the person, so that the pipe is theirs:
#   relay.ps1 -To 10.0.2.2:47700
# It writes its process id to C:\Users\cardinal\relay.pid, and runs until stopped.
# The pipe is opened for overlapped I/O: reading and writing it from two
# threads at once would otherwise wait on each other, and a reply would
# wait behind the next request.
param([string]$To = "10.0.2.2:47700")
$ErrorActionPreference = "Stop"
$PID | Set-Content C:\Users\cardinal\relay.pid
$src = @"
using System;
using System.IO;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Threading;

public static class Relay
{
    public static void Run(string pipe, string host, int port)
    {
        while (true)
        {
            var p = new NamedPipeServerStream(pipe, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Message, PipeOptions.Asynchronous, 1 << 20, 1 << 20);
            p.WaitForConnection();
            var t = new Thread(() => Serve(p, host, port));
            t.IsBackground = true;
            t.Start();
        }
    }

    static void Serve(NamedPipeServerStream p, string host, int port)
    {
        TcpClient c = null;
        try
        {
            c = new TcpClient(host, port);
            c.NoDelay = true;
            var s = c.GetStream();
            var up = new Thread(() =>
            {
                try
                {
                    var buf = new byte[1 << 20];
                    while (true)
                    {
                        var m = new MemoryStream();
                        do
                        {
                            int n = p.Read(buf, 0, buf.Length);
                            if (n == 0) { c.Close(); return; }
                            m.Write(buf, 0, n);
                        } while (!p.IsMessageComplete);
                        var msg = m.ToArray();
                        var head = BitConverter.GetBytes(msg.Length);
                        if (BitConverter.IsLittleEndian) Array.Reverse(head);
                        s.Write(head, 0, 4);
                        s.Write(msg, 0, msg.Length);
                    }
                }
                catch (Exception) { try { c.Close(); } catch (Exception) { } }
            });
            up.IsBackground = true;
            up.Start();
            var h = new byte[4];
            while (Fill(s, h, 4))
            {
                if (BitConverter.IsLittleEndian) Array.Reverse(h);
                int len = BitConverter.ToInt32(h, 0);
                var msg = new byte[len];
                if (!Fill(s, msg, len)) break;
                p.Write(msg, 0, msg.Length);
                p.Flush();
            }
        }
        catch (Exception) { }
        try { p.Dispose(); } catch (Exception) { }
        try { if (c != null) c.Close(); } catch (Exception) { }
    }

    static bool Fill(Stream s, byte[] b, int n)
    {
        int at = 0;
        while (at < n)
        {
            int got = s.Read(b, at, n - at);
            if (got <= 0) return false;
            at += got;
        }
        return true;
    }
}
"@
Add-Type -TypeDefinition $src -Language CSharp
$hostName, $port = $To.Split(":")
[Relay]::Run("cardinal-$env:USERNAME", $hostName, [int]$port)
