using System.Collections.Generic;

namespace Game
{
	public class BedrockBlock : CubeBlock
	{
		public const int Index = 1;
        public override IEnumerable<int> GetCreativeValues()
        {
            return new int[] { 1 };
        }
        public override int GetFaceTextureSlot(int face, int value)
        {
            return base.GetFaceTextureSlot(face, value);
        }
        public override string GetDescription(int value)
        {
            return base.GetDescription(value);
        }
    }

}
