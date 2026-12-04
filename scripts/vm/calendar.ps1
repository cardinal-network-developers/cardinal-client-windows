# Runs cardinal-calendar.exe (beside this script) as a program of the
# person's, against the service's pipe for programs, and writes what it said
# and its exit code to calendar-out.txt beside it: run in the signed-in
# session (a scheduled task), not elevated, as a person starts a program.
#   calendar.ps1 -Pipe \\.\pipe\cardinal-cardinal-apps new Holidays
param([Parameter(Mandatory)][string]$Pipe, [Parameter(ValueFromRemainingArguments)][string[]]$Rest)
$dir = $PSScriptRoot
$env:CARDINAL_APP_SOCKET = $Pipe
$said = & (Join-Path $dir "cardinal-calendar.exe") @Rest 2>&1
"$(($said | ForEach-Object { "$_" }) -join ' ') exit $LASTEXITCODE" | Set-Content (Join-Path $dir "calendar-out.txt") -Encoding utf8
