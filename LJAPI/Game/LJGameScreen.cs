using Engine;
using Engine.Graphics;
using System.Xml.Linq;

namespace Game
{
	public class LJGameScreen : GameScreen
	{
		private double m_lastAutosaveTime;

		private bool m_waitingForPlayer;

		public LJGameScreen()
		{
			//XElement node = ContentManager.Get<XElement>("Screens/GameScreen");
			//XElement node = ModUtils.LoadXmlFromAssembly(this, "LJGameScreen.xml");
			//WidgetsManager.LoadWidgetContents(this, this, node);

			Children.Clear();

			var gamesWidget = new LJGamesWidget();
			gamesWidget.Name = "GamesWidget";
			Children.Add(gamesWidget);

			IsDrawRequired = true;
			Window.Deactivated += delegate
			{
				GameManager.SaveProject(waitForCompletion: true, showErrorDialog: true);
			};
		}

		public override void Enter(object[] parameters)
		{
			if (GameManager.Project != null)
			{
				GameManager.Project.FindSubsystem<SubsystemAudio>(throwOnError: true).Unmute();
			}
			MusicManager.CurrentMix = MusicManager.Mix.None;

			if (ScreensManager.PreviousScreen is PlayerScreen)
			{
				m_waitingForPlayer = true;
			}
			else
			{
				m_waitingForPlayer = false;
				NetworkManager.ClientStage = NetworkManager.PeerStage.Ready;
			}
		}

		public override void Leave()
		{
			NetworkManager.Manager.DisconnectAll();
			NetworkManager.ClientStage = NetworkManager.PeerStage.NotReady;

			if (GameManager.Project != null)
			{
				GameManager.Project.FindSubsystem<SubsystemAudio>(throwOnError: true).Mute();
				GameManager.SaveProject(waitForCompletion: true, showErrorDialog: true);
			}
			ShowHideCursors(show: true);
			MusicManager.CurrentMix = MusicManager.Mix.Menu;
		}

		public override void Update()
		{
			if (GameManager.Project != null)
			{
				double realTime = Time.RealTime;
				if (realTime - m_lastAutosaveTime > 120.0)
				{
					m_lastAutosaveTime = realTime;
					GameManager.SaveProject(waitForCompletion: false, showErrorDialog: true);
				}
				//if (MarketplaceManager.IsTrialMode && GameManager.Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true).TotalElapsedGameTime > 1140.0)
				//{
				//	GameManager.SaveProject(waitForCompletion: true, showErrorDialog: false);
				//	GameManager.DisposeProject();
				//	ScreensManager.SwitchScreen("TrialEnded");
				//}
				GameManager.UpdateProject();

				if (m_waitingForPlayer)
				{
					var players = GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData;
					bool isAllReady = true;
					foreach (var p in players)
					{
						isAllReady &= p.IsReadyForPlaying;
					}
					if (isAllReady || players.Count == 0)
					{
						m_waitingForPlayer = false;
						NetworkManager.ClientStage = NetworkManager.PeerStage.Ready;
					}
				}
			}
			ShowHideCursors(GameManager.Project == null || DialogsManager.HasDialogs(this) || DialogsManager.HasDialogs(base.RootWidget) || ScreensManager.CurrentScreen != this);
		}

		public override void Draw()
		{
			if (!ScreensManager.IsAnimating && SettingsManager.ResolutionMode == ResolutionMode.High)
			{
				Display.Clear(Color.Black, 1f, 0);
			}
		}

		private void ShowHideCursors(bool show)
		{
			Input.IsMouseCursorVisible = show;
			Input.IsPadCursorVisible = show;
		}
	}
}
