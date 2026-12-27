[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Root,
    [ValidateSet('Inspect','Button','Menu','Expand','Group')][string]$Action='Inspect',
    [string]$Name,
    [string]$Value
)
$ErrorActionPreference='Stop'
if ([IO.File]::ReadAllText((Join-Path $Root '.brimdeck-relay-acceptance')) -ne 'brimdeck-relay-acceptance-v1') {throw 'Only the marked isolated island can be automated.'}
$manifest=Get-Content (Join-Path $Root 'acceptance.json') -Raw | ConvertFrom-Json
$process=Get-Process -Id $manifest.processId -ErrorAction Stop
if ($process.Path -ne $manifest.executable -or $process.StartTime.ToUniversalTime().Ticks -ne ([DateTime]$manifest.started).ToUniversalTime().Ticks) {throw 'Acceptance process identity mismatch.'}
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$uia=[System.Windows.Automation.AutomationElement]
$scope=[System.Windows.Automation.TreeScope]::Descendants
$byProcess=[System.Windows.Automation.PropertyCondition]::new($uia::ProcessIdProperty,[int]$process.Id)
$windows=$uia::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,$byProcess)
$elements=[Collections.Generic.List[object]]::new()
foreach($window in $windows){
    $elements.Add($window)
    foreach($element in $window.FindAll($scope,[System.Windows.Automation.Condition]::TrueCondition)){$elements.Add($element)}
}
if($Action -eq 'Inspect'){
    $elements | ForEach-Object {[pscustomobject]@{name=$_.Current.Name;type=$_.Current.ControlType.ProgrammaticName;enabled=$_.Current.IsEnabled;offscreen=$_.Current.IsOffscreen}}
    exit
}
$type=if($Action -eq 'Button'){'ControlType.Button'}elseif($Action -eq 'Group'){'ControlType.Edit'}else{'ControlType.MenuItem'}
$element=$elements | Where-Object {$_.Current.Name -eq $Name -and $_.Current.ControlType.ProgrammaticName -eq $type -and -not $_.Current.IsOffscreen} | Select-Object -First 1
if(-not $element){throw ('Isolated UI element not found: '+$Name)}
switch($Action){
    'Expand' {$element.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()}
    'Group' {$element.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Value)}
    default {$element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()}
}
