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

    public LabelWidget m_blankSeedLabel;

    public LabelWidget m_descriptionLabel;

    public LabelWidget m_errorLabel;

    public static string fName = "NewWorldScreen";

    public ButtonWidget m_playButton;

    public Random m_random = new Random();

    public WorldSettings m_worldSettings;

    public CheckboxWidget RunServer, NeedLogin,RandomSpawPostion;

    public UniformSpacingPanelWidget ServerConfigPanelWidget, MaxPlayerConfigPanelWidget, LoginConfigPanelWidget, DaySpeedConfig, DisableBlocksPanel, RecoverySpeedConfig, RandomSpawnPostionPanel, KeywordBlockingConfigPanel;

    public TextBoxWidget Password, MaxPlayer, DaySpeedTextBox ,DisableBlocks, RecoverySpeed,KeywordBlocking;

    public NewWorldScreen()
    {
        XElement node = ContentManager.Get<XElement>("Screens/NewWorldScreen");
        LoadContents(this, node);
        m_nameTextBox = Children.Find<TextBoxWidget>("Name");
        m_seedTextBox = Children.Find<TextBoxWidget>("Seed");
        m_gameModeButton = Children.Find<ButtonWidget>("GameMode");
        m_startingPositionButton = Children.Find<ButtonWidget>("StartingPosition");
        m_worldOptionsButton = Children.Find<ButtonWidget>("WorldOptions");
        m_blankSeedLabel = Children.Find<LabelWidget>("BlankSeed");
        m_descriptionLabel = Children.Find<LabelWidget>("Description");
        m_errorLabel = Children.Find<LabelWidget>("Error");
        m_playButton = Children.Find<ButtonWidget>("Play");
        ServerConfigPanelWidget = Children.Find<UniformSpacingPanelWidget>("ServerConfig");
        MaxPlayerConfigPanelWidget = Children.Find<UniformSpacingPanelWidget>("MaxPlayerConfig");
        LoginConfigPanelWidget = Children.Find<UniformSpacingPanelWidget>("LoginConfig");
        DaySpeedConfig = Children.Find<UniformSpacingPanelWidget>("DaySpeedConfig");
        RecoverySpeedConfig = Children.Find<UniformSpacingPanelWidget>("RecoverySpeedConfig");
        DisableBlocksPanel = Children.Find<UniformSpacingPanelWidget>("DisableBlocksPanel");
        RandomSpawnPostionPanel = Children.Find<UniformSpacingPanelWidget>("RandomSpawnPositionPanel");
        KeywordBlockingConfigPanel = Children.Find<UniformSpacingPanelWidget>("KeywordBlockingConfig");
        RunServer = Children.Find<CheckboxWidget>("RunServer");
        NeedLogin = Children.Find<CheckboxWidget>("NeedLogin");
        RandomSpawPostion = Children.Find<CheckboxWidget>("RandomSpawnPosition");
        Password = Children.Find<TextBoxWidget>("Password");
        MaxPlayer = Children.Find<TextBoxWidget>("MaxPlayers");
        DisableBlocks = Children.Find<TextBoxWidget>("DisableBlocks");
        DaySpeedTextBox = Children.Find<TextBoxWidget>("DaySpeed");
        RecoverySpeed = Children.Find<TextBoxWidget>("RecoverySpeed");
        KeywordBlocking = Children.Find<TextBoxWidget>("KeywordBlocking");

        DaySpeedTextBox.Text = "1.0";

        RecoverySpeed.Text = "1.0";

        DisableBlocks.MaximumLength = int.MaxValue;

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
        if (ScreensManager.PreviousScreen.GetType() != typeof(WorldOptionsScreen))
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
        RunServer.IsChecked = m_worldSettings.RunServer;
        NeedLogin.IsChecked = m_worldSettings.IsNeedCommunityLogin;
        RandomSpawPostion.IsChecked = m_worldSettings.RandomSpawnPosition;
    }

    public override void Update()
    {
        m_worldSettings.RunServer = RunServer.IsChecked;
        ServerConfigPanelWidget.IsVisible = m_worldSettings.RunServer;
        MaxPlayerConfigPanelWidget.IsVisible = m_worldSettings.RunServer;
        LoginConfigPanelWidget.IsVisible = m_worldSettings.RunServer;
        DaySpeedConfig.IsVisible = m_worldSettings.RunServer;
        RecoverySpeedConfig.IsVisible = m_worldSettings.RunServer;
        DisableBlocksPanel.IsVisible = m_worldSettings.RunServer;
        RandomSpawnPostionPanel.IsVisible = m_worldSettings.RunServer;
        KeywordBlockingConfigPanel.IsVisible = m_worldSettings.RunServer;
        KeywordBlocking.IsVisible = m_worldSettings.RunServer;

        int.TryParse(MaxPlayer.Text, out int reslut);
        m_worldSettings.MaxOnlinePlayerCount = (ushort)Engine.MathUtils.Max(reslut, 1);
        m_worldSettings.DisableBlocks = DisableBlocks.Text;
        m_worldSettings.IsNeedCommunityLogin = NeedLogin.IsChecked;
        m_worldSettings.Password = Password.Text;
        m_worldSettings.KeywordBlocking = KeywordBlocking.Text;
        float.TryParse(DaySpeedTextBox.Text, out float daySpeed);
        float.TryParse(RecoverySpeed.Text, out float recoverSpeed);
        if (daySpeed <= 0f || daySpeed > 1f) daySpeed = 1f;
        if (recoverSpeed <= 0f) recoverSpeed = 1f;
        m_worldSettings.DaySpeed = daySpeed;
        m_worldSettings.RecoverFator = recoverSpeed;
        m_worldSettings.RandomSpawnPosition = RandomSpawPostion.IsChecked;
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
        m_gameModeButton.Text = LanguageControl.Get("GameMode", m_worldSettings.GameMode.ToString());
        m_startingPositionButton.Text =LanguageControl.Get("StartingPositionMode", m_worldSettings.StartingPositionMode.ToString());
        m_playButton.IsVisible = flag;
        m_errorLabel.IsVisible = !flag;
        m_blankSeedLabel.IsVisible = m_worldSettings.Seed.Length == 0 && !m_seedTextBox.HasFocus;
        m_descriptionLabel.Text = StringsManager.GetString("GameMode." + m_worldSettings.GameMode.ToString() + ".Description");
        if (m_worldOptionsButton.IsClicked)
        {
            ScreensManager.SwitchScreen("WorldOptions", m_worldSettings, false);
        }

        if (m_playButton.IsClicked && WorldsManager.ValidateWorldName(m_nameTextBox.Text))
        {

            WorldInfo worldInfo = WorldsManager.CreateWorld(m_worldSettings);
            if (m_worldSettings.GameMode != GameMode.Creative)
            {
                m_worldSettings.ResetOptionsForNonCreativeMode();
            }

            if (RunServer.IsChecked)
            {
                if (CommonLib.StartServer())
                {
                    ScreensManager.SwitchScreen("GameLoading", worldInfo, null);
                }
                else
                {
                    DialogsManager.ShowDialog(this, new MessageDialog("提示", "创建服务器失败，端口已被占用", "确定", null, (txt) => {
                        CommonLib.Net.StopImmediate(); DialogsManager.HideAllDialogs();
                    }));
                }
            }
            else
            {
                ScreensManager.SwitchScreen("GameLoading", worldInfo, null);
            }
        }
        if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
        {
            ScreensManager.SwitchScreen("Play");
        }
    }
}
