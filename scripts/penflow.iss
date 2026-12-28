#ifndef AppVersion
  #error Pass the project version through release.ps1
#endif
[Setup]
AppId={{06F8CE83-BE7D-4E67-AFB3-E25F0FD2828C}
AppName=PenFlow
AppVersion={#AppVersion}
AppVerName=PenFlow {#AppVersion}
UninstallDisplayName=PenFlow
AppPublisher=Emre Can
AppPublisherURL=https://github.com/emrecan15/penflow
VersionInfoVersion={#AppVersion}
VersionInfoProductName=PenFlow
VersionInfoCompany=Emre Can
VersionInfoDescription=PenFlow Setup
VersionInfoProductVersion={#AppVersion}
VersionInfoProductTextVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\penflow
DefaultGroupName=PenFlow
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
OutputBaseFilename=penflow-setup-x64
Compression=lzma2/fast
SolidCompression=yes

[Messages]
SetupWindowTitle=PenFlow {#AppVersion}
WelcomeLabel1=PenFlow {#AppVersion}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\PenFlow"; Filename: "{app}\penflow.exe"
Name: "{autodesktop}\PenFlow"; Filename: "{app}\penflow.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\penflow.exe"; Description: "{cm:LaunchProgram,PenFlow}"; Flags: nowait postinstall skipifsilent

[Code]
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
