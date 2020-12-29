using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using TemplatesDatabase;

namespace Game
{
	public class SubsystemLJBlockBehaviors : SubsystemBlockBehaviors
	{
		protected override void Load(ValuesDictionary valuesDictionary)
		{
			var blockBehaviorsByContents = new SubsystemBlockBehavior[BlocksManager.Blocks.Length][];
			Dictionary<int, List<SubsystemBlockBehavior>> dictionary = new Dictionary<int, List<SubsystemBlockBehavior>>();
			for (int i = 0; i < blockBehaviorsByContents.Length; i++)
			{
				dictionary[i] = new List<SubsystemBlockBehavior>();
				//string[] array = BlocksManager.Blocks[i].Behaviors.Split(new char[1]
				//{
				//	','
				//}, StringSplitOptions.RemoveEmptyEntries);
				//foreach (string text in array)
				//{
				//	SubsystemBlockBehavior item = base.Project.FindSubsystem<SubsystemBlockBehavior>(text.Trim(), throwOnError: true);
				//	dictionary[i].Add(item);
				//}
			}
			var blockBehaviors = this.GetField("m_blockBehaviors") as List<SubsystemBlockBehavior>;
			foreach (SubsystemBlockBehavior item2 in base.Project.FindSubsystems<SubsystemBlockBehavior>())
			{
				blockBehaviors.Add(item2);
				int[] handledBlocks = item2.HandledBlocks;

				foreach (int key in handledBlocks)
				{
					dictionary[key].Add(item2);
				}
			}
			for (int k = 0; k < blockBehaviorsByContents.Length; k++)
			{
				blockBehaviorsByContents[k] = dictionary[k].ToArray();
			}
			this.SetField("m_blockBehaviorsByContents", blockBehaviorsByContents);
		}
	}
}
