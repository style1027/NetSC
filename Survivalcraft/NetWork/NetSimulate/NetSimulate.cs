using System;
namespace Game.NetWork
{
    public abstract class NetSimulate<T>
    {
		private T Base;
		private T Next;
		private float times;
		protected Func<T, T, float, T> LerpFunc;

		public NetSimulate(T v)
		{
			Base = v;
			Next = v;
			times = 0;
		}

		public void SetNext(T v)
		{
			Base = Next;
			Next = v;
			times = 0;
		}

		public T Get()
		{
			times += 0.1f;
			return LerpFunc(Base, Next, times);
		}
	}
}
