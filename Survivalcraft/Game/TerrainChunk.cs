using Engine;
using Engine.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Game;

public class TerrainChunk : IDisposable
{
    public struct BrushPaint
    {
        public Point3 Position;

        public TerrainBrush Brush;
    }

    public const int SizeBits = 4;

    public const int Size = 16;

    public const int HeightBits = 9;

    public const int Height = 512;

    public const int SizeMinusOne = 15;

    public const int HeightMinusOne = 511;

    public const int SliceHeight = 16;

    public const int SlicesCount = 32;

    public Terrain Terrain;

    public Point2 Coords;

    public Point2 Origin;

    public BoundingBox BoundingBox;

    public Vector2 Center;

    public TerrainChunkState State;

    public TerrainChunkState ThreadState
    {
        get;
        set;
    }

    public bool WasDowngraded;

    public TerrainChunkState? DowngradedState;

    public bool WasUpgraded;

    public TerrainChunkState? UpgradedState;

    public float DrawDistanceSquared;

    public int LightPropagationMask;

    public int ModificationCounter;

    public int[] SliceContentsHashes = new int[SlicesCount];

    public TerrainGeometry[] ChunkSliceGeometries = new TerrainGeometry[SlicesCount];

    public bool AreBehaviorsNotified;

    public bool IsLoaded;

    public bool IsRequested;

    public volatile bool NewGeometryData;

    public int[] Cells = new int[Size * Size * Height];

    public long[] Shafts = new long[Size * Size];

    public long StartTime;

    public int[] GeneratedSliceContentsHashes = new int[SlicesCount];

    public Dictionary<int, float> HazeEnds = new Dictionary<int, float>();

    //public Dictionary<int,float> FogEnds = new Dictionary<int, float>();

    public TerrainChunkGeometry Geometry = new TerrainChunkGeometry();

    public Dictionary<Texture2D, TerrainGeometry[]> Draws = new Dictionary<Texture2D, TerrainGeometry[]>();

    public DynamicArray<TerrainChunkGeometry.Buffer> Buffers = new DynamicArray<TerrainChunkGeometry.Buffer>();


    public DynamicArray<BrushPaint> m_brushPaints = new DynamicArray<BrushPaint>();

    public TerrainChunk(Terrain terrain, int x, int z)
    {
        Terrain = terrain;
        Coords = new Point2(x, z);
        Origin = new Point2(x * Size, z * Size);
        BoundingBox = new BoundingBox(new Vector3(Origin.X, 0f, Origin.Y), new Vector3(Origin.X + Size, 512f, Origin.Y + Size));
        Center = new Vector2(Origin.X + 8f, Origin.Y + 8f);
    }

    public void Dispose()
    {
        for (int i = 0; i < Buffers.Count; i++)
        {
            Buffers[i].Dispose();
        }
        var l = Draws.ToArray();
        for (int i = 0; i < l.Length; i++)
        {
            var ll = l[i].Value.ToArray();
            for (int j = 0; j < ll.Length; j++)
            {
                ll[j].Dispose();
            }
        }
        Draws = null;
        Cells = null;
        Shafts = null;
    }

    public void InvalidateSliceContentsHashes()
    {
        for (int i = 0; i < GeneratedSliceContentsHashes.Length; i++)
        {
            GeneratedSliceContentsHashes[i] = 0;
        }
    }
    public void CopySliceContentsHashes()
    {
        for (int i = 0; i < GeneratedSliceContentsHashes.Length; i++)
        {
            GeneratedSliceContentsHashes[i] = SliceContentsHashes[i];
        }

    }

    public static bool IsCellValid(int x, int y, int z)
    {
        if (x >= 0 && x < Size && y >= 0 && y < Height && z >= 0)
        {
            return z < Size;
        }
        return false;
    }

    public static bool IsShaftValid(int x, int z)
    {
        if (x >= 0 && x < Size && z >= 0)
        {
            return z < Size;
        }
        return false;
    }

    public static int CalculateCellIndex(int x, int y, int z)
    {
        return y + x * Height + z * Height * Size;
    }

    public int CalculateTopmostCellHeight(int x, int z)
    {
        int cellIndex = CalculateCellIndex(x, HeightMinusOne, z);
        int localHeightMinusOne = HeightMinusOne;
        while (localHeightMinusOne >= 0)
        {
            if (Terrain.ExtractContents(GetCellValueFast(cellIndex)) != 0)
            {
                return localHeightMinusOne;
            }
            localHeightMinusOne--;
            cellIndex--;
        }
        return 0;
    }

    public int GetCellValueFast(int index)
    {
        return Cells[index];
    }

    public int GetCellValueFast(int x, int y, int z)
    {
        return Cells[y + x * Height + z * Height * Size];
    }

    public void SetCellValueFast(int x, int y, int z, int value)
    {
        Cells[y + x * Height + z * Height * Size] = value;
    }

    public void SetCellValueFast(int index, int value)
    {
        Cells[index] = value;
    }

    public int GetCellContentsFast(int x, int y, int z)
    {
        return Terrain.ExtractContents(GetCellValueFast(x, y, z));
    }

    public int GetCellLightFast(int x, int y, int z)
    {
        return Terrain.ExtractLight(GetCellValueFast(x, y, z));
    }

    public long GetShaftValueFast(int x, int z)
    {
        return Shafts[x + z * Size];
    }

    public void SetShaftValueFast(int x, int z, long value)
    {
        Shafts[x + z * Size] = value;

    }

    public int GetTemperatureFast(int x, int z)
    {
        return Terrain.ExtractTemperature(GetShaftValueFast(x, z));
    }

    public void SetTemperatureFast(int x, int z, int temperature)
    {
        SetShaftValueFast(x, z, Terrain.ReplaceTemperature(GetShaftValueFast(x, z), temperature));
    }

    public int GetHumidityFast(int x, int z)
    {
        return Terrain.ExtractHumidity(GetShaftValueFast(x, z));
    }

    public void SetHumidityFast(int x, int z, int humidity)
    {
        SetShaftValueFast(x, z, Terrain.ReplaceHumidity(GetShaftValueFast(x, z), humidity));
    }

    public int GetTopHeightFast(int x, int z)
    {
        return Terrain.ExtractTopHeight(GetShaftValueFast(x, z));
    }

    public void SetTopHeightFast(int x, int z, int topHeight)
    {
        SetShaftValueFast(x, z, Terrain.ReplaceTopHeight(GetShaftValueFast(x, z), topHeight));
    }

    public int GetBottomHeightFast(int x, int z)
    {
        return Terrain.ExtractBottomHeight(GetShaftValueFast(x, z));
    }

    public void SetBottomHeightFast(int x, int z, int bottomHeight)
    {
        SetShaftValueFast(x, z, Terrain.ReplaceBottomHeight(GetShaftValueFast(x, z), bottomHeight));
    }

    public int GetSunlightHeightFast(int x, int z)
    {
        return Terrain.ExtractSunlightHeight(GetShaftValueFast(x, z));
    }

    public void SetSunlightHeightFast(int x, int z, int sunlightHeight)
    {
        SetShaftValueFast(x, z, Terrain.ReplaceSunlightHeight(GetShaftValueFast(x, z), sunlightHeight));
    }
    public void AddBrushPaint(int x, int y, int z, TerrainBrush brush)
    {
        m_brushPaints.Add(new BrushPaint
        {
            Position = new Point3(x, y, z),
            Brush = brush
        });
    }

    public void ApplyBrushPaints(TerrainChunk chunk)
    {
        foreach (BrushPaint brushPaint in m_brushPaints)
        {
            brushPaint.Brush.PaintFast(chunk, brushPaint.Position.X, brushPaint.Position.Y, brushPaint.Position.Z);
        }
    }
}
