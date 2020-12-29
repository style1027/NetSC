using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

using LiteNetLib;
using LiteNetLib.Utils;

using Engine;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game
{
    public class SubsystemRemotePlayers : Subsystem
    {
        #region NetPackets
        private class AddPlayerPacket
        {
            public string PlayerData { get; set; }
        }

        private class RemovePlayerPacket
        {
            public int PlayerIndex { get; set; }
        }

        private class PlayerInputPacket
        {
            public int Index { get; set; }
            public RemotePlayerInput Input { get; set; }
        }
        #endregion

        private class RemotePlayerData
        {
            public bool IsAlive;
            public readonly Guid PlayerUserId;

            public RemotePlayerData(Guid userId)
            {
                PlayerUserId = userId;
            }
        }

        public bool HasAuthority { get; private set; }

        private SubsystemPlayers subsystemPlayers_;

        private readonly HashSet<int> pendingNewPlayers_ = new HashSet<int>();

        private readonly Dictionary<int, RemotePlayerData> playersData_ = new Dictionary<int, RemotePlayerData>();

        public IEnumerable<ComponentPlayer> AlivePlayers
        {
            get
            {
                foreach (var player in subsystemPlayers_.ComponentPlayers)
                {
                    if (playersData_[player.PlayerData.PlayerIndex].IsAlive)
                    {
                        yield return player;
                    }
                }
            }
        }

        public bool IsMainPlayer(Entity e)
        {
            var p = e.FindComponent<ComponentPlayer>();
            if (p != null)
            {
                return IsMainPlayer(p.PlayerData);
            }
            return false;
        }

        public bool IsMainPlayer(PlayerData player)
        {
            return playersData_[player.PlayerIndex].PlayerUserId == NetworkManager.ClientId;
        }

        public bool IsNewPlayer(int playerIndex)
        {
            return pendingNewPlayers_.Contains(playerIndex);
        }

        protected override void OnEntityAdded(Entity entity)
        {
            var p = entity.FindComponent<ComponentPlayer>();
            if (p != null)
            {
                int index = p.PlayerData.PlayerIndex;
                if (IsMainPlayer(p.PlayerData))
                {
                    RemotePlayerData remotePlayerData = playersData_[index];
                    if (pendingNewPlayers_.Remove(index))
                    {
                        var elem = new XElement("Player");
                        var dict = new ValuesDictionary();
                        var playerDataDict = new ValuesDictionary();
                        p.PlayerData.Save(playerDataDict);

                        dict.SetValue("PlayerData", playerDataDict);
                        dict.SetValue("PlayerIndex", p.PlayerData.PlayerIndex);
                        dict.SetValue("UserId", remotePlayerData.PlayerUserId);
                        dict.Save(elem);

                        Log.Information("Sending add player packet");
                        NetworkManager.SendPacketToAll(
                            new AddPlayerPacket
                            {
                                PlayerData = XmlUtilities.XmlUtils.SaveXmlToString(elem, true)
                            },
                            DeliveryMethod.ReliableOrdered,
                            NetworkManager.PeerStage.Ready);
                    }
                }
            }
        }

        protected override void Load(ValuesDictionary valuesDictionary)
        {
            HasAuthority = valuesDictionary.GetValue<bool>("HasAuthority");

            subsystemPlayers_ = Project.FindSubsystem<SubsystemPlayers>(true);

            subsystemPlayers_.PlayerAdded += (data) =>
            {
                if (data.ComponentPlayer == null && !playersData_.ContainsKey(data.PlayerIndex))
                {
                    pendingNewPlayers_.Add(data.PlayerIndex);
                    playersData_.Add(data.PlayerIndex, new RemotePlayerData(NetworkManager.ClientId));
                }
            };
            subsystemPlayers_.PlayerRemoved += (data) =>
            {
                playersData_.Remove(data.PlayerIndex);
            };

            NetworkManager.PeerStateChanged += OnPeerStateChanged;

            NetworkManager.RegisterStructPacket<RemotePlayerInput>();
            NetworkManager.RegisterStructPacket<Vector3>();

            NetworkManager.RegisterPacketClass<InventoryChangeData>();
            NetworkManager.SubscribeReusablePacket<AddPlayerPacket>(OnAddPlayer);
            NetworkManager.SubscribeReusablePacket<RemovePlayerPacket>(OnRemovePlayer);

            //var dps = valuesDictionary.GetValue<ValuesDictionary>("DisabledPlayers", null);
            //if (dps != null)
            //{
            //    foreach (var d in dps)
            //    {
            //        disabledPlayers_.Add(e);
            //    }
            //}

            var userIds = valuesDictionary.GetValue<ValuesDictionary>("PlayerUserIds", null);
            if (userIds != null)
            {
                foreach (var key in userIds.Keys)
                {
                    playersData_.Add(int.Parse(key), new RemotePlayerData(userIds.GetValue<Guid>(key)));
                }
            }

            foreach (var p in NetworkManager.ReadyPeers)
            {
                foreach (var player in playersData_.Values)
                {
                    if (player.PlayerUserId == p.UserId)
                    {
                        player.IsAlive = true;
                    }
                }
            }
        }

        protected override void Save(ValuesDictionary valuesDictionary)
        {
            base.Save(valuesDictionary);
            var userIds = new ValuesDictionary();
            foreach (var pair in playersData_)
            {
                userIds[pair.Key.ToString()] = pair.Value.PlayerUserId;
            }
            valuesDictionary.SetValue("PlayerUserIds", userIds);
        }

        public override void Dispose()
        {
            //NetworkManager.Listener.ConnectionRequestEvent -= ConnectionRequestEvent;
            NetworkManager.ClientStage = NetworkManager.PeerStage.NotReady;
            NetworkManager.RemoveSubscribtion<PlayerInputPacket>();
            NetworkManager.RemoveSubscribtion<AddPlayerPacket>();
            NetworkManager.RemoveSubscribtion<RemovePlayerPacket>();
            NetworkManager.RemoveSubscribtion<InventoryChangePacket>();

            NetworkManager.PeerStateChanged -= OnPeerStateChanged;
        }

        public PlayerData FindPlayer(Guid userId)
        {
            foreach (var pair in playersData_)
            {
                if (pair.Value.PlayerUserId == userId)
                {
                    return subsystemPlayers_.PlayersData.FirstOrDefault((d) => d.PlayerIndex == pair.Key);
                }
            }
            return null;
        }

        private void OnPeerStateChanged(NetPeer peer)
        {
            var data = peer.GetData();
            if (data.PeerStage == NetworkManager.PeerStage.Ready)
            {
                //EnablePlayersForPeer(data);

                var d = FindPlayer(data.UserId);
                if (d != null)
                {
                    foreach (var p in subsystemPlayers_.ComponentPlayers)
                    {
                        if (IsMainPlayer(p.PlayerData))
                        {
                            p.ComponentGui.DisplaySmallMessage($"Player {d.Name} has connected", true, true);
                        }
                    }

                    if (NetworkManager.ClientStage == NetworkManager.PeerStage.Ready)
                    {
                        Log.Information("Player " + d.Name + " is now alive");
                        playersData_[d.PlayerIndex].IsAlive = true;
                    }
                }
            }
            else if (data.PeerStage == NetworkManager.PeerStage.DownloadingWorld)
            {
                if (NetworkManager.ClientStage == NetworkManager.PeerStage.Ready &&
                    subsystemPlayers_.PlayersData.Count > 0 &&
                    HasAuthority)
                {
                    Log.Information("Preparing client world");
                    LJGameManager.PrepareClientWorld(Project);
                    using (var s = new System.IO.MemoryStream())
                    {
                        LJGameManager.ExportClientWorld(s);
                        var worldFilePacket = new WorldFilePacket
                        {
                            Peers = NetworkManager.Manager.ConnectedPeerList.Select((p) => p.EndPoint).Where((p) => p != peer.EndPoint).ToArray(),
                            WorldFile = s.ToArray()
                        };
                        NetworkManager.SendPacket(peer, worldFilePacket, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.DownloadingWorld);
                    }
                    List<Entity> nonPlayerEntities = new List<Entity>();
                    foreach (var e in Project.Entities)
                    {
                        if (e.FindComponent<ComponentPlayer>() == null)
                        {
                            nonPlayerEntities.Add(e);
                        }
                    }
                    Project.FindSubsystem<SubsystemRemoteEntities>().SendEntities(peer, nonPlayerEntities);
                    //ScreensManager.SwitchScreen("LJConnection", GameManager.WorldInfo.DirectoryName, data.Peer);
                }
                else
                {
                    peer.Disconnect();
                }
            }
            else if (data.PeerStage == NetworkManager.PeerStage.Invalid)
            {
                var d = FindPlayer(data.UserId);
                if (d != null)
                {
                    Log.Information("Player " + d.Name + " is now not alive");
                    playersData_[d.PlayerIndex].IsAlive = false;
                }
                peer.Disconnect();
                if (!HasAuthority)
                {
                    GameManager.DisposeProject();
                    NetworkManager.ClientStage = NetworkManager.PeerStage.Invalid;
                    ScreensManager.SwitchScreen("MainMenu");
                    DialogsManager.ShowDialog(null, new MessageDialog("Disconnected from server", "", "OK", null, null));
                }
            }
        }

        private void OnAddPlayer(AddPlayerPacket packet, NetPeer p)
        {
            var dict = new ValuesDictionary();
            dict.ApplyOverrides(XmlUtilities.XmlUtils.LoadXmlFromString(packet.PlayerData, true));
            var data = new PlayerData(Project);
            data.Load(dict.GetValue<ValuesDictionary>("PlayerData"));
            var index = dict.GetValue<int>("PlayerIndex");
            playersData_.Add(index, new RemotePlayerData(dict.GetValue<Guid>("UserId")));

            subsystemPlayers_.AddPlayerData(data);
            if (data.PlayerIndex != index && HasAuthority)
            {
                Log.Error($"Unsynced client at {p.EndPoint}, kicking...");
                p.Disconnect();
            }
        }

        private void OnRemovePlayer(RemovePlayerPacket packet, NetPeer p)
        {
            subsystemPlayers_.RemovePlayerData(subsystemPlayers_.PlayersData.First((player) => player.PlayerIndex == packet.PlayerIndex));
        }
    }
}
