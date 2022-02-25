using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GameEntitySystem;

namespace Game.NetWork.Packages
{
    public class SubsystemElectricityPackage : IPackage
    {

        public byte ID => (byte)PacketType.SubsystemElectricity;
        public Client To { get; set; }
        public Client Except { get; set; }

        public SubsystemElectricity m_subsystem;
        public int m_circuitStep;

        public SubsystemElectricityPackage()
        {
        }
        public SubsystemElectricityPackage(SubsystemElectricity electricity)
        {
            m_subsystem = electricity;
            m_circuitStep = m_subsystem.CircuitStep;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_circuitStep);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_circuitStep = reader.ReadInt32();
            m_subsystem = reader.Project.FindSubsystem<SubsystemElectricity>();
            if (m_subsystem.CircuitStep == 0) m_subsystem.CircuitStep = m_circuitStep;
            m_subsystem.RequireCircuitStep = m_circuitStep;
        }
    }
}
