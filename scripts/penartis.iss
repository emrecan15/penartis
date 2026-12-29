#ifndef AppVersion
  #error Pass the project version through release.ps1
#endif
[Setup]
AppId={{6849BD9E-2348-45F4-8596-7C66A6C2FBFF}
AppName=Penartis
AppVersion={#AppVersion}
AppVerName=Penartis {#AppVersion}
UninstallDisplayName=Penartis
AppPublisher=Emre Can
AppPublisherURL=https://github.com/emrecan15/penartis
VersionInfoVersion={#AppVersion}
VersionInfoProductName=Penartis
VersionInfoCompany=Emre Can
VersionInfoDescription=Penartis Setup
VersionInfoProductVersion={#AppVersion}
VersionInfoProductTextVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\penartis
DefaultGroupName=Penartis
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
AppMutex=Local\penartis.Desktop
CloseApplications=no
WizardStyle=modern
SetupIconFile=..\src\penartis\Resources\penartis.ico
UninstallDisplayIcon={app}\penartis.exe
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
Name: "{autoprograms}\Penartis"; Filename: "{app}\penartis.exe"
Name: "{autodesktop}\Penartis"; Filename: "{app}\penartis.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\penartis.exe"; Description: "{cm:LaunchProgram,Penartis}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
  Key: String;
begin
  if CurUninstallStep = usUninstall then begin
    Key := 'Software\Microsoft\Windows\CurrentVersion\Run';
    if RegQueryStringValue(HKCU, Key, 'penartis', Command) and
       (CompareText(Command, '"' + ExpandConstant('{app}\penartis.exe') + '"') = 0) then
      RegDeleteValue(HKCU, Key, 'penartis');
  end;
end;
