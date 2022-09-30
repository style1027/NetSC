using Engine;

namespace Game.NetWork
{
	public class NetRotation : NetSimulate<Quaternion>
	{
		public NetRotation(Quaternion quaternion) : base(quaternion)
		{
			LerpFunc = Lerp;
		}
		public static Quaternion Lerp(Quaternion rotation, Quaternion target, float tick)
		{
			if (tick >= 1f) return target;
			float from = MathUtils.Atan2(2f * rotation.Y * rotation.W - 2f * rotation.X * rotation.Z, 1f - 2f * rotation.Y * rotation.Y - 2f * rotation.Z * rotation.Z);
			float to = MathUtils.Atan2(2f * target.Y * target.W - 2f * target.X * target.Z, 1f - 2f * target.Y * target.Y - 2f * target.Z * target.Z);
			var dist = MathUtils.Abs(from - to);
			if (dist > MathUtils.PI)
			{
				if (from < to)
				{
					to -= MathUtils.PI * 2;
				}
				else
				{
					to += MathUtils.PI * 2;
				}
			}
			return Quaternion.CreateFromAxisAngle(Vector3.UnitY, from + (to - from) * tick);
		}
	}
}
