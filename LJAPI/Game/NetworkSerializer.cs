using System;
using System.Collections.Generic;
using System.Reflection;

using LiteNetLib.Utils;

using Engine;

namespace Game
{
    public static class NetworkSerializer
    {
        public interface INetFormatter
        {
            object Deserialize(NetDataReader reader);
            void Serialize(NetDataWriter writer, object value);
        }

        private sealed class IntFormatter : INetFormatter
        {
            public object Deserialize(NetDataReader reader)
            {
                return reader.GetInt();
            }

            public void Serialize(NetDataWriter writer, object value)
            {
                writer.Put((int)value);
            }
        }

        private sealed class FloatFormatter : INetFormatter
        {
            public object Deserialize(NetDataReader reader)
            {
                return reader.GetFloat();
            }

            public void Serialize(NetDataWriter writer, object value)
            {
                writer.Put((float)value);
            }
        }

        private sealed class DoubleFormatter : INetFormatter
        {
            public object Deserialize(NetDataReader reader)
            {
                return reader.GetDouble();
            }

            public void Serialize(NetDataWriter writer, object value)
            {
                writer.Put((double)value);
            }
        }

        private sealed class BoolFormatter : INetFormatter
        {
            public object Deserialize(NetDataReader reader)
            {
                return reader.GetBool();
            }

            public void Serialize(NetDataWriter writer, object value)
            {
                writer.Put((bool)value);
            }
        }

        private sealed class StringFormatter : INetFormatter
        {
            public object Deserialize(NetDataReader reader)
            {
                return reader.GetString();
            }

            public void Serialize(NetDataWriter writer, object value)
            {
                writer.Put((string)value);
            }
        }

        static Dictionary<Type, INetFormatter> formatters = new Dictionary<Type, INetFormatter>();

        static NetworkSerializer()
        {
            formatters.Add(typeof(int), new IntFormatter());
            formatters.Add(typeof(float), new FloatFormatter());
            formatters.Add(typeof(double), new DoubleFormatter());
            formatters.Add(typeof(bool), new BoolFormatter());
            formatters.Add(typeof(string), new StringFormatter());
        }

        public static void Write<T>(NetDataWriter writer, T value)
        {
            Write(writer, typeof(T), value);
        }

        public static void Write(NetDataWriter writer, Type type, object value)
        {
            if (formatters.TryGetValue(type, out INetFormatter f))
            {
                f.Serialize(writer, value);
            }
            else if (type.IsValueType)
            {
                Type underlyingType = Nullable.GetUnderlyingType(type);
                if (underlyingType != null)
                {
                    if (value != null)
                    {
                        writer.Put(true);
                        Write(writer, underlyingType, Convert.ChangeType(value, underlyingType));
                    }
                    else
                    {
                        writer.Put(false);
                    }
                }
                else if (type.Assembly == typeof(int).Assembly)
                {
                    throw new Exception($"invalid call to Serialize<{type.Name}>");
                }
                else
                {
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                    {
                        Write(writer, field.FieldType, field.GetValue(value));
                    }
                }
            }
            else if (type.IsArray)
            {
                var arr = value as Array;
                writer.Put(arr.Length);
                foreach (object obj in arr)
                {
                    Write(writer, type.GetElementType(), obj);
                }
            }
            else
            {
                throw new Exception($"invalid call to Serialize<{type.Name}>");
            }
        }

        public static T Read<T>(NetDataReader reader)
        {
            return (T)Read(reader, typeof(T));
        }

        public static object Read(NetDataReader reader, Type type)
        {
            if (formatters.TryGetValue(type, out INetFormatter f))
            {
                return f.Deserialize(reader);
            }
            else if (type.IsValueType)
            {
                Type underlyingType = Nullable.GetUnderlyingType(type);
                if (underlyingType != null)
                {
                    if (reader.GetBool())
                    {
                        return Activator.CreateInstance(type, Read(reader, underlyingType));
                    }
                    else
                    {
                        return null;
                    }
                }
                else if (type.Assembly == typeof(int).Assembly)
                {
                    throw new Exception($"invalid call to Serialize<{type.Name}");
                }
                var res = Activator.CreateInstance(type);
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    field.SetValue(res, Read(reader, field.FieldType));
                }
                return res;
            }
            else if (type.IsArray)
            {
                var res = (Array)Activator.CreateInstance(type, reader.GetInt());
                for (int i = 0; i < res.Length; i++)
                {
                    res.SetValue(Read(reader, type.GetElementType()), i);
                }
                return res;
            }
            throw new Exception($"invalid call to Deserialize<{type}>");
        }
    }
}
