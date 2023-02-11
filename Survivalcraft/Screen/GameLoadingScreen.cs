using System;
using System.Net;
using System.Threading.Tasks;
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
		public SpawnDialog spawnDialog = new SpawnDialog();
		private IPEndPoint m_serverEndPoint;
		private string m_projectXmlData;
		private byte[] m_blockTextureData;
		private bool IsServerReply;
		private bool existBlockTexture;
        private string m_password;
		private bool IsAdventureRestart;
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
						if (m_serverEndPoint != null)
						{
							SetSpwanDialogMessage("连接服务器...", 0.2f);
							CommonLib.BlockTexture = null;
							CommonLib.Net.ConnectServer(m_serverEndPoint, m_password);
							CommonLib.Net.OnRecieve += OnReceive;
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
			m_stateMachine.AddState("Loading", null,
            delegate
            {
                if (m_serverEndPoint != null)
                {
                    if (Time.PeriodicEvent(1.0, 0.0))
                    {
						int d = (int)Time.RealTime;
						d %= 4;
						string str = "等待Project和材质";
                        switch (d)
                        {
                            case 1:
								str += ".";
                                break;
                            case 2:
                                str += "..";
                                break;
                            case 3:
                                str += "...";
                                break;
                        }
                        SetSpwanDialogMessage(str, 0.4f);
                    }
                    if (IsServerReply)
                    {
                        m_stateMachine.TransitionTo("LoadServerReply");
                    }
                    if (!CommonLib.Net.IsConnected)
                    {
                        throw new Exception(CommonLib.Net.Error ?? "与服务器连接断开");
                    }
                }
                else
                {
                    ContainerWidget gamesWidget = ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget");
                    GameManager.LoadProject(m_worldInfo, gamesWidget);
                    if (IsAdventureRestart && CommonLib.WorkType == WorkType.Client)
                    {
                        CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentPlayerPackage(CommonLib.MainPlayer, NetWork.Packages.ComponentPlayerPackage.PlayerAction.IntoPlaying));
                    }
                    ScreensManager.SwitchScreen("Game");
                }
            }, delegate {
                IsServerReply = false;
            });
            m_stateMachine.AddState("LoadServerReply", delegate
			{
				SetSpwanDialogMessage("加载服务器Project", 0.6f);
			}, delegate
			{
				if (CommonLib.Net.CurrentStage == NetNode.Stage.Connected)
				{
					GameManager.LoadNetProject(m_projectXmlData, ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget"));
                    ScreensManager.SwitchScreen("Game");
                    m_projectXmlData = null;
					m_blockTextureData = null;
					IsServerReply = false;
					existBlockTexture = false;
                }
            }, null);


			m_stateMachine.AddState("RestoringSnapshot", null, delegate
			{
				GameManager.DisposeProject();
				WorldsManager.RestoreWorldFromSnapshot(m_worldInfo.DirectoryName, m_worldSnapshotName);
				m_stateMachine.TransitionTo("Loading");
			}, null);
		}
		public void OnReceive(Package p)
		{
			switch (p.Flag)
			{
				case PackageFlag.ClientJoin:
					existBlockTexture = p.Reader.GetBool();
					if (existBlockTexture)
					{
						m_blockTextureData = CommonLib.Decompress(p.Reader.GetBytesWithLength());
						using (System.IO.MemoryStream stream = new System.IO.MemoryStream(m_blockTextureData))
						{
							CommonLib.BlockTexture = Engine.Graphics.Texture2D.Load(stream);
						}
					}
					else m_blockTextureData = null;
                    m_projectXmlData = p.Reader.GetString();
					IsServerReply = true;
					break;
			}
		}
		public void SetSpwanDialogMessage(string msg,float Progress)
		{
			spawnDialog.LargeMessage = msg;
			spawnDialog.Progress = Progress;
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
				Log.Error(e);
				ScreensManager.SwitchScreen(ScreensManager.PreviousScreen);
				DialogsManager.ShowDialog(null, new MessageDialog(LanguageControl.Get(fName, 1), ExceptionManager.MakeFullErrorMessage(e), LanguageControl.Get("Usual", "ok"), null, null));
			}
		}
        public override void Leave()
        {
			DialogsManager.HideDialog(spawnDialog);
			CommonLib.Net.OnRecieve -= OnReceive;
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
