using System.Collections.Generic;
using Engine;
namespace Game
{
	public class BedrockBlock : CubeBlock
	{
		public const int Index = 1;

        private string[] needIngredians = null;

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

        public override CraftingRecipe GetAdHocCraftingRecipe(SubsystemTerrain subsystemTerrain, string[] ingredients, float heatLevel, ComponentPlayer player)
        {
            if (player != null)
            {
                int needDay = 10;
                int day = (int)((player.Project.FindSubsystem<SubsystemGameInfo>().TotalElapsedGameTime - player.PlayerData.FirstSpawnTime) / 1200.0);
                bool flag = true;
                for (int i = 0; i < 9; i++)
                {
                    if (ingredients[i] != needIngredians[i]) { flag = false; break; }
                }
                if (flag)
                {
                    if (day < needDay)
                    {
                        player.ComponentGui.DisplaySmallMessage($"需要生存天数大于{needDay}天才能制作领地石，当前生存{day}天", Color.Red, false, true);
                        return null;
                    }
                    else
                    {
                        return new CraftingRecipe() { ResultValue = Terrain.MakeBlockValue(Index, 0, 1), ResultCount = 1, Ingredients = needIngredians };
                    }
                }
            }
            return null;
        }
        public override IEnumerable<CraftingRecipe> GetProceduralCraftingRecipes()
        {
            if (needIngredians == null)
            {
                needIngredians = new string[]{
                    BlocksManager.Blocks[CopperIngotBlock.Index].CraftingId, BlocksManager.Blocks[DiamondChunkBlock.Index].CraftingId, BlocksManager.Blocks[IronIngotBlock.Index].CraftingId,
                    BlocksManager.Blocks[CopperIngotBlock.Index].CraftingId, BlocksManager.Blocks[DiamondChunkBlock.Index].CraftingId, BlocksManager.Blocks[IronIngotBlock.Index].CraftingId,
                    BlocksManager.Blocks[GraniteBlock.Index].CraftingId, BlocksManager.Blocks[GraniteBlock.Index].CraftingId, BlocksManager.Blocks[GraniteBlock.Index].CraftingId
                };
                for (int i = 0; i < needIngredians.Length; i++)
                {
                    needIngredians[i] = needIngredians[i] + ":0";
                }
            }
            return new CraftingRecipe[] { new CraftingRecipe() { ResultValue = Terrain.MakeBlockValue(Index, 0, 1), ResultCount = 1, Ingredients = needIngredians, IsAdHocCraftingRecipe = true } };
        }
        public override int GetMaxStacking(int value)
        {
            int id = Terrain.ExtractData(value);
            switch (id)
            {
                case 1: { return 1; }
                default: return MaxStacking;
            }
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

        public override void GetDropValues(SubsystemTerrain subsystemTerrain, int oldValue, int newValue, int toolLevel, List<BlockDropValue> dropValues, out bool showDebris)
        {
            base.GetDropValues(subsystemTerrain, oldValue, newValue, toolLevel, dropValues, out showDebris);
            if (oldValue == Terrain.MakeBlockValue(Index, 0, 1))
            {
                dropValues.Clear();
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
