#ifndef AppVersion
  #error Pass the project version through release.ps1
#endif
[Setup]
AppId={{06F8CE83-BE7D-4E67-AFB3-E25F0FD2828C}
AppName=Penartis
AppVersion={#AppVersion}
AppVerName=Penartis {#AppVersion}
UninstallDisplayName=Penartis
AppPublisher=Emre Can
AppPublisherURL=https://github.com/emrecan15/penflow
VersionInfoVersion={#AppVersion}
VersionInfoProductName=Penartis
VersionInfoCompany=Emre Can
VersionInfoDescription=Penartis Setup
VersionInfoProductVersion={#AppVersion}
VersionInfoProductTextVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\penflow
DefaultGroupName=Penartis
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
AppMutex=Local\penflow.Desktop
CloseApplications=no
WizardStyle=modern
SetupIconFile=..\src\penflow\Resources\penflow.ico
UninstallDisplayIcon={app}\penflow.exe
OutputBaseFilename=penartis-setup-x64
Compression=lzma2/fast
SolidCompression=yes

[Messages]
SetupWindowTitle=Penartis {#AppVersion}
WelcomeLabel1=Penartis {#AppVersion}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Penartis"; Filename: "{app}\penflow.exe"
Name: "{autodesktop}\Penartis"; Filename: "{app}\penflow.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\penflow.exe"; Description: "{cm:LaunchProgram,Penartis}"; Flags: nowait postinstall skipifsilent

[Code]
procedure RetireOldShortcut(Path: String);
var
  Shell, Link: Variant;
begin
  if not FileExists(Path) then exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Link := Shell.CreateShortcut(Path);
    if CompareText(Link.TargetPath, ExpandConstant('{app}\penflow.exe')) = 0 then
      DeleteFile(Path);
  except
    Log('Could not check the previous shortcut.');
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then begin
    RetireOldShortcut(ExpandConstant('{autoprograms}\PenFlow.lnk'));
    if FileExists(ExpandConstant('{autodesktop}\Penartis.lnk')) then
      RetireOldShortcut(ExpandConstant('{autodesktop}\PenFlow.lnk'));
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
  Key: String;
begin
  if CurUninstallStep = usUninstall then begin
    Key := 'Software\Microsoft\Windows\CurrentVersion\Run';
    if RegQueryStringValue(HKCU, Key, 'penflow', Command) and
       (CompareText(Command, '"' + ExpandConstant('{app}\penflow.exe') + '"') = 0) then
      RegDeleteValue(HKCU, Key, 'penflow');
  end;
end;
