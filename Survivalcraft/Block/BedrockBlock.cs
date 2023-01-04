using System.Collections.Generic;
using Engine;
namespace Game
{
	public class BedrockBlock : CubeBlock
	{
		public const int Index = 1;
        public override void Initialize()
        {
            base.Initialize();
            IsPlaceable = true;
            CraftingId = "BedrockBlock";
        }
        public override int GetFaceTextureSlot(int face, int value)
        {
            int id = Terrain.ExtractData(value);
            switch (id)
            {
                case 1: return 255;
            }
            return base.GetFaceTextureSlot(face, value);
        }
        public override IEnumerable<int> GetCreativeValues()
        {
            return new int[] { Terrain.MakeBlockValue(Index,0,1) };
        }
        public override BlockDigMethod GetBlockDigMethod(int value)
        {
            int id = Terrain.ExtractData(value);
            switch (id)
            {
                case 1: { return BlockDigMethod.Quarry; }
                default: return BlockDigMethod.None;
            }
        }
        public override IEnumerable<CraftingRecipe> GetProceduralCraftingRecipes()
        {
            return new CraftingRecipe[] {
                new CraftingRecipe(){ ResultValue=Terrain.MakeBlockValue(Index,0,1),ResultCount=1,Ingredients=new string[]{ "granite", "granite", "granite", "granite", "granite", "granite", "granite", "granite", "granite" } }
            };
        }

        public override float GetDigResilience(int value)
        {
            int id = Terrain.ExtractData(value);
            switch (id)
            {
                case 1: { return 12f; }
                default: return float.PositiveInfinity;
            }
        }
        public override string GetDisplayName(SubsystemTerrain subsystemTerrain, int value)
        {
            int id = Terrain.ExtractData(value);
            switch (id)
            {
                case 1: { return "领地石"; }
                default: return base.GetDisplayName(subsystemTerrain, value);
            }
        }
        public override BlockPlacementData GetPlacementValue(SubsystemTerrain subsystemTerrain, ComponentMiner componentMiner, int value, TerrainRaycastResult raycastResult)
        {
            int id = Terrain.ExtractData(value);
            switch (id)
            {
                case 1: { return new BlockPlacementData() { Value=value,CellFace=raycastResult.CellFace}; }
                default: return base.GetPlacementValue(subsystemTerrain, componentMiner, value, raycastResult);
            }
        }

        public override string GetDescription(int value)
        {
            int id = Terrain.ExtractData(value);
            switch (id)
            {
                case 1: { return "放置后可拥有该方块周围1x1区块的挖掘放置权限，每个玩家仅能拥有一个领地石，若放置多个，以最后放置的为准"; }
                default: return base.GetDescription(value);
            }
        }
    }

}
