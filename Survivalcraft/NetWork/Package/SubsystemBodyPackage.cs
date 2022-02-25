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
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client.State RequireState => Client.State.Playing;

        public byte CreatureId;
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;

        public SubsystemBodyPackage()
        {

        }
        public SubsystemBodyPackage(ComponentBody body)
        {
            CreatureId = body.CreatureID;
            Position = body.Position;
            Velocity = body.Velocity;
            Rotation = body.Rotation;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(CreatureId);
            writer.Write(Position);
            writer.Write(Velocity);
            writer.Write(Rotation);
        }
        public void ReadData(PackageStreamReader reader)
        {
            CreatureId = reader.ReadByte();
            Position = reader.ReadVector3();
            Velocity = reader.ReadVector3();
            Rotation = reader.ReadQuaternion();
            reader.Project.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(CreatureId, (body) => {
                body.m_position = Position;
                body.m_velocity = Velocity;
                body.m_rotation = Rotation;
            });

        }
    }
}
