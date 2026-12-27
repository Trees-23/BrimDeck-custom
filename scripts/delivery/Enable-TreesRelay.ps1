[CmdletBinding()]
param(
    [ValidateSet('Verify','Activate','Rollback')][string]$Action='Verify',
    [string]$BackupRoot='D:\Code\WorkerData\relay-backups\stage8-20261227-03',
    [string]$PackageRoot=$PSScriptRoot,
    [string]$RehearsalRoot
)
$ErrorActionPreference='Stop'
$PackageRoot=[IO.Path]::GetFullPath($PackageRoot)
$manifestPath=Join-Path $PackageRoot 'package-manifest.json'
$manifest=Get-Content -LiteralPath $manifestPath -Raw|ConvertFrom-Json
if($manifest.kind -ne 'trees-relay-delivery-v1'){throw 'Unsupported delivery package.'}
$ccProfile=Get-Content (Join-Path $PackageRoot 'CCSwitch\relay-profile.json') -Raw|ConvertFrom-Json
$brimProfile=Get-Content (Join-Path $PackageRoot 'BrimDeck\relay-profile.json') -Raw|ConvertFrom-Json
$ccData=[IO.Path]::GetFullPath($ccProfile.dataDirectory)
$brimData=[IO.Path]::GetFullPath($brimProfile.dataDirectory)
$dataParent=[IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'TreesRelay'))
if($ccData -ne (Join-Path $dataParent 'CCSwitch') -or $brimData -ne (Join-Path $dataParent 'BrimDeck') -or
    $brimProfile.ccSwitchDataDirectory -ne $ccData){throw 'Delivery data paths do not belong to this Windows user.'}
if($RehearsalRoot){
    $RehearsalRoot=[IO.Path]::GetFullPath($RehearsalRoot)
    if([IO.File]::ReadAllText((Join-Path $RehearsalRoot '.relay-activation-owned')) -ne 'relay-activation-test-v1'){throw 'Rehearsal marker missing.'}
    foreach($path in @($PackageRoot,$BackupRoot,$dataParent)){
        if(![IO.Path]::GetFullPath($path).StartsWith($RehearsalRoot+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Rehearsal paths must remain inside the owned fixture.'}
    }
}
foreach($entry in $manifest.files){
    $path=[IO.Path]::GetFullPath((Join-Path $PackageRoot $entry.path))
    if(!$path.StartsWith($PackageRoot+'\',[StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $path) -or
        (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $entry.sha256){throw 'Package verification failed. Do not activate this copy.'}
}
if($Action -eq 'Verify'){'PASS: package files and personal data paths verified; no source settings changed.';exit}

function New-PrivateDirectory([string]$Path){
    New-Item -ItemType Directory -Path $Path -ErrorAction Stop|Out-Null
    $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User
    $acl=[Security.AccessControl.DirectorySecurity]::new();$acl.SetAccessRuleProtection($true,$false);$acl.SetOwner($sid)
    $acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid,'FullControl','ContainerInherit,ObjectInherit','None','Allow'))
    Set-Acl -LiteralPath $Path -AclObject $acl
}
function Copy-PrivateTree([string]$Source,[string]$Target){
    foreach($item in Get-ChildItem -LiteralPath $Source -Force){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked data is not copied automatically.'}
        $destination=Join-Path $Target $item.Name
        if($item.PSIsContainer){New-Item -ItemType Directory -Path $destination|Out-Null;Copy-PrivateTree $item.FullName $destination}
        else{Copy-Item -LiteralPath $item.FullName -Destination $destination -ErrorAction Stop}
    }
}
$ccExe=Join-Path $PackageRoot 'CCSwitch\cc-switch.exe';$brimExe=Join-Path $PackageRoot 'BrimDeck\BrimDeck.exe'
$activation=Join-Path $dataParent 'activation.json'
if($Action -eq 'Rollback'){
    if(!(Test-Path -LiteralPath $activation)){throw 'No activation record found; original applications remain unchanged.'}
    $record=Get-Content -LiteralPath $activation -Raw|ConvertFrom-Json
    if($record.packageRoot -ne $PackageRoot){throw 'This package does not own the active installation.'}
    foreach($item in @(@{path=$ccExe;name='cc-switch'},@{path=$brimExe;name='BrimDeck'})){
        foreach($process in Get-Process -Name $item.name -ErrorAction SilentlyContinue){if($process.Path -eq $item.path){Stop-Process -Id $process.Id -Force}}
    }
    if(!$RehearsalRoot){
        $run=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Microsoft\Windows\CurrentVersion\Run',$true)
        try{if($run){$registered=$run.GetValue('Trees.BrImDeck.Relay');if($registered -is [string] -and $registered.Contains($brimExe)){$run.DeleteValue('Trees.BrImDeck.Relay',$false)}}}
        finally{if($run){$run.Dispose()}}
    }
    foreach($path in @($ccData,$brimData)){
        if(![IO.File]::ReadAllText((Join-Path $path '.relay-data-owned')).StartsWith('relay-data-v1:')){throw 'Custom data ownership marker missing.'}
        $destination=$path+'.disabled-'+[DateTime]::Now.ToString('yyyyMMdd-HHmmss')
        Move-Item -LiteralPath $path -Destination $destination
    }
    Move-Item -LiteralPath $activation -Destination ($activation+'.disabled-'+[DateTime]::Now.ToString('yyyyMMdd-HHmmss'))
    'Custom applications disabled; custom data retained in .disabled folders. Original installations/configurations were not overwritten.'
    exit
}
if(!$RehearsalRoot -and (Get-Process -Name cc-switch,BrimDeck -ErrorAction SilentlyContinue)){throw '请先从托盘退出原 CC Switch 和 BrimDeck，再运行启用。此脚本不会强制结束日常软件。'}
if(Test-Path -LiteralPath $ccData){throw 'Custom CC Switch data already exists; this activation never overwrites it.'}
if(Test-Path -LiteralPath $brimData){throw 'Custom BrimDeck data already exists; this activation never overwrites it.'}
if([IO.File]::ReadAllText((Join-Path $BackupRoot '.relay-backup-owned')) -ne 'relay-backup-v1'){throw 'Verified private migration backup required.'}
$private=Get-Content -LiteralPath (Join-Path $BackupRoot 'private-manifest.json') -Raw|ConvertFrom-Json
if($RehearsalRoot){foreach($source in @($private.ccSwitchSource,$private.brimDeckActual)){if(!$source.StartsWith($RehearsalRoot+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Rehearsal source must be synthetic and fixture-owned.'}}}
foreach($entry in $private.files.PSObject.Properties){
    $snapshot=[IO.Path]::GetFullPath((Join-Path (Join-Path $BackupRoot 'snapshot') $entry.Name))
    if(!$snapshot.StartsWith([IO.Path]::GetFullPath((Join-Path $BackupRoot 'snapshot'))+'\',[StringComparison]::OrdinalIgnoreCase) -or
        !(Test-Path -LiteralPath $snapshot) -or (Get-FileHash -LiteralPath $snapshot -Algorithm SHA256).Hash.ToLowerInvariant() -ne $entry.Value){throw 'Private snapshot verification failed.'}
}
if((Get-FileHash -LiteralPath (Join-Path $BackupRoot 'rehearsal\cc-switch\cc-switch.db')).Hash -ne
    (Get-FileHash -LiteralPath (Join-Path $BackupRoot 'snapshot\cc-switch\cc-switch.db')).Hash){throw 'Rehearsed provider database changed.'}
# Detect changes since review, instead of importing an old library over new work.
$review=Start-Process -FilePath $brimExe -ArgumentList @('--relay-verify-migration',('"'+$BackupRoot+'"')) -WindowStyle Hidden -PassThru -Wait
if($review.ExitCode -ne 0){throw 'Source configuration changed or backup could not be verified. Refresh the private backup before activating.'}
New-Item -ItemType Directory -Path $dataParent -Force|Out-Null
$pendingCc=$ccData+'.pending-'+[guid]::NewGuid().ToString('N');$pendingBrim=$brimData+'.pending-'+[guid]::NewGuid().ToString('N')
New-PrivateDirectory $pendingCc;New-PrivateDirectory $pendingBrim
Copy-PrivateTree (Join-Path $BackupRoot 'rehearsal\cc-switch') $pendingCc
Copy-PrivateTree (Join-Path $BackupRoot 'rehearsal\brimdeck') $pendingBrim
[IO.File]::WriteAllText((Join-Path $pendingCc '.relay-data-owned'),'relay-data-v1:cc-switch')
[IO.File]::WriteAllText((Join-Path $pendingBrim '.relay-data-owned'),'relay-data-v1:brimdeck')
Move-Item -LiteralPath $pendingCc -Destination $ccData
Move-Item -LiteralPath $pendingBrim -Destination $brimData
[ordered]@{version=1;packageRoot=$PackageRoot;backupRoot=$BackupRoot;activated=[DateTime]::UtcNow.ToString('o');originalInstallationUntouched=$true}|ConvertTo-Json|Set-Content -LiteralPath $activation -Encoding utf8
'启用完成。双击 Start-TreesRelay.vbs 启动两端；原版安装、快捷方式和配置仍保留。'
