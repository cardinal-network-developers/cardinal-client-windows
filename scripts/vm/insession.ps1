# Runs uia.ps1 in the signed-in session with the arguments given, waits for it,
# and prints its answer: insession.ps1 <cmd> [name] [text]
param([string]$Cmd = "dump", [string]$Name = "", [string]$Text = "")
$dir = "C:\Users\cardinal"
@{cmd = $Cmd; name = $Name; text = $Text} | ConvertTo-Json | Set-Content "$dir\uia-args.json" -Encoding utf8
Remove-Item "$dir\uia-out.txt" -ErrorAction SilentlyContinue
$a = New-ScheduledTaskAction -Execute "powershell.exe" `
  -Argument "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File $dir\uia.ps1 file"
$p = New-ScheduledTaskPrincipal -UserId "cardinal" -LogonType Interactive
Register-ScheduledTask -TaskName "uia" -Action $a -Principal $p -Force | Out-Null
Start-ScheduledTask -TaskName "uia"
for ($i = 0; $i -lt 60; $i++) {
  Start-Sleep -Milliseconds 250
  if (Test-Path "$dir\uia-out.txt") { Start-Sleep -Milliseconds 150; Get-Content "$dir\uia-out.txt" -Encoding utf8; exit 0 }
}
"ERROR no answer"
