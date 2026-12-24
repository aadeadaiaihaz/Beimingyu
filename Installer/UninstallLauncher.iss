#define ProductId "Beimingyu.Huihe"
#define ProductVersion "Release 1.0"

[Setup]
AppName=北溟鱼卸载工具
AppVersion={#ProductVersion}
AppPublisher=绘河-Huihe
VersionInfoVersion=1.0.0.0
VersionInfoTextVersion={#ProductVersion}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
CreateAppDir=no
Uninstallable=no
DisableWelcomePage=yes
DisableStartupPrompt=yes
SetupIconFile=..\Beimingyu.ico
OutputDir=..\..\Beimingyu-Installers
OutputBaseFilename=Beimingyu-Uninstall

[Languages]
Name: "chinesesimp"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[CustomMessages]
chinesesimp.NotInstalled=当前 Windows 用户尚未通过安装包安装北溟鱼。
english.NotInstalled=Beimingyu is not installed for the current Windows user.
japanese.NotInstalled=現在の Windows ユーザーには北溟魚がインストールされていません。
korean.NotInstalled=현재 Windows 사용자에게 베이밍위가 설치되어 있지 않습니다.
chinesesimp.MissingUninstaller=找不到北溟鱼的已安装卸载程序。请重新安装后再卸载。
english.MissingUninstaller=The installed uninstaller was not found. Reinstall Beimingyu before uninstalling.
japanese.MissingUninstaller=アンインストーラーが見つかりません。再インストールしてから削除してください。
korean.MissingUninstaller=제거 프로그램을 찾을 수 없습니다. 다시 설치한 후 제거하세요.
chinesesimp.LaunchFailed=无法启动北溟鱼卸载程序。
english.LaunchFailed=Could not start the Beimingyu uninstaller.
japanese.LaunchFailed=北溟魚のアンインストーラーを起動できません。
korean.LaunchFailed=베이밍위 제거 프로그램을 시작하지 못했습니다.

[Code]
function InitializeSetup(): Boolean;
var
  Command, InstallDirectory, Uninstaller, Arguments: String;
  ExitCode: Integer;
begin
  Result := False;
  if not RegQueryStringValue(HKCU,
    'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#ProductId}_is1',
    'UninstallString', Command) then
  begin
    SuppressibleMsgBox(CustomMessage('NotInstalled'), mbInformation, MB_OK, IDOK);
    Exit;
  end;

  RegQueryStringValue(HKCU,
    'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#ProductId}_is1',
    'InstallLocation', InstallDirectory);
  Uninstaller := RemoveQuotes(Command);
  if (InstallDirectory = '') or
     (CompareText(AddBackslash(ExtractFileDir(Uninstaller)), AddBackslash(InstallDirectory)) <> 0) or
     not FileExists(Uninstaller) then
  begin
    SuppressibleMsgBox(CustomMessage('MissingUninstaller'), mbError, MB_OK, IDOK);
    Exit;
  end;

  Arguments := '';
  if WizardSilent then
    Arguments := '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART';
  if not Exec(Uninstaller, Arguments, ExtractFileDir(Uninstaller), SW_SHOW, ewWaitUntilTerminated, ExitCode) then
    SuppressibleMsgBox(CustomMessage('LaunchFailed'), mbError, MB_OK, IDOK);
end;
