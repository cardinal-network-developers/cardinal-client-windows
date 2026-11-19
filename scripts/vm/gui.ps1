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
# A program still running from the last start does not stop this one, and
# none is stopped after a while.
$s = New-ScheduledTaskSettingsSet -MultipleInstances Parallel -ExecutionTimeLimit ([TimeSpan]::Zero)
Register-ScheduledTask -TaskName "gui" -Action $a -Principal $p -Settings $s -Force | Out-Null
Start-ScheduledTask -TaskName "gui"
