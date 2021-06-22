using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Linq;

using System.Threading;
using TemplatesDatabase;
using Game.NetWork;
namespace Game
{
	public class SubsystemPlayers : Subsystem, IUpdateable
	{
		public static int MaxPlayers = 20;
		public SubsystemTime m_subsystemTime;
		public List<PlayerData> m_playersData = new List<PlayerData>();
		public List<(PlayerData, Entity)> m_offlinePlayers = new List<(PlayerData, Entity)>();
		public List<ComponentPlayer> m_componentPlayers = new List<ComponentPlayer>();
		public int m_nextPlayerIndex;
		public ReadOnlyList<PlayerData> PlayersData => new ReadOnlyList<PlayerData>(m_playersData);
		public ReadOnlyList<ComponentPlayer> ComponentPlayers => new ReadOnlyList<ComponentPlayer>(m_componentPlayers);
		public Vector3 GlobalSpawnPosition
		{
			get;
			set;
		}

		public UpdateOrder UpdateOrder => UpdateOrder.SubsystemPlayers;

		public event Action<PlayerData> PlayerAdded;

		public event Action<PlayerData> PlayerRemoved;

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
			m_offlinePlayers.RemoveAll(p => p.Item1.PlayerGUID == playerData.PlayerGUID);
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

			if (CommonLib.MType == CommonLib.MType_Server)
            {
				var mainPlayer = FindPlayerData(p => p.IsMainPlayer);
				if (mainPlayer != null)
					mainPlayer.GameWidget.messageWidget.AddMsg(playerData.Name + " 加入游戏");
			}
		}

		public void RemovePlayerData(PlayerData playerData,bool disposeEntity=true)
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
					if (disposeEntity)
						Project.RemoveEntity(playerData.ComponentPlayer.Entity, disposeEntity);
					else
						ProjectNet.project.RemoveNetEntity(playerData.ComponentPlayer.Entity);

				}
				catch { }
			}
			this.PlayerRemoved?.Invoke(playerData);
			playerData.Dispose();
		}

		public void Update(float dt)
		{
            if (m_playersData.Count == 0 || m_playersData.All(p => !p.IsMainPlayer))
            {
                ScreensManager.SwitchScreen("Player", PlayerScreen.Mode.Initial, base.Project);
            }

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
		public bool FindPlayerByClient(Client client,out ComponentPlayer componentPlayer) {
			PlayerData playerData = m_playersData.Find(p=>p.PlayerGUID==client.GUID);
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
			m_subsystemTime = base.Project.FindSubsystem<SubsystemTime>(throwOnError: true);
			m_nextPlayerIndex = valuesDictionary.GetValue<int>("NextPlayerIndex");
			GlobalSpawnPosition = valuesDictionary.GetValue<Vector3>("GlobalSpawnPosition");
			foreach (KeyValuePair<string, object> item in valuesDictionary.GetValue<ValuesDictionary>("Players"))
			{
				PlayerData playerData = new PlayerData(Project);
				playerData.Load((ValuesDictionary)item.Value);
				playerData.PlayerIndex = int.Parse(item.Key, CultureInfo.InvariantCulture);
				if (CommonLib.Net.GetClientByGUID(playerData.PlayerGUID) != null || playerData.IsMainPlayer)
                {
					m_playersData.Add(playerData);
                }
				else
                {
					m_offlinePlayers.Add((playerData, null));
                }
			}
		}

		public override void Save(ValuesDictionary valuesDictionary)
		{
			valuesDictionary.SetValue("NextPlayerIndex", m_nextPlayerIndex);
			valuesDictionary.SetValue("GlobalSpawnPosition", GlobalSpawnPosition);
			ValuesDictionary valuesDictionary2 = new ValuesDictionary();
			valuesDictionary.SetValue("Players", valuesDictionary2);
			foreach (PlayerData playersDatum in m_playersData.Where(p => p.IsMainPlayer))
			{
				ValuesDictionary valuesDictionary3 = new ValuesDictionary();
				valuesDictionary2.SetValue(playersDatum.PlayerIndex.ToString(CultureInfo.InvariantCulture), valuesDictionary3);
				playersDatum.Save(valuesDictionary3);
			}

			var offlines = new ValuesDictionary();
			valuesDictionary.SetValue("OfflinePlayers", offlines);
			var players = new List<(PlayerData, Entity)>(m_offlinePlayers);
			players.AddRange(m_playersData.Where(p => !p.IsMainPlayer).Select(p => (p, p.ComponentPlayer?.Entity)));
			foreach (var p in m_offlinePlayers)
            {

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

		public void MakePlayerOnline(string playerGuid)
        {
			var pd = m_offlinePlayers.FirstOrDefault(p => p.PlayerGUID == playerGuid);
			if (pd != null)
			{
				m_offlinePlayers.Remove(pd);
				var vd = new ValuesDictionary();
				pd.Save(vd);
				var pd2 = new PlayerData(Project);
				pd2.Load(vd);
				AddPlayerData(pd2, true);
			}
		}

		public void MakePlayerOffline(PlayerData playerData)
        {
			var componentPlayer = playerData.ComponentPlayer;
			if (componentPlayer != null)
            {
				var mainPlayer = PlayersData.FirstOrDefault(p => p.IsMainPlayer);
				componentPlayer.PlayerData.SpawnPosition = componentPlayer.ComponentBody.Position;
				componentPlayer.PlayerData.slots.Clear();
				IInventory inventory = componentPlayer.ComponentMiner.Inventory;
				int count = inventory.SlotsCount;
				if (inventory is ComponentCreativeInventory) count = 26;
				for (int j = 0; j < count; j++)
				{
					componentPlayer.PlayerData.slots.Add(new ComponentInventoryBase.Slot() { Count = inventory.GetSlotCount(j), Value = inventory.GetSlotValue(j) });
				}
				if (mainPlayer != null)
					mainPlayer.GameWidget.messageWidget.AddMsg(componentPlayer.PlayerData.Name + " 退出游戏");
				GameManager.Project.RemoveEntity(componentPlayer.Entity, true);
				playerData.m_stateMachine.TransitionTo(null);
				componentPlayer.Project.FindSubsystem<SubsystemTerrain>().TerrainUpdater.RemoveUpdateLocation(playerData.PlayerIndex);
			}
			m_playersData.Remove(playerData);
			m_offlinePlayers.Add(playerData);
			PlayerRemoved?.Invoke(playerData);
			playerData.Dispose();
		}

		public PlayerData FindPlayerData(Func<PlayerData, bool> f)
        {
			return m_playersData.FirstOrDefault(f) ?? m_offlinePlayers.FirstOrDefault(f);
        }
	}
}
