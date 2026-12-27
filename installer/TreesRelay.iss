#ifndef SourceDir
  #error SourceDir must contain the complete reviewed delivery payload.
#endif
[Setup]
AppId={{74C8D3DB-BDAC-48E8-82C8-736F8E59565B}
AppName=Trees Relay Custom
AppVersion=2026.12.27
AppPublisher=Trees-23
AppPublisherURL=https://github.com/Trees-23/BrimDeck-custom
DefaultDirName={localappdata}\Programs\TreesRelay
DefaultGroupName=Trees Relay Custom
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=TreesRelay-2026.12.27-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes
CloseApplications=no
RestartApplications=no
UninstallDisplayName=Trees Relay Custom
UninstallDisplayIcon={app}\BrimDeck\BrimDeck.exe
[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\启动联动二开版"; Filename: "{app}\Start-TreesRelay.vbs"; IconFilename: "{app}\BrimDeck\BrimDeck.exe"
Name: "{group}\启用说明"; Filename: "{app}\README-启用与回退.txt"
; Installing never starts a program or migrates credentials. Activation is an
; explicit separate operation with a verified private backup. Original app IDs,
; startup entries, protocol handlers and data are not registered or removed.
