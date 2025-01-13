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
        public int seasonindexNet;
        public float TimeOfSeasonNet { get;  set; }
        public SubsystemSeasonPackage()
        {

        }
       
        public SubsystemSeasonPackage(int seasonIndex, float timeofseason)
        {
             seasonindexNet = seasonIndex;//季节编号
             TimeOfSeasonNet = timeofseason;
        }

      
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(seasonindexNet);
            writer.Write(TimeOfSeasonNet);
           
           //writer.Write(FogProgress);
          // writer.Write(m_intensity);
        }
        public void ReadData(PackageStreamReader reader)
        {
            
            seasonindexNet = reader.ReadInt32();
            TimeOfSeasonNet = reader.Read();

            // FogProgress = reader.Read();
            //m_intensity = reader.Read();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            SubsystemSeasons weather = projectNet.FindSubsystem<SubsystemSeasons>();

            if (seasonindexNet == 0)
            {
                weather.Season = Season.Summer;
            }
            else if (seasonindexNet == 1)
            {
                weather.Season = Season.Autumn;
            }
            else if (seasonindexNet == 2)
            {
                weather.Season = Season.Winter;
            }
            else if (seasonindexNet == 3)
            {
                weather.Season = Season.Spring;
            }
           weather.TimeOfSeason = TimeOfSeasonNet;
            // weather.FogProgress = FogProgress;
            // weather.FogIntensity = m_intensity;

        }
    }
}
