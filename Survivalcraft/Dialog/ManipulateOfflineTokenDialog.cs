using System;
using System.Xml.Linq;

namespace Game
{
	public class ManipulateOfflineTokenDialog : Dialog
	{
		public TextBoxWidget m_tokenTextBoxWidget;

		public ButtonWidget m_createButtonWidget;

		public ButtonWidget m_copyButtonWidget;

		public ButtonWidget m_pasteButtonWidget;

		public ButtonWidget m_saveButtonWidget;

		public ButtonWidget m_cancelButtonWidget;

		public ManipulateOfflineTokenDialog()
		{
			XElement node = ContentManager.Get<XElement>("Dialogs/ManipulateOfflineTokenDialog");
			LoadContents(this, node);
			m_tokenTextBoxWidget = Children.Find<TextBoxWidget>("ManipulateOfflineTokenDialog.Token");
			m_createButtonWidget = Children.Find<ButtonWidget>("ManipulateOfflineTokenDialog.Create");
			m_copyButtonWidget = Children.Find<ButtonWidget>("ManipulateOfflineTokenDialog.Copy");
			m_pasteButtonWidget = Children.Find<ButtonWidget>("ManipulateOfflineTokenDialog.Paste");
			m_saveButtonWidget = Children.Find<ButtonWidget>("ManipulateOfflineTokenDialog.Save");
			m_cancelButtonWidget = Children.Find<ButtonWidget>("ManipulateOfflineTokenDialog.Cancel");
			m_tokenTextBoxWidget.Text = SettingsManager.OnlineAccessToken;
		}

        public override void Update()
        {
            if (Input.Cancel || m_cancelButtonWidget.IsClicked)
            {
                // 阻止取消操作
                return;
            }
            string text = m_tokenTextBoxWidget.Text;
            string clipboardString = ClipboardManager.ClipboardString;
            ButtonWidget copyButtonWidget = m_copyButtonWidget;
            bool isEnabled = (m_saveButtonWidget.IsEnabled = IsOfflineToken(text));
            copyButtonWidget.IsEnabled = isEnabled;
            m_pasteButtonWidget.IsEnabled = IsOfflineToken(clipboardString);
            if (m_createButtonWidget.IsClicked)
            {
                m_tokenTextBoxWidget.Text = Guid.NewGuid().ToString();
            }
            if (m_copyButtonWidget.IsClicked)
            {
                ClipboardManager.ClipboardString = text;
            }
            if (m_pasteButtonWidget.IsClicked)
            {
                m_tokenTextBoxWidget.Text = clipboardString;
            }
            if (m_saveButtonWidget.IsClicked)
            {
                try
                {
                    // 调用 SetOnlineAccessToken 方法设置新的 OnlineAccessToken
                    SettingsManager.SetOnlineAccessToken(text);
                    DialogsManager.HideDialog(this);
                }
                catch (InvalidOperationException ex)
                {
                    DialogsManager.Alert("Error", ex.Message); // 显示错误提示
                }
            }
            if (base.Input.Cancel || m_cancelButtonWidget.IsClicked)
            {
                DialogsManager.HideDialog(this);
            }
        }

        private bool IsOfflineToken(string text)
        {
            if (string.IsNullOrEmpty(text)) // 先检查是否为空或 null
            {
                return false;
            }

            if (text.Length != 36 || text[8] != '-' || text[13] != '-' || text[18] != '-' || text[23] != '-')
            {
                return false;
            }

            int num = 0;
            foreach (char c in text)
            {
                if ("0123456789ABCDEFabcdef".Contains(c.ToString())) // 使用 c.ToString() 直接处理字符
                {
                    num++;
                }
            }

            return num == 32; // 确保字符是有效的十六进制字符
        }
    }
}
