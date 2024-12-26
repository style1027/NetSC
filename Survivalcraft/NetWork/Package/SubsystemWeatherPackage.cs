using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Engine;

namespace Game.NetWork.Packages
{
    public class SubsystemWeatherPackage : IPackage
    {
        public byte ID => (byte)PackageType.SubsystemWeather;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;
        public double m_precipitationStartTime;
        public double m_precipitationEndTime;
        public float m_lightningIntensity;
        public int m_weatherType = 0;

        public SubsystemWeatherPackage()
        {

        }
        public SubsystemWeatherPackage(int weatherType)
        {
            m_weatherType = weatherType;
        }
        public SubsystemWeatherPackage(double start, double end, float light)
        {
            m_precipitationEndTime = end;
            m_precipitationStartTime = start;
            m_lightningIntensity = light;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_precipitationStartTime);
            writer.Write(m_precipitationEndTime);
            writer.Write(m_lightningIntensity);
            writer.Write(m_weatherType);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_precipitationStartTime = reader.ReadDouble();
            m_precipitationEndTime = reader.ReadDouble();
            m_lightningIntensity = reader.ReadSingle();
            m_weatherType = reader.ReadInt32();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            SubsystemWeather weather = projectNet.FindSubsystem<SubsystemWeather>();
            if (m_weatherType != 0)
            {
                switch (m_weatherType)
                {
                    case 1:
                        weather.ManualPrecipitationEnd();
                        break;
                    case 2:
                        weather.ManualPrecipitationStart();
                        break;
                    case 3:
                        weather.ManualFogEnd();
                        break;
                    case 4:
                        weather.ManualFogStart();
                        break;
                }
                return;
            }
            weather.m_precipitationStartTime = m_precipitationStartTime;
            weather.m_precipitationEndTime = m_precipitationEndTime;
            weather.m_lightningIntensity = m_lightningIntensity;
        }
    }
}
