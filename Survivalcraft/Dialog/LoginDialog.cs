using System;
using System.Collections.Generic;
using System.IO;
using Engine;
using SimpleJson;

namespace Game
{
    public class LoginDialog : Dialog
    {
        public StackPanelWidget MainView = new StackPanelWidget() { Direction = LayoutDirection.Vertical, HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Near, Margin = new Vector2(10f, 10f) };
        public BevelledButtonWidget LoginBtn, RegBtn, CancelBtn;
        public TextBoxWidget AccountInput, PasswordInput;
        public LabelWidget Tip = new LabelWidget() { HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Near, Size = new Vector2(-1, 48) };
        public LoginDialog()
        {
            Size = new Vector2(600f, 320f);
            HorizontalAlignment = WidgetAlignment.Center;
            VerticalAlignment = WidgetAlignment.Center;
            var rectangleWidget = new RectangleWidget() { FillColor = new Color(0, 0, 0, 255), OutlineColor = new Color(128, 128, 128, 128), OutlineThickness = 2 };
            Children.Add(rectangleWidget);
            Children.Add(MainView);
            MainView.Children.Add(Tip);
            MainView.Children.Add(makeTextBox("账号:"));
            MainView.Children.Add(makeTextBox("密码:"));
            MainView.Children.Add(makeButton());
        }
        public void OnFail(Exception ex)
        {
            LoginBtn.Text = "登录";
            DialogsManager.ShowDialog(null, new MessageDialog(LanguageControl.Error, "登录失败:" + ex.Message, LanguageControl.Ok, null, delegate
            {
                DialogsManager.HideAllDialogs();
            }));
        }
        public void OnSuccess(byte[] result)
        {
            LoginBtn.Text = "登录";
            var streamReader = new StreamReader(new MemoryStream(result));
            var json = (JsonObject)SimpleJson.SimpleJson.DeserializeObject(streamReader.ReadToEnd());
            int code = int.Parse(json["code"].ToString());
            string msg = json["msg"].ToString();
            if (code == 200)
            {
                var data = (JsonObject)json["data"];
                SettingsManager.CommunityAccessUser = AccountInput.Text;
                SettingsManager.CommunityAccessToken = data["accessToken"].ToString();
                SettingsManager.OnlineAccessToken = ModsManager.GetMd5($"{AccountInput.Text}{PasswordInput.Text}");
                SettingsManager.CommunityNickName = data["nickName"].ToString();
                SettingsManager.ScpboxUserInfo = string.Empty;
                SettingsManager.ScpboxUserInfo += "昵称：" + data["nickName"].ToString();
                SettingsManager.ScpboxUserInfo += "\n账号：" + data["user"].ToString();
                SettingsManager.ScpboxUserInfo += "\n登录时间：" + data["loginTime"].ToString();
                DialogsManager.ShowDialog(null, new MessageDialog(LanguageControl.Ok, "登录成功:" + data["nickName"].ToString(), LanguageControl.Ok, null, delegate
                {
                    DialogsManager.HideAllDialogs();
                }));
            }
            else
            {
                Tip.Text = msg;
                DialogsManager.ShowDialog(null, new MessageDialog(LanguageControl.Ok, "登录失败:" + msg, LanguageControl.Ok, null, delegate
                {
                    DialogsManager.HideAllDialogs();
                }));
            }
        }

        public Widget makeTextBox(string title)
        {
            var canvasWidget = new CanvasWidget() { Margin = new Vector2(10f) };
            var rectangleWidget = new RectangleWidget() { FillColor = Color.Black, OutlineColor = Color.White };
            var stack = new StackPanelWidget() { Direction = LayoutDirection.Horizontal, VerticalAlignment = WidgetAlignment.Center };
            var label = new LabelWidget() { HorizontalAlignment = WidgetAlignment.Near, VerticalAlignment = WidgetAlignment.Center, Text = title, Size = new Vector2(80f, -1f) };
            var textBox = new TextBoxWidget() { HorizontalAlignment = WidgetAlignment.Near, VerticalAlignment = WidgetAlignment.Center, Color = new Color(255, 255, 255), Margin = new Vector2(4f, 0f), Size = new Vector2(float.PositiveInfinity, 80) };
            if (title == "账号:")
            {
                AccountInput = textBox;
            }
            if (title == "密码:")
            {
                PasswordInput = textBox;
            }
            stack.Children.Add(label);
            stack.Children.Add(canvasWidget);
            canvasWidget.Children.Add(rectangleWidget);
            canvasWidget.Children.Add(textBox);
            return stack;
        }

        public Widget makeButton()
        {
            var stack = new StackPanelWidget() { Direction = LayoutDirection.Horizontal, Margin = new Vector2(0, 10), HorizontalAlignment = WidgetAlignment.Center };
            LoginBtn = new BevelledButtonWidget() { Size = new Vector2(160, 60), Margin = new Vector2(4f, 0), Text = "登陆" };
            RegBtn = new BevelledButtonWidget() { Size = new Vector2(160, 60), Margin = new Vector2(4f, 0), Text = "注册" };
            CancelBtn = new BevelledButtonWidget() { Size = new Vector2(160, 60), Margin = new Vector2(4f, 0), Text = "取消" };
            stack.Children.Add(LoginBtn);
            stack.Children.Add(RegBtn);
            stack.Children.Add(CancelBtn);
            return stack;
        }
        public override void Update()
        {
            if (LoginBtn.IsClicked)
            {
                LoginBtn.Text = "登录中...";
                var par = new Dictionary<string, string>
                {
                    { "user", AccountInput.Text },
                    { "pass", PasswordInput.Text }
                };
                WebManager.Post(SchubExternalContentProvider.m_redirectUri + "/com/api/login", par, null, new MemoryStream(), new CancellableProgress(), OnSuccess, OnFail);
            }
            if (RegBtn.IsClicked)
            {
                WebBrowserManager.LaunchBrowser(SchubExternalContentProvider.m_redirectUri + "/com/reg");
            }
            if (CancelBtn.IsClicked)
            {
                DialogsManager.HideAllDialogs();
            }

        }
    }
}