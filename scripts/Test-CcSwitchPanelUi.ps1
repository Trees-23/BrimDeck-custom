[CmdletBinding()]
param([Parameter(Mandatory)][string]$Root)
$ErrorActionPreference='Stop'
if([IO.File]::ReadAllText((Join-Path $Root '.brimdeck-relay-acceptance')) -ne 'brimdeck-relay-acceptance-v1'){throw 'Only isolated acceptance is allowed.'}
function Button([string]$Name){ & (Join-Path $PSScriptRoot 'Invoke-CcSwitchIslandUi.ps1') -Root $Root -Action Button -Name $Name }
function Wait-Panel($Expected){
    $timer=[Diagnostics.Stopwatch]::StartNew()
    do {
        $view=Get-Content (Join-Path $Root 'native-view.json') -Raw|ConvertFrom-Json
        if($view.panel -eq $Expected){return $view}
        Start-Sleep -Milliseconds 150
    } while($timer.Elapsed.TotalSeconds -lt 12)
    throw 'Panel lifecycle state did not update.'
}
Button '从 CC Switch 导入'
$view=Wait-Panel 'import'
$buttons=@($view.buttons|Where-Object {$_.name -eq '关闭供应商面板' -or $_.name -like '导入 *'})
if($buttons.Count -lt 2){throw 'Expected flat import choices and close button.'}
foreach($button in $buttons){if($button.x -lt $view.island.left -or $button.y -lt $view.island.top -or
    $button.x+$button.width -gt $view.island.right+1 -or $button.y+$button.height -gt $view.island.bottom+1){throw 'Import action escaped the actual island rectangle.'}}
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$manifest=Get-Content (Join-Path $Root 'acceptance.json') -Raw|ConvertFrom-Json
$uia=[System.Windows.Automation.AutomationElement]
$windows=$uia::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,[System.Windows.Automation.PropertyCondition]::new($uia::ProcessIdProperty,[int]$manifest.processId))
if($windows.Count -ne 1){throw 'Import must not create a detached popup window.'}
Copy-Item -LiteralPath (Join-Path $Root 'native-island.png') -Destination (Join-Path $Root 'fixed-import-panel.png')
Button '关闭供应商面板'; $null=Wait-Panel $null
Button '从 CC Switch 导入';$null=Wait-Panel 'import'
Button '音乐';Button 'AI 用量';$null=Wait-Panel $null
Button '选择 xindu.xyz 的 Key';$null=Wait-Panel 'keys'
Button '显示 Codex · XinDu-主用';$null=Wait-Panel $null
[ordered]@{insideActualIsland=$true;noDetachedPopupWindow=$true;explicitClose=$true;navigationClearsPanel=$true;keyChoiceClosesPanel=$true}|ConvertTo-Json|Set-Content (Join-Path $Root 'panel-regression.json') -Encoding utf8
'PASS: island bounds, no detached window, close, navigation and Key selection'
