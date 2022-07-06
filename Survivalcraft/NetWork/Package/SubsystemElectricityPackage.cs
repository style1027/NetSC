using System.Collections.Generic;
using System.Linq;

namespace Game.NetWork.Packages
{
    public class SubsystemElectricityPackage : IPackage
    {

        public byte ID => (byte)PacketType.SubsystemElectricity;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public SubsystemElectricity m_subsystem;
        public List<IEnumerable<CellFace>> m_electrics = new List<IEnumerable<CellFace>>();


        public SubsystemElectricityPackage()
        {
        }
        public SubsystemElectricityPackage(List<ElectricElement> electrics)
        {
            foreach (var ele in electrics)
            {
                m_electrics.Add(ele.CellFaces);
            }
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_electrics.Count);
            for (int i = 0; i < m_electrics.Count; i++)
            {
                byte c = (byte)m_electrics[i].Count();
                writer.Write(c);
                foreach (var item in m_electrics[i])
                {
                    writer.Write(item);
                }
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                byte c = reader.ReadByte();
                List<CellFace> cellFaces = new List<CellFace>();
                for (int p = 0; p < c; p++)
                {
                    cellFaces.Add(reader.ReadCellFace());
                }
                m_electrics.Add(cellFaces);
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            m_subsystem = projectNet.FindSubsystem<SubsystemElectricity>();
            foreach (var ele in m_electrics)
            {
                foreach (var item in ele)
                {
                    var element = m_subsystem.GetElectricElement(item.X, item.Y, item.Z, item.Face);
                    if (element != null) m_subsystem.list.Add(element);
                }
            }
            m_electrics.Clear();
        }
    }
}
