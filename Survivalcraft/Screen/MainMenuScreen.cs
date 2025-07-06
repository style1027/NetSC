using Engine;
using Engine.Input;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Xml.Linq;

namespace Game
{

    public class MainMenuScreen : Screen
    {
        public string m_versionString = string.Empty;

        public bool m_versionStringTrial;

        public ButtonWidget m_showBulletinButton;

        public StackPanelWidget m_bulletinStackPanel;

        public LabelWidget m_copyrightLabel;
        public BevelledButtonWidget m_languageSwitchButton;
        public BevelledButtonWidget m_helpButton;

        public MainMenuScreen()
        {
            XElement node = ContentManager.Get<XElement>("Screens/MainMenuScreen");
            LoadContents(this, node);
            m_showBulletinButton = Children.Find<ButtonWidget>("BulletinButton");
            m_bulletinStackPanel = Children.Find<StackPanelWidget>("BulletinStackPanel");
            m_copyrightLabel = Children.Find<LabelWidget>("CopyrightLabel");
            m_languageSwitchButton = Children.Find<BevelledButtonWidget>("LanguageButton");
            m_helpButton = Children.Find<BevelledButtonWidget>("LanguageButton");

            // 绑定语言切换按钮的点击事件
            m_languageSwitchButton.m_clickableWidget.ClickAction += OnLanguageButtonClick;

            // 初始化语言相关 UI 状态
            string languageType = (!ModsManager.Configs.ContainsKey("Language")) ? "zh-CN" : ModsManager.Configs["Language"];
            m_bulletinStackPanel.IsVisible = (languageType == "zh-CN");
            m_copyrightLabel.IsVisible = (languageType != "zh-CN");

            // 设置版本字符串
            m_versionString = $"Version 2.4  Net_{ProjectNet.Server_Version}";
        }

        public override void Enter(object[] parameters)
        {
            Children.Find<MotdWidget>().Restart();
            // 检查是否需要迁移数据
            if (SettingsManager.IsolatedStorageMigrationCounter < 3)
            {
                SettingsManager.IsolatedStorageMigrationCounter++;
                VersionConverter126To127.MigrateDataFromIsolatedStorageWithDialog();
            }

            // 如果当前已连接网络，则停止连接
            if (CommonLib.Net.CurrentStage == NetNode.Stage.Connected)
            {
                CommonLib.Net.Stop();
            }
#if !SERVER
            // 显示公告（如果允许）
            if (MotdManager.CanShowBulletin) MotdManager.ShowBulletin();
#endif
        }

        public override void Leave()
        {
            Keyboard.BackButtonQuitsApp = false;
        }
        public static void OnLanguageButtonClick()
        {
            // 显示语言选择对话框
            DialogsManager.ShowDialog(null, new ListSelectionDialog(null, LanguageControl.LanguageTypes, 70f, (object item) => (string)item, delegate (object item)
            {
                // 用户选择语言后调用 ChangeLanguage 方法
                SettingsUiScreen.ChangeLanguage((string)item);
            }));
        }
        public override void Update()
        {
            // 更新版本号显示
            Children.Find<LabelWidget>("Version").Text = m_versionString;

            // 动态调整 Logo 大小
            RectangleWidget rectangleWidget = Children.Find<RectangleWidget>("Logo");
            float scale = 1f + 0.02f * MathUtils.Sin(1.5f * (float)MathUtils.Remainder(Time.FrameStartTime, 10000.0));
            rectangleWidget.RenderTransform = Matrix.CreateTranslation((0f - rectangleWidget.ActualSize.X) / 2f, (0f - rectangleWidget.ActualSize.Y) / 2f, 0f) * Matrix.CreateScale(scale, scale, 1f) * Matrix.CreateTranslation(rectangleWidget.ActualSize.X / 2f, rectangleWidget.ActualSize.Y / 2f, 0f);

            // 处理按钮点击事件
            if (Children.Find<ButtonWidget>("Play").IsClicked)
            {
                ScreensManager.SwitchScreen("Play");
            }
            if (Children.Find<ButtonWidget>("Settings").IsClicked)
            {
                ScreensManager.SwitchScreen("Settings");
            }
            if (Children.Find<ButtonWidget>("LanguageButton").IsClicked)
            {
                Dictionary<string, string> languageMap = new Dictionary<string, string>
            {
                { "简体中文", "zh-CN" },
                { "English", "en-US" },
                { "Русский", "ru-RU" },
                { "Português" , "pt-PT"},
            };
                List<string> displayItems = languageMap.Keys.ToList();

                // 显示语言选择对话框
                DialogsManager.ShowDialog(null, new ListSelectionDialog(null, displayItems, 70f, (object item) => (string)item, delegate (object item)
                {
                    // 用户选择语言后调用 ChangeLanguage 方法
                    if (languageMap.TryGetValue((string)item, out string code))
                    {
                        SettingsUiScreen.ChangeLanguage(code);
                    }
                }));

            }
            if (Children.Find<ButtonWidget>("HelpButton").IsClicked)
            {
                ScreensManager.SwitchScreen("Help");
            }
            if (Children.Find<BevelledButtonWidget>("Manage").IsClicked)
            {
                // 创建管理选项列表
                List<string> list = new List<string>
                {
                    LanguageControl.Get("ContentScreen", 1), // Mod管理
                    LanguageControl.Get("ContentScreen", 2), // 资源管理
                    LanguageControl.Get("ContentScreen", 3), // 内容管理
                    LanguageControl.Get("ContentScreen", 4) // 账号管理
                };

                DialogsManager.ShowDialog(null, new ListSelectionDialog(null, list, 70f, (object item) => (string)item, delegate (object item)
                {
                    string selectionResult = (string)item;
                    if (selectionResult == LanguageControl.Get("ContentScreen", 1)) // Mod管理
                    {
                        ScreensManager.SwitchScreen("ModsManageContent");
                    }
                    else if (selectionResult == LanguageControl.Get("ContentScreen", 2)) // 资源管理
                    {
                        ScreensManager.SwitchScreen("ManageContent");
                    }
                    else if (selectionResult == LanguageControl.Get("ContentScreen", 3)) // 内容管理
                    {
                        ScreensManager.SwitchScreen("Content");
                    }
                    else if (selectionResult == LanguageControl.Get("MainMenuScreen", 13)) // 账号管理
                    {
                        ScreensManager.SwitchScreen("Account");
                    }
                }));
            }

            if (m_showBulletinButton.IsClicked)
            {
                if (MotdManager.m_bulletin != null && MotdManager.m_bulletin.Title.ToLower() != "null")
                {
                    MotdManager.ShowBulletin();
                }
                else
                {
                    DialogsManager.ShowDialog(null, new MessageDialog("公告获取失败", "当前暂无发布公告，\n或者没有联网获取公告信息", LanguageControl.Ok, null, null));
                }
            }
            if (Children.Find<ButtonWidget>("Online").IsClicked)
            {
                // 临时切换到最小化版本进行测试
                ScreensManager.SwitchScreen("NewNetPlay");
            }

            // 处理返回键或 ESC 键
            if ((Input.Back && !Keyboard.BackButtonQuitsApp) || Input.IsKeyDownOnce(Key.Escape))
            {
                Window.Close();
            }
        }
    }
}
