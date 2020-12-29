using System;
using System.Collections.Generic;
using System.Text;

using Engine;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game
{
    // server only
    public class SubsystemPlayerBrains : Subsystem, IUpdateable
    {
        private SubsystemRemotePlayers players_;
        private Dictionary<int, PlayerBrain> playerBrains_ = new Dictionary<int, PlayerBrain>();

        public int UpdateOrder => 0;

        public void Update(float dt)
        {
            foreach (var brain in playerBrains_.Values)
            {
                brain.Update(dt);
            }
        }

        protected override void OnEntityAdded(Entity entity)
        {
            var p = entity.FindComponent<ComponentPlayer>();
            if (p != null && !players_.IsMainPlayer(p.PlayerData))
            {
                var player = entity.FindComponent<ComponentPlayer>();
                playerBrains_.Add(player.PlayerData.PlayerIndex, new PlayerBrain(player, Project));
                Log.Information("new player brain added");
            }
        }

        protected override void Load(ValuesDictionary valuesDictionary)
        {
            players_ = Project.FindSubsystem<SubsystemRemotePlayers>(true);
        }
    }
}
