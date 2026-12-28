[CmdletBinding()]
param([Parameter(Mandatory)][string]$Root)
$ErrorActionPreference='Stop'
if([IO.File]::ReadAllText((Join-Path $Root '.brimdeck-relay-acceptance')) -ne 'brimdeck-relay-acceptance-v1'){throw 'Only a marked isolated UI is allowed.'}
$manifest=Get-Content (Join-Path $Root 'acceptance.json') -Raw|ConvertFrom-Json
$process=Get-Process -Id $manifest.processId -ErrorAction Stop
if($process.Path -ne $manifest.executable -or $process.StartTime.ToUniversalTime().Ticks -ne ([DateTime]$manifest.started).ToUniversalTime().Ticks){throw 'Acceptance process identity mismatch.'}
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$uia=[System.Windows.Automation.AutomationElement];$scope=[System.Windows.Automation.TreeScope]::Descendants
$condition=[System.Windows.Automation.PropertyCondition]::new($uia::ProcessIdProperty,[int]$process.Id)
function Window { $uia::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children,$condition) }
function Invoke-Button([string]$Name,[int]$Index=0){
    $buttons=@((Window).FindAll($scope,[System.Windows.Automation.AndCondition]::new(
        [System.Windows.Automation.PropertyCondition]::new($uia::NameProperty,$Name),
        [System.Windows.Automation.PropertyCondition]::new($uia::ControlTypeProperty,[System.Windows.Automation.ControlType]::Button)))|Where-Object {!$_.Current.IsOffscreen})
    if($buttons.Count -le $Index){throw ('Missing visible button '+$Name)}
    $buttons[$Index].GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}
function Wait-View($Panel,[int]$Count){
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do {
        $view=Get-Content (Join-Path $Root 'native-view.json') -Raw|ConvertFrom-Json
        if($view.panel -eq $Panel -and $view.displays -eq $Count){return $view}
        Start-Sleep -Milliseconds 150
    } while($watch.Elapsed.TotalSeconds -lt 12)
    throw 'Removal UI state did not match expected panel and count.'
}
$initial=Get-Content (Join-Path $Root 'cc-switch-displays.json') -Raw|ConvertFrom-Json
if($initial.displays.Count -ne 2){throw 'Use the controlled two-column fixture.'}
Invoke-Button '选择 xindu.xyz 的 Key';$null=Wait-View 'keys' 2
$names=@((Window).FindAll($scope,[System.Windows.Automation.Condition]::TrueCondition)|ForEach-Object {$_.Current.Name})
if($names -contains '移除此显示'){throw 'Remove must not be hidden in the Key chooser.'}
Invoke-Button '关闭供应商面板';$null=Wait-View $null 2
Invoke-Button '移除当前显示' 1;$null=Wait-View 'remove' 2
Invoke-Button '取消移除显示';$null=Wait-View $null 2
Invoke-Button '移除当前显示' 1;$null=Wait-View 'remove' 2
Invoke-Button '关闭供应商面板';$null=Wait-View $null 2
Invoke-Button '移除当前显示' 1;$null=Wait-View 'remove' 2
Copy-Item -LiteralPath (Join-Path $Root 'native-island.png') -Destination (Join-Path $Root 'remove-confirmation.png')
Invoke-Button '确认移除显示';$after=Wait-View $null 1
if($after.columns -contains 'Codex · XinDu-主用'){throw 'Confirmed display was not removed.'}
Invoke-Button '从 CC Switch 导入';$null=Wait-View 'import' 1
Invoke-Button '导入 codex · XinDu-主用';$restored=Wait-View $null 2
if($restored.columns -notcontains 'Codex · XinDu-主用'){throw 'Removal changed the upstream provider or failed reimport.'}
[ordered]@{outsideKeyChooser=$true;confirmationRequired=$true;cancelPreservesDisplay=$true;closeCancels=$true;confirmRemovesOnlyDisplay=$true;upstreamProviderRemainsImportable=$true;syntheticOnly=$true}|ConvertTo-Json|Set-Content (Join-Path $Root 'remove-regression.json') -Encoding utf8
'PASS: external remove button, confirmation/cancel and source-preserving reimport'
