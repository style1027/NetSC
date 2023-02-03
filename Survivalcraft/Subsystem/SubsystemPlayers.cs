using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TemplatesDatabase;
using Game.NetWork;

namespace Game
{
    public class SubsystemPlayers : Subsystem, IUpdateable
    {
        public SubsystemTime m_subsystemTime;
        public List<PlayerData> m_playersData = new List<PlayerData>();
        public List<PlayerData> m_offlinePlayers = new List<PlayerData>();
        public Dictionary<Guid, EntityData> m_offlinePlayerEntities = new Dictionary<Guid, EntityData>();
        public List<ComponentPlayer> m_componentPlayers = new List<ComponentPlayer>();
        public int m_nextPlayerIndex;
        public ReadOnlyList<PlayerData> PlayersData => new ReadOnlyList<PlayerData>(m_playersData);
        public IEnumerable<PlayerData> AllPlayersData => m_playersData.Concat(m_offlinePlayers);
        public ReadOnlyList<ComponentPlayer> ComponentPlayers => new ReadOnlyList<ComponentPlayer>(m_componentPlayers);
        public Vector3 GlobalSpawnPosition
        {
            get;
            set;
        }
        public UpdateOrder UpdateOrder => UpdateOrder.SubsystemPlayers;
        public event Action<PlayerData> PlayerAdded;
        public event Action<PlayerData> PlayerRemoved;
        private PlayerData m_mainPlayer;
        private Dictionary<int, PlayerData> usedIndies = new Dictionary<int, PlayerData>();
        public List<string> BlackPlayerGuidList = new List<string>();
        public List<string> NoMsgPlayerGuidList = new List<string>();
        public PlayerData MainPlayerData
        {
            get
            {
                if (m_mainPlayer == null)
                {
                    m_mainPlayer = PlayersData.FirstOrDefault(p => p.IsMainPlayer);
                }
                return m_mainPlayer;
            }
        }
        public SubsystemTerrain SubsystemTerrain;
        public ComponentPlayer MainPlayer => MainPlayerData?.ComponentPlayer;

        public bool IsPlayer(Entity entity)
        {
            foreach (ComponentPlayer componentPlayer in m_componentPlayers)
            {
                if (entity == componentPlayer.Entity)
                {
                    return true;
                }
            }
            return false;
        }

        public ComponentPlayer FindNearestPlayer(Vector3 position)
        {
            ComponentPlayer result = null;
            float num = float.MaxValue;
            foreach (ComponentPlayer componentPlayer in ComponentPlayers)
            {
                float num2 = Vector3.DistanceSquared(componentPlayer.ComponentBody.Position, position);
                if (num2 < num)
                {
                    num = num2;
                    result = componentPlayer;
                }
            }
            return result;
        }

        public void FindUnusedIndex(PlayerData playerData)
        {
            for (int i = 0; i < int.MaxValue; i++)
            {
                if (!usedIndies.ContainsKey(i))
                {
                    usedIndies.Add(i, playerData);
                    playerData.PlayerIndex = i;
                    return;
                }
            }
        }

        public void AddPlayerData(PlayerData playerData)
        {
            m_offlinePlayers.RemoveAll(p => p.PlayerGUID == playerData.PlayerGUID);

            if (m_playersData.Contains(playerData) || m_playersData.Any(pd => pd.PlayerGUID == playerData.PlayerGUID))
            {
                throw new InvalidOperationException("Player already added.");
            }

            m_playersData.Add(playerData);

            FindUnusedIndex(playerData);

            PlayerAdded?.Invoke(playerData);

#if DEBUG
            Log.Information($"注册PlayerIndex::{playerData.PlayerIndex}");
#endif
            if (playerData.m_stateMachine.CurrentState == null)
            {
                playerData.m_stateMachine.TransitionTo("FirstUpdate");
            }

            if (CommonLib.WorkType == WorkType.Server)
            {
                Client client = playerData.Client as Client;
                if(client != null && string.IsNullOrEmpty(client.Nickname) == false)
                {
                    playerData.Name = client.Nickname;
                }

#if NOGUI
                Game.Server.PlayerEvent.PlayerEnterGameEventManager.PlayerEnter(playerData);
#endif

                Project.FindSubsystem<SubsystemGameWidgets>().AddMessage(playerData.Name + " 加入游戏");
            }
            SubsystemTerrain.TerrainUpdater.SetLastChunksUpdateCenter(-1, null);
        }

        public void RemovePlayerData(PlayerData playerData, bool disposeEntity = true)
        {
            if (!m_playersData.Contains(playerData))
            {
                throw new InvalidOperationException("Player does not exist.");
            }
            m_playersData.Remove(playerData);
            if (usedIndies.ContainsKey(playerData.PlayerIndex)) usedIndies.Remove(playerData.PlayerIndex);
            if (playerData.ComponentPlayer != null)
            {
                try
                {
                    Project.RemoveEntity(playerData.ComponentPlayer.Entity, disposeEntity);
                }
                catch { }
            }
            PlayerRemoved?.Invoke(playerData);
            playerData.Dispose();
            SubsystemTerrain.TerrainUpdater.SetLastChunksUpdateCenter(-1, null);
        }

        public void Update(float dt)
        {
#if !NOGUI
            if (m_playersData.Count == 0 || m_playersData.All(p => !p.IsMainPlayer))
            {
                ScreensManager.SwitchScreen("Player", PlayerScreen.Mode.Initial, Project);
            }
#endif
            foreach (PlayerData playersDatum in m_playersData)
            {
                playersDatum.Update();
            }
        }

        public override void Dispose()
        {
            foreach (PlayerData playersDatum in m_playersData)
            {
                playersDatum.Dispose();
            }
        }

        public void FindPlayerByClient(Client client, Action<ComponentPlayer> action)
        {
            PlayerData playerData = m_playersData.Find(p => p.PlayerGUID == client.GUID);
            if (playerData != null)
            {
                action.Invoke(playerData.ComponentPlayer);
            }
        }

        public void FindPlayerByClientId(byte id, Action<ComponentPlayer> action)
        {
            PlayerData playerData = m_playersData.Find(p => p.ClientId == id);
            if (playerData != null)
            {
                action.Invoke(playerData.ComponentPlayer);
            }
        }

        public override void Load(ValuesDictionary valuesDictionary)
        {
            SubsystemTerrain = Project.FindSubsystem<SubsystemTerrain>();
            m_subsystemTime = Project.FindSubsystem<SubsystemTime>(throwOnError: true);
            m_nextPlayerIndex = valuesDictionary.GetValue<int>("NextPlayerIndex");
            GlobalSpawnPosition = valuesDictionary.GetValue<Vector3>("GlobalSpawnPosition");
            var blackPlayers = valuesDictionary.GetValue("BlackPlayerGuidList", new ValuesDictionary());
            foreach (string item in blackPlayers.Values)
            {
                BlackPlayerGuidList.Add(item);
            }
            var noMsgPlayers = valuesDictionary.GetValue("NoMsgPlayerGuidList", new ValuesDictionary());
            foreach (string item in noMsgPlayers.Values)
            {
                NoMsgPlayerGuidList.Add(item);
            }


            /*
            foreach (ValuesDictionary item in valuesDictionary.GetValue<ValuesDictionary>("Players").Values)
            {
                var playerData = new PlayerData(Project);
                playerData.Load(item);
                if (!usedIndies.ContainsKey(playerData.PlayerIndex)) usedIndies.Add(playerData.PlayerIndex, playerData);
                else FindUnusedIndex(playerData);
                m_playersData.Add(playerData);
            }
            */

            //只有服务器加载离线玩家
            if (CommonLib.WorkType != WorkType.Client)
            {
                foreach (KeyValuePair<string, object> item in valuesDictionary.GetValue("OfflinePlayerEntities", new ValuesDictionary()))
                {
                    if (Guid.TryParseExact(item.Key, "N", out Guid res))
                    {
                        var entityData = new EntityData(Project.GameDatabase, (ValuesDictionary)item.Value);
                        m_offlinePlayerEntities.Add(res, entityData);
                    }
                }

                foreach (ValuesDictionary item in valuesDictionary.GetValue<ValuesDictionary>("Players").Values)
                {
                    var playerData = new PlayerData(Project);
                    playerData.Load(item);
                    if ((CommonLib.WorkType != WorkType.Local && CommonLib.Net.GetClientByGUID(playerData.PlayerGUID) == null) || (CommonLib.WorkType == WorkType.Local && !playerData.IsMainPlayer))
                    {
                        if (m_offlinePlayerEntities.ContainsKey(playerData.PlayerGUID) == true)
                        {
                            m_offlinePlayers.Add(playerData);
                            continue;
                        }
                    }

                    if (usedIndies.ContainsKey(playerData.PlayerIndex) == false)
                    {
                        usedIndies.Add(playerData.PlayerIndex, playerData);
                    }
                    else
                    {
                        FindUnusedIndex(playerData);
                    }
                    m_playersData.Add(playerData);
                }
            }

            else
            {
                foreach (ValuesDictionary item in valuesDictionary.GetValue<ValuesDictionary>("Players").Values)
                {
                    var playerData = new PlayerData(Project);
                    playerData.Load(item);
                    if ((CommonLib.WorkType != WorkType.Local && CommonLib.Net.GetClientByGUID(playerData.PlayerGUID) == null) || (CommonLib.WorkType == WorkType.Local && !playerData.IsMainPlayer))
                    {
                        m_offlinePlayers.Add(playerData);
                        continue;
                    }
                    else if (usedIndies.ContainsKey(playerData.PlayerIndex) == false)
                    {
                        usedIndies.Add(playerData.PlayerIndex, playerData);
                    }
                    else
                    {
                        FindUnusedIndex(playerData);
                    }
                    m_playersData.Add(playerData);
                }
            }



        }

        public override void Save(ValuesDictionary valuesDictionary)
        {
            var OnlinePlayersListVD = new ValuesDictionary();
            var OfflinePlayerEntitiesVD = new ValuesDictionary();
            var blackPlayers = new ValuesDictionary();
            for (int i = 0; i < BlackPlayerGuidList.Count; i++)
            {
                blackPlayers.SetValue(i.ToString(), BlackPlayerGuidList[i]);
            }
            valuesDictionary.SetValue("BlackPlayerGuidList", blackPlayers);
            var noMsgPlayers = new ValuesDictionary();
            for (int i = 0; i < NoMsgPlayerGuidList.Count; i++)
            {
                blackPlayers.SetValue(i.ToString(), NoMsgPlayerGuidList[i]);
            }
            valuesDictionary.SetValue("NoMsgPlayerGuidList", noMsgPlayers);
            valuesDictionary.SetValue("GlobalSpawnPosition", GlobalSpawnPosition);
            valuesDictionary.SetValue("Players", OnlinePlayersListVD);
            valuesDictionary.SetValue("OfflinePlayerEntities", OfflinePlayerEntitiesVD);
            int num = 0;
            foreach (PlayerData playersDatum in AllPlayersData)
            {
                var valuesDictionary3 = new ValuesDictionary();
                playersDatum.Save(valuesDictionary3);
                OnlinePlayersListVD.SetValue(num++.ToString(), valuesDictionary3);
            }
            var offlines = new ValuesDictionary();
            valuesDictionary.SetValue("OfflinePlayerEntities", offlines);
            //同步Project情况下不保存m_offlinePlayerEntities数据
            if (Project is ProjectNet net && net.SendToClientMode) return;
            foreach (var pair in m_offlinePlayerEntities)
            {
                var dict = new ValuesDictionary();
                offlines.SetValue(pair.Key.ToString("N"), dict);
                pair.Value.Save(dict);
            }
        }

        public override void OnEntityAdded(Entity entity)
        {
            foreach (PlayerData playersDatum in m_playersData)
            {
                playersDatum.OnEntityAdded(entity);
            }
            UpdateComponentPlayers();
        }

        public override void OnEntityRemoved(Entity entity)
        {
            foreach (PlayerData playersDatum in m_playersData)
            {
                playersDatum.OnEntityRemoved(entity);
            }
            UpdateComponentPlayers();
        }

        public void UpdateComponentPlayers()
        {
            m_componentPlayers.Clear();
            foreach (PlayerData playersDatum in m_playersData)
            {
                if (playersDatum.ComponentPlayer != null)
                {
                    m_componentPlayers.Add(playersDatum.ComponentPlayer);
                }
            }
        }
        public void MakePlayerOffline(PlayerData playerData, bool showMsg = true)
        {
            var pd = m_playersData.Find(p => playerData != null && p.PlayerGUID == playerData.PlayerGUID);
            if (pd != null)
            {
                pd.isSetStatus = false;
                var updater = SubsystemTerrain.TerrainUpdater;
                if (pd.Client != null && updater.waitChunkList.ContainsKey(pd.Client)) updater.waitChunkList.Remove(pd.Client);
                var componentPlayer = pd.ComponentPlayer;
                if (componentPlayer != null)
                {
                    if (showMsg && CommonLib.WorkType == WorkType.Server)
                    {
#if NOGUI
                        Game.Server.PlayerEvent.PlayerEnterGameEventManager.PlayerEnter(pd);
#endif
                        Project.FindSubsystem<SubsystemGameWidgets>().AddMessage(pd.Name + " 退出游戏");
                    }
                    var list = Project.SaveEntities(new Entity[] { componentPlayer.Entity });
                    var vdict = new ValuesDictionary();
                    list.EntitiesData[0].Save(vdict);
                    m_offlinePlayerEntities[pd.PlayerGUID] = new EntityData(Project.GameDatabase, vdict);
                    Project.RemoveEntity(componentPlayer.Entity, true);
                }
                m_offlinePlayers.Add(pd);
                SubsystemTerrain.TerrainUpdater.RemoveUpdateLocation(pd.PlayerIndex);
                RemovePlayerData(pd, true);
            }
        }

        public Entity MakePlayerOnline(Guid playerGuid)
        {
            var pd = m_offlinePlayers.FirstOrDefault(p => p.PlayerGUID == playerGuid);
            if (pd != null)
            {
                m_offlinePlayers.Remove(pd);
                pd.m_stateMachine.TransitionTo("FirstUpdate");
                AddPlayerData(pd);
                if (m_offlinePlayerEntities.ContainsKey(playerGuid) && CommonLib.WorkType == WorkType.Server)
                {
                    var list = new EntityDataList
                    {
                        EntitiesData = new List<EntityData>(1)
                    };
                    list.EntitiesData.Add(m_offlinePlayerEntities[playerGuid]);
                    m_offlinePlayerEntities.Remove(playerGuid);
                    var e = Project.LoadEntities(list)[0];
                    e.EntityId = 0;
                    if (e.FindComponent<ComponentPlayer>().PlayerData.PlayerGUID != playerGuid) throw new Exception("缓存PlayerData与实际PlayerData不对应?");
                    Project.AddEntity(e);
                    return e;
                }
            }
            return null;
        }

        public void AddNoMsgList(PlayerData playerData)
        {
            string guid = playerData.PlayerGUID.ToString();
            if (!NoMsgPlayerGuidList.Contains(guid))
            {
                NoMsgPlayerGuidList.Add(guid);
                DialogsManager.Alert($"已成功将{playerData.Name}禁言");
                CommonLib.Net.QueuePackage(new NetWork.Packages.MessagePackage(null, "你已被管理员禁言", 0, new List<byte>() { playerData.ClientId.Value }));
                CommonLib.Net.QueuePackage(new NetWork.Packages.PlayerDataPackage(playerData.PlayerGUID, true));
            }
        }

        public void RemoveNoMsgList(PlayerData playerData)
        {
            string guid = playerData.PlayerGUID.ToString();
            if (NoMsgPlayerGuidList.Contains(guid))
            {
                NoMsgPlayerGuidList.Remove(guid);
                DialogsManager.Alert($"已成功将{playerData.Name}解除禁言");
                CommonLib.Net.QueuePackage(new NetWork.Packages.MessagePackage(null, "你已被管理员解除禁言", 0, new List<byte>() { playerData.ClientId.Value }));
                CommonLib.Net.QueuePackage(new NetWork.Packages.PlayerDataPackage(playerData.PlayerGUID, false));
            }
        }

        public void AddBlackList(PlayerData playerData)
        {
            string guid = playerData.PlayerGUID.ToString();
            if (!BlackPlayerGuidList.Contains(guid))
            {
                BlackPlayerGuidList.Add(guid);
                if (playerData.Client != null) CommonLib.Net.RemoveClientImmediate(playerData.Client, "服务器管理已将你拉入黑名单");
                DialogsManager.Alert($"已成功将{playerData.Name}拉入黑名单");
            }
        }

        public PlayerData FindPlayerData(Func<PlayerData, bool> f)
        {
            return m_playersData.FirstOrDefault(f) ?? m_offlinePlayers.FirstOrDefault(f);
        }

        public static bool IsMainPlayer(Entity e)
        {
            var player = e.FindComponent<ComponentPlayer>();
            return player != null && player.PlayerData.IsMainPlayer;
        }
    }
}
