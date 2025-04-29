[Setup]
AppName=生存战争2.4联机版
AppVersion=1.0
DefaultDirName={pf}\SurvivalcraftNET
DefaultGroupName=生存战争2.4联机版
OutputBaseFilename=生存战争2.4联机版安装助手
Compression=lzma
SolidCompression=yes
PrivilegesRequired=admin

[Tasks]
Name: desktopicon; Description: "创建桌面快捷方式"; GroupDescription: "快捷方式"; Flags: unchecked

[Files]
Source: "C:\SC-DEV\sc2.2network-2.4Multiplayer-Remaster\Survivalcraft\bin\Release\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\Survivalcraft"; Filename: "{app}\Survivalcraft.exe"
Name: "{commondesktop}\Survivalcraft"; Filename: "{app}\Survivalcraft.exe"; Tasks: desktopicon

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Run]
Filename: "{app}\Survivalcraft.exe"; \
  Description: "启动 Survivalcraft"; \
  Flags: postinstall skipifsilent runascurrentuser nowait

