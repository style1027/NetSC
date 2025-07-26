using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Engine;
using SimpleJson;

namespace Game
{
    public class RegisterDialog : Dialog
    {
        // UI组件
        private LabelWidget m_tipLabel;
        private TextBoxWidget m_usernameInput;
        private TextBoxWidget m_nicknameInput;
        private TextBoxWidget m_passwordInput;
        private TextBoxWidget m_confirmPasswordInput;
        private BevelledButtonWidget m_registerButton;
        private BevelledButtonWidget m_loginButton;
        private BevelledButtonWidget m_cancelButton;

        public RegisterDialog()
        {
            // 加载XML布局
            XElement node = ContentManager.Get<XElement>("Dialogs/RegisterDialog");
            LoadContents(this, node);

            // 获取UI组件引用
            InitializeUIComponents();
        }

        private void InitializeUIComponents()
        {
            m_tipLabel = Children.Find<LabelWidget>("Register.TipLabel");
            m_usernameInput = Children.Find<TextBoxWidget>("Register.UsernameInput");
            m_nicknameInput = Children.Find<TextBoxWidget>("Register.NicknameInput");
            m_passwordInput = Children.Find<TextBoxWidget>("Register.PasswordInput");
            m_confirmPasswordInput = Children.Find<TextBoxWidget>("Register.ConfirmPasswordInput");
            m_registerButton = Children.Find<BevelledButtonWidget>("Register.RegisterButton");
            m_loginButton = Children.Find<BevelledButtonWidget>("Register.LoginButton");
            m_cancelButton = Children.Find<BevelledButtonWidget>("Register.CancelButton");
        }

        private bool ValidateInput()
        {
            // 清除之前的提示
            m_tipLabel.Text = "";
            
            // 检查用户名
            string username = m_usernameInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(username))
            {
                ShowError("请输入用户名");
                return false;
            }
            
            if (username.Length < 3 || username.Length > 30)
            {
                ShowError("用户名长度应为3-30个字符");
                return false;
            }
            
            if (!Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
            {
                ShowError("用户名只能包含字母、数字和下划线");
                return false;
            }
            
            // 检查昵称
            string nickname = m_nicknameInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(nickname))
            {
                ShowError("请输入昵称");
                return false;
            }
            
            if (nickname.Length < 2 || nickname.Length > 20)
            {
                ShowError("昵称长度应为2-20个字符");
                return false;
            }
            
            // 检查密码
            string password = m_passwordInput.Text;
            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("请输入密码");
                return false;
            }
            
            if (password.Length < 6)
            {
                ShowError("密码长度至少6个字符");
                return false;
            }
            
            // 检查确认密码
            string confirmPassword = m_confirmPasswordInput.Text;
            if (password != confirmPassword)
            {
                ShowError("两次输入的密码不一致");
                return false;
            }
            
            return true;
        }

        private void ShowError(string message)
        {
            m_tipLabel.Text = message;
            m_tipLabel.Color = new Color(255, 100, 100);
        }

        private void ShowSuccess(string message)
        {
            m_tipLabel.Text = message;
            m_tipLabel.Color = new Color(100, 255, 100);
        }

        private void ShowInfo(string message)
        {
            m_tipLabel.Text = message;
            m_tipLabel.Color = new Color(100, 200, 255);
        }

        public void OnRegisterFail(Exception ex)
        {
            m_registerButton.Text = "注册";
            ShowError("注册失败: " + ex.Message);
            Log.Error($"注册失败: {ex.Message}");
        }

        public void OnRegisterSuccess(byte[] result)
        {
            m_registerButton.Text = "注册";
            
            try
            {
                var streamReader = new StreamReader(new MemoryStream(result));
                var json = (JsonObject)SimpleJson.SimpleJson.DeserializeObject(streamReader.ReadToEnd());
                int code = int.Parse(json["code"].ToString());
                string msg = json["msg"].ToString();
                
                if (code == 200)
                {
                    ShowSuccess("注册成功！");
                    
                    DialogsManager.ShowDialog(null, new MessageDialog("注册成功", 
                        "账号注册成功！请使用新账号登录。", "确定", null, delegate
                    {
                        // 关闭注册对话框并显示登录对话框
                        DialogsManager.HideAllDialogs();
                        DialogsManager.ShowDialog(null, new LoginDialog());
                    }));
                    
                    Log.Information($"用户 {m_usernameInput.Text} 注册成功");
                }
                else
                {
                    ShowError(msg);
                    Log.Warning($"注册失败: {msg}");
                }
            }
            catch (Exception ex)
            {
                OnRegisterFail(ex);
            }
        }

        public override void Update()
        {
            if (m_registerButton.IsClicked)
            {
                if (ValidateInput())
                {
                    m_registerButton.Text = "注册中...";
                    ShowInfo("正在注册，请稍候...");
                    
                    var parameters = new Dictionary<string, string>
                    {
                        { "user", m_usernameInput.Text.Trim() },
                        { "nickname", m_nicknameInput.Text.Trim() },
                        { "pass", m_passwordInput.Text }
                    };
                    
                    // TODO: 这里需要实现实际的注册API调用
                    // 目前先显示一个提示消息
                    m_registerButton.Text = "注册";
                    DialogsManager.ShowDialog(null, new MessageDialog("提示", 
                        "注册功能正在开发中，请稍后再试。", "确定", null, null));
                    
                    /*
                    // 实际的注册API调用代码（待实现）
                    WebManager.Post(SchubExternalContentProvider.m_redirectUri + "/com/api/register", 
                                  parameters, null, new MemoryStream(), new CancellableProgress(), 
                                  OnRegisterSuccess, OnRegisterFail);
                    */
                }
            }
            
            if (m_loginButton.IsClicked)
            {
                // 关闭注册对话框并显示登录对话框
                DialogsManager.HideAllDialogs();
                DialogsManager.ShowDialog(ParentWidget, new LoginDialog());
            }
            
            if (m_cancelButton.IsClicked)
            {
                DialogsManager.HideAllDialogs();
            }
        }
    }
}
