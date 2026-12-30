; Ember Abyss Windows offline installer. Only package a verified native player.
#ifndef GameVersion
  #error GameVersion must be supplied by the approved release build.
#endif
#ifndef GameRoot
  #error GameRoot must point to the unpacked verified portable player.
#endif
#ifndef OutputRoot
  #error OutputRoot must be specified.
#endif

[Setup]
AppId={{C971DCB0-28DB-4DF9-93B9-FD52B8D305C6}
AppName=Ember Abyss
AppVersion={#GameVersion}
AppPublisher=Xelnarek
DefaultDirName={localappdata}\Programs\Ember Abyss
DefaultGroupName=Ember Abyss
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#OutputRoot}
OutputBaseFilename=EmberAbyss-{#GameVersion}-Windows-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\EmberAbyss.exe
CloseApplications=yes
RestartApplications=no
UsePreviousAppDir=yes
UsePreviousLanguage=yes

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#GameRoot}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Ember Abyss"; Filename: "{app}\EmberAbyss.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Ember Abyss"; Filename: "{app}\EmberAbyss.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\EmberAbyss.exe"; Description: "{cm:LaunchProgram,Ember Abyss}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

; Deliberately no Registry, InstallDelete or UninstallDelete sections:
; Unity PlayerPrefs and local profile are not owned by the installer.
