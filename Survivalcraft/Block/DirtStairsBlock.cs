namespace Game
{

	public class DirtStairsBlock : StairsBlock
	{
		public const int Index = 260;

		public DirtStairsBlock()
			: base(2)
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