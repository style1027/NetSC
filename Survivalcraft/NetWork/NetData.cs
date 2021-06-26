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

        public T Value
        {
            get
            {
                return getter();
            }
        }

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

        public void SetToTarget()
        {
            setter(target);
        }

        public void ClearTarget()
        {
            target = getter();
        }

        public void LerpToTarget(float percent)
        {
            setter(lerp(getter(), target, percent));
        }

        public override int GetHashCode()
        {
            return target.GetHashCode();
        }

        public override bool Equals(object obj)
        {
            return target.Equals(obj);
        }
    }

    public class NetVector2 : NetData<Vector2>
    {
        public NetVector2(Func<Vector2> getter, Action<Vector2> setter) : base(Vector2.Lerp, getter, setter)
        {
        }

        public override void Update(float dt)
        {
            float dist = Vector2.DistanceSquared(target, getter());
            if (dist > 100f || dist < 0.001f)
            {
                SetToTarget();
            }
            else
            {
                LerpToTarget(0.4f);
            }
        }
    }

    public class NetVector3 : NetData<Vector3>
    {
        public NetVector3(Func<Vector3> getter, Action<Vector3> setter) : base(Vector3.Lerp, getter, setter)
        {
        }

        public override void Update(float dt)
        {
            float dist = Vector3.DistanceSquared(target, getter());
            if (dist > 100f || dist < 0.001f)
            {
                SetToTarget();
            }
            else
            {
                LerpToTarget(0.1f);
            }
        }
    }

    public class NetQuaternion : NetData<Quaternion>
    {
        public NetQuaternion(Func<Quaternion> getter, Action<Quaternion> setter) : base(Quaternion.Lerp, getter, setter)
        {
        }

        public override void Update(float dt)
        {
            LerpToTarget(0.1f);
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
            byte[] header = new byte[(Count / 8) + 1];
            for (int i = 0; i < Count; i++)
            {
                if (netValues[i].IsDirty)
                {
                    header[i / 8] |= (byte)(1 << (i % 8));
                }
            }
            w.Write((short)Count);
            w.Write(header);

            for (int i = 0; i < Count; i++)
            {
                if ((header[i / 8] & (1 << (i % 8))) != 0)
                {
                    netValues[i].Push(w);
                }
            }
        }

        public void PullAll(BinaryReader r)
        {
            int count = r.ReadInt16();
            byte[] header = r.ReadBytes((count / 8) + 1);
            for (int i = 0; i < count; i++)
            {

            }
        }
    }
}
