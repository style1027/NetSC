using System;

namespace Engine.Graphics
{
	public class LockOnFirstUse
	{
		internal bool IsLocked;

		protected void ThrowIfLocked()
		{
			if (IsLocked)
			{
				throw new InvalidOperationException("对象被附加到设备上，不能再修改。.");
			}
		}
	}
}
