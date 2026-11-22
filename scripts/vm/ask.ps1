# Asks the Cardinal service on this machine one thing, over its pipe in
# message mode, as the window does: ask.ps1 -B64 <one request, its message in
# base64>, and prints the reply's message in base64. scripts/wire.py makes the
# one and reads the other; without -B64 it asks `hello` ({0: 1}).
param([string]$B64 = "DQAI")
$name = Get-ChildItem \\.\pipe\ | Where-Object Name -like "cardinal-*" | Select-Object -First 1 -ExpandProperty Name
$p = New-Object System.IO.Pipes.NamedPipeClientStream(".", $name, [System.IO.Pipes.PipeDirection]::InOut)
$p.Connect(3000)
$p.ReadMode = [System.IO.Pipes.PipeTransmissionMode]::Message
[byte[]]$req = [Convert]::FromBase64String($B64)
$p.Write($req, 0, $req.Length)
$all = New-Object System.IO.MemoryStream
$buf = New-Object byte[] 65536
do {
    $n = $p.Read($buf, 0, $buf.Length)
    if ($n -eq 0) { break }
    $all.Write($buf, 0, $n)
} while (-not $p.IsMessageComplete)
$p.Dispose()
[Convert]::ToBase64String($all.ToArray())
