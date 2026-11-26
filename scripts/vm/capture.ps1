# Asks the Cardinal service on this machine several things, each over its
# own connection to its pipe in message mode, as the window does, and prints
# each reply's message in base64 on a line of its own ("-" where none came):
# capture.ps1 -B64 <requests, each its message in base64, apart by commas>.
# The drive keeps what came (DRIVE_CAPTURE), for the tests that read replies.
param([string]$B64 = "DQAI")
$name = Get-ChildItem \\.\pipe\ | Where-Object Name -like "cardinal-*" | Select-Object -First 1 -ExpandProperty Name
foreach ($one in $B64.Split(",")) {
    try {
        $p = New-Object System.IO.Pipes.NamedPipeClientStream(".", $name, [System.IO.Pipes.PipeDirection]::InOut)
        $p.Connect(3000)
        $p.ReadMode = [System.IO.Pipes.PipeTransmissionMode]::Message
        [byte[]]$req = [Convert]::FromBase64String($one)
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
    } catch {
        "-"
    }
}
