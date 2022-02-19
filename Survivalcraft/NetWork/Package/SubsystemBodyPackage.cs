using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine;

namespace Game.NetWork.Packages
{
    public class SubsystemBodyPackage:IPackage
    {
        public byte ID => (byte)PacketType.SubsystemBody;
        public byte CreatureId;
        public Vector3 Position;
        public Vector3 Velocity;
        public SubsystemBodyPackage() { }
        public SubsystemBodyPackage(ComponentBody body)
        {
            CreatureId = body.CreatureID;
            Position = body.Position;
            Velocity = body.Velocity;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(CreatureId);
            writer.Write(Position);
            writer.Write(Velocity);
        }
        public void ReadData(PackageStreamReader reader)
        {
            CreatureId = reader.ReadByte();
            Position = reader.ReadVector3();
            Velocity = reader.ReadVector3();
            reader.Project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(CreatureId, (body) => {
                body.Position = Position;
                body.Velocity = Velocity;
            });

        }
    }
}
