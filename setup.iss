[Setup]
AppId=WallShot.WallShot
AppName=WallShot
AppVersion={#ReleaseVersion}
DefaultDirName={localappdata}\Programs\WallShot
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=artifacts
OutputBaseFilename=WallShot-Setup
UninstallDisplayIcon={app}\WallShot.exe
WizardStyle=modern
[Files]
Source: "artifacts\WallShot.exe"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\WallShot"; Filename: "{app}\WallShot.exe"
[Run]
Filename: "{app}\WallShot.exe"; Description: "Launch WallShot"; Flags: postinstall nowait skipifsilent
[UninstallRun]
Filename: "{app}\WallShot.exe"; Parameters: "--unschedule"; Flags: runhidden waituntilterminated
