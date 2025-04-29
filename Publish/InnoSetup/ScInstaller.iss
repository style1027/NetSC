[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ch"; MessagesFile: "compiler:ChineseSimplified.isl"

[CustomMessages]
en.DesktopIconGroup=Shortcuts
en.DesktopIcon=Create a desktop shortcut
en.SurvivalcraftIconName=SurvivalcraftNet2.4
en.StartSurvivalcraft=Start SurvivalcraftNet2.4
en.DefaultGroupName=Survivalcraft2.4

ch.DesktopIconGroup=快捷方式
ch.DesktopIcon=创建桌面快捷方式
ch.SurvivalcraftIconName=生存战争 2.4 联机版
ch.StartSurvivalcraft=启动 "生存战争 2.4 联机版"
ch.DefaultGroupName=生存战争 2.4 联机版

[Setup]
AppName=SurvivalcraftNet2.4
AppVersion=2.4.0
DefaultDirName={autopf}\SurvivalcraftNet2.4
DefaultGroupName={cm:DefaultGroupName}
OutputDir=..\Desktop\
OutputBaseFilename=SurvivalcraftNet2.4
Compression=lzma
SolidCompression=yes
PrivilegesRequired=admin

[Tasks]
Name: desktopicon; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:DesktopIconGroup}"; Flags: unchecked

[Files]
Source: "..\Desktop\Content\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\{cm:SurvivalcraftIconName}"; Filename: "{app}\Survivalcraft.exe"
Name: "{commondesktop}\{cm:SurvivalcraftIconName}"; Filename: "{app}\Survivalcraft.exe"; Tasks: desktopicon


[Run]
Filename: "{app}\Survivalcraft.exe"; Description: "{cm:StartSurvivalcraft}"; Flags: postinstall skipifsilent runascurrentuser nowait
