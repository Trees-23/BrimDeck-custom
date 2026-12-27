[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Root,
    [Parameter(Mandatory)][string]$Check,
    [ValidateSet('windows','wsl')][string]$Environment,
    [string]$Column,
    [int]$Displays=-1,
    [switch]$Empty,
    [switch]$Offline,
    [switch]$Online
)
$ErrorActionPreference='Stop'
if([IO.File]::ReadAllText((Join-Path $Root '.brimdeck-relay-acceptance')) -ne 'brimdeck-relay-acceptance-v1'){throw 'Isolated root required.'}
$watch=[Diagnostics.Stopwatch]::StartNew()
do{
    try { $state=Get-Content -LiteralPath (Join-Path $Root 'native-view.json') -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop }
    catch { Start-Sleep -Milliseconds 200; continue }
    $ok=(!$Environment -or $state.environment -eq $Environment) -and (!$Column -or $state.columns -contains $Column) -and
        ($Displays -lt 0 -or $state.displays -eq $Displays) -and (!$Empty -or $state.columns.Count -eq 0) -and
        (!$Offline -or !$state.online) -and (!$Online -or $state.online)
    if($ok){break}
    Start-Sleep -Milliseconds 200
}while($watch.Elapsed.TotalSeconds -lt 20)
if(!$ok){throw ('Island state check failed: '+$Check)}
$path=Join-Path $Root 'ui-checks.json'
[object[]]$checks=@()
if(Test-Path -LiteralPath $path){$checks=@(Get-Content -LiteralPath $path -Raw | ConvertFrom-Json)}
$checks+=@([pscustomobject]@{check=$Check;environment=$state.environment;online=$state.online;displays=$state.displays;columns=$state.columns;time=[DateTime]::UtcNow.ToString('o')})
ConvertTo-Json -InputObject $checks -Depth 6 | Set-Content -LiteralPath $path -Encoding utf8
Copy-Item -LiteralPath (Join-Path $Root 'native-island.png') -Destination (Join-Path $Root ($checks.Count.ToString('00')+'-island.png'))
Write-Output ('PASS: '+$Check)
