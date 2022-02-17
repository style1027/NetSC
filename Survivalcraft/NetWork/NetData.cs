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

    public abstract class NetData<T>
    {
        private double lastUpdateTime;
        public bool Applyed = false;
        public T Target { get; set; }
        public T Cache;

        public double SetValue(T target)
        {
            Applyed = false;
            Target = target;
            var lt = lastUpdateTime;
            lastUpdateTime = Time.RealTime;
            return lastUpdateTime - lt;
        }

        public UpdateOrder UpdateOrder => UpdateOrder.Input;

        public abstract T Update(T current, float dt);

        public NetData(T data)
        {
            Target = data;
        }

		public override int GetHashCode() => Target.GetHashCode();

		public override bool Equals(object obj) => Target.Equals(obj);
	}

    public class NetVector2 : NetData<Vector2>
    {
        private float turnSpeed;

        public NetVector2(Vector2 data, float turnSpeed) : base(data)
        {
            this.turnSpeed = turnSpeed;
        }

        public override Vector2 Update(Vector2 current, float dt)
        {
            float dist = Vector2.DistanceSquared(Target, current);
            if (dist > 100f || dist < 0.001f)
            {
                Target = current;
                return Vector2.Zero;
            }
            else
            {
                return (Target - current) * turnSpeed * dt;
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

        public NetVector3(Vector3 data) : base(data)
        {
        }
        //尝试修复位置突变导致实体消失的Bug
        public override Vector3 Update(Vector3 current, float dt)
        {
            if (!Applyed)
            {
                Cache = (Target - current);
                Applyed = true;
            }
            float dist = Vector3.DistanceSquared(Target, current);
            if (dist > 100f || dist < 0.001f)
            {
                Target = current;
                return Vector3.Zero;
            }
            else
            {
                return Cache * walkSpeed * dt;
            }
        }
    }

    public class NetQuaternion : NetData<float>
    {
        private float turnSpeed = 1f;

        public void SetTurnSpeed(float f)
        {
            turnSpeed = f;
        }

        public NetQuaternion(Quaternion data) : base(ExtractOrientation(data))
        {
        }

        public static float ExtractOrientation(Quaternion rotation)
        {
            return MathUtils.Atan2(2f * rotation.Y * rotation.W - 2f * rotation.X * rotation.Z, 1f - 2f * rotation.Y * rotation.Y - 2f * rotation.Z * rotation.Z);
        }

        public static Quaternion SetOrientation(float angle)
        {
            return Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle);
        }

        public override float Update(float from, float dt)
        {
            var to = Target;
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
                Target = from;
                return 0f;
            }
            else
            {
                return (to - from) * turnSpeed * dt;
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
