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
		public static int MaxPlayers = 20;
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
		public List<string> BlackPlayerGuidList = new List<string>();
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

		public void AddPlayerData(PlayerData playerData, bool usePlayerIndex = false)
		{
			m_offlinePlayers.RemoveAll(p => p.PlayerGUID == playerData.PlayerGUID);

			if (m_playersData.Contains(playerData) || m_playersData.Any(pd => pd.PlayerGUID == playerData.PlayerGUID))
			{
				throw new InvalidOperationException("Player already added.");
			}
			if (usePlayerIndex)
            {
				m_nextPlayerIndex = MathUtils.Max(m_nextPlayerIndex, playerData.PlayerIndex);
            }
			else
            {
				playerData.PlayerIndex = m_nextPlayerIndex++;
			}

			m_playersData.Add(playerData);

			PlayerAdded?.Invoke(playerData);

			if (playerData.m_stateMachine.CurrentState == null)
            {
				playerData.m_stateMachine.TransitionTo("FirstUpdate");
            }

			if (CommonLib.WorkType == WorkType.Server)
            {
				Project.FindSubsystem<SubsystemGameWidgets>().AddMessage(playerData.Name + " 加入游戏");
			}
		}

		public void RemovePlayerData(PlayerData playerData, bool disposeEntity = true)
		{
			if (!m_playersData.Contains(playerData))
			{
				throw new InvalidOperationException("Player does not exist.");
			}
			m_playersData.Remove(playerData);
			if (playerData.ComponentPlayer != null)
			{
				try
				{
					Project.RemoveEntity(playerData.ComponentPlayer.Entity, disposeEntity);
				}
				catch { }
			}
			this.PlayerRemoved?.Invoke(playerData);
			playerData.Dispose();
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

		public bool FindPlayerByClient(Client client, out ComponentPlayer componentPlayer)
		{
			PlayerData playerData = m_playersData.Find(p => p.PlayerGUID==client.GUID);
			if (playerData != null)
			{
				componentPlayer = playerData.ComponentPlayer;
				return true;
			}
			componentPlayer = null;
			return false;
		}
		public bool FindPlayerByClientId(byte id, out ComponentPlayer componentPlayer)
		{
			PlayerData playerData = m_playersData.Find(p => p.ClientId == id);
			if (playerData != null)
			{
				componentPlayer = playerData.ComponentPlayer;
				return true;
			}
			componentPlayer = null;
			return false;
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
			foreach (KeyValuePair<string, object> item in valuesDictionary.GetValue<ValuesDictionary>("Players"))
			{
				var playerData = new PlayerData(Project);
				playerData.Load((ValuesDictionary)item.Value);
				playerData.PlayerIndex = int.Parse(item.Key, CultureInfo.InvariantCulture);
				m_playersData.Add(playerData);
			}

			if (CommonLib.WorkType != WorkType.Client)
            {
				List<PlayerData> toOffline = new List<PlayerData>();
				foreach (PlayerData playerData in m_playersData)
				{
					if (!playerData.IsMainPlayer) toOffline.Add(playerData);
				}
				foreach (var playerData in toOffline)
				{
					MakePlayerOffline(playerData, false);
				}
				foreach (KeyValuePair<string, object> item in valuesDictionary.GetValue("OfflinePlayerEntities", new ValuesDictionary()))
				{
					if (Guid.TryParseExact(item.Key, "N", out Guid res))
					{
						var entityData = new EntityData(Project.GameDatabase, (ValuesDictionary)item.Value);
						m_offlinePlayerEntities.Add(res, entityData);
					}
					else
					{
						continue;
					}
				}
			}
		}

		public override void Save(ValuesDictionary valuesDictionary)
		{
			var valuesDictionary2 = new ValuesDictionary();
			var offlines = new ValuesDictionary();
			var blackPlayers = new ValuesDictionary();
			for (int i = 0; i < BlackPlayerGuidList.Count; i++)
			{
				blackPlayers.SetValue(i.ToString(), BlackPlayerGuidList[i]);
			}
			valuesDictionary.SetValue("BlackPlayerGuidList", blackPlayers);
			valuesDictionary.SetValue("NextPlayerIndex", m_nextPlayerIndex);
			valuesDictionary.SetValue("GlobalSpawnPosition", GlobalSpawnPosition);
			valuesDictionary.SetValue("Players", valuesDictionary2);
			var offlinePlayers = new List<PlayerData>();
			foreach (PlayerData item in m_playersData)
			{
				if (!item.IsMainPlayer) offlinePlayers.Add(item);
			}
			foreach (PlayerData item in offlinePlayers)
			{
				MakePlayerOffline(item);
			}
			offlinePlayers.Clear();
			foreach (PlayerData playersDatum in m_playersData.Concat(m_offlinePlayers))
			{
				var valuesDictionary3 = new ValuesDictionary();
				valuesDictionary2.SetValue(playersDatum.PlayerIndex.ToString(CultureInfo.InvariantCulture), valuesDictionary3);
				playersDatum.Save(valuesDictionary3);
			}
			valuesDictionary.SetValue("OfflinePlayerEntities", offlines);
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

		public void MakePlayerOnline(Guid playerGuid)
        {
			var pd = m_offlinePlayers.FirstOrDefault(p => p.PlayerGUID == playerGuid);
			if (pd != null)
			{
				m_offlinePlayers.Remove(pd);
				var vd = new ValuesDictionary();
				pd.Save(vd);
				var pd2 = new PlayerData(Project);
				pd2.Load(vd);
				pd2.PlayerIndex = pd.PlayerIndex;
				AddPlayerData(pd2, true);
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
					if (e.FindComponent<ComponentPlayer>().PlayerData.PlayerGUID != playerGuid)
						throw new Exception();
					Project.AddEntity(e);
                }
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

		public void MakePlayerOffline(PlayerData playerData, bool showMsg = true)
        {
			if (m_playersData.Contains(playerData))
            {
				playerData.isSetStatus = false;
				if (CommonLib.WorkType != WorkType.Client && playerData.Client != null) SubsystemTerrain.TerrainUpdater.waitChunkList_toRemove.Add(playerData.Client);
				var componentPlayer = playerData.ComponentPlayer;
				if (componentPlayer != null)
				{
					if (showMsg)
					{
						Project.FindSubsystem<SubsystemGameWidgets>().AddMessage(componentPlayer.PlayerData.Name + " 退出游戏");
					}

					var list = Project.SaveEntities(new Entity[] { componentPlayer.Entity });
					var vdict = new ValuesDictionary();
					list.EntitiesData[0].Save(vdict);
					m_offlinePlayerEntities[playerData.PlayerGUID] = new EntityData(Project.GameDatabase, vdict);

					Project.RemoveEntity(componentPlayer.Entity, true);
					playerData.m_stateMachine.TransitionTo(null);
					componentPlayer.Project.FindSubsystem<SubsystemTerrain>().TerrainUpdater.RemoveUpdateLocation(playerData.PlayerIndex);
				}
				m_playersData.Remove(playerData);
				m_offlinePlayers.Add(playerData);
				PlayerRemoved?.Invoke(playerData);
				playerData.Dispose();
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
