using System.Collections.Generic;
using Engine;
namespace Game.NetWork.Packages
{
    public class PistonBlockPackage : IPackage
    {
        public enum ActionType
        {
            StartPiston,
            StopPiston
        }
        public byte ID => (byte)PacketType.PistonBlock;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public Point3 m_position;
        public byte m_length;
        public ActionType m_actionType;

        public PistonBlockPackage()
        {
        }

        public PistonBlockPackage(Point3 position, byte length, ActionType actionType)
        {
            m_position = position;
            m_length = length;
            m_actionType = actionType;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_position);
            writer.Write(m_length);
            writer.WriteEnum(m_actionType);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_position = reader.ReadPoint3();
            m_length = reader.ReadByte();
            m_actionType = reader.ReadEnum<ActionType>();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            SubsystemPistonBlockBehavior pistonBlockBehavior = projectNet.FindSubsystem<SubsystemPistonBlockBehavior>();
            if (m_actionType == ActionType.StartPiston) pistonBlockBehavior.MovePistonNet(m_position, m_length);
            else if (m_actionType == ActionType.StopPiston) pistonBlockBehavior.StopPistonNet(m_position);
        }
    }
}
