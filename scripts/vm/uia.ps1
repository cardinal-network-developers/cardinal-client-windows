# What a screen reader sees of the Cardinal window, and acting on it by name.
# Run in the signed-in session (UI Automation does not cross sessions):
#   uia.ps1 dump                 every element with a name: type|name|value|x,y,w,h
#   uia.ps1 invoke <name>        press the button (or select the item) of that name
#   uia.ps1 set <name> <text>    put text in the field of that name
#   uia.ps1 focus <name>         give that element the keyboard
#   uia.ps1 edit <n> <text>      put text in the window's nth field, from 0
#   uia.ps1 scroll <name> up5    scroll what holds that element, by lines (up5, down12)
# The answer is written to C:\Users\cardinal\uia-out.txt.
param([string]$Cmd = "dump", [string]$Name = "", [string]$Text = "")
$ErrorActionPreference = "Stop"
$out = "C:\Users\cardinal\uia-out.txt"
if ($Cmd -eq "file") {
  $j = Get-Content C:\Users\cardinal\uia-args.json -Raw -Encoding utf8 | ConvertFrom-Json
  $Cmd = $j.cmd; $Name = $j.name; $Text = $j.text
}
try {
  Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
  $A = [System.Windows.Automation.AutomationElement]
  $proc = Get-Process Cardinal -ErrorAction Stop | Select-Object -First 1
  $cond = New-Object System.Windows.Automation.PropertyCondition($A::ProcessIdProperty, $proc.Id)
  # The window and any dialog of its own, the newest last.
  $wins = $A::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $cond)
  if ($wins.Count -eq 0) { throw "no Cardinal window" }
  $all = @()
  foreach ($w in $wins) {
    $all += $w
    $all += @($w.FindAll([System.Windows.Automation.TreeScope]::Descendants,
      [System.Windows.Automation.Condition]::TrueCondition))
  }
  function ValueOf($e) {
    try { return $e.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value } catch { return "" }
  }
  function Candidates($n) {
    @($all | Where-Object { $_.Current.Name -eq $n -and -not $_.Current.IsOffscreen }) +
    @($all | Where-Object { $_.Current.Name -ne $n -and $_.Current.Name -like "*$n*" -and -not $_.Current.IsOffscreen })
  }
  function Find($n) {
    $exact = @($all | Where-Object { $_.Current.Name -eq $n -and -not $_.Current.IsOffscreen })
    if ($exact.Count) { return $exact[0] }
    $part = @($all | Where-Object { $_.Current.Name -like "*$n*" -and -not $_.Current.IsOffscreen })
    if ($part.Count) { return $part[0] }
    throw "nothing named '$n'"
  }
  switch ($Cmd) {
    "dump" {
      $lines = foreach ($e in $all) {
        $c = $e.Current
        if ($c.IsOffscreen) { continue }
        # One line each: line breaks in a name or a value are written \n.
        $v = (ValueOf $e) -replace "`r?`n", "\n"
        $n = $c.Name -replace "`r?`n", "\n"
        if (-not $n -and -not $v) { continue }
        $r = $c.BoundingRectangle
        "{0}|{1}|{2}|{3},{4},{5},{6}" -f $c.ControlType.ProgrammaticName.Replace("ControlType.", ""),
          $n, $v, [int]$r.X, [int]$r.Y, [int]$r.Width, [int]$r.Height
      }
      Set-Content -Path $out -Value (@("OK") + $lines) -Encoding utf8
    }
    "invoke" {
      # The first of that name that can be pressed: a list's row, not the label in it.
      foreach ($e in (Candidates $Name)) {
      foreach ($p in @([System.Windows.Automation.InvokePattern]::Pattern,
                       [System.Windows.Automation.SelectionItemPattern]::Pattern,
                       [System.Windows.Automation.TogglePattern]::Pattern)) {
        $pat = $null
        if ($e.TryGetCurrentPattern($p, [ref]$pat)) {
          if ($pat -is [System.Windows.Automation.InvokePattern]) { $pat.Invoke() }
          elseif ($pat -is [System.Windows.Automation.SelectionItemPattern]) { $pat.Select() }
          else { $pat.Toggle() }
          Set-Content -Path $out -Value "OK" -Encoding utf8
          return
        }
      }
      }
      throw "nothing named '$Name' can be pressed"
    }
    "set" {
      # The first of that name that holds text: a field, not the heading above it.
      foreach ($e in (Candidates $Name)) {
        $pat = $null
        if ($e.TryGetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern, [ref]$pat) -and -not $pat.Current.IsReadOnly) {
          $pat.SetValue($Text)
          Set-Content -Path $out -Value "OK" -Encoding utf8
          return
        }
      }
      throw "nothing named '$Name' takes text"
    }
    "edit" {
      # The field at this place among the window's fields, from 0, for fields
      # without a name.
      $edits = @($all | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Edit -and -not $_.Current.IsOffscreen })
      $edits[[int]$Name].GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Text)
      Set-Content -Path $out -Value "OK" -Encoding utf8
    }
    "scroll" {
      # Scrolls what holds the element of that name: up or down, by lines.
      $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
      $e = Find $Name
      $pat = $null
      while ($e -and -not $e.TryGetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern, [ref]$pat)) {
        $e = $walker.GetParent($e)
      }
      if (-not $pat) { throw "nothing scrolls '$Name'" }
      $step = if ($Text -like "up*") { [System.Windows.Automation.ScrollAmount]::SmallDecrement } else { [System.Windows.Automation.ScrollAmount]::SmallIncrement }
      $n = [int]($Text -replace "[^0-9]", "")
      for ($i = 0; $i -lt $n; $i++) { $pat.ScrollVertical($step) }
      Set-Content -Path $out -Value "OK" -Encoding utf8
    }
    "focus" {
      (Find $Name).SetFocus()
      Set-Content -Path $out -Value "OK" -Encoding utf8
    }
  }
} catch {
  Set-Content -Path $out -Value ("ERROR " + $_.Exception.Message) -Encoding utf8
}
