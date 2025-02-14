using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Engine;

namespace Game.NetWork.Packages
{
    public class SubsystemSeasonPackage : IPackage
    {
        public byte ID => (byte)PackageType.SubsystemSeason;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;
        public Season SeasonNet { get;  set; }
        public int SeasonIndexNet;
        public float TimeOfSeasonNet { get;  set; }
        public SubsystemSeasonPackage()
        {

        }
       
        public SubsystemSeasonPackage(int seasonIndex, float timeofseason)
        {
             SeasonIndexNet = seasonIndex;//季节编号
             TimeOfSeasonNet = timeofseason;
        }

      
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(SeasonIndexNet);
            writer.Write(BitConverter.ToInt32(BitConverter.GetBytes(TimeOfSeasonNet), 0));
        }

        public void ReadData(PackageStreamReader reader)
        {
            SeasonIndexNet = reader.ReadInt32();
            TimeOfSeasonNet = BitConverter.ToSingle(BitConverter.GetBytes(reader.ReadInt32()), 0);
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            SubsystemSeasons weather = projectNet.FindSubsystem<SubsystemSeasons>();
            weather.Season = (Season)SeasonIndexNet;
            weather.TimeOfSeason = TimeOfSeasonNet;
        }
    }
}
