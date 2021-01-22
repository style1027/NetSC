using System;
using System.Xml.Linq;
using Game.NetWork;
namespace Game
{
	public class GameLoadingScreen : Screen
	{
		public WorldInfo m_worldInfo;

		public string m_worldSnapshotName;
		public bool WaitServer;
		public StateMachine m_stateMachine = new StateMachine();
		public static string fName = "GameLoadingScreen";
		public byte[] ProjectXmlData = null;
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
							spawnDialog.LargeMessage = "获取Project";
							spawnDialog.Progress = 0.2f;
							DialogsManager.ShowDialog(this, spawnDialog);
							Package package = new Package(CommonLib.PackageFlag.Hello);
							package.Data = CommonLib.SerializeHello();
							CommonLib.NetWorkClient.SendPackage(package);
							WaitServer = true;
							Engine.Log.Debug("sending hello packege, waiting for reply");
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
					CommonLib.NetWorkClient.CheckConnection();
					if (!CommonLib.NetWorkClient._connected)
                    {
						throw new Exception("与服务器连接断开");
                    }
				}
				else {
					Engine.Log.Debug("recived reply, loading project");
					ContainerWidget gamesWidget = ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget");
					GameManager.LoadProject(m_worldInfo, gamesWidget);
					ScreensManager.SwitchScreen("Game");
					Engine.Log.Debug("project loaded");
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
						spawnDialog.LargeMessage = "加载Project";
						string msg = CommonLib.DeSerializeString(p.Data);
						if (msg != "")
						{
							DialogsManager.ShowDialog(null, new MessageDialog("连接失败", msg, "确定", null, (a) => { CommonLib.NetWorkClient.DisconnectServer(); DialogsManager.HideAllDialogs(); ScreensManager.SwitchScreen("NetPlay"); }));
						}
						else
						{
							spawnDialog.LargeMessage = "获取服务器材质";
							spawnDialog.Progress = 0.4f;
							ProjectXmlData = CommonLib.Decompress(p.Data);
							Package package = new Package(CommonLib.PackageFlag.GetBlockTexture);
							CommonLib.NetWorkClient.SendPackage(package);
						}
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.GetBlockTexture)) {
						CommonLib.DeSerializeTexture2D(p.Data);
						GameManager.LoadNetProject(ProjectXmlData, ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget"));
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
