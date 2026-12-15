#define AppVersion "1.0.0"
#ifndef PayloadDir
  #define PayloadDir SourcePath + "..\dist"
#endif
#ifndef SetupOutput
  #define SetupOutput SourcePath + "..\dist-installer"
#endif
#ifdef InstallerFixture
  #define AppGuid "{5879240D-8B9E-432C-9862-0807E4F64E61}"
  #define OldTitle "LocalShot Installer Fixture"
  #define AppTitle "Kadr Installer Fixture"
  #define AppDirectory "LocalShotInstallerFixture"
  #define RunKey "Software\LocalShot.InstallerFixture\Run"
  #define RunValue "LocalShotFixture"
  #define AppMutexName "Local\LocalShot.InstallerFixture"
  #define SetupName "LocalShot-InstallerFixture"
#else
  #define AppGuid "{A29D1B82-2B7F-4CC0-BB36-8358334A6970}"
  #define OldTitle "LocalShot"
  #define AppTitle "Kadr"
  #define AppDirectory "Kadr"
  #define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"
  #define RunValue "LocalShot"
  #define AppMutexName "Local\LocalShot.Desktop.v1"
  #define SetupName "Kadr-Setup-" + AppVersion
#endif

[Setup]
AppId={{#AppGuid}
AppName={#AppTitle}
AppVersion={#AppVersion}
AppPublisher=Kadr
VersionInfoVersion=1.0.0.0
VersionInfoDescription=Kadr Setup
DefaultDirName={localappdata}\Programs\{#AppDirectory}
DefaultGroupName={#AppTitle}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
AppMutex={#AppMutexName}
SetupMutex={#AppMutexName}.Setup
CloseApplications=no
RestartApplications=no
DisableWelcomePage=no
DisableDirPage=auto
UsePreviousAppDir=yes
UsePreviousGroup=no
DisableProgramGroupPage=yes
AllowNoIcons=yes
UsePreviousTasks=yes
UninstallDisplayIcon={app}\Kadr.exe
UninstallDisplayName={#AppTitle}
Uninstallable=yes
CreateUninstallRegKey=yes
OutputDir={#SetupOutput}
OutputBaseFilename={#SetupName}
SetupIconFile=..\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern dark
WizardBackColor=$1D1710
SetupLogging=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[CustomMessages]
english.StartTask=Start Kadr when I sign in to Windows
russian.StartTask=Запускать Kadr при входе в Windows
english.StartGroup=Startup
russian.StartGroup=Автозапуск
english.NeedNet=Kadr requires Microsoft .NET Framework 4.8. Install it and run setup again.
russian.NeedNet=Для работы Kadr нужен Microsoft .NET Framework 4.8. Установите его и повторите установку.

[Tasks]
Name: "autostart"; Description: "{cm:StartTask}"; GroupDescription: "{cm:StartGroup}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PayloadDir}\Kadr.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\Kadr.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\Kadr.txt"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Only the three known legacy files and the shortcuts of a registered installation.
Type: files; Name: "{app}\LocalShot.exe"; Check: UpgradingLocalShot
Type: files; Name: "{app}\LocalShot.exe.config"; Check: UpgradingLocalShot
Type: files; Name: "{app}\LocalShot.txt"; Check: UpgradingLocalShot
Type: files; Name: "{userprograms}\{#OldTitle}\{#OldTitle}.lnk"; Check: UpgradingLocalShot
Type: files; Name: "{userprograms}\{#OldTitle}\Удалить {#OldTitle}.lnk"; Check: UpgradingLocalShot
Type: dirifempty; Name: "{userprograms}\{#OldTitle}"; Check: UpgradingLocalShot
Type: files; Name: "{userdesktop}\{#OldTitle}.lnk"; Check: UpgradingLocalShot

Type: files; Name: "{userprograms}\{#AppTitle}\Удалить {#AppTitle}.lnk"; Check: UpgradingKadr
Type: files; Name: "{userprograms}\{#AppTitle}\Uninstall {#AppTitle}.lnk"; Check: UpgradingKadr

[Icons]
Name: "{group}\{#AppTitle}"; Filename: "{app}\Kadr.exe"; WorkingDir: "{app}"
Name: "{group}\{cm:UninstallProgram,{#AppTitle}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppTitle}"; Filename: "{app}\Kadr.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "{#RunValue}"; ValueData: """{app}\Kadr.exe"" --background"; Flags: uninsdeletevalue; Tasks: autostart
Root: HKCU; Subkey: "{#RunKey}"; ValueType: none; ValueName: "{#RunValue}"; Flags: deletevalue; Check: WithoutAutoStart

[Run]
Filename: "{app}\Kadr.exe"; Description: "{cm:LaunchProgram,Kadr}"; Flags: nowait postinstall skipifsilent

[Code]
var
  LegacyInstall, PreviousKadr: Boolean;

function UpgradingKadr: Boolean;
begin
  Result := PreviousKadr;
end;

function UpgradingLocalShot: Boolean;
begin
  Result := LegacyInstall;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  OldPath, OldName: String;
begin
  if CurStep = ssInstall then
  begin
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#AppGuid}_is1', 'InstallLocation', OldPath) and
       RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#AppGuid}_is1', 'DisplayName', OldName) and
       (CompareText(AddBackslash(OldPath), AddBackslash(ExpandConstant('{app}'))) = 0) then
    begin
      LegacyInstall := CompareText(OldName, '{#OldTitle}') = 0;
      PreviousKadr := CompareText(OldName, '{#AppTitle}') = 0;
    end;
  end;
end;

function WithoutAutoStart: Boolean;
begin
  Result := not WizardIsTaskSelected('autostart');
end;

function InitializeSetup: Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then
    MsgBox(CustomMessage('NeedNet'), mbCriticalError, MB_OK);
end;
