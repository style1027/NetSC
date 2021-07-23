using Engine;
using Game.NetWork;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Linq;
using TemplatesDatabase;

namespace Game
{
	public class SubsystemGameWidgets : Subsystem, IUpdateable
	{
		public const int MaxMassageCount = 200;

		public SubsystemPlayers m_subsystemPlayers;

		public List<GameWidget> m_gameWidgets = new List<GameWidget>();

		public GameWidget mainPlayerWidget;

		public GamesWidget GamesWidget
		{
			get;
			set;
		}

		public ReadOnlyList<GameWidget> GameWidgets
		{
			get
			{
				return new ReadOnlyList<GameWidget>(m_gameWidgets);
			}
		}

		public SubsystemTerrain SubsystemTerrain
		{
			get;
			set;
		}

		public UpdateOrder UpdateOrder => UpdateOrder.Views;

		private Queue<string> m_playerMessages = new Queue<string>();

		public List<string> PlayerMessages => new List<string>(m_playerMessages);

		public event Action<string> OnMessageRecieved;

		public void AddMessage(string msg, byte? cid = null)
        {
			if (CommonLib.WorkType == WorkType.Client && cid == CommonLib.Net.Self.ID)
            {
				CommonLib.Net.SendPackage(PackageFlag.ClientAddMessage, w =>
				{
					w.Put(msg);
				});
            }
			else if (CommonLib.WorkType == WorkType.Server)
            {
				var reply = CommonLib.Net.MakePackage(PackageFlag.AddMessage, w =>
				{
					w.Put(cid ?? 255);
					w.Put(msg);
				});
				CommonLib.Net.SendToAllExcept(reply, cid);
			}
			if (cid.HasValue)
            {
				var name = m_subsystemPlayers.PlayersData.FirstOrDefault(pd => pd.PlayerGUID == CommonLib.Net.GetClientByID(cid.Value)?.GUID)?.Name;
				if (name != null)
				{
					AddNetMessage($"[{name}] {msg}");
				}
				else
                {
					AddNetMessage(msg);
				}
			}
			else
            {
				AddNetMessage(msg);
			}
		}

		public void AddNetMessage(string msg)
        {
			Log.Information(msg);
			while (m_playerMessages.Count >= MaxMassageCount)
				m_playerMessages.Dequeue();
			m_playerMessages.Enqueue(msg);
			OnMessageRecieved?.Invoke(msg);
        }

		public float CalculateSquaredDistanceFromNearestView(Vector3 p)
		{
			float num = float.MaxValue;
			foreach (GameWidget gameWidget in m_gameWidgets)
			{
				float num2 = Vector3.DistanceSquared(p, gameWidget.ActiveCamera.ViewPosition);
				if (num2 < num)
				{
					num = num2;
				}
			}
			return num;
		}

		public float CalculateDistanceFromNearestView(Vector3 p)
		{
			return MathUtils.Sqrt(CalculateSquaredDistanceFromNearestView(p));
		}

		public void Update(float dt)
		{
			foreach (GameWidget gameWidget in GameWidgets)
			{
				gameWidget.ActiveCamera.Update(Time.FrameDuration);
			}
		}

		public override void Load(ValuesDictionary valuesDictionary)
		{
			m_subsystemPlayers = Project.FindSubsystem<SubsystemPlayers>(throwOnError: true);
			SubsystemTerrain = Project.FindSubsystem<SubsystemTerrain>(throwOnError: true);
			m_subsystemPlayers.PlayerAdded += delegate(PlayerData playerData)
			{
				AddGameWidgetForPlayer(playerData);
			};
			m_subsystemPlayers.PlayerRemoved += delegate(PlayerData playerData)
			{
				if (playerData.GameWidget != null)
				{
					RemoveGameWidget(playerData.GameWidget);
				}
			};
			GamesWidget = valuesDictionary.GetValue<GamesWidget>("GamesWidget");
			foreach (PlayerData playersDatum in m_subsystemPlayers.PlayersData)
			{
				AddGameWidgetForPlayer(playersDatum);
			}
			var listDict = valuesDictionary.GetValue<ValuesDictionary>("Messages", null);
			if (CommonLib.WorkType == WorkType.Client && listDict != null)
            {
				foreach (var pair in listDict)
                {
					if (pair.Value is string msg)
                    {
						AddMessage(msg);
                    }
                }
            }
		}

        public override void Save(ValuesDictionary valuesDictionary)
        {
			if (CommonLib.WorkType == WorkType.Server)
			{
				var listDict = new ValuesDictionary();
				var msgs = PlayerMessages;
				for (int i = 0; i < msgs.Count; i++)
				{
					listDict.Add(i.ToString(), msgs[i]);
				}
				valuesDictionary.Add("Messages", listDict);
			}
        }

        public override void Dispose()
		{
			GameWidget[] array = GameWidgets.ToArray();
			foreach (GameWidget gameWidget in array)
			{
				RemoveGameWidget(gameWidget);
				gameWidget.Dispose();
			}
		}

		public void AddGameWidgetForPlayer(PlayerData playerData)
		{
			var gameWidget = CommonLib.WorkType != WorkType.Local ? new GameWidget(playerData, 0) : new GameWidget(playerData, playerData.PlayerIndex);
			m_gameWidgets.Add(gameWidget);
			GamesWidget.Children.Add(gameWidget);
			if (playerData.IsMainPlayer)
				mainPlayerWidget = gameWidget;
		}

		public void RemoveGameWidget(GameWidget gameWidget)
		{
			m_gameWidgets.Remove(gameWidget);
			GamesWidget.Children.Remove(gameWidget);
			if (gameWidget == mainPlayerWidget)
				mainPlayerWidget = null;
		}
	}
}
