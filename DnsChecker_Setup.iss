; DNS Checker - Inno Setup Script
; Riot Client & Valorant Failed Connection Tracker

#define MyAppName "DNS Checker - Valorant"
#define MyAppVersion "1.0"
#define MyAppPublisher "DNS Checker"
#define MyAppExeName "DnsChecker.exe"

[Setup]
; NOTE: The value of AppId uniquely identifies this application.
AppId={{B8F3A2E1-9D4C-4A5B-8E7F-3C2D1A5B6E9F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\DNSChecker
DefaultGroupName=DNS Checker
AllowNoIcons=yes
OutputDir=Setup
OutputBaseFilename=DNSChecker_Setup
Compression=lzma
SolidCompression=yes
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
SetupIconFile=
UninstallDisplayIcon={app}\{#MyAppExeName}
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "bin\Release\net6.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; NOTE: Don't use "Flags: ignoreversion" on any shared system files

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent runascurrentuser

[Code]
function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
begin
  // Check if .NET 6.0 Runtime is installed
  Result := True;
  if not RegKeyExists(HKLM, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost') then
  begin
    if MsgBox('.NET 6.0 Runtime (or higher) is required but not installed.' + #13#10 + #13#10 + 
              'Would you like to download and install it now?', 
              mbConfirmation, MB_YESNO) = IDYES then
    begin
      ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet/6.0/runtime', '', '', SW_SHOWNORMAL, ewNoWait, ResultCode);
      Result := False;
    end
    else
    begin
      MsgBox('Installation cannot continue without .NET 6.0 Runtime or higher.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;
