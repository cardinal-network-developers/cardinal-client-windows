# Starts a program on the signed-in person's desktop, as if they had:
#   gui.ps1 C:\path\program.exe [arguments]
param([string]$Exe, [string]$Arguments = "")
$dir = Split-Path $Exe
$a = if ($Arguments) {
  New-ScheduledTaskAction -Execute $Exe -Argument $Arguments -WorkingDirectory $dir
} else {
  New-ScheduledTaskAction -Execute $Exe -WorkingDirectory $dir
}
$p = New-ScheduledTaskPrincipal -UserId "cardinal" -LogonType Interactive
Register-ScheduledTask -TaskName "gui" -Action $a -Principal $p -Force | Out-Null
Start-ScheduledTask -TaskName "gui"
