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
		public SubsystemTime m_subsystemTime;
		public List<PlayerData> m_playersData = new List<PlayerData>();
		public List<PlayerData> offline_players = new List<PlayerData>();
		public static int MaxPlayers = 20;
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

		public void AddPlayerData(PlayerData playerData)
		{
			if (m_playersData.Contains(playerData))
			{
				throw new InvalidOperationException("Player already added.");
			}
			if (m_playersData.Count == 0 && CommonLib.MType < 2) {
				playerData.PlayerGUID = SettingsManager.UserId;
			}
			m_playersData.Add(playerData);
			PlayerAdded?.Invoke(playerData);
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
					else ProjectNet.project.RemoveNetEntity(playerData.ComponentPlayer.Entity);

				}
				catch { }
			}
			this.PlayerRemoved?.Invoke(playerData);
			playerData.Dispose();
		}

		public void Update(float dt)
		{
            if (m_playersData.Count == 0)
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
				if (CommonLib.MType == 1)
				{
					if (PlayersData.Count == 0) m_playersData.Add(playerData);
					else offline_players.Add(playerData);
				}
				else {
					m_playersData.Add(playerData);
				}
			}
			if (CommonLib.MType == 1) {
				foreach (KeyValuePair<string, object> item in valuesDictionary.GetValue<ValuesDictionary>("OfflinePlayers"))
				{
					PlayerData playerData = new PlayerData(Project);
					playerData.Load((ValuesDictionary)item.Value);
					playerData.PlayerIndex = int.Parse(item.Key, CultureInfo.InvariantCulture);
					offline_players.Add(playerData);
				}
			}
		}

		public override void Save(ValuesDictionary valuesDictionary)
		{
			valuesDictionary.SetValue("NextPlayerIndex", m_nextPlayerIndex);
			valuesDictionary.SetValue("GlobalSpawnPosition", GlobalSpawnPosition);
			ValuesDictionary valuesDictionary2 = new ValuesDictionary();
			ValuesDictionary valuesDictionary4 = new ValuesDictionary();
			valuesDictionary.SetValue("Players", valuesDictionary2);
			valuesDictionary.SetValue("OfflinePlayers", valuesDictionary4);
			if (CommonLib.NetWorkServer.isServer)
			{
				foreach (PlayerData playersDatum in m_playersData)
				{
					if (playersDatum.IsMainPlayer) {
						ValuesDictionary valuesDictionary3 = new ValuesDictionary();
						valuesDictionary2.SetValue("0", valuesDictionary3);
						playersDatum.Save(valuesDictionary3);
						break;
					}
				}

			} else {
				foreach (PlayerData playersDatum in m_playersData)
				{
					ValuesDictionary valuesDictionary3 = new ValuesDictionary();
					valuesDictionary2.SetValue(playersDatum.PlayerIndex.ToString(CultureInfo.InvariantCulture), valuesDictionary3);
					playersDatum.Save(valuesDictionary3);
				}

			}
			foreach (PlayerData playersDatum in offline_players)
			{

				ValuesDictionary valuesDictionary3 = new ValuesDictionary();
				valuesDictionary4.SetValue(playersDatum.PlayerIndex.ToString(CultureInfo.InvariantCulture), valuesDictionary3);
				playersDatum.Save(valuesDictionary3);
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

		public void MakePlayerOffline(PlayerData playerData)
        {
			var componentPlayer = playerData.ComponentPlayer;
			if (componentPlayer != null)
            {
				var mainPlayer = PlayersData.FirstOrDefault(p => p.IsMainPlayer);
				componentPlayer.PlayerData.IsOnline = false;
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
					mainPlayer.GameWidget.messageWidget.AddMsg(componentPlayer.PlayerData.Name + " ÍË³öÓÎÏ·");
				GameManager.Project.RemoveEntity(componentPlayer.Entity, true);
			}
			RemovePlayerData(playerData, false);
			offline_players.Add(playerData);
		}
	}
}
