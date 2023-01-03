namespace Game.NetWork.Packages
{
    public class ComponentSicknessPackage : IPackage
    {
        public byte ID => (byte)PacketType.ComponentSickness;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;
        public enum EventType
        {
            SyncStat,
            NauseaEffect
        }

        public float m_sicknessDuration;

        public bool m_isNausea;

        public EventType m_eventType;

        public ushort entityId;

        public ComponentSicknessPackage()
        {

        }
        public ComponentSicknessPackage(ComponentSickness sickness)
        {
            entityId = sickness.Entity.EntityId;
            m_sicknessDuration = sickness.m_sicknessDuration;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(entityId);
            writer.Write(m_sicknessDuration);
        }
        public void ReadData(PackageStreamReader reader)
        {
            entityId = reader.ReadUInt16();
            m_sicknessDuration = reader.ReadSingle();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            projectNet.FindEntityById(entityId, (entity) => {
                var sickness = entity.FindComponent<ComponentSickness>();
                if (sickness != null)
                {
                    sickness.m_sicknessDuration = m_sicknessDuration;
                    if (m_sicknessDuration > 0f) sickness.NauseaEffect();
                }
            });
        }
    }
}
