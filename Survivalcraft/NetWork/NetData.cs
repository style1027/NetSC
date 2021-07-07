using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.IO;
using Engine;

namespace Game.NetWork
{
    public interface INetValue : IUpdateable
    {
        bool IsDirty { get; }
        void Push(BinaryWriter w);
        void Pull(BinaryReader r);
    }

    public abstract class NetData<T> : IUpdateable
    {
        private double lastUpdateTime;

        protected T target;
        Func<T, T, float, T> lerp;
        protected Func<T> getter;
        protected Action<T> setter;

        public T Target => target;

		public T Value => getter();

		public double SetValue(T target)
        {
            this.target = target;
            var lt = lastUpdateTime;
            lastUpdateTime = Time.RealTime;
            return lastUpdateTime - lt;
        }

        public UpdateOrder UpdateOrder => UpdateOrder.Input;

        public abstract void Update(float dt);

        public NetData(Func<T, T, float, T> lerp, Func<T> getter, Action<T> setter)
        {
            this.lerp = lerp;
            this.getter = getter;
            this.setter = setter;
            ClearTarget();
        }

		public void SetToTarget() => setter(target);

		public void ClearTarget() => target = getter();

		public void LerpToTarget(float percent)
        {
            setter(lerp(getter(), target, percent));
        }

		public override int GetHashCode() => target.GetHashCode();

		public override bool Equals(object obj) => target.Equals(obj);
	}

    public class NetVector2 : NetData<Vector2>
    {
        private float turnSpeed;

        public NetVector2(Func<Vector2> getter, Action<Vector2> setter, float turnSpeed) : base(Vector2.Lerp, getter, setter)
        {
            this.turnSpeed = turnSpeed;
        }

        public override void Update(float dt)
        {
            var oldVal = getter();
            float dist = Vector2.DistanceSquared(target, oldVal);
            if (dist > 100f || dist < 0.001f)
            {
                SetToTarget();
            }
            else
            {
                setter(oldVal + (target - oldVal) * turnSpeed * dt);
            }
        }
    }

    public class NetVector3 : NetData<Vector3>
    {
        private float walkSpeed = 1f;

        public void SetWalkSpeed(float f)
        {
            walkSpeed = f;
        }

        public NetVector3(Func<Vector3> getter, Action<Vector3> setter) : base(Vector3.Lerp, getter, setter)
        {
        }

        public override void Update(float dt)
        {
            var oldVal = getter();
            float dist = Vector3.DistanceSquared(target, oldVal);
            if (dist > 100f || dist < 0.001f)
            {
                SetToTarget();
            }
            else
            {
                setter(oldVal + (target - oldVal) * walkSpeed * dt);
            }
        }
    }

    public class NetQuaternion : NetData<Quaternion>
    {
        private float turnSpeed = 1f;

        public void SetTurnSpeed(float f)
        {
            turnSpeed = f;
        }

        public NetQuaternion(Func<Quaternion> getter, Action<Quaternion> setter) : base(Quaternion.Lerp, getter, setter)
        {
        }

        public override void Update(float dt)
        {
            var rotation = getter();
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
            if (dist < MathUtils.DegToRad(1f))
            {
                SetToTarget();
            }
            else
            {
                setter(Quaternion.CreateFromAxisAngle(Vector3.UnitY, from + (to - from) * turnSpeed * dt));
            }
        }
    }

    public class NetFloat : NetData<float>, IUpdateable
    {
        public NetFloat(Func<float> getter, Action<float> setter) : base(MathUtils.Lerp, getter, setter)
        {
        }

        public override void Update(float dt)
        {
            float val = getter();
            float dist = target * target + val * val;
            if (dist < 0.0001f)
            {
                SetToTarget();
            }
            else
            {
                LerpToTarget(0.1f);
            }
        }
    }

    // TODO: implement send on changed
    public class NetCollection
    {
        DynamicArray<INetValue> netValues = new DynamicArray<INetValue>();

        public int Count => netValues.Count;

        public void Add(INetValue value)
        {
            netValues.Add(value);
        }

        public void PushAll(BinaryWriter w)
        {
            byte[] header = new byte[(Count >> 3) + 1];
            for (int i = 0; i < Count; i++)
            {
                if (netValues[i].IsDirty)
                {
                    header[i >> 3] |= (byte)(1 << (i & 7));
                }
            }
            w.Write((short)Count);
            w.Write(header);

            for (int i = 0; i < Count; i++)
            {
                if ((header[i >> 3] & (1 << (i & 7))) != 0)
                {
                    netValues[i].Push(w);
                }
            }
        }

        public void PullAll(BinaryReader r)
        {
            int count = r.ReadInt16();
            _ = r.ReadBytes((count >> 3) + 1);
            for (int i = 0; i < count; i++)
            {

            }
        }
    }
}
