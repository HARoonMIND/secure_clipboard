Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$root = [System.Windows.Automation.AutomationElement]::RootElement

# find all buttons/menus that could be tray-related
$cond = New-Object System.Windows.Automation.PropertyCondition(
  [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
  [System.Windows.Automation.ControlType]::Button)
$els = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $cond)
Write-Host "buttons: $($els.Count)"
foreach ($e in $els) {
  $n = $e.Current.Name
  if ($n -match "clip|chevron|hidden|notif|tray|Show") {
    $r = $e.Current.BoundingRectangle
    Write-Host "  '$n' type=$($e.Current.ControlType.ProgrammaticName) rect=$r"
  }
}

# also check taskbar toolbar items
$tc = New-Object System.Windows.Automation.PropertyCondition(
  [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
  [System.Windows.Automation.ControlType]::ToolBar)
$tbs = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $tc)
foreach ($t in $tbs) {
  Write-Host "TOOLBAR '$($t.Current.Name)' rect=$($t.Current.BoundingRectangle)"
  foreach ($c in $t.FindAll([System.Windows.Automation.TreeScope]::Children,
      [System.Windows.Automation.Condition]::TrueCondition)) {
    Write-Host "    item '$($c.Current.Name)' rect=$($c.Current.BoundingRectangle)"
  }
}
