using Engine;

namespace Game
{
	public class Pickable : WorldItem
	{
		public int Count;

		public Vector3? FlyToPosition;

		public Matrix? StuckMatrix;

		public int Id = 0;
		public bool SplashGenerated = true;
		public Pickable() {
			Id = new Game.Random().Int(0,int.MaxValue);
		}
	}
}
