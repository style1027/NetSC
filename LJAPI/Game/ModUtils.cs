using System;
using System.Collections.Generic;
using System.Xml.Linq;

using Engine;
using GameEntitySystem;
using TemplatesDatabase;
using XmlUtilities;

namespace Game
{
    public static class ModUtils
    {
        public static void ChangeState(StateMachine machine, string name, Action enter, Action update, Action leave)
        {
            var dict = machine.GetField("m_states");
            dict.InvokeMethod("Remove", name);
            machine.AddState(name, enter, update, leave);
        }

        // need to be called in phase 2
        public static void AddScreen(string name, Screen s)
        {
            ScreensManager.AddScreen(name, s);
        }

        // need to be called in phase 3
        public static void ReplaceScreen(string name, Screen s)
        {
            var screens = ReflectionUtils.GetStaticField(typeof(ScreensManager), "m_screens") as Dictionary<string, Screen>;
            screens[name] = s;
        }

        // need to be called in phase 2
        public static void AddLoadAction(Action action)
        {
            ScreensManager.FindScreen<LoadingScreen>("Loading").AddLoadAction(action);
        }

        // need to be called in phase 3
        public static void AddDatabaseObjects(XElement node, bool generateNewGuids = false)
        {
            var objs = XmlDatabaseSerializer.LoadDatabaseObjectsList(node, DatabaseManager.GameDatabase.Database, generateNewGuids);
            foreach (DatabaseObject o in objs)
            {
                o.NestingParent = DatabaseManager.GameDatabase.Database.Root;
            }
        }

        public static DatabaseObject AddSubsystem(string projectName, Type type, string dependencies = null)
        {
            var gd = DatabaseManager.GameDatabase;
            var proj = gd.Database.FindDatabaseObject(projectName, gd.ProjectTemplateType, true);
            var obj = new DatabaseObject(gd.MemberSubsystemTemplateType, type.Name);
            obj.ExplicitInheritanceParent = gd.Database.FindDatabaseObject(new Guid("a3914c13-7801-46a6-b23a-9e2b36e9defb"), gd.SubsystemTemplateType, true);
            obj.SetNestedValue("Class", type.FullName);
            if (dependencies != null)
            {
                AddSubsystemDependencies(obj, dependencies);
            }
            obj.NestingParent = proj;
            return obj;
        }

        public static DatabaseObject AddSubsystemWithTemplate(string projectName, string name)
        {
            var gd = DatabaseManager.GameDatabase;
            var proj = gd.Database.FindDatabaseObject(projectName, gd.ProjectTemplateType, true);
            var parent = gd.Database.FindDatabaseObject(name, gd.SubsystemTemplateType, true);
            var obj = new DatabaseObject(gd.MemberSubsystemTemplateType, parent.Name);
            obj.ExplicitInheritanceParent = parent;
            obj.NestingParent = proj;
            return obj;
        }

        private static void AddSubsystemDependencies(DatabaseObject obj, string dependencies)
        {
            var dep = obj.GetNestedValue<string>("Dependencies");
            if (string.IsNullOrEmpty(dep))
            {
                obj.SetNestedValue("Dependencies", dependencies);
            }
            else
            {
                obj.SetNestedValue("Dependencies", dep + ", " + dependencies);
            }
        }

        public static DatabaseObject ReplaceSubsystem(Type oldSubsystem, Type newSubystem, string newDependencies = null)
        {
            var gd = DatabaseManager.GameDatabase;
            foreach (var c in gd.Database.Root.GetEffectiveNestingChildren(gd.SubsystemTemplateType, false))
            {
                if (c.GetNestedValue<string>("Class") == oldSubsystem.FullName)
                {
                    c.SetNestedValue("Class", newSubystem.FullName);
                    if (newDependencies != null)
                    {
                        AddSubsystemDependencies(c, newDependencies);
                    }
                    return c;
                }
            }
            throw new Exception("Cannot find subsystem: " + oldSubsystem);
        }

        public static DatabaseObject AddComponentToEntity(string entity, Type newComponent)
        {
            var gd = DatabaseManager.GameDatabase;
            var e = gd.Database.FindDatabaseObject(entity, gd.EntityTemplateType, true);
            var obj = new DatabaseObject(gd.MemberComponentTemplateType, newComponent.Name);
            obj.ExplicitInheritanceParent = gd.Database.FindDatabaseObject(new Guid("b05700ed-7e4e-4679-98f5-b597f421496b"), gd.ComponentTemplateType, true);
            obj.SetNestedValue("Class", newComponent.FullName);
            obj.NestingParent = e;

            return obj;
        }

        internal static void ReloadEntities()
        {
            Log.Information("Reloading entities");
            var gd = DatabaseManager.GameDatabase;
            var dict = (Dictionary<string, ValuesDictionary>)typeof(DatabaseManager).GetStaticField("m_valueDictionaries");
            dict.Clear();
            foreach (DatabaseObject explicitNestingChild in gd.Database.Root.GetExplicitNestingChildren(gd.EntityTemplateType, directChildrenOnly: false))
            {
                ValuesDictionary valuesDictionary = new ValuesDictionary();
                valuesDictionary.PopulateFromDatabaseObject(explicitNestingChild);
                dict.Add(explicitNestingChild.Name, valuesDictionary);
            }
        }

        // need to be called in phase 3
        public static void ChangeProjectGuid(WorldInfo worldInfo, string customProject)
        {
            string path = Storage.CombinePaths(worldInfo.DirectoryName, "Project.xml");
            XElement prj;
            using (var stream = Storage.OpenFile(path, OpenFileMode.Read))
            {
                prj = XmlUtils.LoadXmlFromStream(stream, null, true);
                prj.SetAttributeValue("Name", customProject);
                prj.SetAttributeValue("Guid", DatabaseManager.GameDatabase.Database.FindDatabaseObject(customProject, DatabaseManager.GameDatabase.ProjectTemplateType, true));
            }
            Storage.DeleteFile(path);
            using (var stream = Storage.OpenFile(path, OpenFileMode.Create))
            {
                XmlUtils.SaveXmlToStream(prj, stream, null, true);
            }
        }

        // need to be called at phase 3
        public static void LoadCustomProject(ValuesDictionary overrides, WorldInfo worldInfo, ContainerWidget gamesWidget)
        {
            using (var stream = Storage.OpenFile(Storage.CombinePaths(worldInfo.DirectoryName, "Project.xml"), OpenFileMode.Read))
            {
                overrides.ApplyOverrides(new ValuesDictionary
                {
                    {
                        "GameInfo", new ValuesDictionary
                        {
                            { "WorldDirectoryName", worldInfo.DirectoryName }
                        }
                    },
                    {
                        "Views", new ValuesDictionary
                        {
                            { "GamesWidget", gamesWidget }
                        }
                    }
                });
                XElement projectNode = XmlUtils.LoadXmlFromStream(stream, null, true);
                ProjectData projectData = new ProjectData(DatabaseManager.GameDatabase, projectNode, overrides, ignoreInvalidEntities: true);
                ReflectionUtils.SetStaticField(typeof(GameManager), "m_project", new Project(DatabaseManager.GameDatabase, projectData));
                ReflectionUtils.SetStaticField(typeof(GameManager), "m_subsystemUpdate", GameManager.Project.FindSubsystem<SubsystemUpdate>(throwOnError: true));
            }
            ReflectionUtils.SetStaticField(typeof(GameManager), "m_worldInfo", worldInfo);

            Log.Information("Loaded world, GameMode={0}, WorldName={1}, VisibilityRange={2}, Resolution={3}", worldInfo.WorldSettings.GameMode, worldInfo.WorldSettings.Name, SettingsManager.VisibilityRange.ToString(), SettingsManager.ResolutionMode.ToString());
            GC.Collect();
        }

        // need to be called at phase 3
        public static XElement CreateProject(string projectDatabaseName, ValuesDictionary gameInfos)
        {
            DatabaseObject databaseObject = DatabaseManager.GameDatabase.Database.FindDatabaseObject(projectDatabaseName, DatabaseManager.GameDatabase.ProjectTemplateType, throwIfNotFound: true);
            XElement xElement = new XElement("Project");
            XmlUtils.SetAttributeValue(xElement, "Guid", databaseObject.Guid);
            XmlUtils.SetAttributeValue(xElement, "Name", projectDatabaseName);
            XmlUtils.SetAttributeValue(xElement, "Version", VersionsManager.SerializationVersion);

            XElement xElement2 = new XElement("Subsystems");
            xElement.Add(xElement2);
            XElement xElement3 = new XElement("Values");
            XmlUtils.SetAttributeValue(xElement3, "Name", "GameInfo");
            gameInfos.Save(xElement3);
            xElement2.Add(xElement3);
            return xElement;
        }

        public static XElement LoadXmlFromAssembly(this object obj, string name)
        {
            return LoadXmlFromAssembly(obj.GetType(), name);
        }

        // can be called at any time
        public static XElement LoadXmlFromAssembly(Type type, string name)
        {
            foreach (string n in type.Assembly.GetManifestResourceNames())
            {
                if (n.EndsWith(name))
                {
                    using (var s = type.Assembly.GetManifestResourceStream(n))
                    {
                        return XmlUtils.LoadXmlFromStream(s, null, true);
                    }
                }
            }
            throw new Exception("cannot find resource in assembly: " + name);
        }
    }
}
