using Engine;
namespace Game.NetWork.Packages
{
    public class ProjectilePackage : IPackage
    {
        public byte ID => (byte)PackageType.Projectile;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;
        public enum ProjectileTailInfo : byte
        {
            None = 0,
            Smoke = 1,
            Fireworks = 2,
            IsOffsetZero = 4
        }

        public int m_value;
        public Vector3 m_position;
        public Vector3 m_velocity;
        public Vector3 m_angularVelocity;
        public Vector3 m_trailOfffset;
        public ushort m_ownerId;
        public bool m_isFireProjectile;

        public byte m_particlesCount;
        public float m_size;
        public float m_duration;
        public Color m_color;

        public ProjectilePackage()
        {
        }
        public ProjectilePackage(Projectile projectile)
        {
            m_value = projectile.Value;
            m_position = projectile.Position;
            m_velocity = projectile.Velocity;
            m_trailOfffset = projectile.TrailOffset;
            m_angularVelocity = projectile.AngularVelocity;
            m_ownerId = projectile.Owner == null ? (ushort)0 : projectile.Owner.Entity.EntityId;
            m_isFireProjectile = projectile.IsFireProjectile;
            if (projectile.TrailParticleSystem is SmokeTrailParticleSystem smokeTrail)
            {
                m_particlesCount = (byte)smokeTrail.Particles.Length;
                m_size = smokeTrail.m_size;
                m_duration = smokeTrail.m_duration;
                m_color = smokeTrail.m_color;
            }
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_value);
            writer.Write(m_position);
            writer.Write(m_velocity);
            writer.Write(m_trailOfffset);
            writer.Write(m_angularVelocity);
            writer.Write(m_ownerId);
            writer.Write(m_isFireProjectile);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_value = reader.ReadInt32();
            m_position = reader.ReadVector3();
            m_velocity = reader.ReadVector3();
            m_trailOfffset = reader.ReadVector3();
            m_angularVelocity = reader.ReadVector3();
            m_ownerId = reader.ReadUInt16();
            m_isFireProjectile = reader.ReadBoolean();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystem = projectNet.FindSubsystem<SubsystemProjectiles>();
            ComponentCreature creature = null;
            if (m_ownerId != 0)
            {
                projectNet.FindEntityById(m_ownerId, (entity) => {
                    creature = entity.FindComponent<ComponentCreature>();
                });
            }
            var proj = m_isFireProjectile ? subsystem.FireProjectileNet(m_value, m_position, m_velocity, m_angularVelocity, creature) : subsystem.AddProjectileNet(m_value, m_position, m_velocity, m_angularVelocity, creature);
            if (isServer)
            {
                netNode.QueuePackage(this);
            }
        }
    }
}
