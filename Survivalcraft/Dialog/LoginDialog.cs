using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using Engine;
using SimpleJson;

namespace Game
{
    public class LoginDialog : Dialog
    {
        // UI组件
        private LabelWidget m_tipLabel;
        private TextBoxWidget m_emailInput;
        private TextBoxWidget m_passwordInput;
        private BevelledButtonWidget m_loginButton;
        private BevelledButtonWidget m_registerButton;
        private BevelledButtonWidget m_cancelButton;
        private BevelledButtonWidget m_forgotPasswordButton;

        public LoginDialog()
        {
            // 加载XML布局
            XElement node = ContentManager.Get<XElement>("Dialogs/LoginDialog");
            LoadContents(this, node);

            // 获取UI组件引用
            InitializeUIComponents();
        }
        private void InitializeUIComponents()
        {
            m_tipLabel = Children.Find<LabelWidget>("Login.TipLabel");
            m_emailInput = Children.Find<TextBoxWidget>("Login.EmailInput");
            m_passwordInput = Children.Find<TextBoxWidget>("Login.PasswordInput");
            m_loginButton = Children.Find<BevelledButtonWidget>("Login.LoginButton");
            m_registerButton = Children.Find<BevelledButtonWidget>("Login.RegisterButton");
            m_cancelButton = Children.Find<BevelledButtonWidget>("Login.CancelButton");
            m_forgotPasswordButton = Children.Find<BevelledButtonWidget>("Login.ForgotPasswordButton");
        }

        public void OnFail(Exception ex)
        {
            m_loginButton.Text = "登录";
            m_tipLabel.Text = "登录失败: " + ex.Message;
            m_tipLabel.Color = new Color(255, 100, 100);

            Log.Error($"登录失败: {ex.Message}");
        }
        public void OnSuccess(byte[] result)
        {
            m_loginButton.Text = "登录";

            try
            {
                var streamReader = new StreamReader(new MemoryStream(result));
                var json = (JsonObject)SimpleJson.SimpleJson.DeserializeObject(streamReader.ReadToEnd());
                int code = int.Parse(json["code"].ToString());
                string msg = json["msg"].ToString();

                if (code == 200)
                {
                    var data = (JsonObject)json["data"];

                    // 保存登录信息
                    SettingsManager.CommunityAccessUser = m_emailInput.Text;
                    SettingsManager.CommunityAccessToken = data["accessToken"].ToString();
                    SettingsManager.OnlineAccessToken = ModsManager.GetMd5($"{m_emailInput.Text}{m_passwordInput.Text}");
                    SettingsManager.CommunityNickName = data["nickName"].ToString();
                    SettingsManager.ScpboxUserInfo = string.Empty;
                    SettingsManager.ScpboxUserInfo += "昵称：" + data["nickName"].ToString();
                    SettingsManager.ScpboxUserInfo += "\n账号：" + data["user"].ToString();
                    SettingsManager.ScpboxUserInfo += "\n登录时间：" + data["loginTime"].ToString();

                    // 保存设置
                    SettingsManager.SaveSettings();

                    // 显示成功消息并关闭对话框
                    m_tipLabel.Text = "登录成功！";
                    m_tipLabel.Color = new Color(100, 255, 100);

                    DialogsManager.ShowDialog(null, new MessageDialog("登录成功", $"欢迎回来，{data["nickName"]}！", "确定", null, delegate
                    {
                        DialogsManager.HideAllDialogs();
                    }));

                    Log.Information($"用户 {m_emailInput.Text} 登录成功");
                }
                else
                {
                    m_tipLabel.Text = msg;
                    m_tipLabel.Color = new Color(255, 100, 100);
                    Log.Warning($"登录失败: {msg}");
                }
            }
            catch (Exception ex)
            {
                OnFail(ex);
            }
        }

        private bool ValidateInput()
        {
            // 清除之前的提示
            m_tipLabel.Text = "";

            // 检查邮箱
            if (string.IsNullOrWhiteSpace(m_emailInput.Text))
            {
                m_tipLabel.Text = "请输入邮箱地址";
                m_tipLabel.Color = new Color(255, 100, 100);
                return false;
            }

            // 简单的邮箱格式验证
            if (!m_emailInput.Text.Contains("@") || !m_emailInput.Text.Contains("."))
            {
                m_tipLabel.Text = "请输入有效的邮箱地址";
                m_tipLabel.Color = new Color(255, 100, 100);
                return false;
            }

            // 检查密码
            if (string.IsNullOrWhiteSpace(m_passwordInput.Text))
            {
                m_tipLabel.Text = "请输入密码";
                m_tipLabel.Color = new Color(255, 100, 100);
                return false;
            }

            return true;
        }
        public override void Update()
        {
            if (m_loginButton.IsClicked)
            {
                if (ValidateInput())
                {
                    m_loginButton.Text = "登录中...";
                    m_tipLabel.Text = "正在登录，请稍候...";
                    m_tipLabel.Color = new Color(100, 200, 255);

                    var parameters = new Dictionary<string, string>
                    {
                        { "email", m_emailInput.Text.Trim() },
                        { "password", m_passwordInput.Text }
                    };

                    WebManager.Post(SchubExternalContentProvider.m_redirectUri + "/com/api/login",
                                  parameters, null, new MemoryStream(), new CancellableProgress(),
                                  OnSuccess, OnFail);
                }
            }

            if (m_registerButton.IsClicked)
            {
                // 显示注册对话框
                DialogsManager.ShowDialog(ParentWidget, new RegisterDialog());
            }

            if (m_cancelButton.IsClicked)
            {
                DialogsManager.HideAllDialogs();
            }

            if (m_forgotPasswordButton.IsClicked)
            {
                // 显示邮箱验证对话框
                DialogsManager.ShowDialog(ParentWidget, new EmailVerificationDialog());
            }
        }
    }
}
