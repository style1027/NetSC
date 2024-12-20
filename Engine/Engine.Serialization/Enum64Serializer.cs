using System;
using System.Reflection;

namespace Engine.Serialization
{
    internal class Enum64Serializer<T>
    {
        static Enum64Serializer()
        {
            if (!typeof(T).GetTypeInfo().IsEnum)
            {
                throw new ArgumentException("Type parameter T must be an enum.");
            }
        }

        public void Serialize(InputArchive archive, ref T value)
        {
            long value2 = 0L;
            archive.Serialize(null, ref value2);
            value = (T)Enum.ToObject(typeof(T), value2);
        }

        public void Serialize(OutputArchive archive, T value)
        {
            long longValue = Convert.ToInt64(value);
            archive.Serialize(null, longValue);
        }
    }
}
