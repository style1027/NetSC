using System;
using System.Xml.Linq;
using Game.NetWork;
namespace Game
{
	public class GameLoadingScreen : Screen
	{
		public WorldInfo m_worldInfo;

		public string m_worldSnapshotName;
		public static bool WaitServer;
		public StateMachine m_stateMachine = new StateMachine();
		public static string fName = "GameLoadingScreen";
		public static SpawnDialog spawnDialog;
		public GameLoadingScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/GameLoadingScreen");
			LoadContents(this, node);
			spawnDialog = new SpawnDialog();
			m_stateMachine.AddState("WaitingForFadeIn", null, delegate
			{
				if (!ScreensManager.IsAnimating)
				{
					if (string.IsNullOrEmpty(m_worldSnapshotName))
					{
						if (CommonLib.NetWorkClient.WorkStatus==WorkStatus.On) {
							spawnDialog.LargeMessage = "获取Project";
							spawnDialog.Progress = 0.2f;
							DialogsManager.ShowDialog(this, spawnDialog);
							Package package = CommonLib.NetWorkClient.MakePackage(PackageFlag.Hello, CommonLib.SerializeHello());
							CommonLib.NetWorkClient.SendPackage(package);
							WaitServer = true;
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
				if (WaitServer)
				{
					//CommonLib.NetWorkClient.CheckConnection();
					if (CommonLib.NetWorkClient.WorkStatus==WorkStatusOff)
                    {
						throw new Exception("与服务器连接断开");
                    }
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
			if (Input.Back || Input.Cancel) ScreensManager.SwitchScreen(ScreensManager.PreviousScreen);
			try
			{
				GameManager.UpdateProject();
				m_stateMachine.Update();
			}
			catch (Exception e)
			{
				Engine.Log.Error(e);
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
			if (CommonLib.WorkType_ != WorkType.Client)
			{
				m_worldInfo = (WorldInfo)parameters[0];
				m_worldSnapshotName = (string)parameters[1];
			}
			m_stateMachine.TransitionTo("WaitingForFadeIn");
			ProgressManager.UpdateProgress("Loading World", 0f);
		}
	}
}
