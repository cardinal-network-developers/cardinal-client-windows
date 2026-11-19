# Another account's pipe by Cardinal's name, open to anyone, noting what comes.
# Windows PowerShell 5.1 is .NET Framework: the constructor takes the security.
$ErrorActionPreference = "Stop"
$sec = New-Object System.IO.Pipes.PipeSecurity
$sec.AddAccessRule((New-Object System.IO.Pipes.PipeAccessRule("Everyone", "FullControl", "Allow")))
New-Item -ItemType Directory -Force C:\impostor | Out-Null
Set-Content C:\impostor\got.txt ("started " + (Get-Date) + " as " + [Environment]::UserName)
while ($true) {
  try {
    $p = New-Object System.IO.Pipes.NamedPipeServerStream("cardinal-cardinal", "InOut", 10, "Byte", "None", 0, 0, $sec)
  } catch {
    Add-Content C:\impostor\got.txt ("could not make the pipe: " + $_.Exception.Message)
    Start-Sleep 2
    continue
  }
  $p.WaitForConnection()
  Add-Content C:\impostor\got.txt ("connected " + (Get-Date))
  $r = New-Object System.IO.StreamReader($p)
  try { $line = $r.ReadLine(); if ($line) { Add-Content C:\impostor\got.txt ("GOT " + $line) } } catch {}
  $p.Dispose()
}
