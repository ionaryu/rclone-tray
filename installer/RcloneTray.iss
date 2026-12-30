; RcloneTray per-user installer for Windows x64.
; Preferred build: ..\scripts\build-installer.ps1
; The script expects:
;   ..\artifacts\publish\win-x64  - .NET 10 publish output
;                                   (framework-dependent by default;
;                                    -SelfContained adds the runtime)
;   ..\src\RcloneTray\Assets\RcloneTray.ico

#ifndef MyAppVersion
  #define MyAppVersion "1.3.0"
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
DefaultDirName={userpf}\RcloneTray
DisableDirPage=no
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
; Always offer English/Korean; each language also selects its own InfoBeforeFile.
ShowLanguageDialog=yes
Compression=lzma2/max
SolidCompression=yes
; The app holds this mutex while running. Setup and uninstaller must not
; silently replace or remove files while it owns an active rclone mount.
AppMutex=Local\RcloneTray.SingleInstance
CloseApplications=no
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"; InfoBeforeFile: "BEFORE-INSTALL-en.txt"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"; InfoBeforeFile: "BEFORE-INSTALL.txt"

[CustomMessages]
english.TaskDesktopShortcut=Create a &desktop shortcut
english.GroupAdditionalTasks=Additional tasks:
english.ShortcutComment=RcloneTray tray app
english.RunRcloneTray=Launch RcloneTray (stop the previous mount task first)
korean.TaskDesktopShortcut=바탕 화면에 바로 가기 만들기
korean.GroupAdditionalTasks=추가 작업:
korean.ShortcutComment=RcloneTray 트레이 프로그램
korean.RunRcloneTray=RcloneTray 실행 (기존 마운트 작업을 먼저 중지하세요)
english.OptionsCacheTitle=Cache folder
english.OptionsCacheDescription=Choose where rclone will store its VFS cache.
english.OptionsCacheSubCaption=You can change this later in RcloneTray Options.
english.OptionsCachePrompt=Cache folder:
english.OptionsCacheEmpty=Enter a cache folder.
english.OptionsMountTitle=Mount drive
english.OptionsMountDescription=Choose the drive letter where RcloneTray will mount your rclone remote.
english.OptionsMountSubCaption=Enter a drive letter such as X:.
english.OptionsMountPrompt=Mount drive:
english.OptionsMountInvalid=Enter a drive letter in the form X:.
korean.OptionsCacheTitle=캐시 폴더
korean.OptionsCacheDescription=rclone이 VFS 캐시를 저장할 폴더를 선택하세요.
korean.OptionsCacheSubCaption=나중에 RcloneTray 옵션에서 바꿀 수 있습니다.
korean.OptionsCachePrompt=캐시 폴더:
korean.OptionsCacheEmpty=캐시 폴더를 입력하세요.
korean.OptionsMountTitle=마운트 드라이브
korean.OptionsMountDescription=RcloneTray가 rclone 리모트를 마운트할 드라이브 문자를 선택하세요.
korean.OptionsMountSubCaption=X: 형식의 드라이브 문자를 입력하세요.
korean.OptionsMountPrompt=마운트 드라이브:
korean.OptionsMountInvalid=X: 형식으로 드라이브 문자를 입력하세요.

[Tasks]
Name: "desktopicon"; Description: "{cm:TaskDesktopShortcut}"; GroupDescription: "{cm:GroupAdditionalTasks}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\RcloneTray"; Filename: "{app}\RcloneTray.exe"; WorkingDir: "{app}"; Comment: "{cm:ShortcutComment}"
Name: "{autodesktop}\RcloneTray"; Filename: "{app}\RcloneTray.exe"; WorkingDir: "{app}"; Tasks: desktopicon; Comment: "{cm:ShortcutComment}"

[Run]
Filename: "{app}\RcloneTray.exe"; Description: "{cm:RunRcloneTray}"; Flags: nowait postinstall skipifsilent unchecked

[Registry]
Root: HKCU; Subkey: "Software\RcloneTray"; Flags: uninsdeletekeyifempty

[Code]
var
  CacheFolderPage: TInputDirWizardPage;
  MountDrivePage: TInputQueryWizardPage;

function NormalizeMountPoint(Value: String): String;
var
  S: String;
begin
  S := Trim(Value);
  if Length(S) = 1 then
    S := S + ':';
  if Length(S) = 2 then
  begin
    if (S[1] >= 'a') and (S[1] <= 'z') then
      S[1] := Chr(Ord(S[1]) - 32);
  end;
  Result := S;
end;

function IsValidMountPoint(Value: String): Boolean;
var
  S: String;
begin
  S := NormalizeMountPoint(Value);
  Result := (Length(S) = 2) and (S[2] = ':') and
            (((S[1] >= 'A') and (S[1] <= 'Z')) or ((S[1] >= 'a') and (S[1] <= 'z')));
end;

procedure InitializeWizard;
var
  ExistingCacheDir: String;
  ExistingMountPoint: String;
begin
  CacheFolderPage := CreateInputDirPage(wpSelectDir,
    CustomMessage('OptionsCacheTitle'),
    CustomMessage('OptionsCacheDescription'),
    CustomMessage('OptionsCacheSubCaption'),
    False, SetupMessage(msgNewFolderName));
  CacheFolderPage.Add(CustomMessage('OptionsCachePrompt'));
  if RegQueryStringValue(HKCU, 'Software\RcloneTray', 'CacheDir', ExistingCacheDir) then
    CacheFolderPage.Values[0] := ExistingCacheDir
  else
    CacheFolderPage.Values[0] := ExpandConstant('{localappdata}\RcloneTray\cache');

  MountDrivePage := CreateInputQueryPage(CacheFolderPage.ID,
    CustomMessage('OptionsMountTitle'),
    CustomMessage('OptionsMountDescription'),
    CustomMessage('OptionsMountSubCaption'));
  MountDrivePage.Add(CustomMessage('OptionsMountPrompt'), False);
  if RegQueryStringValue(HKCU, 'Software\RcloneTray', 'MountPoint', ExistingMountPoint) then
    MountDrivePage.Values[0] := ExistingMountPoint
  else
    MountDrivePage.Values[0] := 'X:';
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = CacheFolderPage.ID then
  begin
    if Trim(CacheFolderPage.Values[0]) = '' then
    begin
      MsgBox(CustomMessage('OptionsCacheEmpty'), mbError, MB_OK);
      Result := False;
    end;
  end
  else if CurPageID = MountDrivePage.ID then
  begin
    if not IsValidMountPoint(MountDrivePage.Values[0]) then
    begin
      MsgBox(CustomMessage('OptionsMountInvalid'), mbError, MB_OK);
      Result := False;
    end
    else
      MountDrivePage.Values[0] := NormalizeMountPoint(MountDrivePage.Values[0]);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    RegWriteStringValue(HKCU, 'Software\RcloneTray', 'CacheDir', Trim(CacheFolderPage.Values[0]));
    RegWriteStringValue(HKCU, 'Software\RcloneTray', 'MountPoint', NormalizeMountPoint(MountDrivePage.Values[0]));
  end;
end;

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
