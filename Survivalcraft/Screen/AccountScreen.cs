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
        private BevelledButtonWidget m_profileButton;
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

            // 已登录用户按钮
            m_profileButton = Children.Find<BevelledButtonWidget>("Account.ProfileButton");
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

            // 已登录用户按钮
            if (m_profileButton.IsClicked)
            {
                OnProfileButtonClicked();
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
            // 使用新的认证管理器检查登录状态，与老系统完全分离
            m_isLoggedIn = NewAuthManager.IsLoggedIn && NewAuthManager.IsTokenValid();

            if (m_isLoggedIn)
            {
                m_currentUsername = NewAuthManager.CurrentUser;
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
                m_userInfoLabel.Text = "点击登录以享受完整功能，新用户将自动注册";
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



        private void OnProfileButtonClicked()
        {
            Log.Information("用户点击个人资料按钮");

            // 显示新认证系统的用户信息
            string userInfo = NewAuthManager.GetUserInfoSummary();
            DialogsManager.ShowDialog(this, new MessageDialog("个人资料", userInfo, "确定", null, null));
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
            // 使用新认证管理器清除登录信息
            NewAuthManager.ClearLoginInfo();

            // 更新界面状态
            m_isLoggedIn = false;
            m_currentUsername = "";
            UpdateUIState();

            Log.Information("用户已退出登录");
            DialogsManager.ShowDialog(this, new MessageDialog("提示", "已成功退出登录", "确定", null, null));
        }
    }
}
