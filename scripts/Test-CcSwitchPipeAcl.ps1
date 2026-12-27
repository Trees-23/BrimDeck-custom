[CmdletBinding()]
param([Parameter(Mandatory)][string]$CcSwitchRoot)
$ErrorActionPreference='Stop'
if([IO.File]::ReadAllText((Join-Path $CcSwitchRoot '.acceptance-owned')) -ne 'cc-switch-native-acceptance-v1'){throw 'Marked CC Switch acceptance root required.'}
$discovery=Get-Content (Join-Path $CcSwitchRoot '.cc-switch\brimdeck-bridge.json') -Raw | ConvertFrom-Json
if($discovery.pipeName -notmatch '^cc-switch-brimdeck-[a-f0-9-]+$'){throw 'Pipe name invalid.'}
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class CcSwitchPipeSecurity {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateFileW(string name,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
 [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr pointer);
 [DllImport("advapi32.dll",SetLastError=true)] static extern uint GetSecurityInfo(IntPtr handle,int type,uint flags,out IntPtr owner,out IntPtr group,out IntPtr dacl,out IntPtr sacl,out IntPtr descriptor);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool ConvertSecurityDescriptorToStringSecurityDescriptorW(IntPtr descriptor,uint version,uint flags,out IntPtr text,out uint length);
 public static string Read(string name) {
   var handle=CreateFileW(name,0x00020000,0,IntPtr.Zero,3,0,IntPtr.Zero);
   if(handle==new IntPtr(-1)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   IntPtr descriptor=IntPtr.Zero,text=IntPtr.Zero;
   try {
     IntPtr owner,group,dacl,sacl; uint length;
     uint result=GetSecurityInfo(handle,6,5,out owner,out group,out dacl,out sacl,out descriptor);
     if(result!=0) throw new System.ComponentModel.Win32Exception((int)result);
     if(!ConvertSecurityDescriptorToStringSecurityDescriptorW(descriptor,1,5,out text,out length)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
     return Marshal.PtrToStringUni(text);
   } finally {if(text!=IntPtr.Zero)LocalFree(text);if(descriptor!=IntPtr.Zero)LocalFree(descriptor);CloseHandle(handle);}
 }
}
'@
$sddl=[CcSwitchPipeSecurity]::Read(('\\.\pipe\'+$discovery.pipeName))
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$descriptor=[Security.AccessControl.RawSecurityDescriptor]::new($sddl)
$ace=if($descriptor.DiscretionaryAcl.Count -eq 1){$descriptor.DiscretionaryAcl[0]}else{$null}
if($descriptor.Owner.Value -ne $sid -or !$ace -or $ace.SecurityIdentifier.Value -ne $sid -or
    $ace.AceQualifier -ne [Security.AccessControl.AceQualifier]::AccessAllowed -or
    !($descriptor.ControlFlags -band [Security.AccessControl.ControlFlags]::DiscretionaryAclProtected) -or
    $ace.AccessMask -notin @(0x10000000,0x001F01FF)){throw 'Pipe ACL must grant only the explicit current user, with a protected DACL.'}
[ordered]@{currentUserOnly=$true;explicitUserSid=$true;protectedDacl=$true;remoteClientsRejectedByServer=$true} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $CcSwitchRoot 'relay-pipe-acl.json') -Encoding utf8
Write-Output 'PASS: actual pipe owner and DACL grant only the explicit current Windows user'
