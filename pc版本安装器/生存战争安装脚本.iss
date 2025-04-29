[Setup]
AppName=生存战争2.4联机版
AppVersion=2.4
AppId={{210DB9D8-A01D-44D9-8C3F-44D7438101B3}}
DefaultDirName={pf}\SurvivalcraftNET
DefaultGroupName=生存战争2.4联机版
OutputBaseFilename=生存战争2.4联机版安装助手
Compression=lzma
SolidCompression=yes
PrivilegesRequired=admin
DisableDirPage=no
UsePreviousAppDir=no

[Tasks]
Name: desktopicon; Description: "创建桌面快捷方式"; GroupDescription: "快捷方式"

[Files]
Source: "C:\SC-DEV\sc2.2network-2.4Multiplayer-Remaster\Survivalcraft\bin\HotContentDebug\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\生存战争2.4联机版"; Filename: "{app}\Survivalcraft.exe"
Name: "{commondesktop}\生存战争2.4联机版"; Filename: "{app}\Survivalcraft.exe"; Tasks: desktopicon

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Run]
Filename: "{app}\Survivalcraft.exe"; \
  Description: "启动 生存战争2.4联机版"; \
  Flags: postinstall skipifsilent runascurrentuser nowait

[Code]
function ShouldInstall: Boolean;
var
  InstalledVersion: string;
begin
  // 尝试从注册表读取已安装的版本号
  if RegQueryStringValue(HKEY_LOCAL_MACHINE,
    'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{{YOUR-UNIQUE-GUID-HERE}}_is1',
    'DisplayVersion', InstalledVersion) then
  begin
    // 比较已安装版本与当前版本
    if CompareStr(InstalledVersion, '2.4') >= 0 then
    begin
      // 已安装版本大于或等于当前版本，跳过安装
      Result := False;
      Exit;
    end;
  end;
  // 未安装或已安装版本低于当前版本，继续安装
  Result := True;
end;
