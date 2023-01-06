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
				return Clipboard.GetDataObject().ToString();
			}
			set
			{
				try
				{
					Clipboard.SetDataObject(value);
				}
				catch(Exception e)
				{
					DialogsManager.Alert("¸´ÖÆÎÄ±¾Ê§°Ü£º" + e.Message);
				}
			}
		}
	}
}
