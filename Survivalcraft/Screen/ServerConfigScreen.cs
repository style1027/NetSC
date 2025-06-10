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
        public CheckboxWidget m_runServerCheckbox;
        public CheckboxWidget m_needLoginCheckbox;
        public CheckboxWidget m_randomSpawnPositionCheckbox;
        
        public TextBoxWidget m_passwordTextBox;
        public TextBoxWidget m_maxPlayersTextBox;
        public TextBoxWidget m_daySpeedTextBox;
        public TextBoxWidget m_recoverySpeedTextBox;
        public TextBoxWidget m_disableBlocksTextBox;
        public TextBoxWidget m_keywordBlockingTextBox;
        
        public ButtonWidget m_okButton;
        public ButtonWidget m_cancelButton;
        public ButtonWidget m_resetButton;
        
        public LabelWidget m_errorLabel;
        
        // Panel widgets for organization
        public UniformSpacingPanelWidget m_basicConfigPanel;
        public UniformSpacingPanelWidget m_advancedConfigPanel;
        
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
            m_runServerCheckbox = Children.Find<CheckboxWidget>("RunServer");
            m_needLoginCheckbox = Children.Find<CheckboxWidget>("NeedLogin");
            m_randomSpawnPositionCheckbox = Children.Find<CheckboxWidget>("RandomSpawnPosition");

            m_passwordTextBox = Children.Find<TextBoxWidget>("Password");
            m_maxPlayersTextBox = Children.Find<TextBoxWidget>("MaxPlayers");
            m_daySpeedTextBox = Children.Find<TextBoxWidget>("DaySpeed");
            m_recoverySpeedTextBox = Children.Find<TextBoxWidget>("RecoverySpeed");
            m_disableBlocksTextBox = Children.Find<TextBoxWidget>("DisableBlocks");
            m_keywordBlockingTextBox = Children.Find<TextBoxWidget>("KeywordBlocking");

            m_okButton = Children.Find<ButtonWidget>("OK");
            m_cancelButton = Children.Find<ButtonWidget>("Cancel");
            m_resetButton = Children.Find<ButtonWidget>("Reset");

            m_errorLabel = Children.Find<LabelWidget>("Error");

            m_basicConfigPanel = Children.Find<UniformSpacingPanelWidget>("BasicConfig");
            m_advancedConfigPanel = Children.Find<UniformSpacingPanelWidget>("AdvancedConfig");

            // Set default values
            if (m_daySpeedTextBox != null) m_daySpeedTextBox.Text = "1.0";
            if (m_recoverySpeedTextBox != null) m_recoverySpeedTextBox.Text = "1.0";
            if (m_maxPlayersTextBox != null) m_maxPlayersTextBox.Text = "20";

            // Set text length limits
            if (m_disableBlocksTextBox != null) m_disableBlocksTextBox.MaximumLength = int.MaxValue;
            if (m_keywordBlockingTextBox != null) m_keywordBlockingTextBox.MaximumLength = int.MaxValue;
            if (m_passwordTextBox != null) m_passwordTextBox.MaximumLength = 16;
            if (m_maxPlayersTextBox != null) m_maxPlayersTextBox.MaximumLength = 3;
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
        }
        
        private void LoadSettingsIntoUI()
        {
            if (m_runServerCheckbox != null) m_runServerCheckbox.IsChecked = m_worldSettings.RunServer;
            if (m_needLoginCheckbox != null) m_needLoginCheckbox.IsChecked = m_worldSettings.IsNeedCommunityLogin;
            if (m_randomSpawnPositionCheckbox != null) m_randomSpawnPositionCheckbox.IsChecked = m_worldSettings.RandomSpawnPosition;

            if (m_passwordTextBox != null) m_passwordTextBox.Text = m_worldSettings.Password ?? "";
            if (m_maxPlayersTextBox != null) m_maxPlayersTextBox.Text = m_worldSettings.MaxOnlinePlayerCount.ToString();
            if (m_daySpeedTextBox != null) m_daySpeedTextBox.Text = m_worldSettings.DaySpeed.ToString("F1");
            if (m_recoverySpeedTextBox != null) m_recoverySpeedTextBox.Text = m_worldSettings.RecoverFator.ToString("F1");
            if (m_disableBlocksTextBox != null) m_disableBlocksTextBox.Text = m_worldSettings.DisableBlocks ?? "";
            if (m_keywordBlockingTextBox != null) m_keywordBlockingTextBox.Text = m_worldSettings.KeywordBlocking ?? "";
        }
        
        private void SaveUIIntoSettings()
        {
            if (m_runServerCheckbox != null) m_worldSettings.RunServer = m_runServerCheckbox.IsChecked;
            if (m_needLoginCheckbox != null) m_worldSettings.IsNeedCommunityLogin = m_needLoginCheckbox.IsChecked;
            if (m_randomSpawnPositionCheckbox != null) m_worldSettings.RandomSpawnPosition = m_randomSpawnPositionCheckbox.IsChecked;

            if (m_passwordTextBox != null) m_worldSettings.Password = m_passwordTextBox.Text;
            if (m_disableBlocksTextBox != null) m_worldSettings.DisableBlocks = m_disableBlocksTextBox.Text;
            if (m_keywordBlockingTextBox != null) m_worldSettings.KeywordBlocking = m_keywordBlockingTextBox.Text;

            // Parse numeric values with validation
            if (m_maxPlayersTextBox != null && int.TryParse(m_maxPlayersTextBox.Text, out int maxPlayers))
            {
                m_worldSettings.MaxOnlinePlayerCount = (ushort)Engine.MathUtils.Max(maxPlayers, 1);
            }

            if (m_daySpeedTextBox != null && float.TryParse(m_daySpeedTextBox.Text, out float daySpeed))
            {
                m_worldSettings.DaySpeed = Engine.MathUtils.Clamp(daySpeed, 0.1f, 1.0f);
            }

            if (m_recoverySpeedTextBox != null && float.TryParse(m_recoverySpeedTextBox.Text, out float recoverySpeed))
            {
                m_worldSettings.RecoverFator = Engine.MathUtils.Max(recoverySpeed, 0.1f);
            }
        }
        
        private void ResetToDefaults()
        {
            m_worldSettings.RunServer = false;
            m_worldSettings.IsNeedCommunityLogin = true;
            m_worldSettings.RandomSpawnPosition = false;
            m_worldSettings.Password = "";
            m_worldSettings.MaxOnlinePlayerCount = 20;
            m_worldSettings.DaySpeed = 1.0f;
            m_worldSettings.RecoverFator = 1.0f;
            m_worldSettings.DisableBlocks = "";
            m_worldSettings.KeywordBlocking = "";
            
            LoadSettingsIntoUI();
        }
        
        private bool ValidateSettings()
        {
            // Validate max players
            if (m_maxPlayersTextBox != null && (!int.TryParse(m_maxPlayersTextBox.Text, out int maxPlayers) || maxPlayers < 1 || maxPlayers > 999))
            {
                if (m_errorLabel != null)
                {
                    m_errorLabel.Text = "最大玩家数必须在1-999之间";
                    m_errorLabel.IsVisible = true;
                }
                return false;
            }

            // Validate day speed
            if (m_daySpeedTextBox != null && (!float.TryParse(m_daySpeedTextBox.Text, out float daySpeed) || daySpeed <= 0 || daySpeed > 1.0f))
            {
                if (m_errorLabel != null)
                {
                    m_errorLabel.Text = "昼夜时间系数必须在0.1-1.0之间";
                    m_errorLabel.IsVisible = true;
                }
                return false;
            }

            // Validate recovery speed
            if (m_recoverySpeedTextBox != null && (!float.TryParse(m_recoverySpeedTextBox.Text, out float recoverySpeed) || recoverySpeed <= 0))
            {
                if (m_errorLabel != null)
                {
                    m_errorLabel.Text = "睡觉恢复系数必须大于0.1";
                    m_errorLabel.IsVisible = true;
                }
                return false;
            }

            if (m_errorLabel != null) m_errorLabel.IsVisible = false;
            return true;
        }
        
        public override void Update()
        {
            // Update panel visibility based on RunServer checkbox
            if (m_runServerCheckbox != null)
            {
                bool isServerEnabled = m_runServerCheckbox.IsChecked;
                if (m_basicConfigPanel != null) m_basicConfigPanel.IsVisible = isServerEnabled;
                if (m_advancedConfigPanel != null) m_advancedConfigPanel.IsVisible = isServerEnabled;
            }

            // Handle button clicks
            if (m_okButton != null && m_okButton.IsClicked)
            {
                if (ValidateSettings())
                {
                    SaveUIIntoSettings();
                    ScreensManager.SwitchScreen(ScreensManager.PreviousScreen, m_worldSettings);
                }
            }

            if (m_cancelButton != null && m_cancelButton.IsClicked)
            {
                // Restore original settings
                var tempData = new ValuesDictionary();
                m_originalWorldSettings.Save(tempData, false);
                m_worldSettings.Load(tempData);

                ScreensManager.SwitchScreen(ScreensManager.PreviousScreen, m_worldSettings);
            }

            if (m_resetButton != null && m_resetButton.IsClicked)
            {
                ResetToDefaults();
            }

            // Handle back button
            if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
            {

                // Same as cancel
                var tempData = new ValuesDictionary();
                m_originalWorldSettings.Save(tempData, false);
                m_worldSettings.Load(tempData);

                ScreensManager.SwitchScreen(ScreensManager.PreviousScreen, m_worldSettings);
            }
        }
    }
}
