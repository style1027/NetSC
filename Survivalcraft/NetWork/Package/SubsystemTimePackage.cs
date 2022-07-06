namespace Game.NetWork.Packages
{
    public class SubsystemTimePackage : IPackage
    {

        public byte ID => (byte)PacketType.SubsystemTime;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public double m_time;

        public SubsystemTimePackage()
        {
        }

        public SubsystemTimePackage(double TotalElapsedGameTime)
        {
            m_time = TotalElapsedGameTime;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_time);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_time = reader.ReadDouble();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var m_info = projectNet.FindSubsystem<SubsystemGameInfo>();
            m_info.TotalElapsedGameTime = m_time;
        }
    }
}
