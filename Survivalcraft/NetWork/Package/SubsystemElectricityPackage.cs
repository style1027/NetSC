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
        public List<ElectricElement> m_electrics = new List<ElectricElement>();


        public SubsystemElectricityPackage()
        {
        }
        public SubsystemElectricityPackage(List<ElectricElement> electrics)
        {
            m_electrics.AddRange(electrics);
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write((ushort)m_electrics.Count);
            for (int i = 0; i < m_electrics.Count; i++)
            {
                writer.Write(m_electrics[i].CellFaces[0]);
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_subsystem = reader.Project.FindSubsystem<SubsystemElectricity>();
            ushort count = reader.ReadUInt16();
            for (int i = 0; i < count; i++)
            {
                CellFace cellFace = reader.ReadCellFace();
                m_electrics.Add(m_subsystem.GetElectricElement(cellFace.X, cellFace.Y, cellFace.Z, cellFace.Face));
            }
            m_subsystem.list.AddRange(m_electrics);
            m_electrics.Clear();
        }
    }
}
