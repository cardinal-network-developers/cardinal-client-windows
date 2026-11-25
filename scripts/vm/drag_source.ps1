# A stand-in for Explorer, for the drive: a small window titled "Drag files"
# at the top left of the screen whose one label is dragged as Explorer drags
# files (a file drop, offering copy and move). When the drag ends it writes
# what the drop took to the report: Copy, Move or None.
#   powershell -STA -File drag_source.ps1 <report> <path>...
param([Parameter(Mandatory)][string]$Report, [Parameter(ValueFromRemainingArguments)][string[]]$Paths)
Add-Type -AssemblyName System.Windows.Forms
$form = New-Object System.Windows.Forms.Form
$form.Text = "Drag files"
$form.StartPosition = "Manual"
$form.Location = New-Object System.Drawing.Point(0, 0)
$form.Size = New-Object System.Drawing.Size(220, 110)
$form.TopMost = $true
$label = New-Object System.Windows.Forms.Label
$label.Text = "$($Paths.Count) to drag"
$label.Dock = "Fill"
$label.TextAlign = "MiddleCenter"
$label.add_MouseDown({
    $files = New-Object System.Collections.Specialized.StringCollection
    foreach ($p in $Paths) { [void]$files.Add($p) }
    $data = New-Object System.Windows.Forms.DataObject
    $data.SetFileDropList($files)
    $took = $label.DoDragDrop($data, [System.Windows.Forms.DragDropEffects]::Copy -bor [System.Windows.Forms.DragDropEffects]::Move)
    Set-Content -Path $Report -Value $took
})
$form.Controls.Add($label)
[System.Windows.Forms.Application]::Run($form)
