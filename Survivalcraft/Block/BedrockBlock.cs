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
        public override IEnumerable<int> GetCreativeValues()
        {
            return new int[] { Terrain.MakeBlockValue(Index,0,1) };
        }
        public override BlockDigMethod GetDigMethod(int value)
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
        public override void OnBlockPlaced(ComponentMiner miner, int x, int y, int z, int newValue)
        {
            int id = Terrain.ExtractData(newValue);
            var player = miner.ComponentPlayer;
            var orign = Terrain.ToChunk(x, z) * 16;
            if (player != null && id == 1)
            {
                if (!SubsystemBedrockBlockBehavior.Territories.TryGetValue(player.PlayerData.PlayerGUID, out Territoriy territoriy))
                {
                    //检测是否会碰撞
                    foreach (var item in SubsystemBedrockBlockBehavior.Territories)
                    {
                        if (Vector2.DistanceSquared(new Vector2(item.Value.Origin), new Vector2(orign)) <= 16 * SubsystemBedrockBlockBehavior.TerritoriySize)
                        {
                            miner.ComponentPlayer.ComponentGui.DisplaySmallMessage("范围内有其它玩家领地，生效失败!", Color.Red, false, true);
                            return;
                        }
                    }
                    territoriy = new Territoriy();
                    territoriy.OwnerGuid = player.PlayerData.PlayerGUID;
                    SubsystemBedrockBlockBehavior.Territories.Add(player.PlayerData.PlayerGUID, territoriy);
                }
                territoriy.OwnChunkCoord = new Point3(x, y, z);
                territoriy.Origin = orign;
            }

        }
        public override string GetDescription(int value)
        {
            int id = Terrain.ExtractData(value);
            switch (id)
            {
                case 1: { return "放置后可拥有该方块周围3x3区块的挖掘放置权限，每个玩家仅能拥有一个领地石，若放置多个，以最后放置的为准"; }
                default: return base.GetDescription(value);
            }
        }
    }

}
