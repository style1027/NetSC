using Engine;

namespace Game
{

	public class PoplarLeavesBlock : DeciduousLeavesBlock
	{
		public const int Index = 263;

		public PoplarLeavesBlock()
			: base(0.97f, 0.17f, 0.52f, 0.84f, BlockColorsMap.PoplarLeavesColorsMap, new Color(220, 130, 20), new Color(255, 190, 60), 1.5f)
		{
		}

        public override int GetFaceTextureSlot(int face, int value)
        {
            Season season = DeciduousLeavesBlock.GetSeason(Terrain.ExtractData(value));
            switch (season)
            {
                case Season.Winter:
                    return 106;
                case Season.Spring:
                    return 107;
                default:
                    return base.GetFaceTextureSlot(face, value);
            }
        }
    }
}