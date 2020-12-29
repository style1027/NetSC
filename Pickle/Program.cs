using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Linq;

using Engine;

namespace Pickle
{
    public class Program
    {
#if DESKTOP
        private const string ModDir = "./PickleMods";
#else
        private static string ModDir;
#endif

        static Dictionary<string, Assembly> loadedAssemblies_ = new Dictionary<string, Assembly>();

        static Mod[] loadedMods_;

        public static event Action OnPostInitializeFinished;

        public static void PickleMain()
        {
            Window.Frame += Update;
        }

        private static void Initialize()
        {
#if ANDROID
            try
            {
                ModDir = Path.Combine(Android.OS.Environment.ExternalStorageDirectory.AbsolutePath, "Survivalcraft", "PickleMods");
                Directory.CreateDirectory(ModDir);
            }
            catch (Exception e)
            {
                Log.Error("Error creating mod dir");
                Log.Error(e);
                loadedMods_ = new Mod[0];
                return;
            }
#elif DESKTOP
            Directory.CreateDirectory(ModDir);
#endif
            LoadAssemblyFiles(GetAssemblyFiles(ModDir));
#if ANDROID
            foreach (var ass in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!Engine.Serialization.TypeCache.IsKnownSystemAssembly(ass))
                {
                    AddAssembly(ass);
                }
            }
#elif DESKTOP
            LoadAssemblyFiles(GetAssemblyFiles("."));
#endif
            loadedMods_ = SearchMods();
            foreach (Mod m in loadedMods_)
            {
                m.Initialize();
            }
        }

        private static string[] GetAssemblyFiles(string dir)
        {
            List<string> result = new List<string>();
            foreach (var file in Directory.EnumerateFiles(dir))
            {
                if (Path.GetExtension(file) == ".dll")
                    result.Add(file);
            }
            return result.ToArray();
        }

        private static void AddAssembly(Assembly ass)
        {
            try
            {
                loadedAssemblies_.Add(ass.GetName().FullName, ass);
                Log.Information("Loaded Assembly: " + ass.GetName().Name);
            }
            catch (Exception)
            {
                Log.Error($"found duplicated definition of {ass.GetName().FullName}, ignoring one of them");
            }
        }

        private static void LoadAssemblyFiles(string[] assemblyList)
        {
            for (int i = 0; i < assemblyList.Length; i++)
            {
                try
                {
#if DESKTOP
                    using (var s = File.OpenRead(assemblyList[i]))
                    {
                        var buf = new byte[s.Length];
                        s.Read(buf, 0, buf.Length);
                        var ass = Assembly.Load(buf);
                        AddAssembly(ass);
                    }
#else
                    var ass = Assembly.LoadFrom(assemblyList[i], null);
                    AppDomain.CurrentDomain.Load(ass.GetName());
                    AddAssembly(ass);
#endif
                }
                catch (Exception e)
                {
                    Log.Error("Error loading Assembly: " + Path.GetFileName(assemblyList[i]));
                    Log.Error(e);
                }
            }
        }

        private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
        {
            if (loadedAssemblies_.ContainsKey(args.Name))
            {
                return loadedAssemblies_[args.Name];
            }
            return null;
        }

        private static Mod[] SearchMods()
        {
            List<Mod> mods = new List<Mod>();
            try
            {
#if DESKTOP
                AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
                foreach (Assembly a in loadedAssemblies_.Values)
                {
                    foreach (Type t in a.DefinedTypes)
                    {
                        if (t.GetInterface("Mod") != null)
                        {
                            mods.Add(Activator.CreateInstance(t) as Mod);
                        }
                    }
                }
#else
                AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
                foreach (Assembly a in loadedAssemblies_.Values)
                {
                    foreach (Type t in a.DefinedTypes)
                    {
                        if (t.GetInterfaces().Contains(typeof(Mod)))
                        {
                            mods.Add(Activator.CreateInstance(t) as Mod);
                        }
                    }
                }
#endif
            }
            catch (Exception e)
            {
                Log.Error("Error loading mods");
                Log.Error(e);
                var e1 = e as ReflectionTypeLoadException;
                if (e1 != null)
                {
                    Log.Error("Loader exceptions:");
                    foreach (var le in e1.LoaderExceptions)
                    {
                        Log.Error(le);
                    }
                }
                return new Mod[0];
            }
            return mods.ToArray();
        }

        private static void Update()
        {
            if (Time.FrameIndex == 1)
            {
                Initialize();
            }
            else if (Time.FrameIndex == 2)
            {
                foreach (Mod m in loadedMods_)
                {
                    m.PostInitialize();
                }
                OnPostInitializeFinished?.Invoke();
                Window.Frame -= Update;
                Log.Information("Pickle API has been initialized, total mods loaded: " + loadedMods_.Length);
            }
        }
    }
}
