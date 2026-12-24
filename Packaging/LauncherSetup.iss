#define Launcher "..\Output\installed\FrostBound-Launcher.exe"
#define Version GetVersionNumbersString(Launcher)

[Setup]
AppId={{96019544-5065-481C-95A4-3DCB9C037582}
AppName=FrostBound
AppVersion={#GetStringFileInfo(Launcher, "ProductVersion")}
VersionInfoProductTextVersion={#GetStringFileInfo(Launcher, "ProductVersion")}
VersionInfoVersion={#Version}
AppPublisher=FrostBound
DefaultDirName={localappdata}\Programs\FrostBound
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
DisableProgramGroupPage=yes
DisableDirPage=yes
WizardStyle=modern
SetupIconFile=FrostBound.ico
UninstallDisplayIcon={app}\FrostBound-Launcher.exe
OutputDir=..\Output
OutputBaseFilename=FrostBound-Setup
AppMutex=Local\FrostBoundLauncher

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Files]
Source: "{#Launcher}"; DestDir: "{app}"; Flags: replacesameversion
Source: "FrostBound.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\FrostBound"; Filename: "{app}\FrostBound-Launcher.exe"; WorkingDir: "{app}"; IconFilename: "{app}\FrostBound.ico"

[Run]
Filename: "{app}\FrostBound-Launcher.exe"; Flags: nowait; Check: IsLauncherUpdate
Filename: "{app}\FrostBound-Launcher.exe"; Description: "{cm:LaunchProgram,FrostBound}"; Flags: nowait postinstall skipifsilent

[CustomMessages]
english.RemovalFailed=Could not complete the mod uninstall. Continue removing only the launcher?
turkish.RemovalFailed=Mod kaldırma işlemi tamamlanamadı. Yalnızca başlatıcı kaldırılsın mı?

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Code: Integer;
  LauncherPath: String;
begin
  if (CurUninstallStep <> usUninstall) or UninstallSilent then Exit;
  LauncherPath := ExpandConstant('{app}\FrostBound-Launcher.exe');
  if Exec(LauncherPath, '--uninstall-prompt ' + ActiveLanguage, ExpandConstant('{app}'),
          SW_SHOWNORMAL, ewWaitUntilTerminated, Code) then
  begin
    if Code = 0 then Exit;
    if Code = 1 then Abort;
  end;
  if MsgBox(CustomMessage('RemovalFailed'), mbError, MB_YESNO or MB_DEFBUTTON2) <> IDYES then Abort;
end;

function IsLauncherUpdate: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:FROSTBOUNDUPDATE|0}') = '1');
end;
