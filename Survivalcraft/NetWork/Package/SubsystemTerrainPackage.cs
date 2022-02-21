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
        }
        public byte ID => (byte)PacketType.SubsystemTerrain;
        public DataType m_type;
        public List<Point2> RelateChunks = new List<Point2>();
        public TerrainChunk Chunk;
        public int[] Cells;
        public int[] Shafts;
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
        }

        public void WriteData(PackageStreamWriter writer)
        {
            var subsystemTerrain = writer.Project.FindSubsystem<SubsystemTerrain>();
            writer.Write((byte)m_type);
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    writer.Write((byte)RelateChunks.Count);
                    foreach (var p in RelateChunks) writer.Write(p);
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
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = (DataType)reader.ReadByte();
            var subsystemTerrain = reader.Project.FindSubsystem<SubsystemTerrain>();
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    byte count = reader.ReadByte();
                    for (int i = 0; i < count; i++)
                    {
                        Point2 Pointx = reader.ReadPoint2();
                        RelateChunks.Add(Pointx);
                    }
                    foreach (var point in RelateChunks)
                    {
                        var chunk = subsystemTerrain.Terrain.GetChunkAtCoords(point.X, point.Y);
                        if (chunk == null)
                        {
                            chunk = subsystemTerrain.Terrain.AllocateChunk(point.X, point.Y);
                            var tmp_chunk = chunk;
                            tmp_chunk.ThreadState = TerrainChunkState.NotLoaded;
                            while (tmp_chunk.ThreadState < TerrainChunkState.InvalidLight)
                            {
                                subsystemTerrain.TerrainUpdater.UpdateChunkSingleStep(tmp_chunk, subsystemTerrain.TerrainUpdater.m_subsystemSky.SkyLightValue);
                            }
                            tmp_chunk.IsLoaded = true;
                            Console.WriteLine("发送区块" + tmp_chunk.Coords);
                            reader.SocketNode.QueuePackage(new SubsystemTerrainPackage(tmp_chunk));
                        }
                        else
                        {
                            Console.WriteLine("发送区块" + chunk.Coords);
                            reader.SocketNode.QueuePackage(new SubsystemTerrainPackage(chunk));
                        }
                    }
                    RelateChunks.Clear();
                    break;
                case DataType.SyncTerrainChunk:
                    var Point = reader.ReadPoint2();
                    bool loaded = reader.ReadBoolean();
                    var chunk2 = subsystemTerrain.Terrain.GetChunkAtCoords(Point.X, Point.Y);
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
                        if (chunk2 != null && chunk2.ThreadState == TerrainChunkState.NotLoaded)
                        {
                            for (int i = 0; i < 65536; i++)
                            {
                                chunk2.Cells[i] = Cells[i];
                            }
                            for (int i = 0; i < 256; i++)
                            {
                                chunk2.Shafts[i] = Shafts[i];
                            }
                            chunk2.ThreadState = TerrainChunkState.InvalidLight;
                            chunk2.WasUpgraded = true;
                        }

                    }
                    else {
                        if (chunk2 != null && chunk2.ThreadState == TerrainChunkState.NotLoaded)
                        {
                            Console.WriteLine("采用系统生成区块:" + chunk2.Coords);
                            chunk2.ThreadState = TerrainChunkState.InvalidContents1;
                            chunk2.WasUpgraded = true;
                        }
                    }
                    break;
            }
        }
    }
}
