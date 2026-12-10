; MP3 Gain & Convert - Inno Setup script
;
; Built by build-release.ps1 (which passes /DAppVersion, /DSourceDir, /DOutputDir and,
; when a certificate is configured, /DSign plus /S"signtool=...").
; The program is installed per user by default (no administrator prompt, silent updates);
; the first page lets the user install it for all users instead.
;
; Silent update (what the program's updater runs):
;   MP3GainConvert-Setup-x.y.z.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /UPDATE=1
; Setup closes the running program, installs over the previous folder (the ffmpeg folder
; and the settings are kept) and starts the program again.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

#define AppName "MP3 Gain & Convert"
#define AppExe "MP3GainConvert.exe"

[Setup]
AppId={{BDF97D18-8B18-4A99-9314-9DF879F3D89C}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Rehvlor
AppPublisherURL=https://github.com/Rehvlor/MP3GainConvert-releases
AppSupportURL=https://github.com/Rehvlor/MP3GainConvert-releases/issues
AppUpdatesURL=https://github.com/Rehvlor/MP3GainConvert-releases/releases
VersionInfoVersion={#AppVersion}
VersionInfoProductName={#AppName}
DefaultDirName={autopf}\MP3 Gain & Convert
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
UsePreviousAppDir=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible arm64
ArchitecturesInstallIn64BitMode=x64compatible arm64
MinVersion=10.0
OutputDir={#OutputDir}
OutputBaseFilename=MP3GainConvert-Setup-{#AppVersion}
SetupIconFile=..\MP3Gain\Resources\main.ico
UninstallDisplayIcon={app}\{#AppExe}
LicenseFile=..\MP3Gain\lgpl.txt
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=force
RestartApplications=no
#ifdef Sign
SignTool=signtool
SignedUninstaller=yes
#endif

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"; InfoAfterFile: "ffmpeg-en.txt"
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"; InfoAfterFile: "ffmpeg-ptbr.txt"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; normal install: the usual "Launch" check box on the last page
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
; silent update from the program: start it again
Filename: "{app}\{#AppExe}"; Flags: nowait runasoriginaluser; Check: IsUpdate

[CustomMessages]
en.NeedDotNet=MP3 Gain & Convert needs the .NET 10 Desktop Runtime, which is not installed.%n%nOpen the download page now? (Install the ".NET Desktop Runtime 10" for x64, then run this setup again.)
ptbr.NeedDotNet=O MP3 Gain & Convert precisa do .NET 10 Desktop Runtime, que não está instalado.%n%nAbrir a página de download agora? (Instale o ".NET Desktop Runtime 10" para x64 e rode este instalador de novo.)

[Code]
function IsUpdate: Boolean;
begin
  Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;

{ .NET 10 Desktop Runtime: a 10.x folder of Microsoft.WindowsDesktop.App }
function HasDesktopRuntime10: Boolean;
var
  FindRec: TFindRec;
begin
  Result := False;
  if FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), FindRec) then
  begin
    try
      Result := True;
    finally
      FindClose(FindRec);
    end;
  end;
end;

function InitializeSetup: Boolean;
var
  ErrorCode: Integer;
begin
  Result := True;
  if not HasDesktopRuntime10 then
  begin
    if WizardSilent then
      Result := True { an update: the runtime was there for the installed version }
    else
    begin
      if SuppressibleMsgBox(CustomMessage('NeedDotNet'), mbConfirmation, MB_YESNO, IDNO) = IDYES then
        ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet/10.0', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
      Result := False;
    end;
  end;
end;
