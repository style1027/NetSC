using System;
using System.Windows.Forms;

namespace Game
{
    public static class ClipboardManager
    {
        public static string ClipboardString
        {
            get
            {
                return Clipboard.GetText();
            }
            set
            {
                try
                {
                    Clipboard.SetText(value);
                }
                catch (Exception e)
                {
                    DialogsManager.Alert("¸´ÖÆÎÄ±¾Ê§°Ü£º" + e.Message);
                }
            }
        }
    }
}
