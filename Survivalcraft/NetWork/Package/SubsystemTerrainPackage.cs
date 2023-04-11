using System;
using System.Collections.Generic;
using Engine;

namespace Game.NetWork.Packages
{
    public struct CellChange
    {
        public int X;
        public int Y;
        public int Z;
        public int Value;
    }
    public class SubsystemTerrainPackage:IPackage
    {
        public byte ID => (byte)PackageType.SubsystemTerrain;

        public enum DataType
        {
            RequestSyncChunks,
            SyncTerrainChunk,
            ReplyResult,
            ChangeCell,
            RequestChangeCell,
            ChangeCellList          // 有这个的话，后面创世神，命令方块处理方块就不用一个包一个包的发了
        }
        
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;
        public DataType m_type;
        public List<Point2> RelateChunks = new List<Point2>();
        public TerrainChunk Chunk;
        public int[] Cells;
        public int[] Shafts;

        public int m_X;
        public byte m_Y;
        public int m_Z;
        public int m_value;
        public bool m_useLocal;
        public Point2 m_chunkCoords;

        public List<Point3> m_modifyCells = new List<Point3>(0);

        public List<int> m_modifyValues = new List<int>(0);
        public List<CellChange> cellChanges = new List<CellChange>();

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

        public SubsystemTerrainPackage(TerrainChunk chunk,bool useLocal)
        {
            m_type = DataType.SyncTerrainChunk;
            Chunk = chunk;
            m_chunkCoords = Chunk.Coords;
            m_useLocal = useLocal;
        }

        public SubsystemTerrainPackage(List<CellChange> changeList)
        {
            cellChanges = changeList;
            m_type = DataType.ChangeCellList;
        }

        public SubsystemTerrainPackage(int x,int y,int z,int v,bool request=false)
        {
            m_type = request ? DataType.RequestChangeCell : DataType.ChangeCell;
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
                    writer.Write(m_useLocal);
                    writer.Write(Chunk.Coords);
                    if (!m_useLocal)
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
                case DataType.RequestChangeCell:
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
                case DataType.ChangeCellList:
                    writer.Write(cellChanges.Count);
                    foreach(CellChange cellChange in cellChanges)
                    {
                        writer.Write(cellChange.X);
                        writer.Write((byte)cellChange.Y);
                        writer.Write(cellChange.Z);
                        writer.Write(cellChange.Value);
                    }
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
                    m_useLocal = reader.ReadBoolean();
                    m_chunkCoords = reader.ReadPoint2();
                    if (!m_useLocal)
                    {
                        Cells = new int[65536];
                        Shafts = new int[256];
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
                case DataType.RequestChangeCell:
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
                case DataType.ChangeCellList:
                    int cellCount = reader.ReadInt32();
                    for(int index = 0; index < cellCount; index++)
                    {
                        CellChange cellChange = new CellChange();
                        cellChange.X = reader.ReadInt32();
                        cellChange.Y = reader.ReadByte();
                        cellChange.Z = reader.ReadInt32();
                        cellChange.Value = reader.ReadInt32();
                        cellChanges.Add(cellChange);
                    }
                    break;

            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemTerrain = projectNet.FindSubsystem<SubsystemTerrain>();
            switch (m_type)
            {
                case DataType.RequestSyncChunks:

#if NOGUI

                    if(Game.Server.Plugins.LimitCore.DataDictionary.LimitView == true)
                    {
                        int limitValue =  Game.Server.Plugins.LimitCore.DataDictionary.LimitViewLength;
                        int value = limitValue * 2;
                        int limitCount = value * value;
                        if (RelateChunks.Count > limitCount)
                        {
                            CommonLib.Net.RemoveClient(From, $"服务器限制视野范围为{limitValue * 16}格，请不要突破这个距离");
                            Log.Information($"玩家 {From.PlayerData.Name} 请求地图块数量突破{limitCount}个，也就是超过了 {limitValue * 16} 的视野");
                            return;
                        }
                    }

#endif
                    if (!subsystemTerrain.TerrainUpdater.waitChunkList.TryGetValue(From, out var list))
                    {
                        list = new List<Point2>();
                        subsystemTerrain.TerrainUpdater.waitChunkList.Add(From, list);
                    }
                    list.AddRange(RelateChunks);
                    break;
                case DataType.SyncTerrainChunk:
                    var chunk2 = subsystemTerrain.Terrain.GetChunkAtCoords(m_chunkCoords.X, m_chunkCoords.Y);
                    if (chunk2 == null) chunk2 = subsystemTerrain.Terrain.AllocateChunk(m_chunkCoords.X, m_chunkCoords.Y);
                    if (chunk2 != null)
                    {
                        if (m_useLocal)
                        {
                            chunk2.ThreadState = TerrainChunkState.InvalidContents1;
                        }
                        else
                        {
                            chunk2.Cells = Cells;
                            chunk2.Shafts = Shafts;
                            chunk2.ThreadState = TerrainChunkState.InvalidLight;
                        }
                        chunk2.IsRequested = false;
                        chunk2.IsLoaded = true;
                        chunk2.WasUpgraded = true;
                    }
                    break;
                case DataType.RequestChangeCell:
                case DataType.ChangeCell:
                    {
                        int chunkX = m_X >> 4;
                        int chunkZ = m_Z >> 4;
                        TerrainChunk chunk = subsystemTerrain.Terrain.GetChunkAtCoords(chunkX, chunkZ);
                        if (chunk != null)
                        {
                            if (m_type == DataType.RequestChangeCell)
                            {
                                subsystemTerrain.ChangeCell(m_X, m_Y, m_Z, m_value);
                            }
                            else
                            {
                                subsystemTerrain.ChangeCellNet(m_X, m_Y, m_Z, m_value);
                            }
                        }
                    }
                    break;
                case DataType.ReplyResult:
                    chunk2 = subsystemTerrain.Terrain.GetChunkAtCoords(m_chunkCoords.X, m_chunkCoords.Y);
                    if (chunk2 != null)
                    {
                        chunk2.IsRequested = false;
                        chunk2.WasUpgraded = true;
                        chunk2.WasDowngraded = true;
                    }
                    break;
                case DataType.ChangeCellList:
                    foreach(var cellChange in cellChanges)
                    {
                        int chunkX = cellChange.X >> 4;
                        int chunkZ = cellChange.Y >> 4;
                        TerrainChunk chunk = subsystemTerrain.Terrain.GetChunkAtCoords(chunkX, chunkZ);
                        if (chunk != null)
                        {
                            subsystemTerrain.ChangeCellNet(cellChange.X, cellChange.Y, cellChange.Z, cellChange.Value);
                        }
                    }
                    break;
            }
        }
    }
}
