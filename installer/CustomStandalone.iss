; Independent packaging for either Custom application. No credential migration.
#ifndef SourceDir
  #error SourceDir must contain one complete application publish directory.
#endif
#ifndef CustomApp
  #error Define CustomApp as CCSwitch or BrimDeck.
#endif
#if CustomApp == "CCSwitch"
  #define CustomId "F4C2A6CD-1A6E-4775-9447-9FB97AD38496"
  #define CustomName "CC Switch Custom"
  #define CustomExe "cc-switch.exe"
  #define CustomRepo "cc-switch-custom"
#elif CustomApp == "BrimDeck"
  #define CustomId "A11962AB-E72B-4982-A04A-D33DC661802C"
  #define CustomName "BrimDeck Custom"
  #define CustomExe "BrimDeck.exe"
  #define CustomRepo "BrimDeck-custom"
#else
  #error Unsupported CustomApp.
#endif
[Setup]
AppId={{{#CustomId}}
AppName={#CustomName}
AppVersion=2026.12.29
AppPublisher=Trees-23
AppPublisherURL=https://github.com/Trees-23/{#CustomRepo}
DefaultDirName={localappdata}\Programs\{#CustomApp}-Custom
DefaultGroupName={#CustomName}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename={#CustomApp}-Custom-Standalone-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes
CloseApplications=no
RestartApplications=no
UninstallDisplayName={#CustomName}
UninstallDisplayIcon={app}\{#CustomExe}
[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\{#CustomName}"; Filename: "{app}\{#CustomExe}"; IconFilename: "{app}\{#CustomExe}"
; Program uninstall never deletes shared private data or the other application.
