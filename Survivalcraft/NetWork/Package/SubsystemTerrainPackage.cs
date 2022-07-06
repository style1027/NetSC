using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine;

namespace Game.NetWork.Packages
{
    public class SubsystemTerrainPackage:IPackage
    {
        public enum DataType
        {
            RequestSyncChunks,
            SyncTerrainChunk,
            ChangeCell,
            ModifyCells
        }
        public byte ID => (byte)PacketType.SubsystemTerrain;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public DataType m_type;
        public List<Point2> RelateChunks = new List<Point2>();
        public TerrainChunk Chunk;
        public int[] Cells;
        public int[] Shafts;

        public int m_X;
        public byte m_Y;
        public int m_Z;
        public int m_value;
        public bool m_isLoad;
        public Point2 m_chunkCoords;

        public List<Point3> m_modifyCells = new List<Point3>(0);

        public List<int> m_modifyValues = new List<int>(0);

        public SubsystemTerrainPackage()
        {
            Cells = new int[65536];
            Shafts = new int[256];
        }
        public SubsystemTerrainPackage(List<Point2> points)
        {
            m_type = DataType.RequestSyncChunks;
            RelateChunks.AddRange(points);
        }
        public SubsystemTerrainPackage(TerrainChunk chunk)
        {
            m_type = DataType.SyncTerrainChunk;
            Chunk = chunk;
            m_chunkCoords = Chunk.Coords;
        }
        public SubsystemTerrainPackage(List<Point3> modifyCells, List<int> modifyValues)
        {
            m_type = DataType.ModifyCells;
            m_modifyCells = modifyCells;
            m_modifyValues = modifyValues;
        }


        public SubsystemTerrainPackage(int x,int y,int z,int v)
        {
            m_type = DataType.ChangeCell;
            m_X = x;
            m_Y = (byte)y;
            m_Z = z;
            m_value = v;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            var subsystemTerrain = writer.Project.FindSubsystem<SubsystemTerrain>();
            writer.Write((byte)m_type);
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    writer.Write((byte)RelateChunks.Count);
                    foreach (var p in RelateChunks)
                    {
                        writer.Write(p);
                    }
                    break;
                case DataType.SyncTerrainChunk:
                    writer.Write(Chunk.Coords);
                    var loaded = subsystemTerrain.TerrainSerializer.m_chunkOffsets.ContainsKey(Chunk.Coords);
                    writer.Write(loaded);
                    if (loaded)
                    {
                        for (int i = 0; i < Chunk.Cells.Length; i++)
                        {
                            writer.Write(Chunk.Cells[i]);
                        }
                        for (int i = 0; i < Chunk.Shafts.Length; i++)
                        {
                            writer.Write(Chunk.Shafts[i]);
                        }
                    }
                    break;
                case DataType.ChangeCell:
                    writer.Write(m_X);
                    writer.Write(m_Y);
                    writer.Write(m_Z);
                    writer.Write(m_value);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = (DataType)reader.ReadByte();
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    byte count = reader.ReadByte();
                    for (int i = 0; i < count; i++)
                    {
                        Point2 Pointx = reader.ReadPoint2();
                        RelateChunks.Add(Pointx);
                    }
                    break;
                case DataType.SyncTerrainChunk:
                    m_chunkCoords = reader.ReadPoint2();
                    bool loaded = reader.ReadBoolean();
                    if (loaded)
                    {
                        for (int i = 0; i < 65536; i++)
                        {
                            Cells[i] = reader.ReadInt32();
                        }
                        for (int i = 0; i < 256; i++)
                        {
                            Shafts[i] = reader.ReadInt32();
                        }
                    }
                    break;
                case DataType.ChangeCell:
                    m_X = reader.ReadInt32();
                    m_Y = reader.ReadByte();
                    m_Z = reader.ReadInt32();
                    m_value = reader.ReadInt32();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemTerrain = projectNet.FindSubsystem<SubsystemTerrain>();
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    foreach (var point in RelateChunks)
                    {
                        var chunk = subsystemTerrain.Terrain.GetChunkAtCoords(point.X, point.Y);
                        if (chunk == null)
                        {
                            var tmp_chunk = subsystemTerrain.Terrain.AllocateChunk(point.X, point.Y);
                            Task.Run(delegate {
                                while (tmp_chunk.ThreadState < TerrainChunkState.InvalidLight) ;
                                netNode.QueuePackage(new SubsystemTerrainPackage(tmp_chunk));
                            });
                        }
                        else
                        {
                            netNode.QueuePackage(new SubsystemTerrainPackage(chunk));
                        }
                    }
                    RelateChunks.Clear();
                    break;
                case DataType.SyncTerrainChunk:
                    var chunk2 = subsystemTerrain.Terrain.GetChunkAtCoords(m_chunkCoords.X, m_chunkCoords.Y);
                    if (m_isLoad)
                    {
                        if (chunk2 != null)
                        {
                            for (int i = 0; i < 65536; i++)
                            {
                                chunk2.Cells[i] = Cells[i];
                            }
                            for (int i = 0; i < 256; i++)
                            {
                                chunk2.Shafts[i] = Shafts[i];
                            }
                        }
                    }
                    else if (chunk2 != null)
                    {
                        chunk2.IsRequested = false;
                        chunk2.IsLoaded = true;
                        chunk2.ThreadState = TerrainChunkState.InvalidContents1;
                        chunk2.WasUpgraded = true;
                    }
                    break;
                case DataType.ChangeCell:
                    if (subsystemTerrain.Terrain.GetChunkAtCell(m_X, m_Z) != null)
                    {
                        subsystemTerrain.ChangeCellNet(m_X, m_Y, m_Z, m_value);
                    }
                    else
                    {
                        (subsystemTerrain.TerrainSerializer as TerrainSerializerNet).InvalidateChunk(m_X >> 4, m_Z >> 4);
                    }
                    break;
            }
        }
    }
}
