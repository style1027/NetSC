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
        public List<SubsystemElectricity.NetSimulate> NetSimulates = new List<SubsystemElectricity.NetSimulate>();

        public SubsystemElectricityPackage()
        {
        }
        public SubsystemElectricityPackage(List<SubsystemElectricity.NetSimulate> netSimulates)
        {
            NetSimulates.AddRange(netSimulates);
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write((byte)NetSimulates.Count);
            for (int p = 0; p < NetSimulates.Count; p++)
            {
                var NetSimulate = NetSimulates[p];
                writer.Write(NetSimulate.StartStep);
                writer.Write((ushort)NetSimulate.m_electrics.Count);
                for (int i = 0; i < NetSimulate.m_electrics.Count; i++)
                {
                    byte cellFaceCount = (byte)NetSimulate.m_electrics[i].Count();
                    writer.Write(cellFaceCount);
                    foreach (var item in NetSimulate.m_electrics[i])
                    {
                        writer.Write(item);
                    }
                }
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            byte count = reader.ReadByte();
            for (byte i = 0; i < count; i++)
            {
                SubsystemElectricity.NetSimulate netSimulate = new SubsystemElectricity.NetSimulate();
                netSimulate.StartStep = reader.ReadInt32();
                ushort m_electricsCount = reader.ReadUInt16();
                netSimulate.m_electrics = new List<IEnumerable<CellFace>>();
                for (int p = 0; p < m_electricsCount; p++)
                {
                    byte cellFaceCount = reader.ReadByte();
                    List<CellFace> cellFaces = new List<CellFace>();
                    for (int t = 0; t < cellFaceCount; t++)
                    {
                        cellFaces.Add(reader.ReadCellFace());
                    }
                    netSimulate.m_electrics.Add(cellFaces);
                }
                NetSimulates.Add(netSimulate);
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            m_subsystem = projectNet.FindSubsystem<SubsystemElectricity>();
            m_subsystem.list.AddRange(NetSimulates);
        }
    }
}
