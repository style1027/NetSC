using Engine;
using GameEntitySystem;
using System;
using TemplatesDatabase;
using Game.NetWork;
namespace Game;

public class SubsystemEggBlockBehavior : SubsystemBlockBehavior
{
    public SubsystemGameInfo m_subsystemGameInfo;

    public SubsystemCreatureSpawn m_subsystemCreatureSpawn;

    public EggBlock m_eggBlock = (EggBlock)BlocksManager.Blocks[118];

    public Random m_random = new Random();

    public override int[] HandledBlocks => new int[0];

    public override bool OnHitAsProjectile(CellFace? cellFace, ComponentBody componentBody, WorldItem worldItem)
    {
        int data = Terrain.ExtractData(worldItem.Value);
        bool isCooked = EggBlock.GetIsCooked(data);
        bool isLaid = EggBlock.GetIsLaid(data);
        if (!isCooked && (m_subsystemGameInfo.WorldSettings.GameMode == GameMode.Creative || m_random.Float(0f, 1f) <= (isLaid ? 0.15f : 1f)))
        {
            int maxCount = 35 * 1000;
            if (m_subsystemCreatureSpawn.Creatures.Count < maxCount)
            {
                EggBlock.EggType eggType = m_eggBlock.GetEggType(data);
                m_subsystemCreatureSpawn.CreateEntity(eggType.TemplateName, worldItem.Position, null, null);
            }
            else
            {
                ((worldItem as Projectile)?.Owner as ComponentPlayer)?.ComponentGui.DisplaySmallMessage("太多生物了", Color.White, blinking: true, playNotificationSound: false);
            }
        }
        return true;
    }

    public override void Load(ValuesDictionary valuesDictionary)
    {
        base.Load(valuesDictionary);
        m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
        m_subsystemCreatureSpawn = Project.FindSubsystem<SubsystemCreatureSpawn>(throwOnError: true);
    }
}
