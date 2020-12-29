using Engine;
using System;
using System.Xml.Linq;

namespace Game
{
	public class AlertDialog : Dialog
	{
		public Action<MessageDialogButton> dismiss_handler;
		public Action<MessageDialogButton> ok_handler;

		public LabelWidget m_largeLabelWidget;

		public LabelWidget m_smallLabelWidget;

		public ButtonWidget m_button1Widget;

		public ButtonWidget m_button2Widget;

		public bool AutoHide
		{
			get;
			set;
		}

		public AlertDialog(string largeMessage, string smallMessage, string button1Text, string button2Text, Action<MessageDialogButton> dismiss = null, Action<MessageDialogButton> ok = null)
		{
			this.dismiss_handler = dismiss;
			ok_handler = ok;
			if (string.IsNullOrEmpty(button2Text) && dismiss != null && ok == null)
			{
				ok_handler = dismiss;
			}
			XElement node = ContentManager.Get<XElement>("Dialogs/MessageDialog");
			LoadContents(this, node);
			Vector2 size = new Vector2(-1f);
			base.Size = new Vector2((size.X >= 0f) ? size.X : base.Size.X, (size.Y >= 0f) ? size.Y : base.Size.Y);
			m_largeLabelWidget = Children.Find<LabelWidget>("MessageDialog.LargeLabel");
			m_smallLabelWidget = Children.Find<LabelWidget>("MessageDialog.SmallLabel");
			m_button1Widget = Children.Find<ButtonWidget>("MessageDialog.Button1");
			m_button2Widget = Children.Find<ButtonWidget>("MessageDialog.Button2");
			m_largeLabelWidget.IsVisible = !string.IsNullOrEmpty(largeMessage);
			m_largeLabelWidget.Text = (largeMessage ?? string.Empty);
			m_smallLabelWidget.IsVisible = !string.IsNullOrEmpty(smallMessage);
			m_smallLabelWidget.Text = (smallMessage ?? string.Empty);
			m_button1Widget.IsVisible = !string.IsNullOrEmpty(button1Text);
			m_button1Widget.Text = (button1Text ?? string.Empty);
			m_button2Widget.IsVisible = !string.IsNullOrEmpty(button2Text);
			m_button2Widget.Text = (button2Text ?? string.Empty);
			if (!m_button1Widget.IsVisible && !m_button2Widget.IsVisible)
			{
				throw new InvalidOperationException("MessageDialog must have at least one button.");
			}
			AutoHide = true;
		}

		public override void Update()
		{
			if (base.Input.Cancel)
			{
				if (m_button2Widget.IsVisible)
				{
					Dismiss(MessageDialogButton.Button2);
				}
				else
				{
					Dismiss(MessageDialogButton.Button1);
				}
			}
			else if (Input.Ok || m_button1Widget.IsClicked)
			{
				Ok(MessageDialogButton.Button1);
			}
			else if (m_button2Widget.IsClicked)
			{
				Dismiss(MessageDialogButton.Button2);
			}
		}
		public void Ok(MessageDialogButton button)
		{
			ok_handler?.Invoke(button);
		}

		public void Dismiss(MessageDialogButton button)
		{
			if (AutoHide)
			{
				DialogsManager.HideDialog(this);
			}
			dismiss_handler?.Invoke(button);
		}
	}
}
