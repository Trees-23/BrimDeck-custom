[CmdletBinding()]
param([Parameter(Mandatory)][string]$Root,[Parameter(Mandatory)][string[]]$Texts)
$ErrorActionPreference='Stop'
if([IO.File]::ReadAllText((Join-Path $Root '.brimdeck-relay-acceptance')) -ne 'brimdeck-relay-acceptance-v1'){throw 'Marked isolated island required.'}
$manifest=Get-Content (Join-Path $Root 'acceptance.json') -Raw|ConvertFrom-Json
$process=Get-Process -Id $manifest.processId -ErrorAction Stop
if($process.Path -ne $manifest.executable -or $process.StartTime.ToUniversalTime().Ticks -ne ([DateTime]$manifest.started).ToUniversalTime().Ticks){throw 'Acceptance process identity mismatch.'}
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$uia=[System.Windows.Automation.AutomationElement]
$scope=[System.Windows.Automation.TreeScope]::Descendants
$window=$uia::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children,[System.Windows.Automation.PropertyCondition]::new($uia::ProcessIdProperty,[int]$process.Id))
$names=@($window.FindAll($scope,[System.Windows.Automation.Condition]::TrueCondition)|ForEach-Object {$_.Current.Name})
foreach($text in $Texts){if($names -notcontains $text){throw ('Original island text missing: '+$text)}}
[ordered]@{originalWpfWindow=$true;texts=$Texts;passed=$true} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $Root 'render-text-checks.json') -Encoding utf8
'PASS: original island exposes all expected official periods and relay date rows'
