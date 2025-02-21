using Engine.Graphics;
using System;
using System.Collections.Generic;

namespace Game;

public class TerrainGeometry
{
    public TerrainGeometrySubset SubsetOpaque;

    public TerrainGeometrySubset SubsetAlphaTest;

    public TerrainGeometrySubset SubsetTransparent;

    public TerrainGeometrySubset[] OpaqueSubsetsByFace;

    public TerrainGeometrySubset[] AlphaTestSubsetsByFace;

    public TerrainGeometrySubset[] TransparentSubsetsByFace;

    public TerrainGeometrySubset[] Subsets;

    public Dictionary<Texture2D, TerrainGeometry[]> Draws;

    public int slice;

    public TerrainGeometry(Dictionary<Texture2D, TerrainGeometry[]> Draws, int slice = 0) { InitSubsets(); this.Draws = Draws; this.slice = slice; }

    public TerrainGeometry()
    {
        InitSubsets();
       // Draws = new Dictionary<Texture2D, TerrainGeometry[]>(); // 初始化 Draws
    }

    public void InitSubsets()
    {
        Subsets = new TerrainGeometrySubset[7];
        for (int i = 0; i < 7; i++) { Subsets[i] = new TerrainGeometrySubset(); }
        SubsetOpaque = Subsets[4];
        SubsetAlphaTest = Subsets[5];
        SubsetTransparent = Subsets[6];
        OpaqueSubsetsByFace = new TerrainGeometrySubset[6]
        {
                Subsets[0],
                Subsets[1],
                Subsets[2],
                Subsets[3],
                Subsets[4],
                Subsets[4]
        };
        AlphaTestSubsetsByFace = new TerrainGeometrySubset[6]
        {
                Subsets[5],
                Subsets[5],
                Subsets[5],
                Subsets[5],
                Subsets[5],
                Subsets[5]
        };
        TransparentSubsetsByFace = new TerrainGeometrySubset[6]
        {
                Subsets[6],
                Subsets[6],
                Subsets[6],
                Subsets[6],
                Subsets[6],
                Subsets[6]
        };
    }

    public TerrainGeometry GetGeometry(Texture2D texture)
    {
        // 判断 Draws 是否为 null
        if (Draws == null)
        {
            // 记录日志或输出错误信息（可选）
            Console.WriteLine("Error: Draws is null.");
            return CreateDefaultGeometry(); // 返回一个默认的 TerrainGeometry，避免返回 null
        }

        // 检查 texture 是否为 null
        if (texture == null)
        {
            Console.WriteLine("Error: texture is null.");
            return CreateDefaultGeometry(); // 返回一个默认的 TerrainGeometry
        }
        if (!Draws.TryGetValue(texture, out var geometries))
        {
            geometries = new TerrainGeometry[32];
            for (int i = 0; i < 32; i++)
            {
                var t = new TerrainGeometry(Draws, i); geometries[i] = t;
            }
            Draws.Add(texture, geometries);
        }
        return geometries[slice];
    }
    public void Dispose()
    {
        for (int i = 0; i < Subsets.Length; i++)
        {
            Subsets[i].Dispose();
        }
        Draws = null;
    }

    // 创建一个默认的 TerrainGeometry（可选）
    private TerrainGeometry CreateDefaultGeometry()
    {
        // 返回一个空的或默认初始化的 TerrainGeometry
        return new TerrainGeometry();
    }
}
