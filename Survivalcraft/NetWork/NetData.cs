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

    public class NetData<T> : IUpdateable
    {
        protected T target;
        Func<T, T, float, T> lerp;
        protected Func<T> getter;
        protected Action<T> setter;

        public T Value
        {
            get
            {
                return getter();
            }
            set
            {
                target = value;
            }
        }

        public UpdateOrder UpdateOrder => UpdateOrder.Input;

        public NetData(Func<T, T, float, T> lerp, Func<T> getter, Action<T> setter)
        {
            this.lerp = lerp;
            this.getter = getter;
            this.setter = setter;
            target = getter();
        }

        public void ClearTarget()
        {
            target = getter();
        }

        public void Update(float dt)
        {
            setter(lerp(getter(), target, 0.1f));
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

    public class NetVector3 : NetData<Vector3>
    {
        public NetVector3(Func<Vector3> getter, Action<Vector3> setter) : base(Vector3.Lerp, getter, setter)
        {
        }

        public new void Update(float dt)
        {
            float dist = Vector3.DistanceSquared(target, getter());
            if (dist > 100f || dist < 0.01f)
            {
                target = getter();
            }
            else
            {
                base.Update(dt);
            }
        }
    }

    public class NetQuaternion : NetData<Quaternion>
    {
        public NetQuaternion(Func<Quaternion> getter, Action<Quaternion> setter) : base(Quaternion.Lerp, getter, setter)
        {
        }
    }

    public class NetFloat : NetData<float>
    {
        public NetFloat(Func<float> getter, Action<float> setter) : base(MathUtils.Lerp, getter, setter)
        {
        }

        public new void Update(float dt)
        {
            float val = getter();
            float dist = target * target + val * val;
            if (dist < 0.0001f)
            {
                target = val;
            }
            else
            {
                base.Update(dt);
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
