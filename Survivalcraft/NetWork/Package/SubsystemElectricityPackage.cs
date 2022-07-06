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
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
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
            writer.Write(m_electrics.Count);
            for (int i = 0; i < m_electrics.Count; i++)
            {
                writer.Write(m_electrics[i].CellFaces[0]);
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                CellFace cellFace = reader.ReadCellFace();
                var ele = m_subsystem.GetElectricElement(cellFace.X, cellFace.Y, cellFace.Z, cellFace.Face);
                if (ele != null) m_electrics.Add(ele);
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            m_subsystem = projectNet.FindSubsystem<SubsystemElectricity>();
            m_subsystem.list.AddRange(m_electrics);
            m_electrics.Clear();
        }
    }
}
