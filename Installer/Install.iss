#define ProductId "Beimingyu.Huihe"
#define ProductVersion "Release 1.0"

[Setup]
AppId={#ProductId}
AppName=北溟鱼
AppVersion={#ProductVersion}
AppPublisher=绘河-Huihe
VersionInfoVersion=1.0.0.0
VersionInfoTextVersion={#ProductVersion}
DefaultDirName=E:\Programs\Beimingyu
DefaultGroupName=北溟鱼
DisableDirPage=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
UninstallDisplayIcon={app}\Beimingyu.exe
SetupIconFile=..\Beimingyu.ico
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
OutputDir=..\..\Beimingyu-Installers
OutputBaseFilename=Beimingyu-Release-1.0-Setup

[Languages]
Name: "chinesesimp"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[CustomMessages]
chinesesimp.LaunchApp=启动北溟鱼
english.LaunchApp=Launch Beimingyu
japanese.LaunchApp=北溟魚を起動
korean.LaunchApp=베이밍위 실행
chinesesimp.NoDriveC=请选择 E 盘或其他非 C 盘目录。
english.NoDriveC=Choose E: or another drive other than C:.
japanese.NoDriveC=E ドライブなど、C ドライブ以外を選択してください。
korean.NoDriveC=E 드라이브 등 C 드라이브 이외의 위치를 선택하세요.

[Files]
Source: "..\obj\InstallerPayload\Beimingyu.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\UserSettings.json"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\ThirdParty\*"; DestDir: "{app}\ThirdParty"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\北溟鱼"; Filename: "{app}\Beimingyu.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\Beimingyu.exe"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent

[Code]
function IsAllowedInstallDirectory(Directory: String): Boolean;
begin
  Result := CompareText(ExtractFileDrive(Directory), 'C:') <> 0;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpSelectDir) and not WizardSilent and not IsAllowedInstallDirectory(WizardDirValue) then
  begin
    MsgBox(CustomMessage('NoDriveC'), mbError, MB_OK);
    Result := False;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not IsAllowedInstallDirectory(WizardDirValue) then
    Result := CustomMessage('NoDriveC');
end;
