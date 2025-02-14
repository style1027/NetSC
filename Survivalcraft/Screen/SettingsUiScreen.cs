using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace Game
{
    public class SettingsUiScreen : Screen
    {
        public ContainerWidget m_windowModeContainer;
        public ButtonWidget m_windowModeButton;
        public ButtonWidget m_languageButton;
        public ButtonWidget m_displayLogButton;
        public SliderWidget m_uiScaleSlider;
        public ButtonWidget m_upsideDownButton;
        public ButtonWidget m_hideMoveLookPadsButton;
        public ButtonWidget m_showGuiInScreenshotsButton;
        public ButtonWidget m_showLogoInScreenshotsButton;
        public ButtonWidget m_screenshotSizeButton;
        public ButtonWidget m_communityContentModeButton;

        public static string fName = "SettingsUiScreen";

        public SettingsUiScreen()
        {
            XElement node = ContentManager.Get<XElement>("Screens/SettingsUiScreen");
            LoadContents(this, node);
            m_windowModeContainer = Children.Find<ContainerWidget>("WindowModeContainer");
            m_languageButton = Children.Find<BevelledButtonWidget>("LanguageButton");
            m_displayLogButton = Children.Find<ButtonWidget>("DisplayLogButton");
            m_windowModeButton = Children.Find<ButtonWidget>("WindowModeButton");
            m_uiScaleSlider = Children.Find<SliderWidget>("UIScaleSlider");
            m_upsideDownButton = Children.Find<ButtonWidget>("UpsideDownButton");
            m_hideMoveLookPadsButton = Children.Find<ButtonWidget>("HideMoveLookPads");
            m_showGuiInScreenshotsButton = Children.Find<ButtonWidget>("ShowGuiInScreenshotsButton");
            m_showLogoInScreenshotsButton = Children.Find<ButtonWidget>("ShowLogoInScreenshotsButton");
            m_screenshotSizeButton = Children.Find<ButtonWidget>("ScreenshotSizeButton");
            m_communityContentModeButton = Children.Find<ButtonWidget>("CommunityContentModeButton");
        }

        public override void Enter(object[] parameters)
        {
            m_windowModeContainer.IsVisible = true;
        }

        public override void Update()
        {
            if (GameManager.Project != null)
            {
                GameManager.UpdateProject();
            }

            if (m_windowModeButton.IsClicked)
            {
                SettingsManager.WindowMode = (Engine.WindowMode)((int)(SettingsManager.WindowMode + 1) % EnumUtils.GetEnumValues(typeof(Engine.WindowMode)).Count);
            }

            if (m_uiScaleSlider.SlidingCompleted)
            {
                SettingsManager.UIScale = m_uiScaleSlider.Value;
            }

            if (m_languageButton.IsClicked)
            {
                OnLanguageButtonClick(); // 调用新的语言选择功能
            }

            if (m_displayLogButton.IsClicked)
            {
                SettingsManager.DisplayLog = !SettingsManager.DisplayLog;
            }

            if (!m_uiScaleSlider.IsSliding)
            {
                m_uiScaleSlider.Value = SettingsManager.UIScale;
            }

            m_uiScaleSlider.Text = $"{m_uiScaleSlider.Value * 100f:0}%";

            if (m_upsideDownButton.IsClicked)
            {
                SettingsManager.UpsideDownLayout = !SettingsManager.UpsideDownLayout;
            }

            if (m_hideMoveLookPadsButton.IsClicked)
            {
                SettingsManager.HideMoveLookPads = !SettingsManager.HideMoveLookPads;
            }

            if (m_showGuiInScreenshotsButton.IsClicked)
            {
                SettingsManager.ShowGuiInScreenshots = !SettingsManager.ShowGuiInScreenshots;
            }

            if (m_showLogoInScreenshotsButton.IsClicked)
            {
                SettingsManager.ShowLogoInScreenshots = !SettingsManager.ShowLogoInScreenshots;
            }

            if (m_screenshotSizeButton.IsClicked)
            {
                SettingsManager.ScreenshotSize = (ScreenshotSize)((int)(SettingsManager.ScreenshotSize + 1) % EnumUtils.GetEnumValues(typeof(ScreenshotSize)).Count);
            }

            if (m_communityContentModeButton.IsClicked)
            {
                SettingsManager.CommunityContentMode = (CommunityContentMode)((int)(SettingsManager.CommunityContentMode + 1) % EnumUtils.GetEnumValues(typeof(CommunityContentMode)).Count);
            }

            // 更新按钮文本
            m_windowModeButton.Text = LanguageControl.Get("WindowMode", SettingsManager.WindowMode.ToString());
            m_languageButton.Text = LanguageControl.Get("Language", "Name");
            m_displayLogButton.Text = SettingsManager.DisplayLog ? LanguageControl.Yes : LanguageControl.No;
            m_upsideDownButton.Text = SettingsManager.UpsideDownLayout ? LanguageControl.Yes : LanguageControl.No;
            m_hideMoveLookPadsButton.Text = SettingsManager.HideMoveLookPads ? LanguageControl.Yes : LanguageControl.No;
            m_showGuiInScreenshotsButton.Text = SettingsManager.ShowGuiInScreenshots ? LanguageControl.Yes : LanguageControl.No;
            m_showLogoInScreenshotsButton.Text = SettingsManager.ShowLogoInScreenshots ? LanguageControl.Yes : LanguageControl.No;
            m_screenshotSizeButton.Text = LanguageControl.Get("ScreenshotSize", SettingsManager.ScreenshotSize.ToString());
            m_communityContentModeButton.Text = LanguageControl.Get("CommunityContentMode", SettingsManager.CommunityContentMode.ToString());

            if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
            {
                ScreensManager.SwitchScreen(ScreensManager.PreviousScreen);
            }
        }

        public static void OnLanguageButtonClick()
        {
            DialogsManager.ShowDialog(null, new ListSelectionDialog(null, LanguageControl.LanguageTypes, 70f, (object item) => (string)item, delegate (object item)
            {
                ChangeLanguage((string)item);
            }));
        }

        public static void ChangeLanguage(string languageType)
        {
            // 确保语言类型有效
            if (string.IsNullOrEmpty(languageType))
            {
                Console.WriteLine("无效的语言类型: " + languageType);
                return;
            }

            // 初始化语言
            LanguageControl.Initialize(languageType);

            // 加载所有插件的语言
            foreach (var mod in ModsManager.ModList)
            {
                mod.LoadLauguage();
            }

            // 重新实例化屏幕对象
            Dictionary<string, object> objs = new Dictionary<string, object>();
            foreach (var screen in ScreensManager.m_screens)
            {
                Type type = screen.Value.GetType();
                try
                {
                    object obj = Activator.CreateInstance(type);
                    objs.Add(screen.Key, obj);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"无法实例化屏幕对象,语言文件错误 {type.FullName}: {ex.Message}");
                }
            }

            // 将重新实例化的屏幕对象赋值回 ScreensManager.m_screens
            foreach (var obj in objs)
            {
                ScreensManager.m_screens[obj.Key] = obj.Value as Screen;
            }

            // 初始化配方管理器
            CraftingRecipesManager.Initialize();

            // 切换到主菜单
            ScreensManager.SwitchScreen("MainMenu");
        }
    }
}