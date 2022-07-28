using System.Collections.Generic;
using Engine;

namespace Game.NetWork.Packages
{
    public class SubsystemTerrainPackage:IPackage
    {
        public enum DataType
        {
            RequestSyncChunks,
            SyncTerrainChunk,
            ReplyResult,
            ChangeCell,
            ModifyCells
        }
        public byte ID => (byte)PacketType.SubsystemTerrain;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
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

        public bool useLocalGenerate;

        public byte m_result;

        public SubsystemTerrainPackage()
        {
        }
        public SubsystemTerrainPackage(List<Point2> points)
        {
            m_type = DataType.RequestSyncChunks;
            RelateChunks.AddRange(points);
        }
        public SubsystemTerrainPackage(Point2 chunkCoord, byte result)
        {
            m_result = result;
            m_type = DataType.ReplyResult;
            m_chunkCoords = chunkCoord;
        }

        public SubsystemTerrainPackage(TerrainChunk chunk, bool useLocalGenerate)
        {
            this.useLocalGenerate = useLocalGenerate;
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
            writer.Write((byte)m_type);
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    writer.Write(RelateChunks.Count);
                    foreach (var p in RelateChunks)
                    {
                        writer.Write(p);
                    }
                    break;
                case DataType.SyncTerrainChunk:
                    writer.Write(Chunk.Coords);
                    writer.Write(useLocalGenerate);
                    if (!useLocalGenerate)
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
                case DataType.ReplyResult:
                    writer.Write(m_chunkCoords);
                    writer.Write(m_result);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = (DataType)reader.ReadByte();
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    int count = reader.ReadInt32();
                    for (int i = 0; i < count; i++)
                    {
                        RelateChunks.Add(reader.ReadPoint2());
                    }
                    break;
                case DataType.SyncTerrainChunk:
                    Cells = new int[65536];
                    Shafts = new int[256];
                    m_chunkCoords = reader.ReadPoint2();
                    useLocalGenerate = reader.ReadBoolean();
                    if (!useLocalGenerate)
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
                case DataType.ReplyResult:
                    m_chunkCoords = reader.ReadPoint2();
                    m_result = reader.ReadByte();
                    break;

            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemTerrain = projectNet.FindSubsystem<SubsystemTerrain>();
            switch (m_type)
            {
                case DataType.RequestSyncChunks:
                    if (!subsystemTerrain.TerrainUpdater.waitChunkList.TryGetValue(From, out var list))
                    {
                        list = new List<Point2>();
                        subsystemTerrain.TerrainUpdater.waitChunkList.Add(From, list);
                    }
#if DEBUG
                    Log.Information($"接收到请求Chunks数量[{RelateChunks.Count}]");
#endif
                    list.AddRange(RelateChunks);
                    break;
                case DataType.SyncTerrainChunk:
                    var chunk2 = subsystemTerrain.Terrain.GetChunkAtCoords(m_chunkCoords.X, m_chunkCoords.Y);
                    if (chunk2 == null) chunk2 = subsystemTerrain.Terrain.AllocateChunk(m_chunkCoords.X, m_chunkCoords.Y);
                    if (useLocalGenerate)
                    {
#if DEBUG
                        //Log.Information($"使用本地生成Chunk{m_chunkCoords}");
#endif
                        chunk2.ThreadState = TerrainChunkState.InvalidContents1;
                        chunk2.IsRequested = false;
                        chunk2.IsLoaded = true;
                        chunk2.WasUpgraded = true;
                    }
                    else
                    {
#if DEBUG
                        //Log.Information($"开始接收Chunk{m_chunkCoords}");
#endif
                        if (chunk2 != null)
                        {
                            chunk2.Cells = Cells;
                            chunk2.Shafts = Shafts;
                            chunk2.ThreadState = TerrainChunkState.InvalidLight;
                            chunk2.IsRequested = false;
                            chunk2.IsLoaded = true;
                            chunk2.WasUpgraded = true;
                        }
                    }
                    break;
                case DataType.ChangeCell:
                    int chunkX = m_X >> 4;
                    int chunkZ = m_Z >> 4;
                    if (subsystemTerrain.Terrain.GetChunkAtCoords(chunkX, chunkZ) != null)
                    {
                        subsystemTerrain.ChangeCellNet(m_X, m_Y, m_Z, m_value);
                    }
                    else
                    {
                        TerrainChunk terrainChunk = subsystemTerrain.Terrain.AllocateChunk(chunkX, chunkZ);
                        if (subsystemTerrain.TerrainSerializer.LoadChunk(terrainChunk))
                        {
                            subsystemTerrain.ChangeCellNet(m_X, m_Y, m_Z, m_value);
                        }
                    }
                    break;
                case DataType.ReplyResult:
                    chunk2 = subsystemTerrain.Terrain.GetChunkAtCoords(m_chunkCoords.X, m_chunkCoords.Y);
                    if (chunk2 != null)
                    {
                        //服务器上未加载的区块，客户端进行Free
                        if (m_result == 1)
                        {
                            subsystemTerrain.Terrain.FreeChunk(chunk2);
                        }
                        else
                        {
                            chunk2.IsRequested = false;
                            chunk2.WasUpgraded = true;
                            chunk2.WasDowngraded = true;
                        }
                    }
                    break;
            }
        }
    }
}
