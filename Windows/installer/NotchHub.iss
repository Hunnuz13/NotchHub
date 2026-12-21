; NotchHub for Windows 10 and 11 — the installer (Inno Setup).
; The release workflow builds it for each processor:
;   ISCC.exe /DAppVersion=1.3.0 /DArch=x64 Windows\installer\NotchHub.iss
; It installs for the current user (no administrator password), adds NotchHub to the Start menu,
; can start it with Windows, and adds an uninstaller to Settings › Apps.

#ifndef AppVersion
  #define AppVersion "1.3.0"
#endif
#ifndef Arch
  #define Arch "x64"
#endif

[Setup]
; Never change AppId: Windows uses it to recognise updates of the same app
AppId={{04FCD3E3-103B-4A2E-8BD2-78B2160CD062}
AppName=NotchHub
AppVersion={#AppVersion}
AppVerName=NotchHub {#AppVersion}
AppPublisher=NotchHub
AppPublisherURL=https://github.com/Hunnuz13/NotchHub
AppSupportURL=https://github.com/Hunnuz13/NotchHub
AppUpdatesURL=https://github.com/Hunnuz13/NotchHub/releases
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\NotchHub
DefaultGroupName=NotchHub
DisableProgramGroupPage=yes
DisableDirPage=yes
DisableReadyPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.17763
#if Arch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif
OutputDir=..\..\dist
OutputBaseFilename=NotchHub-Setup-{#Arch}
SetupIconFile=..\Assets\AppIcon-dark.ico
UninstallDisplayIcon={app}\NotchHub.exe
UninstallDisplayName=NotchHub
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
ShowLanguageDialog=auto

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
#if FileExists(AddBackslash(CompilerPath) + "Languages\Arabic.isl")
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"
#define HasArabic
#endif

[CustomMessages]
english.StartupTask=Start NotchHub when Windows starts
english.ShortcutsGroup=Shortcuts:
#ifdef HasArabic
arabic.StartupTask=تشغيل NotchHub عند بدء تشغيل Windows
arabic.ShortcutsGroup=الاختصارات:
#endif

[Tasks]
Name: "startup"; Description: "{cm:StartupTask}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:ShortcutsGroup}"; Flags: unchecked

[Files]
Source: "..\..\out\win-{#Arch}\NotchHub.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\NotchHub"; Filename: "{app}\NotchHub.exe"
Name: "{autodesktop}\NotchHub"; Filename: "{app}\NotchHub.exe"; Tasks: desktopicon; Check: not IsUpdate

[Registry]
; The same value the app's own "Start NotchHub when Windows starts" setting uses
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "NotchHub"; ValueData: """{app}\NotchHub.exe"""; Tasks: startup; Flags: uninsdeletevalue; Check: not IsUpdate

[Run]
Filename: "{app}\NotchHub.exe"; Description: "{cm:LaunchProgram,NotchHub}"; Flags: nowait postinstall skipifsilent
; After an update from inside the app, start the new version right away
Filename: "{app}\NotchHub.exe"; Parameters: "--updated"; Flags: nowait; Check: IsUpdate

[Code]
// True when NotchHub's own "Check for Updates" runs this setup. The user's startup and shortcut choices are then left alone.
function IsUpdate(): Boolean;
begin
  Result := ExpandConstant('{param:UPDATED|0}') = '1';
end;

// NotchHub runs in the tray, so close it before installing over it or removing it.
procedure CloseNotchHub();
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM NotchHub.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(500);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseNotchHub();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  CloseNotchHub();
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // The app's own setting may have added NotchHub to startup even if the installer did not
  if CurUninstallStep = usUninstall then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'NotchHub');
end;
