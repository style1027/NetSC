using System;
using System.Collections.Generic;
using System.Text;

using Engine;

namespace Game
{
    public class LJMain : Pickle.Mod
    {
        public void Initialize()
        {
            Log.Information("Initializing LJAPI at frame " + Time.FrameIndex);
            NetworkManager.Start();
            Window.Closed += Dispose;
        }

        public void Dispose()
        {
            NetworkManager.Stop();
        }

        public void PostInitialize()
        {
            ModUtils.AddLoadAction(() =>
            {
                Log.AddLogSink(new DebugLogSink());
                ModUtils.AddDatabaseObjects(this.LoadXmlFromAssembly("LJProject.xml"));
                ModUtils.ReplaceSubsystem(typeof(SubsystemViews), typeof(SubsystemLJViews), "RemotePlayers");
                ModUtils.AddSubsystemWithTemplate("GameProject", "RemotePlayers").SetNestedValue("HasAuthority", true);
                ModUtils.AddSubsystemWithTemplate("LJProject", "RemotePlayers").SetNestedValue("HasAuthority", false);

                ModUtils.AddSubsystem("GameProject", typeof(SubsystemPlayerBrains));
                ModUtils.AddSubsystem("LJProject", typeof(SubsystemPlayerInputs));

                ModUtils.AddSubsystem("GameProject", typeof(SubsystemRemoteTerrainSender), "Terrain");
                ModUtils.AddSubsystem("LJProject", typeof(SubsystemRemoteTerrainReciver), "Terrain");

                ModUtils.AddSubsystem("GameProject", typeof(SubsystemRemoteEntities), "Players");
                ModUtils.AddSubsystem("LJProject", typeof(SubsystemRemoteEntities), "Players");

                ModUtils.AddSubsystem("GameProject", typeof(SubsystemRemoteTransmitter), "SubsystemRemoteEntities, RemotePlayers");
                ModUtils.AddSubsystem("LJProject", typeof(SubsystemRemoteTransmitter), "SubsystemRemoteEntities, RemotePlayers");
            });
            ModUtils.AddLoadAction(() =>
            {
                ModUtils.ReplaceScreen("Game", new LJGameScreen());
            });
            ModUtils.AddLoadAction(() =>
            {
                ModUtils.ReplaceScreen("MainMenu", new LJMainMenuScreen());
            });
            ModUtils.AddLoadAction(() =>
            {
                ModUtils.AddScreen("LJLoading", new LJGameLoadingScreen());
            });
        }

        //private void AddTransmitter(string projectName, Type type, bool isSender, string dependencies = null)
        //{
        //    var bodies = ModUtils.AddSubsystem(projectName, type, dependencies);
        //    bodies.SetNestedValue("IsSender", isSender);
        //}
    }
}
