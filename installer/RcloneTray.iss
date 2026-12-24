; RcloneTray per-user installer for Windows x64.
; Preferred build: ..\scripts\build-installer.ps1
; The script expects:
;   ..\artifacts\publish\win-x64  - .NET 10 publish output
;                                   (framework-dependent by default;
;                                    -SelfContained adds the runtime)
;   ..\src\RcloneTray\Assets\RcloneTray.ico

#ifndef MyAppVersion
  #define MyAppVersion "1.1.1"
#endif
#ifndef OutputSuffix
  #define OutputSuffix ""
#endif

#define MyAppName "RcloneTray"
#define MyAppPublisher "RcloneTray"
#define PublishDir "..\artifacts\publish\win-x64"
#define OutputDir "..\dist"

[Setup]
; Keep this AppId stable so upgrades replace the previous installation.
AppId={{8E5F4B2C-9D3A-4F67-B1C2-7A6E5D4C3B21}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Setup
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}
VersionInfoVersion={#MyAppVersion}.0
DefaultDirName=F:\Apps\RcloneTray
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#OutputDir}
OutputBaseFilename=RcloneTray-Setup-{#MyAppVersion}-win-x64{#OutputSuffix}
SetupIconFile=..\src\RcloneTray\Assets\RcloneTray.ico
UninstallDisplayIcon={app}\RcloneTray.exe
UninstallDisplayName={#MyAppName} {#MyAppVersion}
WizardStyle=modern
ShowLanguageDialog=no
InfoBeforeFile=BEFORE-INSTALL.txt
Compression=lzma2/max
SolidCompression=yes
; The app holds this mutex while running. Setup and uninstaller must not
; silently replace or remove files while it owns an active rclone mount.
AppMutex=Local\RcloneTray.SingleInstance
CloseApplications=no
RestartApplications=no

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Tasks]
Name: "desktopicon"; Description: "바탕 화면에 바로 가기 만들기"; GroupDescription: "추가 작업:"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\RcloneTray"; Filename: "{app}\RcloneTray.exe"; WorkingDir: "{app}"; Comment: "RcloneTray 트레이 프로그램"
Name: "{autodesktop}\RcloneTray"; Filename: "{app}\RcloneTray.exe"; WorkingDir: "{app}"; Tasks: desktopicon; Comment: "RcloneTray 트레이 프로그램"

[Run]
Filename: "{app}\RcloneTray.exe"; Description: "RcloneTray 실행 (기존 RcloneMountGcrypt 작업을 먼저 중지하세요)"; Flags: nowait postinstall skipifsilent unchecked

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    // The tray menu registers this value at runtime. Remove it on uninstall so
    // Windows does not try to launch a missing executable at the next logon.
    if RegValueExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'RcloneTray') then
      RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'RcloneTray');
  end;
end;
