using System;
using System.Net;
using System.Xml.Linq;

using Engine;
using Engine.Input;

namespace Game
{
	public class LJMainMenuScreen : Screen
	{
		private string m_versionString = string.Empty;
		private string m_serverInfo = string.Empty;

		private bool m_versionStringTrial;

		public LJMainMenuScreen()
		{
			//XElement node = ContentManager.Get<XElement>("Screens/MainMenuScreen");
			XElement node = ModUtils.LoadXmlFromAssembly(this, "LJMainMenuScreen.xml");
			WidgetsManager.LoadWidgetContents(this, this, node);
		}

		public override void Enter(object[] parameters)
		{
			Children.Find<MotdWidget>().Restart();
			if (SettingsManager.IsolatedStorageMigrationCounter < 3)
			{
				SettingsManager.IsolatedStorageMigrationCounter++;
				VersionConverter126To127.MigrateDataFromIsolatedStorageWithDialog();
			}
		}

		public override void Leave()
		{
			Keyboard.BackButtonQuitsApp = false;
		}

		public override void Update()
		{
			Keyboard.BackButtonQuitsApp = !MarketplaceManager.IsTrialMode;
			if (string.IsNullOrEmpty(m_versionString) || MarketplaceManager.IsTrialMode != m_versionStringTrial)
			{
				m_versionString = string.Format("Version {0}{1}", VersionsManager.Version, MarketplaceManager.IsTrialMode ? " (Demo)" : string.Empty);
				m_versionStringTrial = MarketplaceManager.IsTrialMode;
			}
			if (string.IsNullOrEmpty(m_serverInfo))
			{
				if (NetworkManager.Manager.IsRunning)
				{
					m_serverInfo = string.Format("Server started on " + NetworkManager.LocalAddress);
					if (NetworkManager.Manager.LocalPort != NetworkManager.DEFAULT_PORT)
					{
						m_serverInfo += ":" + NetworkManager.Manager.LocalPort;
					}
				}
				else
					m_serverInfo = "Server failed to start, check logs";
			}
			Children.Find("MultiPlay").IsVisible = NetworkManager.Manager.IsRunning;
			Children.Find("Buy").IsVisible = MarketplaceManager.IsTrialMode;
			Children.Find<LabelWidget>("Version").Text = m_versionString;
			Children.Find<LabelWidget>("ServerInfo").Text = m_serverInfo;
			RectangleWidget rectangleWidget = Children.Find<RectangleWidget>("Logo");
			float num = 1f + 0.02f * MathUtils.Sin(1.5f * (float)MathUtils.Remainder(Time.FrameStartTime, 10000.0));
			rectangleWidget.RenderTransform = Matrix.CreateTranslation((0f - rectangleWidget.ActualSize.X) / 2f, (0f - rectangleWidget.ActualSize.Y) / 2f, 0f) * Matrix.CreateScale(num, num, 1f) * Matrix.CreateTranslation(rectangleWidget.ActualSize.X / 2f, rectangleWidget.ActualSize.Y / 2f, 0f);
			if (Children.Find<ButtonWidget>("Play").IsClicked)
			{
				ScreensManager.SwitchScreen("Play");
			}
			//if (Children.Find<ButtonWidget>("Test").IsClicked)
			//{
			//	ContainerWidget gamesWidget = ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget");
			//	GameManager.LoadProject(LJGameManager.GetClientWorldInfo(), gamesWidget);
			//	LJGameManager.DisableUpdatables(GameManager.Project);
			//	ScreensManager.SwitchScreen("Game");
			//}
			if (Children.Find<ButtonWidget>("MultiPlay").IsClicked)
			{
				DialogsManager.ShowDialog(this, new TextBoxDialog("Enter Server IP", "", 60, (str) =>
				{
					if (!string.IsNullOrEmpty(str))
					{
						try
						{
							int port;
							int pos = str.IndexOf(':');
							if (pos == -1)
							{
								port = NetworkManager.DEFAULT_PORT;
							}
							else
							{
								port = int.Parse(str.Substring(pos + 1));
								str = str.Remove(pos);
							}
							var addr = LiteNetLib.NetUtils.ResolveAddress(str);
							ScreensManager.SwitchScreen("LJLoading", new IPEndPoint(addr, port));
						}
						catch (Exception e)
						{
							Log.Error(e);
							DialogsManager.ShowDialog(this, new MessageDialog(
								"Error",
								"Please enter with the format <ip address>[:<port>]",
								"OK", null, null));
						}
					}
				}));
			}
			if (Children.Find<ButtonWidget>("Help").IsClicked)
			{
				ScreensManager.SwitchScreen("Help");
			}
			if (Children.Find<ButtonWidget>("Content").IsClicked)
			{
				ScreensManager.SwitchScreen("Content");
			}
			if (Children.Find<ButtonWidget>("Settings").IsClicked)
			{
				ScreensManager.SwitchScreen("Settings");
			}
			if ((base.Input.Back && !Keyboard.BackButtonQuitsApp) || base.Input.IsKeyDownOnce(Key.Escape))
			{
				if (MarketplaceManager.IsTrialMode)
				{
					ScreensManager.SwitchScreen("Nag");
				}
				else
				{
					Window.Close();
				}
			}
		}
	}
}
