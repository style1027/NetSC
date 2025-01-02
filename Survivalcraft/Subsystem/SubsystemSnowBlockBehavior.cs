using Game;
using System.Collections.Generic;
using Engine;
using Engine.Graphics;
namespace Game
{
    public class FallenLeavesBlock : CubeBlock//落叶方块暂时和子系统合并在一起
    {
        public const int Index = 261;

        private const float m_height = 0.0625f;

        private BoundingBox[] m_collisionBoxes = new BoundingBox[1]
        {
        new BoundingBox(new Vector3(0f, 0f, 0f), new Vector3(1f, 0.0625f, 1f))
        };

        public override void GenerateTerrainVertices(BlockGeometryGenerator generator, TerrainGeometry geometry, int value, int x, int y, int z)
        {
            Color sideColor = new Color(180, 170, 160);
            Color color = GetColor(x, y, z);
            Color color2 = GetColor(x, y, z + 1);
            Color color3 = GetColor(x + 1, y, z);
            Color color4 = GetColor(x + 1, y, z + 1);
            generator.GenerateCubeVertices(this, value, x, y, z, 0.0625f, 0.0625f, 0.0625f, 0.0625f, sideColor, color, color3, color4, color2, -1, geometry.AlphaTestSubsetsByFace);
        }

        public override void DrawBlock(PrimitivesRenderer3D primitivesRenderer, int value, Color color, float size, ref Matrix matrix, DrawBlockEnvironmentData environmentData)
        {
            BlocksManager.DrawCubeBlock(primitivesRenderer, value, new Vector3(size), 0.0625f, ref matrix, color, color, environmentData);
        }

        public override BlockDebrisParticleSystem CreateDebrisParticleSystem(SubsystemTerrain subsystemTerrain, Vector3 position, int value, float strength)
        {
            Color color = GetColor(Terrain.ToCell(position.X), Terrain.ToCell(position.Y), Terrain.ToCell(position.Z));
            return new BlockDebrisParticleSystem(subsystemTerrain, position, strength, DestructionDebrisScale, color, GetFaceTextureSlot(4, value));
        }

        public override void GetDropValues(SubsystemTerrain subsystemTerrain, int oldValue, int newValue, int toolLevel, List<BlockDropValue> dropValues, out bool showDebris)
        {
            showDebris = true;
        }

        public override BoundingBox[] GetCustomCollisionBoxes(SubsystemTerrain terrain, int value)
        {
            return m_collisionBoxes;
        }

        private static Color GetColor(int x, int y, int z)
        {
            uint num = (uint)MathUtils.Hash(x + y * 59 + z * 2411);
            return Color.Lerp(new Color(128, 110, 110), new Color(255, 255, 220), (float)num / 4.2949673E+09f);
        }
    }
    public class SubsystemSnowBlockBehavior : SubsystemBlockBehavior//new
	{
		public override int[] HandledBlocks => new int[1]
		{
			61
		};

		public override void OnNeighborBlockChanged(int x, int y, int z, int neighborX, int neighborY, int neighborZ)
		{
			if (!CanSupportSnow(SubsystemTerrain.Terrain.GetCellValue(x, y - 1, z)))
			{
                SubsystemTerrain.DestroyCell(0, x, y, z, 0, noDrop: false, noParticleSystem: false);
			}
		}

		public static bool CanSupportSnow(int value)
		{
			int num = Terrain.ExtractContents(value);
			Block block = BlocksManager.Blocks[num];
			if (block.IsTransparent)
			{
				return block is LeavesBlock;
			}
			return true;
		}
        public static bool CanBeReplacedBySnow(int value)
        {
            int num = Terrain.ExtractContents(value);
            return BlocksManager.Blocks[num] is FallenLeavesBlock;//new 新增落叶方块
        }
    }
}
