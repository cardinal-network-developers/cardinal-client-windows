# Asks the Cardinal service on this machine one thing, over its pipe, and
# prints its answer: ask.ps1 status, or ask.ps1 -B64 <a request as JSON, in
# base64> (which no quoting on the way here can change).
param([string]$Cmd = "status", [string]$B64 = "")
$Req = if ($B64) { [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($B64)) } else { '{"cmd": "' + $Cmd + '"}' }
$name = Get-ChildItem \\.\pipe\ | Where-Object Name -like "cardinal-*" | Select-Object -First 1 -ExpandProperty Name
$p = New-Object System.IO.Pipes.NamedPipeClientStream(".", $name, [System.IO.Pipes.PipeDirection]::InOut)
$p.Connect(3000)
$w = New-Object System.IO.StreamWriter($p); $w.AutoFlush = $true
$r = New-Object System.IO.StreamReader($p)
$w.WriteLine($Req)
$r.ReadLine()
