using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Game.NetWork;

namespace Game;

public class NewWorldScreen : Screen
{
    public TextBoxWidget m_nameTextBox;

    public TextBoxWidget m_seedTextBox;

    public ButtonWidget m_gameModeButton;

    public ButtonWidget m_startingPositionButton;

    public ButtonWidget m_worldOptionsButton;

    public ButtonWidget m_serverConfigButton;

    public LabelWidget m_blankSeedLabel;

    public LabelWidget m_descriptionLabel;

    public LabelWidget m_errorLabel;

    public static string fName = "NewWorldScreen";

    public ButtonWidget m_playButton;

    public Random m_random = new Random();

    public WorldSettings m_worldSettings;

    /// <summary>
    /// 检查是否来自多人游戏房间创建流程
    /// </summary>
    private bool IsFromMultiplayerFlow()
    {
        // 检查前一个屏幕是否为CreateRoomWorldSelectScreen
        return ScreensManager.PreviousScreen is CreateRoomWorldSelectScreen;
    }

    // Server configuration is now handled by ServerConfigScreen

    public NewWorldScreen()
    {
        XElement node = ContentManager.Get<XElement>("Screens/NewWorldScreen");
        LoadContents(this, node);
        m_nameTextBox = Children.Find<TextBoxWidget>("Name");
        m_seedTextBox = Children.Find<TextBoxWidget>("Seed");
        m_gameModeButton = Children.Find<ButtonWidget>("GameMode");
        m_startingPositionButton = Children.Find<ButtonWidget>("StartingPosition");
        m_worldOptionsButton = Children.Find<ButtonWidget>("WorldOptions");
        m_serverConfigButton = Children.Find<ButtonWidget>("ServerConfig");
        m_blankSeedLabel = Children.Find<LabelWidget>("BlankSeed");
        m_descriptionLabel = Children.Find<LabelWidget>("Description");
        m_errorLabel = Children.Find<LabelWidget>("Error");
        m_playButton = Children.Find<ButtonWidget>("Play");
        // Server configuration UI components removed - now handled by ServerConfigScreen

        m_nameTextBox.TextChanged += delegate
        {
            m_worldSettings.Name = m_nameTextBox.Text;
        };
        m_seedTextBox.TextChanged += delegate
        {
            m_worldSettings.Seed = m_seedTextBox.Text;
        };
    }

    public override void Enter(object[] parameters)
    {
        if (ScreensManager.PreviousScreen.GetType() != typeof(WorldOptionsScreen) &&
            ScreensManager.PreviousScreen.GetType().Name != "ServerConfigScreen")
        {
            m_worldSettings = new WorldSettings
            {
                Name = WorldsManager.NewWorldNames[m_random.Int(0, WorldsManager.NewWorldNames.Count - 1)],
                OriginalSerializationVersion = VersionsManager.SerializationVersion
            };
#if SERVER
            m_worldSettings.RunServer = true;
            m_worldSettings.IsNeedCommunityLogin = true;
#endif
        }
        else if (parameters.Length > 0 && parameters[0] is WorldSettings worldSettings)
        {
            m_worldSettings = worldSettings;
        }
    }

    public override void Update()
    {
        // Server configuration is now handled by ServerConfigScreen
        if (m_gameModeButton.IsClicked)
        {
#if SERVER
            List<GameMode> gameModeList = new List<GameMode>
            {
                GameMode.Creative,
                GameMode.Survival,
                GameMode.Challenging,
                GameMode.Harmless,
                GameMode.Cruel,
                GameMode.Adventure
            };
            DialogsManager.ShowDialog(null, new ListSelectionDialog(string.Empty, gameModeList, 60f, (object item) => LanguageControl.Get("GameMode", ((GameMode)item).ToString()), delegate (object item)
            {
                m_worldSettings.GameMode = (GameMode)item;
            }));
#else
            DialogsManager.ShowDialog(null, new SelectGameModeDialog(string.Empty, allowAdventure: false, delegate (GameMode gameMode)
            {
                m_worldSettings.GameMode = gameMode;
            }));
#endif
        }
        if (m_startingPositionButton.IsClicked)
        {
            IList<int> enumValues2 = EnumUtils.GetEnumValues(typeof(StartingPositionMode));
            m_worldSettings.StartingPositionMode = (StartingPositionMode)((enumValues2.IndexOf((int)m_worldSettings.StartingPositionMode) + 1) % enumValues2.Count);
        }
        bool flag = WorldsManager.ValidateWorldName(m_worldSettings.Name);
        m_nameTextBox.Text = m_worldSettings.Name;
        m_seedTextBox.Text = m_worldSettings.Seed;
        m_gameModeButton.Text = LanguageControl.Get("GameMode", m_worldSettings.GameMode.ToString()) + "...";
        m_startingPositionButton.Text =LanguageControl.Get("StartingPositionMode", m_worldSettings.StartingPositionMode.ToString()) + "...";
        m_playButton.IsVisible = flag;
        m_errorLabel.IsVisible = !flag;
        m_blankSeedLabel.IsVisible = m_worldSettings.Seed.Length == 0 && !m_seedTextBox.HasFocus;
        m_descriptionLabel.Text = StringsManager.GetString("GameMode." + m_worldSettings.GameMode.ToString() + ".Description");
        if (m_worldOptionsButton.IsClicked)
        {
            ScreensManager.SwitchScreen("WorldOptions", m_worldSettings, false);
        }
        if (m_serverConfigButton.IsClicked)
        {
            ScreensManager.SwitchScreen("ServerConfig", m_worldSettings);
        }

        if (m_playButton.IsClicked && WorldsManager.ValidateWorldName(m_nameTextBox.Text))
        {

            WorldInfo worldInfo = WorldsManager.CreateWorld(m_worldSettings);
            if (m_worldSettings.GameMode != GameMode.Creative)
            {
                m_worldSettings.ResetOptionsForNonCreativeMode();
            }

            // 检查是否来自多人游戏房间创建流程
            if (IsFromMultiplayerFlow())
            {
                // 多人游戏流程：创建世界后跳转到房间设置
                var roomSettingsScreen = ScreensManager.FindScreen<RoomSettingsScreen>("RoomSettings");
                if (roomSettingsScreen != null)
                {
                    roomSettingsScreen.Initialize(worldInfo);
                    ScreensManager.SwitchScreen("RoomSettings");
                }
                else
                {
                    // 如果房间设置屏幕不存在，返回到世界选择屏幕
                    ScreensManager.SwitchScreen("CreateRoomWorldSelect");
                }
            }
            else
            {
                // 单机游戏流程：直接进入游戏
                if (SettingsManager.AllowLanConnection)
                {
                    if (CommonLib.StartServer())
                    {
                        ScreensManager.SwitchScreen("GameLoading", worldInfo, null);
                    }
                    else
                    {
                        DialogsManager.ShowDialog(this, new MessageDialog("提示", "创建服务器失败，端口已被占用", "确定", null, (txt) =>
                        {
                            CommonLib.Net.StopImmediate();
                            DialogsManager.HideAllDialogs();
                        }));
                    }
                }
                else
                {
                    ScreensManager.SwitchScreen("GameLoading", worldInfo, null);
                }
            }
        }
        if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
        {
            // 根据来源决定返回到哪个屏幕
            if (IsFromMultiplayerFlow())
            {
                ScreensManager.SwitchScreen("CreateRoomWorldSelect");
            }
            else
            {
                ScreensManager.SwitchScreen("Play");
            }
        }
    }
}
