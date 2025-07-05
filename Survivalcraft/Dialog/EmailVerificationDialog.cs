using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using Engine;
using SimpleJson;

namespace Game
{
    public class EmailVerificationDialog : Dialog
    {
        // UI组件
        private LabelWidget m_tipLabel;
        private TextBoxWidget m_emailInput;
        private TextBoxWidget m_codeInput;
        private BevelledButtonWidget m_sendCodeButton;
        private BevelledButtonWidget m_verifyButton;
        private BevelledButtonWidget m_backButton;

        // 验证码发送状态
        private bool m_isCodeSent = false;
        private double m_codeCountdown = 0;
        private const double CODE_COOLDOWN = 60; // 60秒冷却时间

        public EmailVerificationDialog()
        {
            // 加载XML布局
            XElement node = ContentManager.Get<XElement>("Dialogs/EmailVerificationDialog");
            LoadContents(this, node);

            // 获取UI组件引用
            InitializeUIComponents();
        }

        private void InitializeUIComponents()
        {
            m_tipLabel = Children.Find<LabelWidget>("EmailVerification.TipLabel");
            m_emailInput = Children.Find<TextBoxWidget>("EmailVerification.EmailInput");
            m_codeInput = Children.Find<TextBoxWidget>("EmailVerification.CodeInput");
            m_sendCodeButton = Children.Find<BevelledButtonWidget>("EmailVerification.SendCodeButton");
            m_verifyButton = Children.Find<BevelledButtonWidget>("EmailVerification.VerifyButton");
            m_backButton = Children.Find<BevelledButtonWidget>("EmailVerification.BackButton");
        }

        public void OnSendCodeSuccess(byte[] result)
        {
            try
            {
                var streamReader = new StreamReader(new MemoryStream(result));
                var json = (JsonObject)SimpleJson.SimpleJson.DeserializeObject(streamReader.ReadToEnd());
                int code = int.Parse(json["code"].ToString());
                string msg = json["msg"].ToString();

                if (code == 200)
                {
                    m_tipLabel.Text = "验证码已发送到您的邮箱，请查收";
                    m_tipLabel.Color = new Color(100, 255, 100);
                    m_isCodeSent = true;
                    m_codeCountdown = CODE_COOLDOWN;
                    Log.Information($"验证码发送成功: {m_emailInput.Text}");
                }
                else
                {
                    m_tipLabel.Text = msg;
                    m_tipLabel.Color = new Color(255, 100, 100);
                    Log.Warning($"验证码发送失败: {msg}");
                }
            }
            catch (Exception ex)
            {
                OnSendCodeFail(ex);
            }
        }

        public void OnSendCodeFail(Exception ex)
        {
            m_sendCodeButton.Text = "发送验证码";
            m_tipLabel.Text = "验证码发送失败: " + ex.Message;
            m_tipLabel.Color = new Color(255, 100, 100);
            Log.Error($"验证码发送失败: {ex.Message}");
        }

        public void OnVerifySuccess(byte[] result)
        {
            m_verifyButton.Text = "验证登录";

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
                    SettingsManager.OnlineAccessToken = ModsManager.GetMd5($"{m_emailInput.Text}{m_codeInput.Text}");
                    SettingsManager.CommunityNickName = data["nickName"].ToString();
                    SettingsManager.ScpboxUserInfo = string.Empty;
                    SettingsManager.ScpboxUserInfo += "昵称：" + data["nickName"].ToString();
                    SettingsManager.ScpboxUserInfo += "\n账号：" + data["user"].ToString();
                    SettingsManager.ScpboxUserInfo += "\n登录时间：" + data["loginTime"].ToString();

                    // 保存设置
                    SettingsManager.SaveSettings();

                    // 显示成功消息并关闭对话框
                    m_tipLabel.Text = "验证成功！";
                    m_tipLabel.Color = new Color(100, 255, 100);

                    DialogsManager.ShowDialog(null, new MessageDialog("验证成功", $"欢迎回来，{data["nickName"]}！", "确定", null, delegate
                    {
                        DialogsManager.HideAllDialogs();
                    }));

                    Log.Information($"用户 {m_emailInput.Text} 邮箱验证登录成功");
                }
                else
                {
                    m_tipLabel.Text = msg;
                    m_tipLabel.Color = new Color(255, 100, 100);
                    Log.Warning($"邮箱验证失败: {msg}");
                }
            }
            catch (Exception ex)
            {
                OnVerifyFail(ex);
            }
        }

        public void OnVerifyFail(Exception ex)
        {
            m_verifyButton.Text = "验证登录";
            m_tipLabel.Text = "验证失败: " + ex.Message;
            m_tipLabel.Color = new Color(255, 100, 100);
            Log.Error($"邮箱验证失败: {ex.Message}");
        }

        private bool ValidateEmailInput()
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

            return true;
        }

        private bool ValidateVerificationInput()
        {
            if (!ValidateEmailInput())
                return false;

            // 检查验证码
            if (string.IsNullOrWhiteSpace(m_codeInput.Text))
            {
                m_tipLabel.Text = "请输入验证码";
                m_tipLabel.Color = new Color(255, 100, 100);
                return false;
            }

            if (m_codeInput.Text.Length != 6)
            {
                m_tipLabel.Text = "验证码应为6位数字";
                m_tipLabel.Color = new Color(255, 100, 100);
                return false;
            }

            return true;
        }

        public override void Update()
        {
            // 更新验证码发送按钮状态
            if (m_codeCountdown > 0)
            {
                m_codeCountdown -= Time.FrameDuration;
                int remainingSeconds = (int)Math.Ceiling(m_codeCountdown);
                m_sendCodeButton.Text = $"重新发送({remainingSeconds})";
                m_sendCodeButton.IsEnabled = false;
            }
            else if (m_isCodeSent)
            {
                m_sendCodeButton.Text = "重新发送";
                m_sendCodeButton.IsEnabled = true;
            }

            // 发送验证码按钮点击
            if (m_sendCodeButton.IsClicked && m_sendCodeButton.IsEnabled)
            {
                if (ValidateEmailInput())
                {
                    m_sendCodeButton.Text = "发送中...";
                    m_tipLabel.Text = "正在发送验证码，请稍候...";
                    m_tipLabel.Color = new Color(100, 200, 255);

                    var parameters = new Dictionary<string, string>
                    {
                        { "email", m_emailInput.Text.Trim() }
                    };

                    WebManager.Post(SchubExternalContentProvider.m_redirectUri + "/com/api/send-verification-code",
                                  parameters, null, new MemoryStream(), new CancellableProgress(),
                                  OnSendCodeSuccess, OnSendCodeFail);
                }
            }

            // 验证登录按钮点击
            if (m_verifyButton.IsClicked)
            {
                if (ValidateVerificationInput())
                {
                    m_verifyButton.Text = "验证中...";
                    m_tipLabel.Text = "正在验证，请稍候...";
                    m_tipLabel.Color = new Color(100, 200, 255);

                    var parameters = new Dictionary<string, string>
                    {
                        { "email", m_emailInput.Text.Trim() },
                        { "code", m_codeInput.Text.Trim() }
                    };

                    WebManager.Post(SchubExternalContentProvider.m_redirectUri + "/com/api/verify-email-login",
                                  parameters, null, new MemoryStream(), new CancellableProgress(),
                                  OnVerifySuccess, OnVerifyFail);
                }
            }

            // 返回登录按钮点击
            if (m_backButton.IsClicked)
            {
                DialogsManager.HideAllDialogs();
                DialogsManager.ShowDialog(ParentWidget, new LoginDialog());
            }
        }
    }
}
