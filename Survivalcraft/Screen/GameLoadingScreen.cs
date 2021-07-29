using System;
using System.Net;
using System.Xml.Linq;
using Engine;
using Game.NetWork;
namespace Game
{
	public class GameLoadingScreen : Screen
	{
		public WorldInfo m_worldInfo;

		public string m_worldSnapshotName;
		public StateMachine m_stateMachine = new StateMachine();
		public static string fName = "GameLoadingScreen";
		public static SpawnDialog spawnDialog;

		private IPEndPoint m_serverEndPoint;
		private byte[] m_projectXmlData;
		private bool m_recievedTexture;
		private string m_password;
		private bool IsAdventureRestart;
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
						if (m_serverEndPoint != null)
						{
							spawnDialog.LargeMessage = "连接服务器";
							spawnDialog.Progress = 0.2f;
							CommonLib.BlockTexture = null;
                            CommonLib.Net.OnRecieve += OnRecieve;
							CommonLib.Net.ConnectServer(m_serverEndPoint, m_password);
							DialogsManager.ShowDialog(this, spawnDialog);
						}
						m_stateMachine.TransitionTo("Loading");
					}
					else
					{
						m_stateMachine.TransitionTo("RestoringSnapshot");
					}
				}
			}, null);
			m_stateMachine.AddState("Loading", delegate
			{
				spawnDialog.LargeMessage = "下载Project和材质";
				spawnDialog.Progress = 0.4f;
			},
			delegate
			{
				if (m_serverEndPoint != null)
				{
					//CommonLib.NetWorkClient.CheckConnection();
					if (!CommonLib.Net.IsConnected)
                    {
						throw new Exception(CommonLib.Net.Error ?? "与服务器连接断开");
					}
					if (m_recievedTexture && m_projectXmlData != null)
                    {
						m_stateMachine.TransitionTo("WaitMType2");
					}
				}
				else
				{
					ContainerWidget gamesWidget = ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget");
					GameManager.LoadProject(m_worldInfo, gamesWidget);
					if (IsAdventureRestart && CommonLib.WorkType == WorkType.Client)
					{
						CommonLib.Net.SendPackage(PackageFlag.AdventureRestart, null);
					}
					ScreensManager.SwitchScreen("Game");
				}
			}, null);
			m_stateMachine.AddState("WaitMType2", delegate
			{
				spawnDialog.LargeMessage = "等待服务器回应";
				spawnDialog.Progress = 0.6f;
			}, delegate
			{
				if (CommonLib.GetCurrentWorkType() == WorkType.Client)
				{
					GameManager.LoadNetProject(CommonLib.Decompress(m_projectXmlData), ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget"));
					m_projectXmlData = null;
					GC.Collect();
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

        private void OnRecieve(Package p)
        {
			switch (p.Flag)
            {
				case PackageFlag.NetProject:
					m_projectXmlData = p.Reader.GetRemainingBytes();
					break;
				case PackageFlag.BlockTexture:
					var bs = p.Reader.GetRemainingBytes();
					if (bs.Length > 0)
                    {
						CommonLib.BlockTexture = Engine.Graphics.Texture2D.Load(new System.IO.MemoryStream(bs));
                    }
					m_recievedTexture = true;
					break;

			}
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
			CommonLib.Net.OnRecieve -= OnRecieve;
            base.Leave();
        }

        public override void Enter(object[] parameters)
		{
			if (parameters.Length < 3)
			{
				m_worldInfo = (WorldInfo)parameters[0];
				m_worldSnapshotName = (string)parameters[1];
				m_serverEndPoint = null;
				IsAdventureRestart = m_worldSnapshotName == "AdventureRestart";
			}
			else
			{
				m_worldSnapshotName = null;
				m_serverEndPoint = (IPEndPoint)parameters[2];
				if (parameters.Length == 4) m_password = (string)parameters[3];
			}
			CommonLib.WorkType = m_serverEndPoint != null ? WorkType.Client : CommonLib.GetCurrentWorkType();
			m_stateMachine.TransitionTo("WaitingForFadeIn");
			ProgressManager.UpdateProgress("Loading World", 0f);
		}
	}
}
