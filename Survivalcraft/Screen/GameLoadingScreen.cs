using System;
using System.Xml.Linq;
using Game.NetWork;
namespace Game
{
	public class GameLoadingScreen : Screen
	{
		public WorldInfo m_worldInfo;

		public string m_worldSnapshotName;

		public StateMachine m_stateMachine = new StateMachine();
		public static string fName = "GameLoadingScreen";
		public SpawnDialog spawnDialog = new SpawnDialog();
		public GameLoadingScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/GameLoadingScreen");
			LoadContents(this, node);
			m_stateMachine.AddState("WaitingForFadeIn", null, delegate
			{
				if (!ScreensManager.IsAnimating)
				{
					if (string.IsNullOrEmpty(m_worldSnapshotName))
					{
						if (CommonLib.NetWorkClient._connected) {
							spawnDialog.LargeMessage = "ªÒ»°Project";
							spawnDialog.Progress = 0.2f;
							DialogsManager.ShowDialog(this, spawnDialog);
							Package package = new Package(CommonLib.PackageFlag.Hello);
							CommonLib.NetWorkClient.SendPackage(package);
						}
						m_stateMachine.TransitionTo("Loading");
					}
					else
					{
						m_stateMachine.TransitionTo("RestoringSnapshot");
					}
				}
			}, null);
			m_stateMachine.AddState("Loading", null, delegate
			{
				if (CommonLib.NetWorkClient._connected)
				{
				}
				else {
					ContainerWidget gamesWidget = ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget");
					GameManager.LoadProject(m_worldInfo, gamesWidget);
					ScreensManager.SwitchScreen("Game");
				}
			}, null);
			m_stateMachine.AddState("RestoringSnapshot", null, delegate
			{
				GameManager.DisposeProject();
				WorldsManager.RestoreWorldFromSnapshot(m_worldInfo.DirectoryName, m_worldSnapshotName);
				m_stateMachine.TransitionTo("Loading");
			}, null);
		}

		public override void Update()
		{
			if (CommonLib.NetWorkClient._connected) {
				while (CommonLib.NetWorkClient.NextPackage(out Package p)) {
					if (p.MatchFlag(CommonLib.PackageFlag.Hello))
					{
						spawnDialog.LargeMessage = "º”‘ÿProject";
						GameManager.LoadNetProject(p.Data, ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget"));
						ScreensManager.SwitchScreen("Game");
					}
				}

			}
			try
			{
				m_stateMachine.Update();
			}
			catch (Exception e)
			{
				ScreensManager.SwitchScreen(ScreensManager.PreviousScreen);
				DialogsManager.ShowDialog(null, new MessageDialog(LanguageControl.Get(fName, 1), ExceptionManager.MakeFullErrorMessage(e), LanguageControl.Get("Usual", "ok"), null, null));
			}
		}
        public override void Leave()
        {
			DialogsManager.HideDialog(spawnDialog);
            base.Leave();
        }

        public override void Enter(object[] parameters)
		{
			if (CommonLib.MType != 2)
			{
				m_worldInfo = (WorldInfo)parameters[0];
				m_worldSnapshotName = (string)parameters[1];
			}
			m_stateMachine.TransitionTo("WaitingForFadeIn");
			ProgressManager.UpdateProgress("Loading World", 0f);
		}
	}
}
