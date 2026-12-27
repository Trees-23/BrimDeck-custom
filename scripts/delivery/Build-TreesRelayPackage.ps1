[CmdletBinding()]
param(
    [string]$CcSwitchRepo='D:\Code\Worker\cc-switch',
    [string]$DotNet='D:\Code\Worker\.brimdeck-tools\dotnet\dotnet.exe',
    [switch]$SkipPublish
)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$base=Join-Path $repo '.artifacts\delivery-stage8'
$payload=Join-Path $base 'payload';$brim=Join-Path $payload 'BrimDeck';$cc=Join-Path $payload 'CCSwitch'
New-Item -ItemType Directory -Path $cc -Force|Out-Null
if(!$SkipPublish){
    foreach($project in @('BrimDeck.Notify','BrimDeck.Cli','BrimDeck')){
        & $DotNet publish (Join-Path $repo ('src\'+$project+'\'+$project+'.csproj')) -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $brim -v:q
        if($LASTEXITCODE -ne 0){throw ('Publish failed: '+$project)}
    }
}
if(!(Test-Path -LiteralPath (Join-Path $brim 'coreclr.dll')) -or !(Test-Path -LiteralPath (Join-Path $brim 'BrimDeck.exe'))){throw 'Complete self-contained BrimDeck publish required.'}
$ccExe=Join-Path $CcSwitchRepo 'src-tauri\target\release\cc-switch.exe'
if((Get-Item -LiteralPath $ccExe).LastWriteTimeUtc -lt (Get-Item -LiteralPath (Join-Path $CcSwitchRepo 'src-tauri\src\relay_delivery.rs')).LastWriteTimeUtc){throw 'Wait for the new CC Switch delivery-profile executable to finish building.'}
$stamp=Get-Content (Join-Path $CcSwitchRepo 'src-tauri\target\release\cc-switch.local-build.json') -Raw|ConvertFrom-Json
if(!$stamp.embeddedRenderer -or (Get-FileHash -LiteralPath $ccExe).Hash -ne $stamp.sha256){throw 'CC Switch complete build stamp mismatch.'}
Copy-Item -LiteralPath $ccExe -Destination (Join-Path $cc 'cc-switch.exe')
Copy-Item -LiteralPath (Join-Path $CcSwitchRepo 'LICENSE') -Destination (Join-Path $cc 'LICENSE')
Copy-Item -LiteralPath (Join-Path $CcSwitchRepo 'docs\relay-environment-bridge.md') -Destination (Join-Path $cc 'CUSTOM-NOTES.md')
$data=Join-Path $env:LOCALAPPDATA 'TreesRelay';$ccData=Join-Path $data 'CCSwitch';$brimData=Join-Path $data 'BrimDeck'
[ordered]@{version=1;application='cc-switch';profileId='trees-relay';dataDirectory=$ccData;updateMode='manual'}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $cc 'relay-profile.json') -Encoding utf8NoBOM
[ordered]@{version=1;application='brimdeck';profileId='trees-relay';dataDirectory=$brimData;ccSwitchDataDirectory=$ccData;updateMode='manual'}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $brim 'relay-profile.json') -Encoding utf8NoBOM
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Enable-TreesRelay.ps1') -Destination $payload
$launcher=@'
Option Explicit
Dim fso, shell, root, local, cc, brim
Set fso = CreateObject("Scripting.FileSystemObject")
Set shell = CreateObject("WScript.Shell")
root = fso.GetParentFolderName(WScript.ScriptFullName)
local = shell.ExpandEnvironmentStrings("%LOCALAPPDATA%") & "\TreesRelay"
If Not fso.FileExists(local & "\CCSwitch\.relay-data-owned") Or Not fso.FileExists(local & "\BrimDeck\.relay-data-owned") Then
  MsgBox "请先按 README-启用与回退.txt 完成启用。原版配置没有被修改。", 64, "Trees Relay"
  WScript.Quit 1
End If
cc = root & "\CCSwitch\cc-switch.exe"
brim = root & "\BrimDeck\BrimDeck.exe"
shell.Run Chr(34) & cc & Chr(34), 1, False
shell.Run Chr(34) & brim & Chr(34), 1, False
'@
# WSH reads ANSI/UTF-16; use UTF-16 so the activation message is not garbled.
[IO.File]::WriteAllText((Join-Path $payload 'Start-TreesRelay.vbs'),$launcher,[Text.Encoding]::Unicode)
$readme=@'
Trees Relay · CC Switch / BrimDeck 个人二开版

本包使用独立的程序目录、数据目录、单实例和手动更新；不覆盖原版。
包内包含完整 .NET 桌面运行时。CC Switch 仍需系统 WebView2（本机已有）。
仅适用于本次准备的 Windows 用户；迁移备份和真实 Key 不在安装包中。

启用前：
1. 将整个文件夹放到最终使用的位置，或运行 Setup 安装到独立目录。
2. 退出原 CC Switch 与 BrimDeck（含托盘），原版无需卸载。
3. 在本文件夹 PowerShell 执行：
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Enable-TreesRelay.ps1 -Action Activate
4. 双击 Start-TreesRelay.vbs。两端自动进入 Windows/WSL 管理，不需设置环境变量。
5. CC Switch 选择环境；原更多菜单“添加到 BrimDeck”；岛上选择 Key 仅改变显示，“使用”才切换。

单独校验包，不启用：
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Enable-TreesRelay.ps1 -Action Verify

停用并保留二开数据：
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Enable-TreesRelay.ps1 -Action Rollback
随后从原有快捷方式启动原版。停用脚本不会覆盖原版数据或回写过期的 OAuth 凭据。
如果曾在二开版实际切换 CLI：先在二开版选回原配置，再停用；否则 CLI 会保留最后实际使用的 Key。

当前边界：Claude/Codex 直连；路由/聚合和未适配全局功能仍受限。
BrimDeck 支持普通开机自启动，单独保存；高优先级启动服务暂不接管原版。
官方今日/七日为所选环境本地 CLI 统计，不区分 Key/账户，费用可为估算。
星渡今日/7/30日为接口实际费用、Token、请求数；未返回的字段显示“—”。
更新只从 Trees-23 的个人仓库审阅安装；不会自动安装官方版本。
https://github.com/Trees-23/BrimDeck-custom
https://github.com/Trees-23/cc-switch-custom

备份：D:\Code\WorkerData\relay-backups\stage8-20261227-03
二开数据：%LOCALAPPDATA%\TreesRelay\CCSwitch 和 BrimDeck
激活脚本发现来源配置变化时会拒绝，请重新制作私有备份；不会用过期副本覆盖新配置。
'@
[IO.File]::WriteAllText((Join-Path $payload 'README-启用与回退.txt'),$readme,[Text.Encoding]::UTF8)
$files=@(Get-ChildItem -LiteralPath $payload -File -Recurse|Where-Object Name -ne 'package-manifest.json'|ForEach-Object{
    [ordered]@{path=[IO.Path]::GetRelativePath($payload,$_.FullName);bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant()}
})
[ordered]@{kind='trees-relay-delivery-v1';date='2026-12-27';credentialFilesIncluded=$false;ccSwitchCommit=(& git -C $CcSwitchRepo rev-parse HEAD);brimDeckCommit=(& git -C $repo rev-parse HEAD);files=$files}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $payload 'package-manifest.json') -Encoding utf8
$zip=Join-Path $base 'TreesRelay-2026.12.27-Portable-x64.zip'
if(Test-Path -LiteralPath $zip){throw 'Package archive already exists; preserve it and choose a fresh output before rebuilding.'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($payload,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)
$env:PATH=(Split-Path $DotNet -Parent)+';'+$env:PATH
$iscc=& (Join-Path $repo 'scripts\Get-InnoSetup.ps1')|Select-Object -Last 1
& $iscc ('/DSourceDir='+$payload) ('/O'+$base) (Join-Path $repo 'installer\TreesRelay.iss')
if($LASTEXITCODE -ne 0){throw 'Custom installer compilation failed.'}
Get-ChildItem -LiteralPath $base -File|Select-Object Name,Length
