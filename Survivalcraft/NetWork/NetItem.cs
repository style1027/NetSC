using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

using Engine;

namespace Game.NetWork
{
    public interface ISerializer
    {
        void Serialize(BinaryWriter writer, object value);
        object Deserialize(BinaryReader reader);
    }

    public class NetSerialization
    {
        private class SimpleSerializer<T> : ISerializer
        {
            Action<BinaryWriter, T> serialize;
            Func<BinaryReader, T> deserialize;

            public SimpleSerializer(Action<BinaryWriter, T> serialize, Func<BinaryReader, T> deserialize)
            {
                this.serialize = serialize;
                this.deserialize = deserialize;
            }

            public object Deserialize(BinaryReader reader)
            {
                return deserialize(reader);
            }

            public void Serialize(BinaryWriter writer, object value)
            {
                serialize(writer, (T)value);
            }
        }

        private class NullableSerializer<T> : ISerializer where T : struct
        {
            private ISerializer original;

            public NullableSerializer(ISerializer original)
            {
                this.original = original;
            }

            public object Deserialize(BinaryReader reader)
            {
                if (reader.ReadBoolean())
                {
                    return original.Deserialize(reader);
                }
                return null;
            }

            public void Serialize(BinaryWriter writer, object value)
            {
                var data = value as T?;
                if (data != null)
                {
                    writer.Write(data.HasValue);
                    if (data.HasValue)
                    {
                        original.Serialize(writer, data.Value);
                    }
                }
            }
        }

        private static Dictionary<string, ISerializer> serializers = new Dictionary<string, ISerializer>();

        static NetSerialization()
        {
            RegisterSerializer((w, b) => w.Write(b), r => r.ReadBoolean());
            RegisterSerializer((w, i) => w.Write(i), r => r.ReadInt16());
            RegisterSerializer((w, i) => w.Write(i), r => r.ReadInt32());
            RegisterSerializer((w, i) => w.Write(i), r => r.ReadSingle());
            RegisterSerializer(CommonLib.WriteQuaternion, CommonLib.ReadQuaternion);
            RegisterSerializer(CommonLib.WriteVector2, CommonLib.ReadVector2);
            RegisterSerializer(CommonLib.WriteVector3, CommonLib.ReadVector3);
            RegisterSerializer(CommonLib.WriteRay3, CommonLib.ReadRay3);
            RegisterSerializer(CommonLib.WriteCellFace, CommonLib.ReadCellFace);
            RegisterSerializer(CommonLib.WriteColor, CommonLib.ReadColor);

            RegisterSerializer<Vector2?>(new NullableSerializer<Vector2>(serializers[typeof(Vector2).FullName]));
            RegisterSerializer<Vector3?>(new NullableSerializer<Vector3>(serializers[typeof(Vector3).FullName]));
        }

        public static void RegisterSerializer<T>(Action<BinaryWriter, T> serialize, Func<BinaryReader, T> deserialize, bool throwOnError = true)
        {
            RegisterSerializer<T>(new SimpleSerializer<T>(serialize, deserialize), throwOnError);
        }

        public static void RegisterSerializer<T>(ISerializer serializer, bool throwOnError = true)
        {
            RegisterSerializer(typeof(T), serializer, throwOnError);
        }

        public static void RegisterSerializer(Type type, ISerializer serializer, bool throwOnError = true)
        {
            if (serializers.ContainsKey(type.FullName))
            {
                if (throwOnError) throw new Exception($"serializer for type {type.Name} is already registered");
            }
            else
            {
                serializers[type.FullName] = serializer;
            }
        }

        public static void Serialize(object obj, BinaryWriter w)
        {
            var type = obj.GetType();
            if (IsRegistered(type))
            {
                serializers[type.FullName].Serialize(w, obj);
            }
            else
            {
                throw new Exception($"serializer for type {type.Name} is not registered");
            }
        }

        public static T Deserialize<T>(BinaryReader r)
        {
            return (T)Deserialize(typeof(T), r);
        }

        public static object Deserialize(Type type, BinaryReader r)
        {
            if (IsRegistered(type))
            {
                return serializers[type.FullName].Deserialize(r);
            }
            throw new Exception($"serializer for type {type.Name} is not registered");
        }

        public static bool IsRegistered(Type type)
        {
            return serializers.ContainsKey(type.FullName);
        }
    }

    public interface IPredictor
    {
        Type PredictType { get; }
        void NewValue(params object[] values);
        void Update(ref object output);
    }

    public class Vector3LinearPredictor : IPredictor
    {
        Vector3 lastValue;
        Vector3 currentValue;

        public Type PredictType => typeof(Vector3);

        public void NewValue(params object[] values)
        {
            lastValue = Vector3.Lerp(lastValue, currentValue, 0.1f);
            currentValue = (Vector3)values[0];
        }

        public void Update(ref object output)
        {
            lastValue = Vector3.Lerp(lastValue, currentValue, 0.1f);
            output = lastValue;
        }
    }

    public class QuaternionLinearPredictor : IPredictor
    {
        Quaternion lastValue;
        Quaternion currentValue;

        public Type PredictType => typeof(Quaternion);

        public void NewValue(params object[] values)
        {
            lastValue = Quaternion.Slerp(lastValue, currentValue, 0.1f);
            currentValue = (Quaternion)values[0];
        }

        public void Update(ref object output)
        {
            lastValue = Quaternion.Slerp(lastValue, currentValue, 0.1f);
            output = lastValue;
        }
    }

    public class NetItem
    {
        (Type ty, object old, object changed)[] fields;
        DynamicArray<(int index, IPredictor p)> predictors = new DynamicArray<(int, IPredictor)>();

        public int FieldCount => fields.Length;
        public NetItem(params object[] initialValues)
        {
            fields = new (Type, object, object)[initialValues.Length];
            for (int i = 0; i < initialValues.Length; i++)
            {
                if (NetSerialization.IsRegistered(initialValues[i].GetType()))
                {
                    fields[i].ty = initialValues[i].GetType();
                    fields[i].old = initialValues[i];
                    fields[i].changed = initialValues[i];
                }
                else
                {
                    throw new Exception($"type {fields[i].ty.Name} is not registered");
                }
            }
        }
        public NetItem(params Type[] fieldTypes)
        {
            fields = new (Type, object, object)[fieldTypes.Length];
            for (int i = 0; i < fieldTypes.Length; i++)
            {
                if (NetSerialization.IsRegistered(fieldTypes[i]))
                {
                    fields[i].ty = fieldTypes[i];
                    if (fieldTypes[i].IsValueType)
                    {
                        fields[i].old = Activator.CreateInstance(fieldTypes[i]);
                        fields[i].changed = fields[i].old;
                    }
                }
                else
                {
                    throw new Exception($"type {fieldTypes[i].Name} is not registered");
                }
            }
        }

        public T Get<T>(int index)
        {
            return (T)this[index];
        }

        public void Set(int index, object value)
        {
            Type ty = fields[index].ty;
            if (ty.IsInstanceOfType(value) || value == null && (!ty.IsValueType || Nullable.GetUnderlyingType(ty) != null))
            {
                fields[index].changed = value;
            }
            else
            {
                throw new Exception($"new value has type {value.GetType().Name} but old value has type {fields[index].old.GetType()}");
            }
        }

        public object this[int index]
        {
            get
            {
                return fields[index].changed;
            }
            set
            {
                Set(index, value);
            }
        }

        public void PushChanges(BinaryWriter writer)
        {
            byte[] header = new byte[(FieldCount / 8) + 1];
            for (int i = 0; i < FieldCount; i++)
            {
                var pair = fields[i];
                if (!Equals(pair.old, pair.changed))
                {
                    header[i / 8] |= (byte)(1 << (i % 8));
                    Check(i);
                    pair.old = pair.changed;
                }
            }
            writer.Write(header);

            for (int i = 0; i < FieldCount; i++)
            {
                if ((header[i / 8] & (1 << (i % 8))) != 0)
                {
                    NetSerialization.Serialize(fields[i].changed, writer);
                }
            }
        }

        public void PullChanges(BinaryReader reader)
        {
            byte[] header = reader.ReadBytes((FieldCount / 8) + 1);
            for (int i = 0; i < FieldCount; i++)
            {
                if ((header[i / 8] & (1 << (i % 8))) != 0)
                {
                    fields[i].old = NetSerialization.Deserialize(fields[i].ty, reader);
                    fields[i].changed = fields[i].old;
                }
                else
                {
                    fields[i].changed = fields[i].old;
                }
            }
            foreach (var pair in predictors)
            {
                pair.p.NewValue(this[pair.index]);
            }
        }

        public NetItem SetPredictor(int index, IPredictor p)
        {
            predictors.Add((index, p));
            return this;
        }

        public void UpdatePredictors()
        {
            foreach (var pair in predictors)
            {
                pair.p.Update(ref fields[pair.index].old);
                fields[pair.index].changed = fields[pair.index].old;
            }
        }

        private void Check(int index)
        {
            var (_, v1, v2) = fields[index];
            if (v1 is Vector3 && v2 is Vector3)
            {
                if (Vector3.Distance((Vector3)v1, (Vector3)v2) > 100f)
                {
                    Log.Information($"zero detected {v1}; {v2}");
                }
            }
        }
    }
}
