using Engine;
using GameEntitySystem;
using System;
using TemplatesDatabase;

namespace Game
{
	public class ComponentBlockEntity : Component
	{
        public Point3 Coordinates { get; set; }
        public Guid Owner { get; set; }
        private SubsystemPlayers SubPlayers;

        public PlayerData OwnPlayerData
        {
            get
            {
                var p = SubPlayers.PlayersData.Find(x => x.PlayerGUID == Owner);
                if (p == null)
                {
                    p = SubPlayers.m_offlinePlayers.Find(x => x.PlayerGUID == Owner);
                }
                return p;
            }
        }

        public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap)
		{
            SubPlayers = Project.FindSubsystem<SubsystemPlayers>();
            Coordinates = valuesDictionary.GetValue("Coordinates", Coordinates);
            Owner = valuesDictionary.GetValue("Owner", Owner);
        }

        public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap)
		{
            valuesDictionary.SetValue("Coordinates", Coordinates);
            valuesDictionary.SetValue("Owner", Owner);
        }
    }
}
