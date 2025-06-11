using System;
using System.Xml.Linq;
using TemplatesDatabase;

namespace Game
{
    public class ServerConfigScreen : Screen
    {
        public WorldSettings m_worldSettings;
        public WorldSettings m_originalWorldSettings;

        // UI Components
        public Widget m_basicConfigPanel;
        public Widget m_advancedConfigPanel;

        public ButtonWidget m_passwordButton;
        public ButtonWidget m_maxPlayersButton;
        public ButtonWidget m_needLoginButton;
        public ButtonWidget m_randomSpawnButton;
        public ButtonWidget m_daySpeedButton;
        public ButtonWidget m_recoverySpeedButton;
        public ButtonWidget m_disableBlocksButton;
        public ButtonWidget m_keywordBlockingButton;

        public LabelWidget m_descriptionLabel;

        // Server configuration data
        public string m_password = "";
        public int m_maxPlayers = 20;
        public bool m_needLogin = false;
        public bool m_randomSpawn = false;
        public float m_daySpeed = 1.0f;
        public float m_recoverySpeed = 1.0f;
        public string m_disableBlocks = "";
        public string m_keywordBlocking = "";

        public static string fName = "ServerConfigScreen";

        public ServerConfigScreen()
        {
            XElement node = ContentManager.Get<XElement>("Screens/ServerConfigScreen");
            LoadContents(this, node);

            InitializeComponents();
        }

        private void InitializeComponents()
        {
            // Find UI components
            m_basicConfigPanel = Children.Find<Widget>("BasicConfig");
            m_advancedConfigPanel = Children.Find<Widget>("AdvancedConfig");

            m_passwordButton = Children.Find<ButtonWidget>("PasswordButton");
            m_maxPlayersButton = Children.Find<ButtonWidget>("MaxPlayersButton");
            m_needLoginButton = Children.Find<ButtonWidget>("NeedLoginButton");
            m_randomSpawnButton = Children.Find<ButtonWidget>("RandomSpawnButton");
            m_daySpeedButton = Children.Find<ButtonWidget>("DaySpeedButton");
            m_recoverySpeedButton = Children.Find<ButtonWidget>("RecoverySpeedButton");
            m_disableBlocksButton = Children.Find<ButtonWidget>("DisableBlocksButton");
            m_keywordBlockingButton = Children.Find<ButtonWidget>("KeywordBlockingButton");

            m_descriptionLabel = Children.Find<LabelWidget>("Description");
        }

        public override void Enter(object[] parameters)
        {
            if (parameters.Length > 0 && parameters[0] is WorldSettings worldSettings)
            {
                m_worldSettings = worldSettings;
                m_originalWorldSettings = new WorldSettings();

                // Copy original settings for comparison
                var tempData = new ValuesDictionary();
                m_worldSettings.Save(tempData, false);
                m_originalWorldSettings.Load(tempData);

                // Load current values into UI
                LoadSettingsIntoUI();
            }
            else
            {
                // Create default settings if none provided
                m_worldSettings = new WorldSettings();
                m_originalWorldSettings = new WorldSettings();
                LoadSettingsIntoUI();
            }
            m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.Password.Description");
        }

        private void LoadSettingsIntoUI()
        {
            m_password = m_worldSettings.Password ?? "";
            m_maxPlayers = m_worldSettings.MaxOnlinePlayerCount;
            m_needLogin = m_worldSettings.IsNeedCommunityLogin;
            m_randomSpawn = m_worldSettings.RandomSpawnPosition;
            m_daySpeed = m_worldSettings.DaySpeed;
            m_recoverySpeed = m_worldSettings.RecoverFator;
            m_disableBlocks = m_worldSettings.DisableBlocks ?? "";
            m_keywordBlocking = m_worldSettings.KeywordBlocking ?? "";
        }

        private void SaveUIIntoSettings()
        {
            m_worldSettings.Password = m_password;
            m_worldSettings.MaxOnlinePlayerCount = (ushort)Engine.MathUtils.Max(m_maxPlayers, 1);
            m_worldSettings.IsNeedCommunityLogin = m_needLogin;
            m_worldSettings.RandomSpawnPosition = m_randomSpawn;
            m_worldSettings.DaySpeed = Engine.MathUtils.Clamp(m_daySpeed, 0.1f, 1.0f);
            m_worldSettings.RecoverFator = Engine.MathUtils.Max(m_recoverySpeed, 0.1f);
            m_worldSettings.DisableBlocks = m_disableBlocks;
            m_worldSettings.KeywordBlocking = m_keywordBlocking;
        }

        public override void Update()
        {
            m_basicConfigPanel.IsVisible = true;
            m_advancedConfigPanel.IsVisible = true;

            // Handle button clicks for configuration options
            if (m_passwordButton != null && m_passwordButton.IsClicked)
            {
                DialogsManager.ShowDialog(null, new TextBoxDialog(LanguageControl.Get(fName, "3"), m_password, 16, delegate (string text)
                {
                    if (text != null)
                    {
                        m_password = text;
                        if (m_descriptionLabel != null) m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.Password.Description");
                    }
                }));
            }

            if (m_maxPlayersButton != null && m_maxPlayersButton.IsClicked)
            {
                DialogsManager.ShowDialog(null, new TextBoxDialog(LanguageControl.Get(fName, "4"), m_maxPlayers.ToString(), 3, delegate (string text)
                {
                    if (text != null && int.TryParse(text, out int value) && value >= 1 && value <= 999)
                    {
                        m_maxPlayers = value;
                        if (m_descriptionLabel != null) m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.MaxPlayers.Description");
                    }
                }));
            }

            if (m_needLoginButton != null && m_needLoginButton.IsClicked)
            {
                m_needLogin = !m_needLogin;
                if (m_descriptionLabel != null) m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.NeedLogin.Description");
            }

            if (m_randomSpawnButton != null && m_randomSpawnButton.IsClicked)
            {
                m_randomSpawn = !m_randomSpawn;
                if (m_descriptionLabel != null) m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.RandomSpawn.Description");
            }

            if (m_daySpeedButton != null && m_daySpeedButton.IsClicked)
            {
                DialogsManager.ShowDialog(null, new TextBoxDialog(LanguageControl.Get(fName, "8"), m_daySpeed.ToString("F1"), 5, delegate (string text)
                {
                    if (text != null && float.TryParse(text, out float value) && value >= 0.1f && value <= 1.0f)
                    {
                        m_daySpeed = value;
                        if (m_descriptionLabel != null) m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.DaySpeed.Description");
                    }
                }));
            }

            if (m_recoverySpeedButton != null && m_recoverySpeedButton.IsClicked)
            {
                DialogsManager.ShowDialog(null, new TextBoxDialog(LanguageControl.Get(fName, "9"), m_recoverySpeed.ToString("F1"), 5, delegate (string text)
                {
                    if (text != null && float.TryParse(text, out float value) && value >= 0.1f)
                    {
                        m_recoverySpeed = value;
                        if (m_descriptionLabel != null) m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.RecoverySpeed.Description");
                    }
                }));
            }

            if (m_disableBlocksButton != null && m_disableBlocksButton.IsClicked)
            {
                DialogsManager.ShowDialog(null, new TextBoxDialog(LanguageControl.Get(fName, "10"), m_disableBlocks, 1000, delegate (string text)
                {
                    if (text != null)
                    {
                        m_disableBlocks = text;
                        if (m_descriptionLabel != null) m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.DisableBlocks.Description");
                    }
                }));
            }

            if (m_keywordBlockingButton != null && m_keywordBlockingButton.IsClicked)
            {
                DialogsManager.ShowDialog(null, new TextBoxDialog(LanguageControl.Get(fName, "12"), m_keywordBlocking, 1000, delegate (string text)
                {
                    if (text != null)
                    {
                        m_keywordBlocking = text;
                        if (m_descriptionLabel != null) m_descriptionLabel.Text = StringsManager.GetString("ServerConfig.KeywordBlocking.Description");
                    }
                }));
            }

            // Update button texts
            if (m_passwordButton != null) m_passwordButton.Text = string.IsNullOrEmpty(m_password) ? LanguageControl.Get("Usual", "none") : "***";
            if (m_maxPlayersButton != null) m_maxPlayersButton.Text = m_maxPlayers.ToString();
            if (m_needLoginButton != null) m_needLoginButton.Text = m_needLogin ? LanguageControl.Get("Usual", "yes") : LanguageControl.Get("Usual", "no");
            if (m_randomSpawnButton != null) m_randomSpawnButton.Text = m_randomSpawn ? LanguageControl.Get("Usual", "yes") : LanguageControl.Get("Usual", "no");
            if (m_daySpeedButton != null) m_daySpeedButton.Text = m_daySpeed.ToString("F1");
            if (m_recoverySpeedButton != null) m_recoverySpeedButton.Text = m_recoverySpeed.ToString("F1");
            if (m_disableBlocksButton != null) m_disableBlocksButton.Text = string.IsNullOrEmpty(m_disableBlocks) ? LanguageControl.Get("Usual", "none") : m_disableBlocks.Length > 20 ? m_disableBlocks.Substring(0, 20) + "..." : m_disableBlocks;
            if (m_keywordBlockingButton != null) m_keywordBlockingButton.Text = string.IsNullOrEmpty(m_keywordBlocking) ? LanguageControl.Get("Usual", "none") : m_keywordBlocking.Length > 20 ? m_keywordBlocking.Substring(0, 20) + "..." : m_keywordBlocking;

            // Handle back button
            if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
            {
                SaveUIIntoSettings();
                ScreensManager.SwitchScreen(ScreensManager.PreviousScreen, m_worldSettings);
            }
        }
    }
}
