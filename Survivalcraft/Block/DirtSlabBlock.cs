namespace Game
{

	public class DirtSlabBlock : SlabBlock
	{
		public const int Index = 259;

		public DirtSlabBlock()
			: base(2, 2)
		{
		}

		public override int Paint(SubsystemTerrain terrain, int value, int? color)
		{
			return value;
		}

		public override int? GetPaintColor(int value)
		{
			return null;
		}
	}
}