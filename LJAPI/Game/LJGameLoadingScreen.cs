using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Net;

using Engine;
using XmlUtilities;

namespace Game
{
	public class LJGameLoadingScreen : Screen
	{
		private string m_downloadedWorld;

		private IPEndPoint m_serverEndPoint;
		private StateMachine m_stateMachine = new StateMachine();

		public LJGameLoadingScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/GameLoadingScreen");
			WidgetsManager.LoadWidgetContents(this, this, node);
			m_stateMachine.AddState("WaitingForFadeIn", null, delegate
			{
				if (!ScreensManager.IsAnimating)
				{
					m_stateMachine.TransitionTo("Connecting");
				}
			}, null);
			m_stateMachine.AddState("Loading", null, delegate
			{
				ContainerWidget gamesWidget = ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget");
				var worldInfo = WorldsManager.GetWorldInfo(m_downloadedWorld);
				GameManager.LoadProject(worldInfo, gamesWidget);
				LJGameManager.DisableUpdatables(GameManager.Project);

				NetworkManager.ClientStage = NetworkManager.PeerStage.Ready;

				int mainPlayerCount = 0;
				var remotePlayers = GameManager.Project.FindSubsystem<SubsystemRemotePlayers>(true);
				foreach (var data in GameManager.Project.FindSubsystem<SubsystemPlayers>(true).PlayersData)
				{
					if (remotePlayers.IsMainPlayer(data))
					{
						mainPlayerCount++;
						data.InputDevice = WidgetInputDevice.All;
					}
					else
					{
						data.InputDevice = WidgetInputDevice.None;
					}
				}

				if (mainPlayerCount == 0)
				{
					ScreensManager.SwitchScreen("Player", PlayerScreen.Mode.Initial, GameManager.Project);
				}
				else
				{
					ScreensManager.SwitchScreen("Game");
				}
			}, null);
			m_stateMachine.AddState("Connecting", delegate
			{
				NetworkManager.Listener.NetworkErrorEvent += (ep, err) =>
				{
					NetworkManager.ClientStage = NetworkManager.PeerStage.Invalid;
					ScreensManager.SwitchScreen("MainMenu");
					Log.Error(err);
					DialogsManager.ShowDialog(null, new MessageDialog("Network Error", err.ToString(), "OK", null, null));
				};
				Log.Information("Connecting to server: " + m_serverEndPoint);
				NetworkManager.ClientStage = NetworkManager.PeerStage.DownloadingWorld;
				NetworkManager.SendConnectionRequest(m_serverEndPoint);
			}, null, null);
		}

		public override void Update()
		{
			try
			{
				m_stateMachine.Update();
			}
			catch (Exception e)
			{
				NetworkManager.Listener.PeerDisconnectedEvent -= PeerDisconnectedEvent;
				NetworkManager.Manager.DisconnectAll();
				ScreensManager.SwitchScreen(ScreensManager.PreviousScreen);
				Log.Error(e);
				DialogsManager.ShowDialog(null, new MessageDialog("Error loading client world", ExceptionManager.MakeFullErrorMessage(e), "OK", null, null));
			}
		}

		public override void Enter(object[] parameters)
		{
			m_serverEndPoint = parameters[0] as IPEndPoint;
			m_stateMachine.TransitionTo("WaitingForFadeIn");

			NetworkManager.PeerStateChanged += PeerStateChanged;
			NetworkManager.Listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
			NetworkManager.SubscribePacket<WorldFilePacket>(NetworkReceiveEvent);
		}

		public override void Leave()
		{
			NetworkManager.Listener.PeerDisconnectedEvent -= PeerDisconnectedEvent;
			NetworkManager.RemoveSubscribtion<WorldFilePacket>();
		}

		private void NetworkReceiveEvent(WorldFilePacket packet, LiteNetLib.NetPeer peer)
		{
			Log.Information("recived world file");
			using (Stream s = new MemoryStream(packet.WorldFile))
			{
				m_downloadedWorld = LJGameManager.ImportClientWorld(s);
			}
			m_stateMachine.TransitionTo("Loading");
		}

		private void PeerStateChanged(LiteNetLib.NetPeer peer)
		{
			if (peer.EndPoint == m_serverEndPoint)
			{
				if (peer.GetData().PeerStage != NetworkManager.PeerStage.Ready)
				{
					Log.Information("Server is not ready");
					LiteNetLib.Utils.NetDataWriter w = new LiteNetLib.Utils.NetDataWriter();
					w.Put("Server not ready");
					peer.Disconnect(w);
				}
				NetworkManager.PeerStateChanged -= PeerStateChanged;
			}
		}

		private void PeerDisconnectedEvent(LiteNetLib.NetPeer peer, LiteNetLib.DisconnectInfo info)
		{
			if (peer.EndPoint == m_serverEndPoint)
			{
				NetworkManager.ClientStage = NetworkManager.PeerStage.Invalid;
				ScreensManager.SwitchScreen("MainMenu");
				string reason;
				if (!info.AdditionalData.TryGetString(out reason))
				{
					reason = info.Reason.ToString();
				}
				Log.Error($"Disconnected: {reason}");
				DialogsManager.ShowDialog(null, new MessageDialog("Disconnected", reason, "OK", null, null));
			}
		}
	}
}
