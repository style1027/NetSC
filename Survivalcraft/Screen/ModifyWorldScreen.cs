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

    public ButtonWidget m_serverConfigButton;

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

    // Server configuration is now handled by ServerConfigScreen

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
        m_seedLabel = Children.Find<LabelWidget>("Seed");
        m_gameModeButton = Children.Find<ButtonWidget>("GameMode");
        m_worldOptionsButton = Children.Find<ButtonWidget>("WorldOptions");
        m_serverConfigButton = Children.Find<ButtonWidget>("ServerConfig");
        m_errorLabel = Children.Find<LabelWidget>("Error");
        m_descriptionLabel = Children.Find<LabelWidget>("Description");
        m_applyButton = Children.Find<ButtonWidget>("Apply");
        m_deleteButton = Children.Find<ButtonWidget>("Delete");
        m_uploadButton = Children.Find<ButtonWidget>("Upload");

        // Server configuration UI components removed - now handled by ServerConfigScreen
        m_nameTextBox.TextChanged += delegate
        {
            m_worldSettings.Name = m_nameTextBox.Text;
        };

    }

    public override void Enter(object[] parameters)
    {
        if (ScreensManager.PreviousScreen.GetType() != typeof(WorldOptionsScreen) &&
            ScreensManager.PreviousScreen.GetType().Name != "ServerConfigScreen")
        {
            m_directoryName = (string)parameters[0];
            m_worldSettings = (WorldSettings)parameters[1];
            m_originalWorldSettingsData.Clear();
            m_worldSettings.Save(m_originalWorldSettingsData, true);
            // 修改逻辑：根据 allowGameModeChangeInCruelMode 的值来决定是否允许更改游戏模式
            m_changingGameModeAllowed = allowGameModeChangeInCruelMode || m_worldSettings.GameMode != GameMode.Cruel;
        }
        else if (parameters.Length > 0 && parameters[0] is WorldSettings worldSettings)
        {
            m_worldSettings = worldSettings;
        }
    }

    public override void Update()
    {
        // Server configuration is now handled by ServerConfigScreen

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
        m_currentWorldSettingsData.Clear();
        m_worldSettings.Save(m_currentWorldSettingsData, liveModifiableParametersOnly: true);
        bool flag  = !CompareValueDictionaries(m_originalWorldSettingsData, m_currentWorldSettingsData);
        bool flag2 = WorldsManager.ValidateWorldName(m_worldSettings.Name);
        m_nameTextBox.Text = m_worldSettings.Name;
        m_seedLabel.Text = m_worldSettings.Seed;
        m_gameModeButton.Text =LanguageControl.Get("GameMode" , m_worldSettings.GameMode.ToString()) + "...";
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
        if (m_serverConfigButton.IsClicked)
        {
            ScreensManager.SwitchScreen("ServerConfig", m_worldSettings);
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
