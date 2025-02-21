using Engine;
using Engine.Graphics;
using System;
using System.Collections.Generic;
namespace Game;


public class TerrainRenderer : IDisposable
{
    public SubsystemTerrain m_subsystemTerrain;

    public SubsystemSky m_subsystemSky;

    public SubsystemAnimatedTextures m_subsystemAnimatedTextures;

    public static Shader m_opaqueShader;

    public static Shader m_alphaTestedShader;

    public static Shader m_transparentShader;

    public SamplerState m_samplerState = new SamplerState
    {
        AddressModeU = TextureAddressMode.Clamp,
        AddressModeV = TextureAddressMode.Clamp,
        FilterMode = TextureFilterMode.Point,
        MaxLod = 0f
    };

    public SamplerState m_samplerStateMips = new SamplerState
    {
        AddressModeU = TextureAddressMode.Clamp,
        AddressModeV = TextureAddressMode.Clamp,
        FilterMode = TextureFilterMode.PointMipLinear,
        MaxLod = 4f
    };

    public DynamicArray<TerrainChunk> m_chunksToDraw = new DynamicArray<TerrainChunk>();

    public static DynamicArray<int> m_tmpIndices = new DynamicArray<int>();

    public static bool DrawChunksMap;

    public static int ChunksDrawn;

    public static int ChunkDrawCalls;

    public static int ChunkTrianglesDrawn;

    public string ChunksGpuMemoryUsage
    {
        get
        {
            long num = 0L;
            TerrainChunk[] allocatedChunks = m_subsystemTerrain.Terrain.AllocatedChunks;
            foreach (TerrainChunk terrainChunk in allocatedChunks)
            {
                if (terrainChunk.Geometry != null)
                {
                    foreach (TerrainChunkGeometry.Buffer buffer in terrainChunk.Buffers)
                    {
                        num += (buffer.VertexBuffer?.GetGpuMemoryUsage() ?? 0);
                        num += (buffer.IndexBuffer?.GetGpuMemoryUsage() ?? 0);
                    }
                }
            }
            return $"{num / 1024 / 1024:0.0}MB";
        }
    }

    public TerrainRenderer(SubsystemTerrain subsystemTerrain)
    {
        m_subsystemTerrain = subsystemTerrain;
        m_subsystemSky = subsystemTerrain.Project.FindSubsystem<SubsystemSky>(throwOnError: true);
        m_subsystemAnimatedTextures = subsystemTerrain.SubsystemAnimatedTextures;
        if (m_opaqueShader == null) m_opaqueShader = new Shader(ShaderCodeManager.GetFast("Shaders/Opaque.vsh"), ShaderCodeManager.GetFast("Shaders/Opaque.psh"), new ShaderMacro[] { new ShaderMacro("Opaque") });
        if (m_alphaTestedShader == null) m_alphaTestedShader = new Shader(ShaderCodeManager.GetFast("Shaders/AlphaTested.vsh"), ShaderCodeManager.GetFast("Shaders/AlphaTested.psh"), new ShaderMacro[] { new ShaderMacro("ALPHATESTED") });
        if (m_transparentShader == null) m_transparentShader = new Shader(ShaderCodeManager.GetFast("Shaders/Transparent.vsh"), ShaderCodeManager.GetFast("Shaders/Transparent.psh"), new ShaderMacro[] { new ShaderMacro("Transparent") });
        Display.DeviceReset += Display_DeviceReset;
    }

    public void PrepareForDrawing(Camera camera)
    {
        Vector2 xZ = camera.ViewPosition.XZ;
        float num = MathUtils.Sqr(m_subsystemSky.VisibilityRange);
        BoundingFrustum viewFrustum = camera.ViewFrustum;
        int gameWidgetIndex = camera.GameWidget.GameWidgetIndex;
        m_chunksToDraw.Clear();
        TerrainChunk[] allocatedChunks = m_subsystemTerrain.Terrain.AllocatedChunks;
        foreach (TerrainChunk terrainChunk in allocatedChunks)
        {
            if (!terrainChunk.HazeEnds.ContainsKey(gameWidgetIndex)) terrainChunk.HazeEnds.Add(gameWidgetIndex, 0);
            if (terrainChunk.NewGeometryData)
            {
                lock (terrainChunk.Geometry)
                {
                    if (terrainChunk.NewGeometryData)
                    {
                        terrainChunk.NewGeometryData = false;
                        SetupTerrainChunkGeometryVertexIndexBuffers(terrainChunk);
                    }
                }
            }
            terrainChunk.DrawDistanceSquared = Vector2.DistanceSquared(xZ, terrainChunk.Center);
            if (terrainChunk.DrawDistanceSquared <= num)
            {
                if (viewFrustum.Intersection(terrainChunk.BoundingBox))
                {
                    m_chunksToDraw.Add(terrainChunk);
                }
                if (terrainChunk.State != TerrainChunkState.Valid)
                {
                    continue;
                }
                float num2 = terrainChunk.HazeEnds[gameWidgetIndex];
                if (num2 != 3.40282347E+38f)
                {
                    if (num2 == 0f)
                    {
                        StartChunkFadeIn(camera, terrainChunk);
                    }
                    else
                    {
                        RunChunkFadeIn(camera, terrainChunk);
                    }
                }
            }
            else
            {
                terrainChunk.HazeEnds[gameWidgetIndex] = 0f;
            }
        }
        ChunksDrawn = 0;
        ChunkDrawCalls = 0;
        ChunkTrianglesDrawn = 0;
    }

    public void DrawOpaque(Camera camera)
    {
        int gameWidgetIndex = camera.GameWidget.GameWidgetIndex;
        Vector3 viewPosition = camera.ViewPosition;
        Vector3 v = new Vector3(MathUtils.Floor(viewPosition.X), 0f, MathUtils.Floor(viewPosition.Z));
        Matrix value = Matrix.CreateTranslation(v - viewPosition) * camera.ViewMatrix.OrientationMatrix * camera.ProjectionMatrix;
        Display.BlendState = BlendState.Opaque;
        Display.DepthStencilState = DepthStencilState.Default;
        Display.RasterizerState = RasterizerState.CullCounterClockwiseScissor;
        m_opaqueShader.GetParameter("u_origin", true).SetValue(v.XZ);
        m_opaqueShader.GetParameter("u_viewProjectionMatrix", true).SetValue(value);
        m_opaqueShader.GetParameter("u_viewPosition", true).SetValue(viewPosition);
        m_opaqueShader.GetParameter("u_samplerState", true).SetValue(SettingsManager.TerrainMipmapsEnabled ? m_samplerStateMips : m_samplerState);
        m_opaqueShader.GetParameter("u_fogYMultiplier", true).SetValue(m_subsystemSky.VisibilityRangeYMultiplier);
        m_opaqueShader.GetParameter("u_fogColor", true).SetValue(new Vector3(m_subsystemSky.ViewFogColor));
        m_opaqueShader.GetParameter("u_fogBottomTopDensity").SetValue(new Vector3(m_subsystemSky.ViewFogBottom, m_subsystemSky.ViewFogTop, m_subsystemSky.ViewFogDensity));
        ShaderParameter parameter = m_opaqueShader.GetParameter("u_hazeStartDensity");
        ModsManager.HookAction("SetShaderParameter", (modLoader) => { modLoader.SetShaderParameter(m_opaqueShader, camera); return true; });
        Point2 point = Terrain.ToChunk(camera.ViewPosition.XZ);
        var chunk = m_subsystemTerrain.Terrain.GetChunkAtCoords(point.X, point.Y);
        for (int i = 0; i < m_chunksToDraw.Count; i++)
        {
            TerrainChunk terrainChunk = m_chunksToDraw[i];
            float num = MathUtils.Min(terrainChunk.HazeEnds[gameWidgetIndex], m_subsystemSky.ViewHazeStart + 1f / m_subsystemSky.ViewHazeDensity);
            float num2 = MathUtils.Min(m_subsystemSky.ViewHazeStart, num - 1f);
            parameter.SetValue(new Vector2(num2, 1f / (num - num2)));
            int num3 = 16;
            if (viewPosition.Z > terrainChunk.BoundingBox.Min.Z)
            {
                num3 |= 1;
            }
            if (viewPosition.X > terrainChunk.BoundingBox.Min.X)
            {
                num3 |= 2;
            }
            if (viewPosition.Z < terrainChunk.BoundingBox.Max.Z)
            {
                num3 |= 4;
            }
            if (viewPosition.X < terrainChunk.BoundingBox.Max.X)
            {
                num3 |= 8;
            }
            DrawTerrainChunkGeometrySubsets(m_opaqueShader, terrainChunk, num3);
            ChunksDrawn++;
        }
    }

    public void DrawAlphaTested(Camera camera)
    {
        int gameWidgetIndex = camera.GameWidget.GameWidgetIndex;
        Vector3 viewPosition = camera.ViewPosition;
        Vector3 v = new Vector3(MathUtils.Floor(viewPosition.X), 0f, MathUtils.Floor(viewPosition.Z));
        Matrix value = Matrix.CreateTranslation(v - viewPosition) * camera.ViewMatrix.OrientationMatrix * camera.ProjectionMatrix;
        Display.BlendState = BlendState.Opaque;
        Display.DepthStencilState = DepthStencilState.Default;
        Display.RasterizerState = RasterizerState.CullCounterClockwiseScissor;
        m_alphaTestedShader.GetParameter("u_origin", true).SetValue(v.XZ);
        m_alphaTestedShader.GetParameter("u_viewProjectionMatrix", true).SetValue(value);
        m_alphaTestedShader.GetParameter("u_viewPosition", true).SetValue(viewPosition);
        m_alphaTestedShader.GetParameter("u_samplerState", true).SetValue(SettingsManager.TerrainMipmapsEnabled ? m_samplerStateMips : m_samplerState);
        m_alphaTestedShader.GetParameter("u_fogYMultiplier", true).SetValue(m_subsystemSky.VisibilityRangeYMultiplier);
        m_alphaTestedShader.GetParameter("u_fogColor", true).SetValue(new Vector3(m_subsystemSky.ViewFogColor));
        m_alphaTestedShader.GetParameter("u_fogBottomTopDensity").SetValue(new Vector3(m_subsystemSky.ViewFogBottom, m_subsystemSky.ViewFogTop, m_subsystemSky.ViewFogDensity));
        m_alphaTestedShader.GetParameter("u_alphaThreshold").SetValue(0.5f);
        ShaderParameter parameter = m_alphaTestedShader.GetParameter("u_hazeStartDensity");
        ModsManager.HookAction("SetShaderParameter", (modLoader) => { modLoader.SetShaderParameter(m_alphaTestedShader, camera); return true; });
        for (int i = 0; i < m_chunksToDraw.Count; i++)
        {
            TerrainChunk terrainChunk = m_chunksToDraw[i];
            float num = MathUtils.Min(terrainChunk.HazeEnds[gameWidgetIndex], m_subsystemSky.ViewHazeStart + 1f / m_subsystemSky.ViewHazeDensity);
            float num2 = MathUtils.Min(m_subsystemSky.ViewHazeStart, num - 1f); ;
            parameter.SetValue(new Vector2(num2, 1f / (num - num2)));
            int subsetsMask = 32;
            DrawTerrainChunkGeometrySubsets(m_alphaTestedShader, terrainChunk, subsetsMask);
        }
    }

    public void DrawTransparent(Camera camera)
    {
        int gameWidgetIndex = camera.GameWidget.GameWidgetIndex;
        Vector3 viewPosition = camera.ViewPosition;
        Vector3 v = new Vector3(MathUtils.Floor(viewPosition.X), 0f, MathUtils.Floor(viewPosition.Z));
        Matrix value = Matrix.CreateTranslation(v - viewPosition) * camera.ViewMatrix.OrientationMatrix * camera.ProjectionMatrix;
        Display.BlendState = BlendState.AlphaBlend;
        Display.DepthStencilState = DepthStencilState.Default;
        Display.RasterizerState = ((m_subsystemSky.ViewUnderWaterDepth > 0f) ? RasterizerState.CullClockwiseScissor : RasterizerState.CullCounterClockwiseScissor);
        m_transparentShader.GetParameter("u_origin", true).SetValue(v.XZ);
        m_transparentShader.GetParameter("u_viewProjectionMatrix", true).SetValue(value);
        m_transparentShader.GetParameter("u_viewPosition", true).SetValue(viewPosition);
        m_transparentShader.GetParameter("u_samplerState", true).SetValue(SettingsManager.TerrainMipmapsEnabled ? m_samplerStateMips : m_samplerState);
        m_transparentShader.GetParameter("u_fogYMultiplier", true).SetValue(m_subsystemSky.VisibilityRangeYMultiplier);
        m_transparentShader.GetParameter("u_fogColor", true).SetValue(new Vector3(m_subsystemSky.ViewFogColor));
        m_transparentShader.GetParameter("u_fogBottomTopDensity").SetValue(new Vector3(m_subsystemSky.ViewFogBottom, m_subsystemSky.ViewFogTop, m_subsystemSky.ViewFogDensity));
        ShaderParameter parameter = m_transparentShader.GetParameter("u_hazeStartDensity");
        ModsManager.HookAction("SetShaderParameter", (modLoader) => { modLoader.SetShaderParameter(m_transparentShader, camera); return true; });
        for (int i = 0; i < m_chunksToDraw.Count; i++)
        {
            TerrainChunk terrainChunk = m_chunksToDraw[i];
            float num = MathUtils.Min(terrainChunk.HazeEnds[gameWidgetIndex], m_subsystemSky.ViewHazeStart + 1f / m_subsystemSky.ViewHazeDensity);
            float num2 = MathUtils.Min(m_subsystemSky.ViewHazeStart, num - 1f);
            parameter.SetValue(new Vector2(num2, 1f / (num - num2)));
            int subsetsMask = 64;
            DrawTerrainChunkGeometrySubsets(m_transparentShader, terrainChunk, subsetsMask);
        }
    }

    public void Dispose()
    {
        Display.DeviceReset -= Display_DeviceReset;
    }

    public void Display_DeviceReset()
    {
        m_subsystemTerrain.TerrainUpdater.DowngradeAllChunksState(TerrainChunkState.InvalidVertices1, forceGeometryRegeneration: false);
        TerrainChunk[] allocatedChunks = m_subsystemTerrain.Terrain.AllocatedChunks;
        foreach (TerrainChunk terrainChunk in allocatedChunks)
        {
            DisposeTerrainChunkGeometryVertexIndexBuffers(terrainChunk);
        }
    }

    public void DisposeTerrainChunkGeometryVertexIndexBuffers(TerrainChunk chunk)
    {
        foreach (TerrainChunkGeometry.Buffer buffer in chunk.Buffers)
        {
            buffer.Dispose();
        }
        chunk.Buffers.Clear();
        chunk.InvalidateSliceContentsHashes();
    }

    public void SetupTerrainChunkGeometryVertexIndexBuffers(TerrainChunk chunk)
    {
        DisposeTerrainChunkGeometryVertexIndexBuffers(chunk);
        CompileDrawSubsets(chunk.Draws, chunk.Buffers);
        chunk.CopySliceContentsHashes();
    }

    public static void CompileDrawSubsets(Dictionary<Texture2D, TerrainGeometry[]> list, DynamicArray<TerrainChunkGeometry.Buffer> buffers, Func<TerrainVertex, TerrainVertex> vertexTransform = null)
    {
        foreach (var item in list)
        {
            var geometry = item.Value;
            int num = 0;
            while (num < 224)
            {
                int num2 = 0;
                int num3 = 0;
                int i;
                for (i = num; i < 224; i++)
                {
                    int num4 = i / 32;
                    int num5 = i % 32;
                    TerrainGeometrySubset terrainGeometrySubset = geometry[num5].Subsets[num4];
                    if (vertexTransform != null)
                    {
                        var tmpList = new DynamicArray<TerrainVertex>();
                        for (int p = 0; p < terrainGeometrySubset.Vertices.Count; p++)
                        {
                            var vertex = vertexTransform(terrainGeometrySubset.Vertices[p]);
                            tmpList.Add(vertex);
                        }
                        terrainGeometrySubset.Vertices = tmpList;
                    }
                    if (num2 + terrainGeometrySubset.Vertices.Count > 65535 && i > num)
                    {
                        break;
                    }
                    num2 += terrainGeometrySubset.Vertices.Count;
                    num3 += terrainGeometrySubset.Indices.Count;
                }
                if (num2 > 0 && num3 > 0)
                {
                    TerrainChunkGeometry.Buffer buffer = new TerrainChunkGeometry.Buffer();
                    buffer.Texture = item.Key;
                    buffers.Add(buffer);
                    buffer.VertexBuffer = new VertexBuffer(TerrainVertex.VertexDeclaration, num2);
                    buffer.IndexBuffer = new IndexBuffer(IndexFormat.ThirtyTwoBits, num3);
                    int num6 = 0;
                    int num7 = 0;
                    for (int j = num; j < i; j++)
                    {
                        int num8 = j / 32;
                        int num9 = j % 32;
                        TerrainGeometrySubset terrainGeometrySubset2 = geometry[num9].Subsets[num8];
                        if (num9 == 0 || j == num)
                        {
                            buffer.SubsetIndexBufferStarts[num8] = num7;
                        }
                        if (terrainGeometrySubset2.Indices.Count > 0)
                        {
                            m_tmpIndices.Count = terrainGeometrySubset2.Indices.Count;
                            ShiftIndices(terrainGeometrySubset2.Indices.Array, m_tmpIndices.Array, num6, terrainGeometrySubset2.Indices.Count);
                            buffer.IndexBuffer.SetData(m_tmpIndices.Array, 0, m_tmpIndices.Count, num7);
                            num7 += m_tmpIndices.Count;
                        }
                        if (terrainGeometrySubset2.Vertices.Count > 0)
                        {
                            buffer.VertexBuffer.SetData(terrainGeometrySubset2.Vertices.Array, 0, terrainGeometrySubset2.Vertices.Count, num6);
                            num6 += terrainGeometrySubset2.Vertices.Count;
                        }
                        if (num9 == 31 || j == i - 1)
                        {
                            buffer.SubsetIndexBufferEnds[num8] = num7;
                        }
                    }
                }
                num = i;
            }
        }

    }
    public void DrawTerrainChunkGeometrySubsets(Shader shader, TerrainChunk chunk, int subsetsMask, bool ApplyTexture = true)
    {
        foreach (TerrainChunkGeometry.Buffer buffer in chunk.Buffers)
        {
            int num = 2147483647;
            int num2 = 0;
            for (int i = 0; i < 8; i++)
            {
                if (i < 7 && (subsetsMask & (1 << i)) != 0)
                {
                    if (buffer.SubsetIndexBufferEnds[i] > 0)
                    {
                        if (num == 2147483647)
                        {
                            num = buffer.SubsetIndexBufferStarts[i];
                        }
                        num2 = buffer.SubsetIndexBufferEnds[i];
                    }
                }
                else
                {
                    if (num2 > num)
                    {
                        if (ApplyTexture) shader.GetParameter("u_texture", true).SetValue(buffer.Texture);
                        Display.DrawIndexed(PrimitiveType.TriangleList, shader, buffer.VertexBuffer, buffer.IndexBuffer, num, num2 - num);
                        ChunkTrianglesDrawn += (num2 - num) / 3;
                        ChunkDrawCalls++;
                    }
                    num = 2147483647;
                }
            }
        }
    }

    public void StartChunkFadeIn(Camera camera, TerrainChunk chunk)
    {
        Vector3 viewPosition = camera.ViewPosition;
        Vector2 v = new Vector2(chunk.Origin.X, chunk.Origin.Y);
        Vector2 v2 = new Vector2(chunk.Origin.X + 16, chunk.Origin.Y);
        Vector2 v3 = new Vector2(chunk.Origin.X, chunk.Origin.Y + 16);
        Vector2 v4 = new Vector2(chunk.Origin.X + 16, chunk.Origin.Y + 16);
        float x = Vector2.Distance(viewPosition.XZ, v);
        float x2 = Vector2.Distance(viewPosition.XZ, v2);
        float x3 = Vector2.Distance(viewPosition.XZ, v3);
        float x4 = Vector2.Distance(viewPosition.XZ, v4);
        chunk.HazeEnds[camera.GameWidget.GameWidgetIndex] = MathUtils.Max(MathUtils.Min(x, x2, x3, x4), 0.001f);
    }

    public void RunChunkFadeIn(Camera camera, TerrainChunk chunk)
    {
        chunk.HazeEnds[camera.GameWidget.GameWidgetIndex] += 32f * Time.FrameDuration;
        if (chunk.HazeEnds[camera.GameWidget.GameWidgetIndex] >= m_subsystemSky.VisibilityRange)
        {
            chunk.HazeEnds[camera.GameWidget.GameWidgetIndex] = 3.40282347E+38f;
        }
    }

    public static void ShiftIndices(int[] source, int[] destination, int shift, int count)
    {
        for (int i = 0; i < count; i++)
        {
            destination[i] = (source[i] + shift);
        }
    }
}
