[CmdletBinding()]
param(
    [ValidateSet('Prepare','Start','Stop')][string]$Action = 'Prepare',
    [string]$Root,
    [string]$Discovery
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$artifacts = [IO.Path]::GetFullPath((Join-Path $repo '.artifacts'))
if (-not $Root) { $Root = Join-Path $artifacts ('relay-native-' + [guid]::NewGuid().ToString('N')) }
$Root = [IO.Path]::GetFullPath($Root)
if (-not $Root.StartsWith($artifacts + '\', [StringComparison]::OrdinalIgnoreCase) -or -not (Split-Path $Root -Leaf).StartsWith('relay-native-')) { throw 'Use a new relay-native-* directory inside this repository .artifacts.' }
$marker = Join-Path $Root '.brimdeck-relay-acceptance'
$manifestPath = Join-Path $Root 'acceptance.json'
if ($Action -eq 'Prepare') {
    if (Test-Path -LiteralPath $Root) { throw 'Prepare requires a fresh directory.' }
    if (-not $Discovery -or -not [IO.Path]::IsPathFullyQualified($Discovery)) { throw 'An isolated CC Switch discovery path is required.' }
    $ccRoot = Split-Path (Split-Path $Discovery -Parent) -Parent
    if (-not (Split-Path $ccRoot -Leaf).StartsWith('native-acceptance-') -or [IO.File]::ReadAllText((Join-Path $ccRoot '.acceptance-owned')) -ne 'cc-switch-native-acceptance-v1') { throw 'Discovery must belong to the marked CC Switch acceptance instance.' }
    New-Item -ItemType Directory -Path $Root | Out-Null
    [IO.File]::WriteAllText($marker, 'brimdeck-relay-acceptance-v1')
    [ordered]@{ root=$Root; discovery=$Discovery; executable=(Join-Path $repo 'src\BrimDeck\bin\Release\net10.0-windows10.0.22621.0\BrimDeck.exe'); processId=$null; started=$null } | ConvertTo-Json | Set-Content -LiteralPath $manifestPath -Encoding utf8
    [pscustomobject]@{root=$Root; prepared=$true}; exit
}
if ([IO.File]::ReadAllText($marker) -ne 'brimdeck-relay-acceptance-v1') { throw 'Acceptance marker missing.' }
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($manifest.root -ne $Root) { throw 'Acceptance manifest mismatch.' }
$running = if ($manifest.processId) {Get-Process -Id $manifest.processId -ErrorAction SilentlyContinue} else {$null}
if ($running -and ($running.Path -ne $manifest.executable -or $running.StartTime.ToUniversalTime().ToString('o') -ne ([DateTime]$manifest.started).ToUniversalTime().ToString('o'))) {throw 'Process identity mismatch.'}
if ($Action -eq 'Stop') {
    if ($running) { Stop-Process -Id $running.Id -Force }
    $manifest.processId=$null; $manifest.started=$null
} else {
    if ($running) {throw 'Acceptance instance already running.'}
    $env:DOTNET_ROOT='D:\Code\Worker\.brimdeck-tools\dotnet'
    $process = Start-Process -FilePath $manifest.executable -ArgumentList @('--relay-acceptance', ('"'+$Root+'"'), ('"'+$manifest.discovery+'"')) -WorkingDirectory $Root -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $Root 'stdout.log') -RedirectStandardError (Join-Path $Root 'stderr.log')
    $manifest.processId=$process.Id; $manifest.started=$process.StartTime.ToUniversalTime().ToString('o')
}
$manifest | ConvertTo-Json | Set-Content -LiteralPath $manifestPath -Encoding utf8
$manifest
