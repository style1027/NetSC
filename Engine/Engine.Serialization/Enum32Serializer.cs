using System;
using System.Reflection;

namespace Engine.Serialization
{
    internal class Enum32Serializer<T>
    {
        static Enum32Serializer()
        {
            if (!typeof(T).GetTypeInfo().IsEnum)
            {
                throw new ArgumentException("Type parameter T must be an enum.");
            }
        }

        public void Serialize(InputArchive archive, ref T value)
        {
            int value2 = 0;
            archive.Serialize(null, ref value2);
            value = (T)(object)value2; // Cast to object first to avoid direct cast from int to enum
        }

        public void Serialize(OutputArchive archive, T value)
        {
            int intValue = (int)(object)value; // Cast to object first to avoid direct cast from enum to int
            archive.Serialize(null, intValue);
        }
    }
}
