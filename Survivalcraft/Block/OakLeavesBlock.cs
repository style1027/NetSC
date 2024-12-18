using Engine;

namespace Game
{

    public class OakLeavesBlock : DeciduousLeavesBlock
    {
        public const int Index = 12;

        public OakLeavesBlock()
            : base(0f, 0.25f, 0.54f, 0.85f, BlockColorsMap.OakLeavesColorsMap, new Color(230, 80, 0), new Color(255, 130, 20), 2f)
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