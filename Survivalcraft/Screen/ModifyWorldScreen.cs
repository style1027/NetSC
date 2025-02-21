using System.Collections.Generic;
using System.Xml.Linq;
using TemplatesDatabase;

namespace Game;

public class ModifyWorldScreen : Screen
{
    public TextBoxWidget m_nameTextBox;

    public LabelWidget m_seedLabel;

    public ButtonWidget m_gameModeButton;

    public ButtonWidget m_worldOptionsButton;

    public LabelWidget m_errorLabel;

    public LabelWidget m_descriptionLabel;

    public ButtonWidget m_applyButton;

    public ButtonWidget m_deleteButton;

    public ButtonWidget m_uploadButton;

    public string m_directoryName;

    public WorldSettings m_worldSettings;

    public ValuesDictionary m_currentWorldSettingsData = new ValuesDictionary();

    public ValuesDictionary m_originalWorldSettingsData = new ValuesDictionary();

    public static string fName = "ModifyWorldScreen";

    public CheckboxWidget RunServer, NeedLogin, RandomSpawPostion;

    public UniformSpacingPanelWidget ServerConfigPanelWidget, MaxPlayerConfigPanelWidget, LoginConfigPanelWidget, DaySpeedConfig, DisableBlocksPanel, RecoverySpeedConfig, RandomSpawnPostionPanel, KeywordBlockingConfigPanel;

    public TextBoxWidget Password, MaxPlayer, DaySpeedTextBox, DisableBlocks, RecoverySpeed, KeywordBlocking;

    public bool m_changingGameModeAllowed;
    //其他模式能否改残酷模式
    public bool m_cruelAllowed = true;
    // 新增一个布尔变量，用于控制是否允许在残酷模式下更改游戏模式
    public bool allowGameModeChangeInCruelMode = false; // 默认值为 false
    public ModifyWorldScreen()
    {
        XElement node = ContentManager.Get<XElement>("Screens/ModifyWorldScreen");
        LoadContents(this, node);
        m_nameTextBox = Children.Find<TextBoxWidget>("Name");
        DaySpeedTextBox = Children.Find<TextBoxWidget>("DaySpeed");
        m_seedLabel = Children.Find<LabelWidget>("Seed");
        m_gameModeButton = Children.Find<ButtonWidget>("GameMode");
        m_worldOptionsButton = Children.Find<ButtonWidget>("WorldOptions");
        m_errorLabel = Children.Find<LabelWidget>("Error");
        m_descriptionLabel = Children.Find<LabelWidget>("Description");
        m_applyButton = Children.Find<ButtonWidget>("Apply");
        m_deleteButton = Children.Find<ButtonWidget>("Delete");
        m_uploadButton = Children.Find<ButtonWidget>("Upload");

        MaxPlayerConfigPanelWidget = Children.Find<UniformSpacingPanelWidget>("MaxPlayerConfig");
        ServerConfigPanelWidget = Children.Find<UniformSpacingPanelWidget>("ServerConfig");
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

        DisableBlocks.MaximumLength = int.MaxValue;
        m_nameTextBox.TextChanged += delegate
        {
            m_worldSettings.Name = m_nameTextBox.Text;
        };

    }

    public override void Enter(object[] parameters)
    {
        if (ScreensManager.PreviousScreen.GetType() != typeof(WorldOptionsScreen))
        {
            m_directoryName = (string)parameters[0];
            m_worldSettings = (WorldSettings)parameters[1];
            m_originalWorldSettingsData.Clear();
            MaxPlayer.Text = m_worldSettings.MaxOnlinePlayerCount.ToString();
            RunServer.IsChecked = m_worldSettings.RunServer;
            NeedLogin.IsChecked = m_worldSettings.IsNeedCommunityLogin;
            RandomSpawPostion.IsChecked = m_worldSettings.RandomSpawnPosition;
            DaySpeedTextBox.Text = m_worldSettings.DaySpeed.ToString();
            RecoverySpeed.Text = m_worldSettings.RecoverFator.ToString();
            DisableBlocks.Text = m_worldSettings.DisableBlocks;
            m_worldSettings.Save(m_originalWorldSettingsData, true);
            // 修改逻辑：根据 allowGameModeChangeInCruelMode 的值来决定是否允许更改游戏模式
            m_changingGameModeAllowed = allowGameModeChangeInCruelMode || m_worldSettings.GameMode != GameMode.Cruel;
            KeywordBlocking.Text = m_worldSettings.KeywordBlocking;
        }
    }

    public override void Update()
    {
        ServerConfigPanelWidget.IsVisible = RunServer.IsChecked;
        MaxPlayerConfigPanelWidget.IsVisible = RunServer.IsChecked;
        LoginConfigPanelWidget.IsVisible = RunServer.IsChecked;
        DaySpeedConfig.IsVisible = RunServer.IsChecked;
        RecoverySpeedConfig.IsVisible = RunServer.IsChecked;
        DisableBlocksPanel.IsVisible = RunServer.IsChecked;
        RandomSpawnPostionPanel.IsVisible = RunServer.IsChecked;
        KeywordBlockingConfigPanel.IsVisible = RunServer.IsChecked;
        KeywordBlocking.IsVisible = RunServer.IsChecked;
        m_worldSettings.KeywordBlocking = KeywordBlocking.Text;

        int.TryParse(MaxPlayer.Text, out int reslut);
        m_worldSettings.MaxOnlinePlayerCount = (ushort)Engine.MathUtils.Max(reslut, 1);
        m_worldSettings.DisableBlocks = DisableBlocks.Text;

        if (m_gameModeButton.IsClicked && m_changingGameModeAllowed)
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
             DialogsManager.ShowDialog(null, new SelectGameModeDialog(string.Empty, allowAdventure: m_cruelAllowed, delegate (GameMode gameMode)
            {
                m_worldSettings.GameMode = gameMode;
            }));
#endif
        }
        m_worldSettings.RunServer = RunServer.IsChecked;
        m_worldSettings.IsNeedCommunityLogin = NeedLogin.IsChecked;
        m_worldSettings.Password = Password.Text;
        m_worldSettings.RandomSpawnPosition = RandomSpawPostion.IsChecked;

        float.TryParse(DaySpeedTextBox.Text, out float daySpeed);
        float.TryParse(RecoverySpeed.Text, out float recoverSpeed);
        if (daySpeed <= 0f || daySpeed > 1f) daySpeed = 1f;
        if (recoverSpeed <= 0f) recoverSpeed = 1f;
        m_worldSettings.DaySpeed = daySpeed;
        m_worldSettings.RecoverFator = recoverSpeed;
        m_currentWorldSettingsData.Clear();
        m_worldSettings.Save(m_currentWorldSettingsData, liveModifiableParametersOnly: true);
        bool flag  = !CompareValueDictionaries(m_originalWorldSettingsData, m_currentWorldSettingsData);
        bool flag2 = WorldsManager.ValidateWorldName(m_worldSettings.Name);
        m_nameTextBox.Text = m_worldSettings.Name;
        m_seedLabel.Text = m_worldSettings.Seed;
        m_gameModeButton.Text =LanguageControl.Get("GameMode" , m_worldSettings.GameMode.ToString());
        m_gameModeButton.IsEnabled = m_changingGameModeAllowed;
        m_errorLabel.IsVisible = !flag2;
        m_descriptionLabel.IsVisible = flag2;
        m_uploadButton.IsEnabled = flag2 && !flag;
        m_applyButton.IsEnabled = flag2 && flag;
        m_descriptionLabel.Text = StringsManager.GetString("GameMode." + m_worldSettings.GameMode.ToString() + ".Description");
        if (m_worldOptionsButton.IsClicked)
        {
            ScreensManager.SwitchScreen("WorldOptions", m_worldSettings, true);
        }
        if (m_deleteButton.IsClicked)
        {
            MessageDialog dialog = null;
            dialog = new MessageDialog(LanguageControl.Get(fName, 1), LanguageControl.Get(fName, 2), LanguageControl.Get("Usual", "yes"), LanguageControl.Get("Usual", "no"), delegate (MessageDialogButton button)
             {
                 if (button == MessageDialogButton.Button1)
                 {
                     WorldsManager.DeleteWorld(m_directoryName);
                     ScreensManager.SwitchScreen("Play");
                     DialogsManager.HideDialog(dialog);
                 }
                 else
                 {
                     DialogsManager.HideDialog(dialog);
                 }
             })
            {
                AutoHide = false
            };
            DialogsManager.ShowDialog(null, dialog);
        }
        if (m_uploadButton.IsClicked && flag2 && !flag)
        {
            ExternalContentManager.ShowUploadUi(ExternalContentType.World, m_directoryName);
        }
        if ((m_applyButton.IsClicked && flag2) & flag)
        {
            if (m_worldSettings.GameMode != 0 && m_worldSettings.GameMode != GameMode.Adventure)
            {
                m_worldSettings.ResetOptionsForNonCreativeMode();
            }
            WorldsManager.ChangeWorld(m_directoryName, m_worldSettings);
            ScreensManager.SwitchScreen("Play");
        }
        if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
        {
            if (flag)
            {
                DialogsManager.ShowDialog(null, new MessageDialog(LanguageControl.Get(fName, 3), LanguageControl.Get(fName, 4), LanguageControl.Get("Usual","yes"), LanguageControl.Get("Usual","no"), delegate(MessageDialogButton button)
                {
                    if (button == MessageDialogButton.Button1)
                    {
                        ScreensManager.SwitchScreen("Play");
                    }
                }));
            }
            else
            {
                ScreensManager.SwitchScreen("Play");
            }
        }
    }

    public static bool CompareValueDictionaries(ValuesDictionary d1, ValuesDictionary d2)
    {
        if (d1.Count != d2.Count)
        {
            return false;
        }
        foreach (KeyValuePair<string, object> item in d1)
        {
            object value = d2.GetValue<object>(item.Key, null);
            var valuesDictionary = value as ValuesDictionary;
            if (valuesDictionary != null)
            {
                var valuesDictionary2 = item.Value as ValuesDictionary;
                if (valuesDictionary2 == null || !CompareValueDictionaries(valuesDictionary, valuesDictionary2))
                {
                    return false;
                }
            }
            else if (!Equals(value, item.Value))
            {
                return false;
            }
        }
        return true;
    }
}
