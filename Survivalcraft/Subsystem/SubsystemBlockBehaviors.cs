using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using TemplatesDatabase;

namespace Game;

public class SubsystemBlockBehaviors : Subsystem
{
    public SubsystemBlockBehavior[][] m_blockBehaviorsByContents;

    public List<SubsystemBlockBehavior> m_blockBehaviors = new List<SubsystemBlockBehavior>();

    public ReadOnlyList<SubsystemBlockBehavior> BlockBehaviors => new ReadOnlyList<SubsystemBlockBehavior>(m_blockBehaviors);

    public SubsystemBlockBehavior[] GetBlockBehaviors(int contents, ComponentMiner miner = null, Point3? point = null)
    {
        if (point.HasValue)
        {
            if (SubsystemBedrockBlockBehavior.CheckIsInTerritoriy(point.Value.X, point.Value.Z, out Territoriy territoriy))
            {
                if (miner == null || !SubsystemBedrockBlockBehavior.AllowPlayerAction(miner.ComponentPlayer, territoriy))
                {
                    if (!territoriy.AllowBlockBehavior)
                    {
                        miner?.ComponentPlayer.ComponentGui.DisplaySmallMessage("你在这里没有方块行为权限", Color.Yellow, false, true);
                        return new SubsystemBlockBehavior[0];
                    }
                }
            }
        }
        return m_blockBehaviorsByContents[contents];
    }

    public override void Load(ValuesDictionary valuesDictionary)
    {
        m_blockBehaviorsByContents = new SubsystemBlockBehavior[BlocksManager.Blocks.Length][];
        var dictionary = new Dictionary<int, List<SubsystemBlockBehavior>>();
        for (int i = 0; i < m_blockBehaviorsByContents.Length; i++)
        {
            dictionary[i] = new List<SubsystemBlockBehavior>();
            string[] array = BlocksManager.Blocks[i].Behaviors.Split(new char[1]
            {
                ','
            }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string text in array)
            {
                SubsystemBlockBehavior item = Project.FindSubsystem<SubsystemBlockBehavior>(text.Trim(), throwOnError: true);
                dictionary[i].Add(item);
            }
        }
        foreach (SubsystemBlockBehavior item2 in Project.FindSubsystems<SubsystemBlockBehavior>())
        {
            m_blockBehaviors.Add(item2);
            int[] handledBlocks = item2.HandledBlocks;
            foreach (int key in handledBlocks)
            {
                dictionary[key].Add(item2);
            }
        }
        for (int k = 0; k < m_blockBehaviorsByContents.Length; k++)
        {
            m_blockBehaviorsByContents[k] = dictionary[k].ToArray();
        }
    }
}
