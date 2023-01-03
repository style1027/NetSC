using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Engine;

namespace Game.NetWork.Packages
{
    public class SubsystemWeatherPackage : IPackage
    {
        public byte ID => (byte)PacketType.SubsystemWeather;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;
        public double m_precipitationStartTime;
        public double m_precipitationEndTime;
        public float m_lightningIntensity;

        public SubsystemWeatherPackage()
        {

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
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_precipitationStartTime = reader.ReadDouble();
            m_precipitationEndTime = reader.ReadDouble();
            m_lightningIntensity = reader.ReadSingle();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            SubsystemWeather weather = projectNet.FindSubsystem<SubsystemWeather>();
            weather.m_precipitationStartTime = m_precipitationStartTime;
            weather.m_precipitationEndTime = m_precipitationEndTime;
            weather.m_lightningIntensity = m_lightningIntensity;
        }
    }
}
