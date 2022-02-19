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
        public SubsystemTerrainPackage()
        {
        }
        public SubsystemTerrainPackage(List<Point2> points)
        {
            m_type = DataType.RequestSyncChunks;
            RelateChunks = points;
        }
        public SubsystemTerrainPackage(TerrainChunk chunk)
        {
            m_type = DataType.SyncTerrainChunk;
            Chunk = chunk;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write((byte)m_type);
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    writer.Write((byte)RelateChunks.Count);
                    foreach (var p in RelateChunks) writer.Write(p);
                    break;
                case DataType.SyncTerrainChunk:
                    writer.Write(Chunk.Coords);
                    writer.Write(Chunk);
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
                    while (count-- > 0)
                    {
                        RelateChunks.Add(reader.ReadPoint2());
                    }
                    foreach (var point in RelateChunks)
                    {
                        var chunk = subsystemTerrain.Terrain.GetChunkAtCoords(point.X, point.Y);
                        if (chunk == null)
                        {
                            //申请新的chunk
                            Task.Run(delegate {
                                chunk = subsystemTerrain.Terrain.AllocateChunk(point.X, point.Y);
                                while (chunk.ThreadState < TerrainChunkState.InvalidLight)
                                {
                                    subsystemTerrain.TerrainUpdater.UpdateChunkSingleStep(chunk, subsystemTerrain.TerrainUpdater.m_subsystemSky.SkyLightValue);
                                }
                                reader.SocketNode.QueuePackage(new SubsystemTerrainPackage(chunk));
                            });
                        }
                        else
                        {
                            reader.SocketNode.QueuePackage(new SubsystemTerrainPackage(chunk));
                        }
                    }
                    break;
                case DataType.SyncTerrainChunk:
                    var Point = reader.ReadPoint2();
                    var chunk2 = subsystemTerrain.Terrain.GetChunkAtCoords(Point.X,Point.Y);
                    reader.ReadTerrainChunk(chunk2);
                    chunk2.ThreadState = TerrainChunkState.InvalidLight;
                    break;
            }
        }
    }
}
