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
        private LabelWidget m_titleLabel;
        private LabelWidget m_tipLabel;
        private TextBoxWidget m_emailInput;
        private TextBoxWidget m_codeInput;
        private BevelledButtonWidget m_sendCodeButton;
        private BevelledButtonWidget m_verifyButton;
        private BevelledButtonWidget m_resendButton;
        private BevelledButtonWidget m_backButton;
        private BevelledButtonWidget m_cancelButton;
        private StackPanelWidget m_emailStep;
        private StackPanelWidget m_codeStep;
        private LabelWidget m_codeTipLabel;

        // 状态管理
        private bool m_isCodeSent = false;
        private double m_resendCooldown = 0;
        private const double RESEND_COOLDOWN_TIME = 60; // 60秒重发冷却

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
            m_titleLabel = Children.Find<LabelWidget>("Login.TitleLabel");
            m_tipLabel = Children.Find<LabelWidget>("Login.TipLabel");
            m_emailInput = Children.Find<TextBoxWidget>("Login.EmailInput");
            m_codeInput = Children.Find<TextBoxWidget>("Login.CodeInput");
            m_sendCodeButton = Children.Find<BevelledButtonWidget>("Login.SendCodeButton");
            m_verifyButton = Children.Find<BevelledButtonWidget>("Login.VerifyButton");
            m_resendButton = Children.Find<BevelledButtonWidget>("Login.ResendButton");
            m_backButton = Children.Find<BevelledButtonWidget>("Login.BackButton");
            m_cancelButton = Children.Find<BevelledButtonWidget>("Login.CancelButton");
            m_emailStep = Children.Find<StackPanelWidget>("Login.EmailStep");
            m_codeStep = Children.Find<StackPanelWidget>("Login.CodeStep");
            m_codeTipLabel = Children.Find<LabelWidget>("Login.CodeTipLabel");
        }

        public void OnSendCodeFail(Exception ex)
        {
            m_sendCodeButton.Text = "发送验证码";
            m_tipLabel.Text = "发送验证码失败: " + ex.Message;
            m_tipLabel.Color = new Color(255, 100, 100);

            Log.Error($"发送验证码失败: {ex.Message}");
        }

        public void OnSendCodeSuccess(byte[] result)
        {
            m_sendCodeButton.Text = "发送验证码";

            try
            {
                var streamReader = new StreamReader(new MemoryStream(result));
                var json = (JsonObject)SimpleJson.SimpleJson.DeserializeObject(streamReader.ReadToEnd());

                // 解析新的API响应格式: {"success": true, "message": "...", "data": {...}}
                bool success = json.ContainsKey("success") && (bool)json["success"];
                string message = json.ContainsKey("message") ? json["message"].ToString() : "未知错误";

                if (success)
                {
                    // 切换到验证码输入步骤
                    m_emailStep.IsVisible = false;
                    m_codeStep.IsVisible = true;
                    m_titleLabel.Text = "输入验证码";
                    m_tipLabel.Text = $"验证码已发送到 {m_emailInput.Text}";
                    m_tipLabel.Color = new Color(100, 255, 100);
                    m_isCodeSent = true;
                    m_resendCooldown = RESEND_COOLDOWN_TIME;

                    Log.Information($"验证码已发送到 {m_emailInput.Text}: {message}");
                }
                else
                {
                    m_tipLabel.Text = message;
                    m_tipLabel.Color = new Color(255, 100, 100);
                    Log.Warning($"发送验证码失败: {message}");
                }
            }
            catch (Exception ex)
            {
                OnSendCodeFail(ex);
            }
        }

        public void OnVerifyFail(Exception ex)
        {
            m_verifyButton.Text = "验证并登录";
            m_codeTipLabel.Text = "验证失败: " + ex.Message;
            m_codeTipLabel.Color = new Color(255, 100, 100);

            Log.Error($"验证失败: {ex.Message}");
        }

        public void OnVerifySuccess(byte[] result)
        {
            m_verifyButton.Text = "验证并登录";

            try
            {
                var streamReader = new StreamReader(new MemoryStream(result));
                var json = (JsonObject)SimpleJson.SimpleJson.DeserializeObject(streamReader.ReadToEnd());

                // 解析新的API响应格式: {"success": true, "message": "...", "data": {...}}
                bool success = json.ContainsKey("success") && (bool)json["success"];
                string message = json.ContainsKey("message") ? json["message"].ToString() : "未知错误";

                if (success && json.ContainsKey("data"))
                {
                    var data = (JsonObject)json["data"];

                    // 检查是否为新用户（如果API返回此信息）
                    bool isNewUser = data.ContainsKey("isNewUser") ? (bool)data["isNewUser"] : false;

                    // 保存登录信息
                    SettingsManager.CommunityAccessUser = m_emailInput.Text;

                    // 根据API返回的数据结构保存token
                    if (data.ContainsKey("accessToken"))
                    {
                        SettingsManager.CommunityAccessToken = data["accessToken"].ToString();
                    }
                    else if (data.ContainsKey("token"))
                    {
                        SettingsManager.CommunityAccessToken = data["token"].ToString();
                    }
                    else
                    {
                        // 如果没有返回token，生成一个临时的
                        SettingsManager.CommunityAccessToken = ModsManager.GetMd5($"{m_emailInput.Text}{m_codeInput.Text}");
                    }

                    SettingsManager.OnlineAccessToken = ModsManager.GetMd5($"{m_emailInput.Text}{m_codeInput.Text}");

                    // 设置昵称
                    if (data.ContainsKey("nickName"))
                    {
                        SettingsManager.CommunityNickName = data["nickName"].ToString();
                    }
                    else if (data.ContainsKey("nickname"))
                    {
                        SettingsManager.CommunityNickName = data["nickname"].ToString();
                    }
                    else
                    {
                        SettingsManager.CommunityNickName = m_emailInput.Text.Split('@')[0]; // 使用邮箱前缀作为昵称
                    }

                    // 构建用户信息
                    SettingsManager.ScpboxUserInfo = string.Empty;
                    SettingsManager.ScpboxUserInfo += "昵称：" + SettingsManager.CommunityNickName;
                    SettingsManager.ScpboxUserInfo += "\n账号：" + m_emailInput.Text;
                    SettingsManager.ScpboxUserInfo += "\n登录时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                    // 保存设置
                    SettingsManager.SaveSettings();

                    // 刷新屏幕
                    ScreensManager.FindScreen<AccountScreen>().Enter(null);

                    // 显示成功消息并关闭对话框
                    string welcomeMessage = isNewUser ?
                        $"欢迎加入，{SettingsManager.CommunityNickName}！您的账号已成功注册并登录。" :
                        $"欢迎回来，{SettingsManager.CommunityNickName}！";

                    string dialogTitle = isNewUser ? "注册成功" : "登录成功";

                    DialogsManager.ShowDialog(null, new MessageDialog(dialogTitle, welcomeMessage, "确定", null, delegate
                    {
                        DialogsManager.HideAllDialogs();
                    }));

                    Log.Information($"用户 {m_emailInput.Text} {(isNewUser ? "注册并" : "")}登录成功");
                }
                else
                {
                    m_codeTipLabel.Text = message;
                    m_codeTipLabel.Color = new Color(255, 100, 100);
                    Log.Warning($"验证失败: {message}");
                }
            }
            catch (Exception ex)
            {
                OnVerifyFail(ex);
            }
        }

        private bool ValidateEmail()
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

        private bool ValidateCode()
        {
            // 清除之前的提示
            m_codeTipLabel.Text = "";

            // 检查验证码
            if (string.IsNullOrWhiteSpace(m_codeInput.Text))
            {
                m_codeTipLabel.Text = "请输入验证码";
                m_codeTipLabel.Color = new Color(255, 100, 100);
                return false;
            }

            // 检查验证码长度
            if (m_codeInput.Text.Length != 6)
            {
                m_codeTipLabel.Text = "验证码应为6位数字";
                m_codeTipLabel.Color = new Color(255, 100, 100);
                return false;
            }

            return true;
        }
        public override void Update()
        {
            // 更新重发冷却时间
            if (m_resendCooldown > 0)
            {
                m_resendCooldown -= Time.FrameDuration;
                if (m_resendCooldown <= 0)
                {
                    m_resendButton.Text = "重新发送";
                }
                else
                {
                    m_resendButton.Text = $"重新发送({(int)Math.Ceiling(m_resendCooldown)})";
                }
            }

            // 发送验证码按钮
            if (m_sendCodeButton.IsClicked)
            {
                if (ValidateEmail())
                {
                    m_sendCodeButton.Text = "发送中...";
                    m_tipLabel.Text = "正在发送验证码，请稍候...";
                    m_tipLabel.Color = new Color(100, 200, 255);

                    // 构建JSON请求体
                    var jsonObject = new SimpleJson.JsonObject
                    {
                        { "recipient", m_emailInput.Text.Trim() },
                        { "type", "email" },
                        { "purpose", "register" }
                    };

                    // 设置请求头
                    var headers = new Dictionary<string, string>
                    {
                        { "Content-Type", "application/json" }
                    };

                    // 将JSON转换为Stream
                    var jsonString = SimpleJson.SimpleJson.SerializeObject(jsonObject);
                    var jsonStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(jsonString));

                    // 发送POST请求到新的API端点
                    WebManager.Post(CloudServerConfig.CloudApiBaseUrl + "/verification/send",
                                  null, headers, jsonStream, new CancellableProgress(),
                                  OnSendCodeSuccess, OnSendCodeFail);
                }
            }

            // 验证并登录按钮
            if (m_verifyButton.IsClicked)
            {
                if (ValidateCode())
                {
                    m_verifyButton.Text = "验证中...";
                    m_codeTipLabel.Text = "正在验证，请稍候...";
                    m_codeTipLabel.Color = new Color(100, 200, 255);

                    // 构建JSON请求体
                    var jsonObject = new SimpleJson.JsonObject
                    {
                        { "recipient", m_emailInput.Text.Trim() },
                        { "type", "email" },
                        { "purpose", "register" },
                        { "code", m_codeInput.Text.Trim() }
                    };

                    // 设置请求头
                    var headers = new Dictionary<string, string>
                    {
                        { "Content-Type", "application/json" }
                    };

                    // 将JSON转换为Stream
                    var jsonString = SimpleJson.SimpleJson.SerializeObject(jsonObject);
                    var jsonStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(jsonString));

                    // 发送POST请求到验证API端点
                    WebManager.Post(CloudServerConfig.CloudApiBaseUrl + "/verification/verify",
                                  null, headers, jsonStream, new CancellableProgress(),
                                  OnVerifySuccess, OnVerifyFail);
                }
            }

            // 重新发送按钮
            if (m_resendButton.IsClicked && m_resendCooldown <= 0)
            {
                m_resendButton.Text = "发送中...";
                m_codeTipLabel.Text = "正在重新发送验证码...";
                m_codeTipLabel.Color = new Color(100, 200, 255);

                // 构建JSON请求体
                var jsonObject = new SimpleJson.JsonObject
                {
                    { "recipient", m_emailInput.Text.Trim() },
                    { "type", "email" },
                    { "purpose", "register" }
                };

                // 设置请求头
                var headers = new Dictionary<string, string>
                {
                    { "Content-Type", "application/json" }
                };

                // 将JSON转换为Stream
                var jsonString = SimpleJson.SimpleJson.SerializeObject(jsonObject);
                var jsonStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(jsonString));

                // 发送POST请求到新的API端点
                WebManager.Post(CloudServerConfig.CloudApiBaseUrl + "/verification/send",
                              null, headers, jsonStream, new CancellableProgress(),
                              OnSendCodeSuccess, OnSendCodeFail);
            }

            // 返回按钮
            if (m_backButton.IsClicked)
            {
                m_emailStep.IsVisible = true;
                m_codeStep.IsVisible = false;
                m_titleLabel.Text = "邮箱验证登录";
                m_tipLabel.Text = "输入邮箱地址，我们将发送验证码到您的邮箱";
                m_tipLabel.Color = new Color(200, 200, 200);
                m_codeInput.Text = "";
                m_isCodeSent = false;
                m_resendCooldown = 0;
            }

            // 取消按钮
            if (m_cancelButton.IsClicked)
            {
                DialogsManager.HideAllDialogs();
            }
        }
    }
}
