using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Game;

/* Chunk 数据块中未压缩的 Block 方块结构以及 Shaft 簇的结构:
 *
 *                              (0xFFFFC000)              (0x3C00)       (0x3FF)
 *                  +-------------- data ---------------+ +light+ +---- contents ----+
 *                  |                                   | |     | |                  |
 *      BlockValue: 0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0      (32 bit)
 *
 *                   (0xFF000000)                     (0xF000)              (0xFF)
 *
 * 2.3 版本的 Shaft 簇信息如下，使用 4 Byte 32 bit 存储:
 *
                    (0xFF000000)                     (0xF000)              (0xFF)
 *                 sun light height                   humidity            top height
 *                  +-------------+                   +-----+          +-------------+
 *                  |             |                   |     |          |             |
 *      ShaftValue: 0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0      (32 bit)
 *                                   |             |          |     |
 *                                   +-------------+          +-----+
 *                                    bottom height         temperature
 *                                      (0xFF0000)            (0xF00)
 *
 * 2.4 版本的 Shaft 簇信息如下，使用 8 Byte 64 bit 存储:
 *                                                               (0xFFF00000000)
 *                                                               sun light height
 *                                                           +----------------------+
 *                                                           |                      |
 *      High32Bit: 0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0      (32 bit)
 *
 *                                          (0xF0000)                (0xFFF)
 *                                          humidity                top height
 *                                          +-----+          +----------------------+
 *                                          |     |          |                      |
 *       Low32Bit: 0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0      (64 bit)
 *                 |                      |          |     |
 *                 +----------------------+          +-----+
 *                        bottom height            temperature
 *                         (0xFFF00000)              (0xF000)
 *
 * 对于 Block 方块的结构，在存储前 light 光照位的信息会被清除，并用于存储使用 RLE 算法计算出的该 Block 方块在 Chunk 中重复的次数，即:
 *
 *                                  (0xFFFFC000)              (0x3C00)       (0x3FF)
 *                      +-------------- data ---------------+ +count+ +---- contents ----+
 *                      |                                   | |     | |                  |
 *      ValueCountPair: 0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0  0 0 0 0 0 0 0 0      (32 bit)
 */

/// <summary>
/// 地形信息
/// </summary>
public class Terrain : IDisposable
{
    public class ChunksStorage
    {
        public const int Shift = 8;

        public const int Capacity = 65536;

        public const int CapacityMinusOne = 0xFFFF;

        public TerrainChunk[] m_array = new TerrainChunk[Capacity];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TerrainChunk Get(int x, int y)
        {
            var index = (x + (y << Shift)) & CapacityMinusOne;
            TerrainChunk terrainChunk;
            while (true)
            {
                terrainChunk = m_array[index];
                if (terrainChunk == null)
                {
                    return null;
                }

                if (terrainChunk.Coords.X == x && terrainChunk.Coords.Y == y)
                {
                    break;
                }

                index = (index + 1) & CapacityMinusOne;
            }

            return terrainChunk;
        }

        public void Add(int x, int y, TerrainChunk chunk)
        {
            var index = (x + (y << Shift)) & CapacityMinusOne;
            while (m_array[index] != null)
            {
                index = (index + 1) & CapacityMinusOne;
            }

            m_array[index] = chunk;
        }

        public void Remove(int x, int y)
        {
            var index = (x + (y << Shift)) & CapacityMinusOne;
            while (true)
            {
                TerrainChunk terrainChunk = m_array[index];
                if (terrainChunk == null)
                {
                    return;
                }

                if (terrainChunk.Coords.X == x && terrainChunk.Coords.Y == y)
                {
                    break;
                }

                index = (index + 1) & CapacityMinusOne;
            }

            m_array[index].Dispose();
            m_array[index] = null;
        }
    }

    /// <summary>
    /// 区块高度
    /// </summary>
    public const int Height = 512;

    /// <summary>
    /// 数据块区块坐标的偏移
    /// </summary>
    public const int ChunkRegionCoordsShift = 4;

    /// <summary>
    /// 数据块坐标掩码
    /// </summary>
    public const int ChunkCoordsMask = 0xF;

    /// <summary>
    /// 内容掩码
    /// </summary>
    public const int ContentsMask = 0x3FF;

    /// <summary>
    /// 光照掩码
    /// </summary>
    public const int LightMask = 0x3C00;

    /// <summary>
    /// 光照偏移
    /// </summary>
    public const int LightShift = 10;

    /// <summary>
    /// 数据掩码
    /// </summary>
    public const int DataMask = unchecked((int)0xFFFFC000);

    /// <summary>
    /// 数据偏移
    /// </summary>
    public const int DataShift = 14;

    /// <summary>
    /// 最大高度掩码
    /// </summary>
    public const long TopHeightMask = 0xFFF;

    /// <summary>
    /// 最大高度偏移
    /// </summary>
    public const int TopHeightShift = 0;

    /// <summary>
    /// 温度掩码
    /// </summary>
    public const long TemperatureMask = 0xF000;

    /// <summary>
    /// 温度偏移
    /// </summary>
    public const int TemperatureShift = 12;

    /// <summary>
    /// 湿度掩码
    /// </summary>
    public const int HumidityMask = 0xF0000;

    /// <summary>
    /// 湿度偏移
    /// </summary>
    public const int HumidityShift = 16;

    /// <summary>
    /// 最小高度掩码
    /// </summary>
    public const long BottomHeightMask = 0xFFF00000;

    /// <summary>
    /// 最小高度偏移
    /// </summary>
    public const int BottomHeightShift = 20;

    /// <summary>
    /// 阳光高度掩码
    /// </summary>
    public const long SunlightHeightMask = 0xFFF00000000;

    /// <summary>
    /// 阳光高度偏移
    /// </summary>
    public const int SunlightHeightShift = 32;

    public ChunksStorage m_allChunks;

    public HashSet<TerrainChunk> m_allocatedChunks;

    public TerrainChunk[] m_allocatedChunksArray;

    public int SeasonTemperature;

    public int SeasonHumidity;

    public TerrainChunk[] AllocatedChunks
    {
        get
        {
            if (m_allocatedChunksArray == null)
            {
                m_allocatedChunksArray = m_allocatedChunks.ToArray();
            }

            return m_allocatedChunksArray;
        }
    }

    public Terrain()
    {
        m_allChunks = new ChunksStorage();
        m_allocatedChunks = new HashSet<TerrainChunk>();
    }

    public void Dispose()
    {
        foreach (TerrainChunk allocatedChunk in m_allocatedChunks)
        {
            allocatedChunk.Dispose();
        }
    }

    public TerrainChunk GetNextChunk(int chunkX, int chunkZ)
    {
        TerrainChunk terrainChunk = GetChunkAtCoords(chunkX, chunkZ);
        if (terrainChunk != null)
        {
            return terrainChunk;
        }

        TerrainChunk[] allocatedChunks = AllocatedChunks;
        for (int i = 0; i < allocatedChunks.Length; i++)
        {
            if (ComparePoints(allocatedChunks[i].Coords, new Point2(chunkX, chunkZ)) >= 0 && (terrainChunk == null ||
                    ComparePoints(allocatedChunks[i].Coords, terrainChunk.Coords) < 0))
            {
                terrainChunk = allocatedChunks[i];
            }
        }

        if (terrainChunk == null)
        {
            for (int j = 0; j < allocatedChunks.Length; j++)
            {
                if (terrainChunk == null || ComparePoints(allocatedChunks[j].Coords, terrainChunk.Coords) < 0)
                {
                    terrainChunk = allocatedChunks[j];
                }
            }
        }

        return terrainChunk;
    }

    public TerrainChunk GetChunkAtCoords(int chunkX, int chunkZ)
    {
        return m_allChunks.Get(chunkX, chunkZ);
    }

    public TerrainChunk GetChunkAtCell(int x, int z)
    {
        return GetChunkAtCoords(x >> 4, z >> 4);
    }

    public TerrainChunk GetChunkAtCell(int x, int y, int z)
    {
        return (y >= 0 && y < Height) ? m_allChunks.Get(x >> ChunkRegionCoordsShift, z >> ChunkRegionCoordsShift) : null;
    }

    public TerrainChunk AllocateChunk(int chunkX, int chunkZ)
    {
        if (GetChunkAtCoords(chunkX, chunkZ) != null)
        {
            throw new InvalidOperationException("Chunk already allocated.");
        }

        var terrainChunk = new TerrainChunk(this, chunkX, chunkZ);
        m_allocatedChunks.Add(terrainChunk);
        m_allChunks.Add(chunkX, chunkZ, terrainChunk);
        m_allocatedChunksArray = null;
        return terrainChunk;
    }

    public void FreeChunk(TerrainChunk chunk)
    {
        if (!m_allocatedChunks.Remove(chunk))
        {
            throw new InvalidOperationException("Chunk not allocated.");
        }

        m_allChunks.Remove(chunk.Coords.X, chunk.Coords.Y);
        m_allocatedChunksArray = null;
    }

    public static int ComparePoints(Point2 c1, Point2 c2)
    {
        if (c1.Y == c2.Y)
        {
            return c1.X - c2.X;
        }

        return c1.Y - c2.Y;
    }

    public static Point2 ToChunk(Vector2 p)
    {
        return ToChunk(ToCell(p.X), ToCell(p.Y));
    }

    public static Point2 ToChunk(int x, int z)
    {
        return new Point2(x >> ChunkRegionCoordsShift, z >> ChunkRegionCoordsShift);
    }

    public static int ToCell(float x)
    {
        return (int)MathUtils.Floor(x);
    }

    public static Point2 ToCell(float x, float y)
    {
        return new Point2((int)MathUtils.Floor(x), (int)MathUtils.Floor(y));
    }

    public static Point2 ToCell(Vector2 p)
    {
        return new Point2((int)MathUtils.Floor(p.X), (int)MathUtils.Floor(p.Y));
    }

    public static Point3 ToCell(float x, float y, float z)
    {
        return new Point3((int)MathUtils.Floor(x), (int)MathUtils.Floor(y), (int)MathUtils.Floor(z));
    }

    public static Point3 ToCell(Vector3 p)
    {
        return new Point3((int)MathUtils.Floor(p.X), (int)MathUtils.Floor(p.Y), (int)MathUtils.Floor(p.Z));
    }

    public bool IsCellValid(int x, int y, int z)
    {
        if (y >= 0)
        {
            return y < Height;
        }

        return false;
    }

    public int GetCellValue(int x, int y, int z)
    {
        if (!IsCellValid(x, y, z))
        {
            return 0;
        }

        return GetCellValueFast(x, y, z);
    }

    public int GetCellContents(int x, int y, int z)
    {
        if (!IsCellValid(x, y, z))
        {
            return 0;
        }

        return GetCellContentsFast(x, y, z);
    }

    public int GetCellLight(int x, int y, int z)
    {
        if (!IsCellValid(x, y, z))
        {
            return 0;
        }

        return GetCellLightFast(x, y, z);
    }

    public int GetCellValueFast(int x, int y, int z)
    {
        return GetChunkAtCell(x, z)?.GetCellValueFast(x & ChunkCoordsMask, y, z & ChunkCoordsMask) ?? 0;
    }

    public int GetCellValueFastChunkExists(int x, int y, int z)
    {
        return GetChunkAtCell(x, z).GetCellValueFast(x & ChunkCoordsMask, y, z & ChunkCoordsMask);
    }

    public int GetCellContentsFast(int x, int y, int z)
    {
        return ExtractContents(GetCellValueFast(x, y, z));
    }

    public int GetCellLightFast(int x, int y, int z)
    {
        return ExtractLight(GetCellValueFast(x, y, z));
    }

    public void SetCellValueFast(int x, int y, int z, int value)
    {
        GetChunkAtCell(x, z)?.SetCellValueFast(x & ChunkCoordsMask, y, z & ChunkCoordsMask, value);
    }

    public int CalculateTopmostCellHeight(int x, int z)
    {
        return GetChunkAtCell(x, z)?.CalculateTopmostCellHeight(x & ChunkCoordsMask, z & ChunkCoordsMask) ?? 0;
    }

    public long GetShaftValue(int x, int z)
    {
        return GetChunkAtCell(x, z)?.GetShaftValueFast(x & ChunkCoordsMask, z & ChunkCoordsMask) ?? 0;
    }

    public void SetShaftValue(int x, int z, long value)
    {
        GetChunkAtCell(x, z)?.SetShaftValueFast(x & ChunkCoordsMask, z & ChunkCoordsMask, value);
    }

    public int GetTemperature(int x, int z)
    {
        return ExtractTemperature(GetShaftValue(x, z));
    }

    public void SetTemperature(int x, int z, int temperature)
    {
        SetShaftValue(x, z, ReplaceTemperature(GetShaftValue(x, z), temperature));
    }

    public int GetHumidity(int x, int z)
    {
        return ExtractHumidity(GetShaftValue(x, z));
    }

    public void SetHumidity(int x, int z, int humidity)
    {
        SetShaftValue(x, z, ReplaceHumidity(GetShaftValue(x, z), humidity));
    }

    public int GetTopHeight(int x, int z)
    {
        return ExtractTopHeight(GetShaftValue(x, z));
    }

    public void SetTopHeight(int x, int z, int topHeight)
    {
        SetShaftValue(x, z, ReplaceTopHeight(GetShaftValue(x, z), topHeight));
    }

    public int GetBottomHeight(int x, int z)
    {
        return ExtractBottomHeight(GetShaftValue(x, z));
    }

    public void SetBottomHeight(int x, int z, int bottomHeight)
    {
        SetShaftValue(x, z, ReplaceBottomHeight(GetShaftValue(x, z), bottomHeight));
    }

    public int GetSunlightHeight(int x, int z)
    {
        return ExtractSunlightHeight(GetShaftValue(x, z));
    }

    public void SetSunlightHeight(int x, int z, int sunlightHeight)
    {
        SetShaftValue(x, z, ReplaceSunlightHeight(GetShaftValue(x, z), sunlightHeight));
    }

    public static int MakeBlockValue(int contents)
    {
        return contents & ContentsMask;
    }

    public static int MakeBlockValue(int contents, int light, int data)
    {
        return (contents & ContentsMask) | ((light << LightShift) & LightMask) | ((data << DataShift) & DataMask);
    }

    public static int ExtractContents(int value)
    {
        return value & ContentsMask;
    }

    public static int ExtractLight(int value)
    {
        return (value & LightMask) >> LightShift;
    }

    public static int ExtractData(int value)
    {
        return (value & DataMask) >> DataShift;
    }

    /// <summary>
    /// 提取最大高度
    /// </summary>
    /// <param name="value"> ShaftValue 簇的信息 </param>
    /// <param name="topHeightMask"> 最大高度掩码 </param>
    /// <returns> 最大高度 </returns>
    public static int ExtractTopHeight(long value, long topHeightMask = TopHeightMask)
    {
        return (int)((value & topHeightMask)>> TopHeightShift);
    }

    /// <summary>
    /// 提取最小高度
    /// </summary>
    /// <param name="value"> ShaftValue 信息 </param>
    /// <param name="bottomHeightMask"> 最小高度掩码 </param>
    /// <param name="bottomHeightShift"> 最小高度偏移 </param>
    /// <returns> 最小高度 </returns>
    public static int ExtractBottomHeight(long value, long bottomHeightMask = BottomHeightMask, int bottomHeightShift = BottomHeightShift)
    {
        return (int)((value & bottomHeightMask) >> bottomHeightShift);
    }

    /// <summary>
    /// 提取阳光高度
    /// </summary>
    /// <param name="value"> ShaftValue 信息 </param>
    /// <param name="sunlightHeightMask"> 阳光高度掩码 </param>
    /// <param name="sunlightHeightShift"> 阳光高度偏移 </param>
    /// <returns> 阳光高度 </returns>
    public static int ExtractSunlightHeight(long value, long sunlightHeightMask = SunlightHeightMask, int sunlightHeightShift = SunlightHeightShift)
    {
        return (int)((value & sunlightHeightMask) >> sunlightHeightShift);
    }

    /// <summary>
    /// 提取湿度
    /// </summary>
    /// <param name="value"> ShaftValue 信息 </param>
    /// <param name="humidityMask"> 湿度掩码 </param>
    /// <param name="humidityShift"> 湿度偏移 </param>
    /// <returns> 湿度高度 </returns>
    public static int ExtractHumidity(long value, long humidityMask = HumidityMask, int humidityShift = HumidityShift)
    {
        return (int)((value & humidityMask) >> humidityShift);
    }

    /// <summary>
    /// 提取温度
    /// </summary>
    /// <param name="value"> ShaftValue 信息 </param>
    /// <param name="temperatureMask"> 温度掩码 </param>
    /// <param name="temperatureShift"> 温度偏移 </param>
    /// <returns> 温度高度 </returns>
    public static int ExtractTemperature(long value, long temperatureMask = TemperatureMask, int temperatureShift = TemperatureShift)
    {
        return (int)((value & temperatureMask) >> temperatureShift);
    }

    public static int ReplaceContents(int value, int contents)
    {
        return value ^ ((value ^ contents) & ContentsMask);
    }

    public static int ReplaceLight(int value, int light)
    {
        return value ^ ((value ^ (light << LightShift)) & LightMask);
    }

    public static int ReplaceData(int value, int data)
    {
        return value ^ ((value ^ (data << DataShift)) & DataMask);
    }

    /// <summary>
    /// 替换最大高度
    /// </summary>
    /// <param name="value"> Shaft 簇信息 </param>
    /// <param name="topHeight"> 替换的高度 </param>
    /// <returns> 替换之后的 Shaft 簇信息 </returns>
    public static long ReplaceTopHeight(long value, int topHeight)
    {
        return value ^ ((value ^ (topHeight << TopHeightShift)) & TopHeightMask);
    }

    /// <summary>
    /// 替换最小高度
    /// </summary>
    /// <param name="value"> Shaft 簇信息 </param>
    /// <param name="bottomHeight"> 替换的高度 </param>
    /// <returns> 替换之后的 Shaft 簇信息 </returns>
    public static long ReplaceBottomHeight(long value, int bottomHeight)
    {
        return value ^ ((value ^ (bottomHeight << BottomHeightShift)) & BottomHeightMask);
    }

    /// <summary>
    /// 替换阳光高度
    /// </summary>
    /// <param name="value"> Shaft 簇信息 </param>
    /// <param name="sunlightHeight"> 替换的高度 </param>
    /// <returns> 替换之后的 Shaft 簇信息 </returns>
    public static long ReplaceSunlightHeight(long value, int sunlightHeight)
    {
        return value ^ ((value ^ ((long)sunlightHeight << SunlightHeightShift)) & SunlightHeightMask);
    }

    /// <summary>
    /// 替换湿度
    /// </summary>
    /// <param name="value"> Shaft 簇信息 </param>
    /// <param name="humidity"> 替换的湿度 </param>
    /// <returns> 替换之后的 Shaft 簇信息 </returns>
    public static long ReplaceHumidity(long value, int humidity)
    {
        return value ^ ((value ^ (humidity << HumidityShift)) & HumidityMask);
    }

    /// <summary>
    /// 替换温度
    /// </summary>
    /// <param name="value"> Shaft 簇信息 </param>
    /// <param name="temperature"> 替换的温度 </param>
    /// <returns> 替换之后的 Shaft 簇信息 </returns>
    public static long ReplaceTemperature(long value, int temperature)
    {
        return value ^ ((value ^ (temperature << TemperatureShift)) & TemperatureMask);
    }

    public int GetSeasonalTemperature(int x, int z)
    {
        return GetTemperature(x, z) + SeasonTemperature;
    }

    public int GetSeasonalTemperature(long shaftValue)
    {
        return ExtractTemperature(shaftValue) + SeasonTemperature;
    }

    public int GetSeasonalHumidity(int x, int z)
    {
        return GetHumidity(x, z) + SeasonHumidity;
    }

    public int GetSeasonalHumidity(long shaftValue)
    {
        return ExtractHumidity(shaftValue) + SeasonHumidity;
    }
}
