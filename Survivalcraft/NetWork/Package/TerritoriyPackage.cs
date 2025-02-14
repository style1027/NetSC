using System;
namespace Game.NetWork.Packages
{
    public class TerritoriyPackage:IPackage
    {
        public byte ID => (byte)PackageType.Territoriy;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public Guid m_guid;
        public bool m_allowPlace;
        public bool m_allowDig;
        public bool m_applyToFirend;
        public bool m_allowBehavior;
        public bool m_isVisible;
        public TerritoriyPackage()
        {
        }

        public TerritoriyPackage(Territoriy territoriy)
        {
            m_guid = territoriy.OwnerGuid;
            m_allowBehavior = territoriy.AllowBlockBehavior;
            m_allowDig = territoriy.AllowDig;
            m_allowPlace = territoriy.AllowPlace;
            m_applyToFirend = territoriy.ApplyToFirend;
            m_isVisible = territoriy.IsVisible;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_guid);
            byte flag = 0;
            if (m_allowBehavior) flag |= 1;
            if (m_allowDig) flag |= 2;
            if (m_allowPlace) flag |= 4;
            if (m_applyToFirend) flag |= 8;
            if (m_isVisible) flag |= 16;
            writer.Write(flag);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_guid = reader.ReadGuid();
            byte flag = reader.ReadByte();
            if ((flag & 1) == 1) m_allowBehavior = true;
            if (((flag >> 1) & 1) == 1) m_allowDig = true;
            if (((flag >> 2) & 1) == 1) m_allowPlace = true;
            if (((flag >> 3) & 1) == 1) m_applyToFirend = true;
            if (((flag >> 4) & 1) == 1) m_isVisible = true;
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            if (SubsystemBedrockBlockBehavior.Territories.TryGetValue(m_guid, out Territoriy territoriy))
            {
                //territoriy.AllowBlockBehavior = m_allowBehavior;
                territoriy.AllowDig = m_allowDig;
                territoriy.AllowPlace = m_allowPlace;
                territoriy.ApplyToFirend = m_applyToFirend;
                territoriy.IsVisible = m_isVisible;
                if (isServer)
                {
                    Except = From;
                    netNode.QueuePackage(this);
                }
            }
        }
    }
}
