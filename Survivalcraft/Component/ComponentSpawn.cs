using GameEntitySystem;
using System;
using TemplatesDatabase;

namespace Game;

public class ComponentSpawn : Component, IUpdateable
{
    public SubsystemGameInfo m_subsystemGameInfo;

    public ComponentFrame ComponentFrame { get; set; }

    public ComponentCreature ComponentCreature { get; set; }

    public bool AutoDespawn { get; set; }

    public bool IsDespawning => DespawnTime.HasValue;

    public double SpawnTime { get; set; }

    public double? DespawnTime { get; set; }

    public float _SpawnDuration;

    public float SpawnDuration { get; set; }

    public float DespawnDuration { get; set; }

    public UpdateOrder UpdateOrder => UpdateOrder.Default;

    public event Action<ComponentSpawn> Despawned;

    public ComponentBody Body;

    public bool ConstantSpawn;

    public void Despawn()
    {
        if (!DespawnTime.HasValue)
        {
            DespawnTime = m_subsystemGameInfo.TotalElapsedGameTime;
        }
    }

    public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap)
    {
        Body = Entity.FindComponent<ComponentBody>();
        m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
        ComponentFrame = Entity.FindComponent<ComponentFrame>(throwOnError: true);
        ComponentCreature = Entity.FindComponent<ComponentCreature>();
        AutoDespawn = valuesDictionary.GetValue<bool>("AutoDespawn");
        double value = valuesDictionary.GetValue<double>("SpawnTime");
        double value2 = valuesDictionary.GetValue<double>("DespawnTime");
        //解决客户端动物隐形问题
        if (NetWork.CommonLib.WorkType == NetWork.WorkType.Client) SpawnDuration = 0f;
        else SpawnDuration = 2f;
        DespawnDuration = 2f;
        SpawnTime = (value < 0.0) ? m_subsystemGameInfo.TotalElapsedGameTime : value;
        DespawnTime = (value2 >= 0.0) ? new double?(value2) : null;
    }

    public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap)
    {
        valuesDictionary.SetValue("SpawnTime", SpawnTime);
        if (DespawnTime.HasValue && ComponentCreature != null && ComponentCreature.ComponentHealth.Health <= 0.0f)
        {
            valuesDictionary.SetValue("DespawnTime", DespawnTime.Value);
        }
    }

    public void Update(float dt)
    {
        if (DespawnTime.HasValue && m_subsystemGameInfo.TotalElapsedGameTime >= DespawnTime.Value + DespawnDuration)
        {
            //Console.WriteLine($"remove entity : {Entity.EntityId}");
            Project.RemoveEntity(Entity, disposeEntity: true);
            Despawned?.Invoke(this);
        }
    }
}
