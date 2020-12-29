using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Game
{
    public static class ReflectionUtils
    {
        private const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

        public static object GetField(this object obj, string name)
        {
            return GetField(obj.GetType(), name, all | BindingFlags.Instance, obj);
        }

        public static void SetField(this object obj, string name, object value)
        {
            SetField(obj.GetType(), name, all | BindingFlags.Instance, obj, value);
        }

        public static object GetStaticField(this Type type, string name)
        {
            return GetField(type, name, all | BindingFlags.Static, null);
        }

        public static void SetStaticField(this Type type, string name, object value)
        {
            SetField(type, name, all | BindingFlags.Static, null, value);
        }

        private static object GetField(Type type, string name, BindingFlags flags, object instance)
        {
            var fi = type.GetField(name, flags);
            if (fi != null)
            {
                return fi.GetValue(instance);
            }
            if (type.BaseType != null)
            {
                return GetField(type.BaseType, name, flags, instance);
            }
            else
            {
                throw new InvalidOperationException("Cannot find field: " + name);
            }
        }

        private static void SetField(Type type, string name, BindingFlags flags, object instance, object value)
        {
            var fi = type.GetField(name, flags);
            if (fi != null)
            {
                fi.SetValue(instance, value);
            }
            else if (type.BaseType != null)
            {
                SetField(type.BaseType, name, flags, instance, value);
            }
            else
            {
                throw new InvalidOperationException("Cannot find field: " + name);
            }
        }

        public static object InvokeMethod(this object obj, string name, params object[] args)
        {
            Type[] types = new Type[args.Length];
            for (int i = 0; i < types.Length; i++)
            {
                types[i] = args[i].GetType();
            }
            return InvokeMethod(obj.GetType(), name, all | BindingFlags.Instance, types, obj, args);
        }

        public static object InvokeStaticMethod(Type type, string name, params object[] args)
        {
            Type[] types = new Type[args.Length];
            for (int i = 0; i < types.Length; i++)
            {
                types[i] = args[i].GetType();
            }
            return InvokeMethod(type, name, all | BindingFlags.Static, types, null, args);
        }

        private static object InvokeMethod(Type type,
                                         string name,
                                         BindingFlags flags,
                                         Type[] types,
                                         object instance,
                                         object[] args)
        {
            var mi = type.GetMethod(name, flags, null, types, null);
            if (mi != null)
            {
                return mi.Invoke(instance, args);
            }
            else if (type.BaseType != null)
            {
                return InvokeMethod(type.BaseType, name, flags, types, instance, args);
            }
            else
            {
                throw new InvalidOperationException("Cannot find method: " + name);
            }
        }

        public static object GetProperty(this object obj, string name)
        {
            return GetProperty(obj.GetType(), name, all | BindingFlags.Instance, obj);
        }

        public static void SetProperty(this object obj, string name, object value)
        {
            SetProperty(obj.GetType(), name, all | BindingFlags.Instance, obj, new object[] { value });
        }

        private static object GetProperty(Type type,
                                          string name,
                                          BindingFlags flags,
                                          object instance)
        {
            var p = type.GetProperty(name, flags);
            if (p != null && p.GetGetMethod(true) != null)
            {
                return p.GetGetMethod(true).Invoke(instance, null);
            }
            else if (type.BaseType != null)
            {
                return GetProperty(type.BaseType, name, flags, instance);
            }
            else
            {
                throw new InvalidOperationException("Cannot find property: " + name);
            }
        }

        private static void SetProperty(Type type,
                                          string name,
                                          BindingFlags flags,
                                          object instance,
                                          object[] arguments)
        {
            var p = type.GetProperty(name, flags);
            if (p != null && p.GetSetMethod(true) != null)
            {
                p.GetSetMethod(true).Invoke(instance, arguments);
            }
            else if (type.BaseType != null)
            {
                SetProperty(type.BaseType, name, flags, instance, arguments);
            }
            else
            {
                throw new InvalidOperationException("Cannot find property: " + name);
            }
        }
    }
}
