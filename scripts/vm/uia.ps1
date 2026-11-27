# What a screen reader sees of the Cardinal window, and acting on it by name.
# Run in the signed-in session (UI Automation does not cross sessions):
#   uia.ps1 dump                 every element with a name: type|name|value|x,y,w,h
#                                (a check box's value is On or Off)
#   uia.ps1 invoke <name>        press the button (or select the item, or open the expander) of that name
#   uia.ps1 focused              what has the keyboard: type|name|x,y,w,h
#   uia.ps1 tree                 every element, named or not, as a screen reader's tree
#   uia.ps1 set <name> <text>    put text in the field of that name
#   uia.ps1 focus <name>         give that element the keyboard
#   uia.ps1 edit <n> <text>      put text in the window's nth field, from 0
#   uia.ps1 scroll <name> up5    scroll what holds that element, by lines (up5, down12)
#   uia.ps1 reveal <name>        scroll a list until its row of that name (or starting with it) is in sight
#   uia.ps1 toasts               Cardinal's notifications: group|tag|text|text
#   uia.ps1 close                close the window, as its close button does
#   uia.ps1 getclip | setclip <text>   this person's clipboard
#   uia.ps1 press <name>         press a button of that name anywhere on the desktop
#   uia.ps1 where <name> [type]  where the first element of that name (and type, such as Button) on the desktop is: x,y,w,h
#   uia.ps1 resize <w>x<h> <x>,<y>   the window moved to x,y and made w by h, as dragging its edges does
# The answer is written to C:\Users\cardinal\uia-out.txt.
param([string]$Cmd = "dump", [string]$Name = "", [string]$Text = "")
$ErrorActionPreference = "Stop"
$out = "C:\Users\cardinal\uia-out.txt"
if ($Cmd -eq "file") {
  $j = Get-Content C:\Users\cardinal\uia-args.json -Raw -Encoding utf8 | ConvertFrom-Json
  $Cmd = $j.cmd; $Name = $j.name; $Text = $j.text
}
if ($Cmd -eq "focused") {
  Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
  $e = [System.Windows.Automation.AutomationElement]::FocusedElement
  $c = $e.Current; $r = $c.BoundingRectangle
  if ($r.IsEmpty) { $r = New-Object System.Windows.Rect(0, 0, 0, 0) }
  $line = "{0}|{1}|{2},{3},{4},{5}" -f $c.ControlType.ProgrammaticName.Replace("ControlType.", ""), ($c.Name -replace "`r?`n", "\n"), [int]$r.X, [int]$r.Y, [int]$r.Width, [int]$r.Height
  Set-Content -Path $out -Value @("OK", $line) -Encoding utf8
  return
}
if ($Cmd -eq "tree") {
  # Every element of Cardinal's windows, named or not, as a screen reader's tree: depth, type, name, id, class, focusable, help text.
  try {
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $A = [System.Windows.Automation.AutomationElement]
    $proc = Get-Process Cardinal -ErrorAction Stop | Select-Object -First 1
    $cond = New-Object System.Windows.Automation.PropertyCondition($A::ProcessIdProperty, $proc.Id)
    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    $lines = New-Object System.Collections.ArrayList
    function Walk($e, $d) {
      $c = $e.Current
      if (-not $c.IsOffscreen) {
        $r = $c.BoundingRectangle
        if ($r.IsEmpty) { $r = New-Object System.Windows.Rect(0, 0, 0, 0) }
        $null = $lines.Add(("{0}{1}|{2}|{3}|{4}|focusable={5}|help={6}|{7},{8},{9},{10}" -f ("  " * $d), $c.ControlType.ProgrammaticName.Replace("ControlType.", ""), ($c.Name -replace "`r?`n", "\n"), $c.AutomationId, $c.ClassName, $c.IsKeyboardFocusable, $c.HelpText, [int]$r.X, [int]$r.Y, [int]$r.Width, [int]$r.Height))
      }
      $ch = $walker.GetFirstChild($e)
      while ($ch) { Walk $ch ($d + 1); $ch = $walker.GetNextSibling($ch) }
    }
    foreach ($w in $A::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $cond)) { Walk $w 0 }
    Set-Content -Path $out -Value (@("OK") + $lines) -Encoding utf8
  } catch { Set-Content -Path $out -Value ("ERROR " + $_.Exception.Message) -Encoding utf8 }
  return
}
if ($Cmd -eq "desktop") {
  # Each top-level window: its class, process and name, and the buttons in it.
  Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
  $A = [System.Windows.Automation.AutomationElement]
  $lines = foreach ($w in $A::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
      [System.Windows.Automation.Condition]::TrueCondition)) {
    $c = $w.Current
    $p = (Get-Process -Id $c.ProcessId -ErrorAction SilentlyContinue).ProcessName
    "{0}|{1}|{2}" -f $c.ClassName, $p, $c.Name
    $bc = New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)
    foreach ($b in $w.FindAll([System.Windows.Automation.TreeScope]::Descendants, $bc)) { "  button|" + $b.Current.Name }
  }
  Set-Content -Path $out -Value (@("OK") + $lines) -Encoding utf8
  return
}
if ($Cmd -eq "where") {
  # Anything on the desktop by its name, such as an icon in the notification
  # area or an item of its menu, for a real click there.
  try {
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $cond = New-Object System.Windows.Automation.PropertyCondition(
      [System.Windows.Automation.AutomationElement]::NameProperty, $Name)
    $e = @([System.Windows.Automation.AutomationElement]::RootElement.FindAll(
      [System.Windows.Automation.TreeScope]::Descendants, $cond) |
      Where-Object { -not $Text -or $_.Current.ControlType.ProgrammaticName -eq "ControlType.$Text" })[0]
    if (-not $e) { throw "nothing on the desktop is named '$Name'" }
    $r = $e.Current.BoundingRectangle
    Set-Content -Path $out -Value @("OK", ("{0},{1},{2},{3}" -f [int]$r.X, [int]$r.Y, [int]$r.Width, [int]$r.Height)) -Encoding utf8
  } catch {
    Set-Content -Path $out -Value ("ERROR " + $_.Exception.Message) -Encoding utf8
  }
  return
}
if ($Cmd -eq "press") {
  # A button of that name anywhere on the desktop, such as on a notification.
  try {
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $cond = New-Object System.Windows.Automation.PropertyCondition(
      [System.Windows.Automation.AutomationElement]::NameProperty, $Name)
    $e = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst(
      [System.Windows.Automation.TreeScope]::Descendants, $cond)
    if (-not $e) { throw "nothing on the desktop is named '$Name'" }
    $e.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Set-Content -Path $out -Value "OK" -Encoding utf8
  } catch {
    Set-Content -Path $out -Value ("ERROR " + $_.Exception.Message) -Encoding utf8
  }
  return
}
if ($Cmd -eq "toasts-clear") {
  $null = [Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
  Get-ChildItem HKCU:\Software\Classes\AppUserModelId -ErrorAction SilentlyContinue |
    Where-Object { (Get-ItemProperty $_.PSPath).DisplayName -eq "Cardinal" } |
    ForEach-Object { [Windows.UI.Notifications.ToastNotificationManager]::History.Clear($_.PSChildName) }
  Set-Content -Path $out -Value "OK" -Encoding utf8
  return
}
if ($Cmd -eq "getclip") {
  Add-Type -AssemblyName System.Windows.Forms
  $t = [System.Windows.Forms.Clipboard]::GetText()
  Set-Content -Path $out -Value (@("OK") + ($t -replace "`r?`n", "\n")) -Encoding utf8
  return
}
if ($Cmd -eq "setclip") {
  Add-Type -AssemblyName System.Windows.Forms
  [System.Windows.Forms.Clipboard]::SetText($Name)
  Set-Content -Path $out -Value "OK" -Encoding utf8
  return
}
if ($Cmd -eq "toasts") {
  # What the notification centre holds of Cardinal's: group|tag|its lines.
  try {
    $null = [Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
    $ids = @(Get-ChildItem HKCU:\Software\Classes\AppUserModelId -ErrorAction SilentlyContinue |
      Where-Object { (Get-ItemProperty $_.PSPath).DisplayName -eq "Cardinal" } | ForEach-Object PSChildName)
    $lines = foreach ($id in $ids) {
      foreach ($n in [Windows.UI.Notifications.ToastNotificationManager]::History.GetHistory($id)) {
        $texts = @($n.Content.GetElementsByTagName("text") | ForEach-Object { $_.InnerText -replace "`r?`n", "\n" })
        "{0}|{1}|{2}" -f $n.Group, $n.Tag, ($texts -join "|")
      }
    }
    Set-Content -Path $out -Value (@("OK") + $lines) -Encoding utf8
  } catch {
    Set-Content -Path $out -Value ("ERROR " + $_.Exception.Message) -Encoding utf8
  }
  return
}
try {
  Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
  $A = [System.Windows.Automation.AutomationElement]
  $proc = Get-Process Cardinal -ErrorAction Stop | Select-Object -First 1
  $cond = New-Object System.Windows.Automation.PropertyCondition($A::ProcessIdProperty, $proc.Id)
  # The window and any dialog of its own, the newest first: with a dialog
  # open, a name is looked for in it before the window behind it.
  $wins = @($A::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $cond))
  if ($wins.Count -eq 0) { throw "no Cardinal window" }
  [array]::Reverse($wins)
  $all = @()
  foreach ($w in $wins) {
    $all += $w
    $all += @($w.FindAll([System.Windows.Automation.TreeScope]::Descendants,
      [System.Windows.Automation.Condition]::TrueCondition))
  }
  function ValueOf($e) {
    try { return $e.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value } catch { }
    # A check box or a switch says whether it is on: On, Off or Indeterminate.
    try { return [string]$e.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Current.ToggleState } catch { return "" }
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
        # An element with no size (a picture not yet there) has an empty box.
        if ($r.IsEmpty) { $r = New-Object System.Windows.Rect(0, 0, 0, 0) }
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
                       [System.Windows.Automation.TogglePattern]::Pattern,
                       [System.Windows.Automation.ExpandCollapsePattern]::Pattern)) {
        $pat = $null
        if ($e.TryGetCurrentPattern($p, [ref]$pat)) {
          if ($pat -is [System.Windows.Automation.InvokePattern]) { $pat.Invoke() }
          elseif ($pat -is [System.Windows.Automation.SelectionItemPattern]) { $pat.Select() }
          elseif ($pat -is [System.Windows.Automation.TogglePattern]) { $pat.Toggle() }
          elseif ($pat.Current.ExpandCollapseState -eq [System.Windows.Automation.ExpandCollapseState]::Expanded) { $pat.Collapse() }
          else { $pat.Expand() }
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
    "reveal" {
      # A list's row brought into sight: the first whose name is, or else
      # starts with, that name. Earlier parts leave many conversations, and
      # a row scrolled out of the list's sight, or not drawn at all (the
      # list draws only the rows in sight), cannot be clicked.
      foreach ($l in @($all | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::List })) {
        $ic = $null
        if (-not $l.TryGetCurrentPattern([System.Windows.Automation.ItemContainerPattern]::Pattern, [ref]$ic)) { continue }
        $hit = $null
        $item = $ic.FindItemByProperty($null, $null, $null)
        while ($item) {
          $n = "$($item.Current.Name)"
          if ($n -eq $Name) { $hit = $item; break }
          if (-not $hit -and $n.StartsWith($Name)) { $hit = $item }
          $item = $ic.FindItemByProperty($item, $null, $null)
        }
        if (-not $hit) { continue }
        $v = $null
        if ($hit.TryGetCurrentPattern([System.Windows.Automation.VirtualizedItemPattern]::Pattern, [ref]$v)) { $v.Realize() }
        $s = $null
        if ($hit.TryGetCurrentPattern([System.Windows.Automation.ScrollItemPattern]::Pattern, [ref]$s)) { $s.ScrollIntoView() }
        Set-Content -Path $out -Value "OK" -Encoding utf8
        return
      }
      throw "no list has a row named '$Name'"
    }
    "resize" {
      # The window itself (not a dialog of it), through its Transform pattern.
      $w = @($wins | Where-Object { $_.Current.Name -eq "Cardinal" })[0]
      $t = $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)
      $size = $Name -split "x"
      $at = $Text -split ","
      if ($at.Count -eq 2) { $t.Move([double]$at[0], [double]$at[1]) }
      $t.Resize([double]$size[0], [double]$size[1])
      Set-Content -Path $out -Value "OK" -Encoding utf8
    }
    "close" {
      # The window's own close button, as a person presses it.
      $wins[0].GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
      Set-Content -Path $out -Value "OK" -Encoding utf8
    }
    "focus" {
      # The window first: started in the background it may not have the
      # foreground, and keys would go to whatever has. Windows lets a program
      # take the foreground just after a key it sees, so an Alt goes first.
      Add-Type -Namespace W -Name U -MemberDefinition @"
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
"@
      [W.U]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero)
      [W.U]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)
      $null = [W.U]::SetForegroundWindow([IntPtr]$wins[0].Current.NativeWindowHandle)
      Start-Sleep -Milliseconds 200
      (Find $Name).SetFocus()
      Set-Content -Path $out -Value "OK" -Encoding utf8
    }
  }
} catch {
  Set-Content -Path $out -Value ("ERROR " + $_.Exception.Message) -Encoding utf8
}
