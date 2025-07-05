using System;
using System.Xml.Linq;
using Engine;

namespace Game
{
    public class AccountScreen : Screen
    {
        // UI组件
        private LabelWidget m_statusLabel;
        private LabelWidget m_userInfoLabel;
        private StackPanelWidget m_guestModeButtons;
        private StackPanelWidget m_loggedInButtons;
        private BevelledButtonWidget m_loginButton;
        private BevelledButtonWidget m_registerButton;
        private BevelledButtonWidget m_profileButton;
        private BevelledButtonWidget m_changePasswordButton;
        private BevelledButtonWidget m_accountSettingsButton;
        private BevelledButtonWidget m_logoutButton;

        // 账号状态
        private bool m_isLoggedIn = false;
        private string m_currentUsername = "";

        public AccountScreen()
        {
            // 加载UI布局
            XElement node = ContentManager.Get<XElement>("Screens/AccountScreen");
            LoadContents(this, node);

            // 获取UI组件引用
            InitializeUIComponents();

            // 初始化界面状态
            UpdateUIState();
        }

        private void InitializeUIComponents()
        {
            // 状态显示组件
            m_statusLabel = Children.Find<LabelWidget>("Account.StatusLabel");
            m_userInfoLabel = Children.Find<LabelWidget>("Account.UserInfoLabel");

            // 按钮组
            m_guestModeButtons = Children.Find<StackPanelWidget>("Account.GuestModeButtons");
            m_loggedInButtons = Children.Find<StackPanelWidget>("Account.LoggedInButtons");

            // 游客模式按钮
            m_loginButton = Children.Find<BevelledButtonWidget>("Account.LoginButton");
            m_registerButton = Children.Find<BevelledButtonWidget>("Account.RegisterButton");

            // 已登录用户按钮
            m_profileButton = Children.Find<BevelledButtonWidget>("Account.ProfileButton");
            m_changePasswordButton = Children.Find<BevelledButtonWidget>("Account.ChangePasswordButton");
            m_accountSettingsButton = Children.Find<BevelledButtonWidget>("Account.AccountSettingsButton");
            m_logoutButton = Children.Find<BevelledButtonWidget>("Account.LogoutButton");
        }

        public override void Enter(object[] parameters)
        {
            // 检查当前登录状态
            CheckLoginStatus();
            UpdateUIState();
        }

        public override void Update()
        {
            base.Update();

            // 处理按钮点击事件
            HandleButtonClicks();

            // 处理返回按钮
            if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
            {
                ScreensManager.SwitchScreen("MainMenu");
            }
        }

        private void HandleButtonClicks()
        {
            // 游客模式按钮
            if (m_loginButton.IsClicked)
            {
                OnLoginButtonClicked();
            }

            if (m_registerButton.IsClicked)
            {
                OnRegisterButtonClicked();
            }

            // 已登录用户按钮
            if (m_profileButton.IsClicked)
            {
                OnProfileButtonClicked();
            }

            if (m_changePasswordButton.IsClicked)
            {
                OnChangePasswordButtonClicked();
            }

            if (m_accountSettingsButton.IsClicked)
            {
                OnAccountSettingsButtonClicked();
            }

            if (m_logoutButton.IsClicked)
            {
                OnLogoutButtonClicked();
            }
        }

        private void CheckLoginStatus()
        {
            // 检查是否已登录
            // 这里先使用简单的检查逻辑，后续会完善
            m_isLoggedIn = !string.IsNullOrEmpty(SettingsManager.CommunityAccessUser) && 
                          !string.IsNullOrEmpty(SettingsManager.CommunityAccessToken);
            
            if (m_isLoggedIn)
            {
                m_currentUsername = SettingsManager.CommunityAccessUser;
            }
        }

        private void UpdateUIState()
        {
            if (m_isLoggedIn)
            {
                // 已登录状态
                m_statusLabel.Text = $"当前状态：已登录 ({m_currentUsername})";
                m_userInfoLabel.Text = "欢迎回来！您可以管理您的账号设置";
                m_guestModeButtons.IsVisible = false;
                m_loggedInButtons.IsVisible = true;
            }
            else
            {
                // 游客模式状态
                m_statusLabel.Text = "当前状态：游客模式";
                m_userInfoLabel.Text = "点击登录或注册账号以享受完整功能";
                m_guestModeButtons.IsVisible = true;
                m_loggedInButtons.IsVisible = false;
            }
        }

        private void OnLoginButtonClicked()
        {
            Log.Information("用户点击登录按钮");
            
            // 显示登录对话框
            var loginDialog = new LoginDialog();
            DialogsManager.ShowDialog(this, loginDialog);
        }

        private void OnRegisterButtonClicked()
        {
            Log.Information("用户点击注册按钮");
            
            // TODO: 显示注册对话框
            DialogsManager.ShowDialog(this, new MessageDialog("提示", "注册功能正在开发中...", "确定", null, null));
        }

        private void OnProfileButtonClicked()
        {
            Log.Information("用户点击个人资料按钮");
            
            // TODO: 显示个人资料界面
            DialogsManager.ShowDialog(this, new MessageDialog("个人资料", $"用户名：{m_currentUsername}\n昵称：{SettingsManager.CommunityNickName}", "确定", null, null));
        }

        private void OnChangePasswordButtonClicked()
        {
            Log.Information("用户点击修改密码按钮");
            
            // TODO: 显示修改密码对话框
            DialogsManager.ShowDialog(this, new MessageDialog("提示", "修改密码功能正在开发中...", "确定", null, null));
        }

        private void OnAccountSettingsButtonClicked()
        {
            Log.Information("用户点击账号设置按钮");
            
            // TODO: 显示账号设置界面
            DialogsManager.ShowDialog(this, new MessageDialog("提示", "账号设置功能正在开发中...", "确定", null, null));
        }

        private void OnLogoutButtonClicked()
        {
            Log.Information("用户点击退出登录按钮");
            
            // 显示确认对话框
            DialogsManager.ShowDialog(this, new MessageDialog("确认", "确定要退出登录吗？", "确定", "取消", (result) =>
            {
                if (result == MessageDialogButton.Button1)
                {
                    PerformLogout();
                }
            }));
        }

        private void PerformLogout()
        {
            // 清除登录信息
            SettingsManager.CommunityAccessUser = string.Empty;
            SettingsManager.CommunityAccessToken = string.Empty;
            SettingsManager.CommunityNickName = string.Empty;
            SettingsManager.ScpboxUserInfo = string.Empty;
            
            // 保存设置
            SettingsManager.SaveSettings();
            
            // 更新界面状态
            m_isLoggedIn = false;
            m_currentUsername = "";
            UpdateUIState();
            
            Log.Information("用户已退出登录");
            DialogsManager.ShowDialog(this, new MessageDialog("提示", "已成功退出登录", "确定", null, null));
        }
    }
}
