using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TemplatesDatabase;
using Game.NetWork;
using System.Xml.Linq;
using System.IO;
using System.Threading.Tasks;

namespace Game
{
    public class SubsystemPlayers : Subsystem, IUpdateable
    {
        public class Group
        {
            public List<Guid> members = new List<Guid>();//队伍成员
            public string Name;//队伍名称
        }
        public int MaxGroup = 100;//最大队伍数量
        public Dictionary<string, Group> ServerGroups = new Dictionary<string, Group>();
        public SubsystemTime m_subsystemTime;
        public List<PlayerData> m_playersData = new List<PlayerData>();
        public List<ComponentPlayer> m_componentPlayers = new List<ComponentPlayer>();
        public int m_nextPlayerIndex;
        public ReadOnlyList<PlayerData> PlayersData => new ReadOnlyList<PlayerData>(m_playersData);
        public ReadOnlyList<ComponentPlayer> ComponentPlayers => new ReadOnlyList<ComponentPlayer>(m_componentPlayers);
        public bool ShouldEnterCreate;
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
        public Dictionary<string,string> BlackPlayerGuidList = new Dictionary<string, string>();
        public List<string> NoMsgPlayerGuidList = new List<string>();
        private Dictionary<Guid, EntityData> m_offlinePlayerEntities = new Dictionary<Guid, EntityData>();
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

        public SubsystemTerrain m_subsystemTerrain;

        public SubsystemGameInfo m_subsystemGameInfo;

        public ComponentPlayer MainPlayer => MainPlayerData?.ComponentPlayer;

        public string PlayerEntitiesDir = string.Empty;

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
            if (SettingsManager.AutoGarbageCollect) GC.Collect();
            m_subsystemTerrain.TerrainUpdater.SetLastChunksUpdateCenter(-1, null);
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
            if (SettingsManager.AutoGarbageCollect) GC.Collect();
            m_subsystemTerrain.TerrainUpdater.SetLastChunksUpdateCenter(-1, null);
        }
        List<PlayerData> toRemove = new List<PlayerData>();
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
                //断开连接离线
                if (CommonLib.WorkType == WorkType.Server && playersDatum.Client == null)
                {
                    toRemove.Add(playersDatum);
                }
                else
                {
                    playersDatum.Update();
                }
            }
            foreach (PlayerData playerData in toRemove)
            {
                MakePlayerOffline(playerData.PlayerGUID);
            }
            toRemove.Clear();
            ////每10s纠正一次玩家数据
            //if (CommonLib.WorkType == WorkType.Server && m_subsystemTime.PeriodicGameTimeEvent(10f, 0))
            //{
            //    CorrectPlayerEntity();
            //}
        }

        /// <summary>
        /// 移除多的实体
        /// </summary>
        public void CorrectPlayerEntity()
        {
            List<Entity> toRemovePlayerData = new List<Entity>();
            DynamicArray<Entity> dynamicEntitys = Project.Entities.ToDynamicArray();
            foreach (Entity entity in dynamicEntitys)
            {
                ComponentPlayer player = entity.FindComponent<ComponentPlayer>();
                if (player != null)
                {
                    PlayerData pdTemp = m_playersData.Find(pd => pd.PlayerGUID == player.PlayerGuid);
                    if (pdTemp == null)
                    {
                        toRemovePlayerData.Add(entity);
                    }
                }
            }
            foreach (var removePlayer in toRemovePlayerData)
            {
                Log.Information("玩家异常实体移除");
                Project.RemoveEntity(removePlayer, true);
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

        public void CreateGroup(PlayerData Main, string name)
        {
            string key = Main.PlayerGUID.ToString();
            if (!ServerGroups.TryGetValue(key, out var v))
            {
                v = new Group() { Name = name };
                ServerGroups.Add(key, v);
                Main.GroupKey = key;
                v.members.Add(Main.PlayerGUID);
            }
        }

        public override void Load(ValuesDictionary valuesDictionary)
        {
            m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>();
            m_subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>();
            m_subsystemTime = Project.FindSubsystem<SubsystemTime>(throwOnError: true);
            m_nextPlayerIndex = valuesDictionary.GetValue<int>("NextPlayerIndex");
            GlobalSpawnPosition = valuesDictionary.GetValue<Vector3>("GlobalSpawnPosition");
            var blackPlayers = valuesDictionary.GetValue("BlackPlayerGuidList", new ValuesDictionary());
            foreach (var item in blackPlayers)
            {
                BlackPlayerGuidList[item.Key] = (string)item.Value;
            }
            var noMsgPlayers = valuesDictionary.GetValue("NoMsgPlayerGuidList", new ValuesDictionary());
            foreach (string item in noMsgPlayers.Values)
            {
                NoMsgPlayerGuidList.Add(item);
            }
            foreach (ValuesDictionary item in valuesDictionary.GetValue("Players", new ValuesDictionary()).Values)
            {
                var playerData = new PlayerData(Project);
                playerData.Load(item);
                AddPlayerData(playerData);
            }

            foreach (var item in valuesDictionary.GetValue("ServerGroups", new ValuesDictionary()))
            {
                Group group = new Group();
                ValuesDictionary vd = item.Value as ValuesDictionary;
                group.Name = vd.GetValue("Name", group.Name);
                foreach (Guid item2 in vd.GetValue<ValuesDictionary>("Members").Values) { group.members.Add(item2); }
                ServerGroups.Add(item.Key, group);
            }

            foreach (KeyValuePair<string, object> item in valuesDictionary.GetValue("OfflinePlayerEntities", new ValuesDictionary()))
            {
                if (Guid.TryParseExact(item.Key, "N", out Guid res))
                {
                    var entityData = new EntityData(Project.GameDatabase, (ValuesDictionary)item.Value);
                    m_offlinePlayerEntities.Add(res, entityData);
                }
            }
        }

        public override void Save(ValuesDictionary valuesDictionary)
        {
            var OnlinePlayersListVD = new ValuesDictionary();
            int num = 0;
            foreach (PlayerData playersDatum in m_playersData)
            {
                var valuesDictionary3 = new ValuesDictionary();
                playersDatum.Save(valuesDictionary3);
                OnlinePlayersListVD.SetValue(num++.ToString(), valuesDictionary3);
            }
            var blackPlayers = new ValuesDictionary();
            foreach(var bpgl in BlackPlayerGuidList)
            {
                blackPlayers.SetValue(bpgl.Key, bpgl.Value);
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
            var offlines = new ValuesDictionary();
            valuesDictionary.SetValue("OfflinePlayerEntities", offlines);
            ValuesDictionary groupValues = new ValuesDictionary();
            valuesDictionary.SetValue("ServerGroups", groupValues);
            foreach (var obj in ServerGroups)
            {
                ValuesDictionary vd = new ValuesDictionary();
                ValuesDictionary ml = new ValuesDictionary();
                groupValues.SetValue(obj.Key, vd);
                vd.SetValue("Name", obj.Value.Name);
                vd.SetValue("Members", ml);
                int dd = 0;
                foreach (var obj2 in obj.Value.members) ml.SetValue(dd++.ToString(), obj2);
            }
            //同步Project情况下不保存m_offlinePlayerEntities数据
            if (Project is ProjectNet net && net.SendToClientMode) return;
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

        /// <summary>
        /// 将实例保存为离线数据
        /// </summary>
        /// <param name="playerData"></param>
        /// <param name="showMsg">是否广播退出消息</param>
        public void MakePlayerOffline(Guid playerGuid, bool showMsg = true)
        {
            var pd = m_playersData.Find(p => p.PlayerGUID == playerGuid);
            if (pd != null)
            {
                var updater = m_subsystemTerrain.TerrainUpdater;
                if (pd.Client != null && updater.waitChunkList.ContainsKey(pd.Client)) updater.waitChunkList.Remove(pd.Client);
                var componentPlayer = pd.ComponentPlayer;
                if (componentPlayer == null && m_offlinePlayerEntities.TryGetValue(playerGuid, out var entityDataPlayer))
                {
                    var list = new EntityDataList
                    {
                        EntitiesData = new List<EntityData>(1)
                    };
                    list.EntitiesData.Add(entityDataPlayer);
                    m_offlinePlayerEntities.Remove(playerGuid);
                    var e = Project.LoadEntities(list)[0];
                    componentPlayer = e.FindComponent<ComponentPlayer>();
                }
                if (componentPlayer != null)
                {
                    Project.RemoveEntity(componentPlayer.Entity, true);
                    if (showMsg && CommonLib.WorkType == WorkType.Server)
                    {
                        Project.FindSubsystem<SubsystemGameWidgets>().AddMessage(pd.Name + " 退出游戏");
                    }
                    if (CommonLib.WorkType == WorkType.Server)
                    {
#if NOGUI
                        Game.Server.PlayerEvent.PlayerEnterGameEventManager.PlayerLeave(pd);
#endif

                        var list = Project.SaveEntities(new Entity[] { componentPlayer.Entity });
                        var dict = new ValuesDictionary();
                        var vdict = new ValuesDictionary();
                        var pdict = new ValuesDictionary();
                        list.EntitiesData[0].Save(vdict);
                        pd.Save(pdict);
                        var entityData = new EntityData(Project.GameDatabase, vdict);
                        var entityFileDir = Storage.CombinePaths(m_subsystemGameInfo.DirectoryName, $"PlayerEntities/");
                        var entityFilePath = Storage.CombinePaths(entityFileDir, $"{pd.PlayerGUID}.dat");
                        if (!Storage.DirectoryExists(entityFileDir)) Storage.CreateDirectory(entityFileDir);
                        dict.SetValue("Entity", vdict);
                        dict.SetValue("Data", pdict);
                        using (Stream s = Storage.OpenFile(entityFilePath, OpenFileMode.CreateOrOpen))
                        {
                            s.SetLength(0);
                            var b = dict.ToMessagePack();
                            s.Write(b, 0, b.Length);
                        }

// 测试用的
#if NOGUI
                            using (Stream stream = Storage.OpenFile(Storage.CombinePaths(entityFileDir, $"{pd.PlayerGUID}.json"), OpenFileMode.Create))
                            {
                                StreamWriter streamWriter = new StreamWriter(stream);
                                streamWriter.Write(dict.ToJsonText());
                                streamWriter.Dispose();
                            }

#endif

                    }
                }
                m_subsystemTerrain.TerrainUpdater.RemoveUpdateLocation(pd.PlayerIndex);
                RemovePlayerData(pd, true);
            }
        }

        public bool CheckPlayerDataExists(Guid playerGuid, out string entityFilePath)
        {
            var entityFileDir = Storage.CombinePaths(m_subsystemGameInfo.DirectoryName, $"PlayerEntities/");
            entityFilePath = Storage.CombinePaths(entityFileDir, $"{playerGuid}.dat");
            return Storage.FileExists(entityFilePath);
        }
        /// <summary>
        /// 读取离线数据到实例，此步骤会将PlayerData添加到在线列表中，但状态是等待玩家实体
        /// </summary>
        /// <param name="playerGuid">客户端GUID</param>
        /// <param name="playerData">对应的玩家数据</param>
        /// <param name="entity">对应的玩家实体数据</param>
        /// <returns></returns>
        public bool MakePlayerOnline(Guid playerGuid, out PlayerData playerData, out Entity entity)
        {
            if (CommonLib.WorkType == WorkType.Server)
            {
                CorrectPlayerEntity();
            }
            if (CheckPlayerDataExists(playerGuid,out string entityFilePath) && CommonLib.WorkType == WorkType.Server)
            {
                playerData = new PlayerData(Project);
                ValuesDictionary dict = new ValuesDictionary();
                using (Stream s = Storage.OpenFile(entityFilePath, OpenFileMode.Read))
                {
                    byte[] d = new byte[s.Length];
                    s.Read(d, 0, d.Length);
                    dict.ApplyOverridesUseMessagePack(d);
                }
                var entityData = new EntityData(Project.GameDatabase, dict.GetValue<ValuesDictionary>("Entity"));
                playerData.Load(dict.GetValue<ValuesDictionary>("Data"));
                AddPlayerData(playerData);
                playerData.WaitEntityAdded();
                //如果队伍不存在了自动退出组队
                if (!ServerGroups.ContainsKey(playerData.GroupKey)) playerData.GroupKey = string.Empty;
                var list = new EntityDataList
                {
                    EntitiesData = new List<EntityData>(1)
                };
                list.EntitiesData.Add(entityData);
                var elist = Project.LoadEntities(list);
                if (elist.Count > 0)
                {
                    entity = elist[0];
                    entity.EntityId = 0;
                    if (entity.FindComponent<ComponentPlayer>().PlayerData.PlayerGUID != playerGuid) throw new Exception("缓存PlayerData与实际PlayerData不对应?");
                }
                else
                {
                    entity = null;
                }
                return true;
            }
            else
            {
                playerData = null;
                entity = null;
                return false;
            }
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
            if (!BlackPlayerGuidList.ContainsKey(guid))
            {
                BlackPlayerGuidList.Add(guid, playerData.Name);
                if (playerData.Client != null) CommonLib.Net.RemoveClientImmediate(playerData.Client, "服务器管理已将你拉入黑名单");
                DialogsManager.Alert($"已成功将{playerData.Name}拉入黑名单");
            }
        }

        public PlayerData FindPlayerData(Func<PlayerData, bool> f)
        {
            return m_playersData.FirstOrDefault(f);
        }

        public static bool IsMainPlayer(Entity e)
        {
            var player = e.FindComponent<ComponentPlayer>();
            return player != null && player.PlayerData.IsMainPlayer;
        }
    }
}
