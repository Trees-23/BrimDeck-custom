param([Parameter(Mandatory)][int]$LabProcessId, [Parameter(Mandatory)][string]$Screenshot)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class RelayLabCapture {
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,uint flags);
}
'@
$scope = [System.Windows.Automation.TreeScope]::Descendants
$all = [System.Windows.Automation.Condition]::TrueCondition
$byPid = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $LabProcessId)
$window = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children, $byPid)
if (-not $window -or $window.Current.Name -notlike '*BrimDeck*验收版*') { throw 'Expected isolated lab window not found' }
function Wait-Lab([scriptblock]$Condition, [string]$Failure) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do { if (& $Condition) { return }; Start-Sleep -Milliseconds 150 } while ($timer.Elapsed.TotalSeconds -lt 12)
    throw $Failure
}
function Text-Contains([string]$Expected) {
    $elements = $window.FindAll($scope, $all)
    foreach ($e in $elements) { if ($e.Current.Name.Contains($Expected)) { return $true } }
    return $false
}
function Button([string]$Name) {
    $condition = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty,$Name)),
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty,[System.Windows.Automation.ControlType]::Button)))
    $button = $window.FindFirst($scope,$condition)
    Wait-Lab { $button.Current.IsEnabled } 'Button remained disabled'
    $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}
Wait-Lab { Text-Contains 'Key A  ·  claude' } 'Worker did not connect'
$comboType = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty,[System.Windows.Automation.ControlType]::ComboBox)
$combos = $window.FindAll($scope, $comboType)
if ($combos.Count -ne 2) { throw 'Expected target and profile selectors' }
function Select-Index($Combo, [int]$Index) {
    Wait-Lab { $Combo.Current.IsEnabled } 'Selector disabled'
    $expand = $Combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern)
    $expand.Expand()
    $itemType = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty,[System.Windows.Automation.ControlType]::ListItem)
    $items = $Combo.FindAll($scope,$itemType)
    $items[$Index].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    $expand.Collapse()
}
Select-Index $combos[0] 3
Select-Index $combos[1] 1
Button '应用到选定目标'
Wait-Lab { Text-Contains 'WSL · Ubuntu:kdm / Codex    →    Key B · codex-demo-b' } 'WSL Codex switch not reflected in UI'
Write-Output 'PASS UI target selection and native switch'
Button '模拟外部切换'
Wait-Lab { Text-Contains 'WSL · Ubuntu:kdm / Codex    →    Key A · codex-demo-a' } 'External switch not observed by poll'
Write-Output 'PASS UI external process state polling'
Button '还原该目标'
Wait-Lab { Text-Contains 'WSL · Ubuntu:kdm / Codex    →    初始配置 / 已还原' } 'Restore not reflected in UI'
Write-Output 'PASS UI restore'
Button '应用到选定目标'
Wait-Lab { Text-Contains 'WSL · Ubuntu:kdm / Codex    →    Key B · codex-demo-b' } 'Final review state not displayed'
$rect = $window.Current.BoundingRectangle
$bitmap = New-Object Drawing.Bitmap([int]$rect.Width,[int]$rect.Height)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
$dc = $graphics.GetHdc()
try { if(-not [RelayLabCapture]::PrintWindow([IntPtr]$window.Current.NativeWindowHandle,$dc,2)){throw 'Window capture failed'} }
finally { $graphics.ReleaseHdc($dc) }
try { $bitmap.Save($Screenshot,[Drawing.Imaging.ImageFormat]::Png) }
finally { $graphics.Dispose(); $bitmap.Dispose() }
Write-Output ('Screenshot: '+$Screenshot)
