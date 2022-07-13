using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GameEntitySystem;

namespace Game.NetWork.Packages
{
    public class ProjectilePackage : IPackage
    {

        public byte ID => (byte)PacketType.Projectile;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public enum ProjectileTailInfo : byte
        {
            None = 0,
            Smoke = 1,
            Fireworks = 2,
            IsOffsetZero = 4
        }

        public int m_value;
        public ProjectileTailInfo m_tailInfo;
        public Engine.Vector3 m_position;
        public Engine.Vector3 m_velocity;
        public Engine.Vector3 m_angularVelocity;
        public Engine.Vector3 m_trailOfffset;
        public ushort m_ownerId;
        public bool m_isFireProjectile;

        public byte m_particlesCount;
        public float m_size;
        public float m_duration;
        public Engine.Color m_color;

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
            writer.WriteEnum(m_tailInfo);
            writer.Write(m_value);
            writer.Write(m_position);
            writer.Write(m_velocity);
            writer.Write(m_trailOfffset);
            writer.Write(m_angularVelocity);
            writer.Write(m_ownerId);
            writer.Write(m_isFireProjectile);
            if (m_tailInfo == ProjectileTailInfo.Smoke)
            {
                writer.Write(m_particlesCount);
                writer.Write(m_size);
                writer.Write(m_duration);
                writer.Write(m_color);
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_tailInfo = reader.ReadEnum<ProjectileTailInfo>();
            m_value = reader.ReadInt32();
            m_position = reader.ReadVector3();
            m_velocity = reader.ReadVector3();
            m_trailOfffset = reader.ReadVector3();
            m_angularVelocity = reader.ReadVector3();
            m_ownerId = reader.ReadUInt16();
            m_isFireProjectile = reader.ReadBoolean();
            if (m_tailInfo == ProjectileTailInfo.Smoke)
            {
                m_particlesCount = reader.ReadByte();
                m_size = reader.ReadSingle();
                m_duration = reader.ReadSingle();
                m_color = reader.ReadColor();
            }

        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystem = projectNet.FindSubsystem<SubsystemProjectiles>();
            ComponentCreature creature = null;
            projectNet.FindEntityById(m_ownerId, (entity) => {
                creature = entity.FindComponent<ComponentCreature>();
            });
            var proj = m_isFireProjectile ? subsystem.FireProjectileNet(m_value, m_position, m_velocity, m_angularVelocity, creature) : subsystem.AddProjectileNet(m_value, m_position, m_velocity, m_angularVelocity, creature);
            if (m_tailInfo == ProjectileTailInfo.Smoke)
            {
                subsystem.AddTrail(proj, m_trailOfffset, new SmokeTrailParticleSystem(m_particlesCount, m_size, m_duration, m_color));
            }
            else if (m_tailInfo == ProjectileTailInfo.Fireworks)
            {
                subsystem.AddTrail(proj, m_trailOfffset, new FireworksTrailParticleSystem());
            }
            if (isServer)
            {
                netNode.QueuePackage(this);
            }
        }
    }
}
