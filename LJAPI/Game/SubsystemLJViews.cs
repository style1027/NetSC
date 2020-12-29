using System;
using System.Collections.Generic;
using System.Linq;

using TemplatesDatabase;

namespace Game
{
	public class SubsystemLJViews : SubsystemViews
	{
		private SubsystemRemotePlayers subsystemRemotePlayers_;

		protected override void Load(ValuesDictionary valuesDictionary)
		{
			var players = base.Project.FindSubsystem<SubsystemPlayers>(throwOnError: true);
			this.SetField("m_subsystemPlayers", players);
			this.SetProperty("SubsystemTerrain", base.Project.FindSubsystem<SubsystemTerrain>(throwOnError: true));
			this.SetProperty("GamesWidget", valuesDictionary.GetValue<GamesWidget>("GamesWidget"));

			subsystemRemotePlayers_ = Project.FindSubsystem<SubsystemRemotePlayers>(true);

			players.PlayerAdded += delegate (PlayerData playerData)
			{
				if (subsystemRemotePlayers_.IsMainPlayer(playerData))
				{
					AddMainPlayer(playerData);
				}
				else
				{
					this.InvokeMethod("AddViewForPlayer", playerData);
				}
			};
			players.PlayerRemoved += delegate (PlayerData playerData)
			{
				if (playerData.View != null)
				{
					this.InvokeMethod("RemoveView", playerData.View);
				}
			};
			var mainPlayer = players.PlayersData.FirstOrDefault((d) => subsystemRemotePlayers_.IsMainPlayer(d));
			if (mainPlayer != null)
			{
				mainPlayer.InputDevice = WidgetInputDevice.All;
				this.InvokeMethod("AddViewForPlayer", mainPlayer);
				foreach (PlayerData p in players.PlayersData)
				{
					if (p != mainPlayer)
					{
						p.InputDevice = WidgetInputDevice.None;
						this.InvokeMethod("AddViewForPlayer", p);
					}
				}
			}
			else
			{
				foreach (PlayerData playersDatum in players.PlayersData)
				{
					this.InvokeMethod("AddViewForPlayer", playersDatum);
				}
			}
		}

		private void AddMainPlayer(PlayerData mainPlayer)
		{
			foreach (var v in Views)
			{
				this.InvokeMethod("RemoveView", v);
			}
			mainPlayer.InputDevice = WidgetInputDevice.All;
			this.InvokeMethod("AddViewForPlayer", mainPlayer);
			foreach (PlayerData p in Project.FindSubsystem<SubsystemPlayers>().PlayersData)
			{
				if (p != mainPlayer)
				{
					p.InputDevice = WidgetInputDevice.None;
					this.InvokeMethod("AddViewForPlayer", p);
				}
			}
		}
	}
}
