using Engine;

namespace Game
{
	public class Pickable : WorldItem
	{
		public int Count;

		public Vector3? FlyToPosition;

		public Matrix? StuckMatrix;
		public int? tmpPlayerId;
		public ushort Id = 0;
		public bool SplashGenerated = true;
		public bool PlayPickupSound = false;
	}
}
