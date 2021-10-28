using Engine;

namespace Game
{
	public class Pickable : WorldItem
	{
		public ushort Id = 0;
		public int Count;
		public Vector3? FlyToPosition;
		public Matrix? StuckMatrix;
		public byte? FlyToPlayerId;
		public bool SplashGenerated = true;
		public bool PlayPickupSound = false;
		public bool Net_ToRemove = false;
		public bool Notify_Remove = false;
		public bool PositionFixed = false;
		public bool Notify_Position = false;
	}
}
