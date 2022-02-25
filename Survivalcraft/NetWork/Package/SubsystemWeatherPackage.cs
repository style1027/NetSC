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
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client.State RequireState => Client.State.Playing;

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
            SubsystemWeather weather = reader.Project.FindSubsystem<SubsystemWeather>();
            m_precipitationStartTime = reader.ReadDouble();
            m_precipitationEndTime = reader.ReadDouble();
            m_lightningIntensity = reader.ReadSingle();
            weather.m_precipitationStartTime = m_precipitationStartTime;
            weather.m_precipitationEndTime = m_precipitationEndTime;
            weather.m_lightningIntensity = m_lightningIntensity;
        }
    }
}
