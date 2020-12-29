using System;
using System.Collections.Generic;
using System.Xml.Linq;
using System.IO;

using Engine;
using TemplatesDatabase;
using GameEntitySystem;
using XmlUtilities;

namespace Game
{
    public static class LJGameManager
    {
        private const string clientWorldDir = "data:/ClientWorld";

        public static string PrepareClientWorld(Project project)
        {
            DeleteClientWorld();
            ValuesDictionary gameInfos = new ValuesDictionary();
            project.FindSubsystem<SubsystemGameInfo>().InvokeMethod("Save", gameInfos);
            gameInfos.SetValue("WorldDirectoryName", clientWorldDir);

            var proj = ModUtils.CreateProject("LJProject", gameInfos);
            var subsystems = proj.Element("Subsystems");

            SaveSubsystem(subsystems, project.FindSubsystem<SubsystemPlayers>(true));
            SaveSubsystem(subsystems, project.FindSubsystem<SubsystemRemotePlayers>(true));
            SaveSubsystem(subsystems, project.FindSubsystem<SubsystemRemoteEntities>(true));
            SaveSubsystem(subsystems, project.FindSubsystem<SubsystemTimeOfDay>(true));

            var entities = new XElement("Entities");
            proj.Add(entities);
            var entityDataList = project.SaveEntities(project.Entities);

            var gd = DatabaseManager.GameDatabase;
            var player = gd.Database.FindDatabaseObject("Player", gd.EntityTemplateType, true);
            foreach (var data in entityDataList.EntitiesData)
            {
                if (data.ValuesDictionary.DatabaseObject.EffectivelyInheritsFrom(player))
                {
                    var entity = new XElement("Entity");
                    data.Save(entity);
                    entities.Add(entity);
                }
            }

            Storage.CreateDirectory(clientWorldDir);
            using (var s = Storage.OpenFile(Storage.CombinePaths(clientWorldDir, "Project.xml"), OpenFileMode.Create))
            {
                XmlUtils.SaveXmlToStream(proj, s, null, true);
            }
            return clientWorldDir;
        }

        public static WorldInfo GetClientWorldInfo()
        {
            return WorldsManager.GetWorldInfo(clientWorldDir);
        }

        public static void ExportClientWorld(Stream s)
        {
            if (Storage.DirectoryExists(clientWorldDir))
            {
                WorldsManager.ExportWorld(clientWorldDir, s);
            }
        }

        public static string ImportClientWorld(Stream s)
        {
            DeleteClientWorld();
            Storage.CreateDirectory(clientWorldDir);
            ReflectionUtils.InvokeStaticMethod(typeof(WorldsManager), "UnpackWorld", clientWorldDir, s, true);
            return clientWorldDir;
        }

        public static void DisableUpdatables(Project project)
        {
            var update = project.FindSubsystem<SubsystemUpdate>(true);
            update.RemoveUpdateable(project.FindSubsystem<SubsystemCreatureSpawn>());
            update.RemoveUpdateable(project.FindSubsystem<SubsystemSpawn>());

            foreach (var entity in project.Entities)
            {
                EntityAdded(project, new EntityAddRemoveEventArgs(entity));
            }
            project.EntityAdded += EntityAdded;
        }

        //public static void LoadLJProject(WorldInfo worldInfo, ContainerWidget gamesWidget)
        //{
        //    using (var stream = Storage.OpenFile(Storage.CombinePaths(worldInfo.DirectoryName, "Project.xml"), OpenFileMode.Read))
        //    {
        //        var overrides = new ValuesDictionary
        //        {
        //            {
        //                "GameInfo", new ValuesDictionary
        //                {
        //                    { "WorldDirectoryName", worldInfo.DirectoryName }
        //                }
        //            },
        //            {
        //                "Views", new ValuesDictionary
        //                {
        //                    { "GamesWidget", gamesWidget }
        //                }
        //            }
        //        };
        //        XElement projectNode = XmlUtils.LoadXmlFromStream(stream, null, true);
        //        ProjectData projectData = new ProjectData(DatabaseManager.GameDatabase, projectNode, overrides, ignoreInvalidEntities: true);
        //        projectData.ValuesDictionary.ApplyOverrides(new ValuesDictionary
        //        {
        //            {
        //                "SubsystemRemoteEntities", new ValuesDictionary
        //                {
        //                    { "EntityDataList", projectData.EntityDataList }
        //                }
        //            }
        //        });
        //        ReflectionUtils.SetStaticField(typeof(GameManager), "m_project", new Project(DatabaseManager.GameDatabase, projectData));
        //        ReflectionUtils.SetStaticField(typeof(GameManager), "m_subsystemUpdate", GameManager.Project.FindSubsystem<SubsystemUpdate>(throwOnError: true));
        //    }
        //    ReflectionUtils.SetStaticField(typeof(GameManager), "m_worldInfo", worldInfo);

        //    Log.Information("Loaded world, GameMode={0}, WorldName={1}, VisibilityRange={2}, Resolution={3}", worldInfo.WorldSettings.GameMode, worldInfo.WorldSettings.Name, SettingsManager.VisibilityRange.ToString(), SettingsManager.ResolutionMode.ToString());
        //    GC.Collect();
        //}

        private static void EntityAdded(object sender, EntityAddRemoveEventArgs e)
        {
            var project = sender as Project;
            var subsystemRemotePlayers = project.FindSubsystem<SubsystemRemotePlayers>(true);
            if (subsystemRemotePlayers.IsMainPlayer(e.Entity))
            {
                return;
            }

            var subsystemUpdate = project.FindSubsystem<SubsystemUpdate>(true);
            foreach (var component in e.Entity.Components)
            {
                var updatable = component as IUpdateable;
                if (updatable != null &&
                    (component is ComponentBehavior || component is ComponentCreature))
                {
                    subsystemUpdate.RemoveUpdateable(updatable);
                }
            }
        }

        private static void DeleteClientWorld()
        {
            if (Storage.DirectoryExists(clientWorldDir))
            {
                WorldsManager.DeleteWorld(clientWorldDir);
            }
        }

        private static void SaveSubsystem(XElement elem, Subsystem subsystem)
        {
            XElement xElement4 = new XElement("Values");
            XmlUtils.SetAttributeValue(xElement4, "Name", subsystem.ValuesDictionary.DatabaseObject.Name);
            ValuesDictionary players = new ValuesDictionary();
            subsystem.InvokeMethod("Save", players);
            players.Save(xElement4);
            elem.Add(xElement4);
        }
    }
}