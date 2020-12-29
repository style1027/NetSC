using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

using LiteNetLib;

using GameEntitySystem;
using TemplatesDatabase;

namespace Game
{
    public class ComponentRemoteControlledBehavior : ComponentBehavior, IUpdateable
    {
        private SubsystemRemotePlayers subsystemRemotePlayers_;
        private ComponentBody componentBody_;

        public override float ImportanceLevel => 100;

        public int UpdateOrder => 0;

        public void Update(float dt)
        {
            throw new NotImplementedException();
        }

        protected override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap)
        {
            subsystemRemotePlayers_ = Project.FindSubsystem<SubsystemRemotePlayers>(true);
            componentBody_ = Entity.FindComponent<ComponentBody>(true);
        }


    }
}
