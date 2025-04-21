using Engine;
using Engine.Graphics;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Game;

public abstract class DoorBlock : Block, IElectricElementBlock
{
    public float m_pivotDistance;

    public string m_modelName;

    public BlockMesh m_standaloneBlockMesh = new BlockMesh();

    public BlockMesh[] m_blockMeshesByData = new BlockMesh[16];

    public BoundingBox[][] m_collisionBoxesByData = new BoundingBox[16][];

    public DoorBlock(string modelName, float pivotDistance)
    {
        m_modelName = modelName;
        m_pivotDistance = pivotDistance;
    }

    public override void Initialize()
    {
        Model model = ContentManager.Get<Model>(m_modelName);
        Matrix boneAbsoluteTransform = BlockMesh.GetBoneAbsoluteTransform(model.FindMesh("Door").ParentBone);
        for (int i = 0; i < 16; i++)
        {
            int rotation = GetRotation(i);
            bool open = GetOpen(i);
            bool rightHanded = GetRightHanded(i);
            float num = (!rightHanded) ? 1 : (-1);
            m_blockMeshesByData[i] = new BlockMesh();
            Matrix identity = Matrix.Identity;
            identity *= Matrix.CreateScale(0f - num, 1f, 1f);
            identity *= Matrix.CreateTranslation((0.5f - m_pivotDistance) * num, 0f, 0f) * Matrix.CreateRotationY(open ? (num * (float)Math.PI / 2f) : 0f) * Matrix.CreateTranslation((0f - (0.5f - m_pivotDistance)) * num, 0f, 0f);
            identity *= Matrix.CreateTranslation(0f, 0f, 0.5f - m_pivotDistance) * Matrix.CreateRotationY(rotation * (float)Math.PI / 2f) * Matrix.CreateTranslation(0.5f, 0f, 0.5f);
            m_blockMeshesByData[i].AppendModelMeshPart(model.FindMesh("Door").MeshParts[0], boneAbsoluteTransform * identity, makeEmissive: false, !rightHanded, doubleSided: false, flipNormals: false, Color.White);
            BoundingBox boundingBox = m_blockMeshesByData[i].CalculateBoundingBox();
            // 提取 Max 分量
            Vector3 max = boundingBox.Max;

            // 修改 Max.Y 的值
            max.Y = 1f;

            // 将修改后的值赋回 BoundingBox.Max
            boundingBox.Max = max;

            // 设置碰撞箱
            m_collisionBoxesByData[i] = new BoundingBox[1]
            {
                boundingBox
            };
        }
        m_standaloneBlockMesh.AppendModelMeshPart(model.FindMesh("Door").MeshParts[0], boneAbsoluteTransform * Matrix.CreateTranslation(0f, -1f, 0f), makeEmissive: false, flipWindingOrder: false, doubleSided: false, flipNormals: false, Color.White);
        base.Initialize();
    }

    public override void GenerateTerrainVertices(BlockGeometryGenerator generator, TerrainGeometry geometry, int value, int x, int y, int z)
    {
        int num = Terrain.ExtractData(value);
        if (IsBottomPart(generator.Terrain, x, y, z) && num < m_blockMeshesByData.Length)
        {
            generator.GenerateMeshVertices(this, x, y, z, m_blockMeshesByData[num], Color.White, null, geometry.SubsetAlphaTest);
        }
        Vector2 centerOffset = GetRightHanded(num) ? new Vector2(-0.45f, 0f) : new Vector2(0.45f, 0f);
        generator.GenerateWireVertices(value, x, y, z, GetHingeFace(num), 0.01f, centerOffset, geometry.SubsetOpaque);
    }

    public float tx = 0.09375f;
    public float ty = 0.375f;

    public override TerrainVertex SetDiggingCrackingTextureTransform(TerrainVertex vertex)
    {
        float fx = vertex.Tx / 32767f;
        float fy = vertex.Ty / 37267f;
        if (fx <= tx) vertex.Tx = 0;
        else vertex.Tx = 32767;
        if (fy <= ty) vertex.Ty = 0;
        else vertex.Ty = 32767;
        return vertex;
    }
    public override void DrawBlock(PrimitivesRenderer3D primitivesRenderer, int value, Color color, float size, ref Matrix matrix, DrawBlockEnvironmentData environmentData)
    {
        BlocksManager.DrawMeshBlock(primitivesRenderer, m_standaloneBlockMesh, color, 0.75f * size, ref matrix, environmentData);
    }

    public override int GetShadowStrength(int value)
    {
        if (!GetOpen(Terrain.ExtractData(value)))
        {
            return DefaultShadowStrength;
        }
        return 4;
    }

    /// <summary>
    /// 获取放置参数
    /// </summary>
    /// <param name="subsystemTerrain"> 地形子系统 </param>
    /// <param name="componentMiner"> 矿工对象 </param>
    /// <param name="value"> 方块 Data 值，在 DoorBlock 门方块中，该值未使用 </param>
    /// <param name="raycastResult"> 光线投射结果 </param>
    /// <returns> 方块放置参数 </returns>
    public override BlockPlacementData GetPlacementValue(SubsystemTerrain subsystemTerrain, ComponentMiner componentMiner, int value, TerrainRaycastResult raycastResult)
    {
        // 获取矿工（这是应该是玩家）的面朝向量，即前面的方向
        var forward = Matrix.CreateFromQuaternion(componentMiner.ComponentCreature.ComponentCreatureModel.EyeRotation).Forward;

        // 计算面朝向量在各个轴方向上的投影值
        var projectionZPositive = Vector3.Dot(forward, Vector3.UnitZ); // 面朝向量在 +Z 方向的投影
        var projectionXPositive = Vector3.Dot(forward, Vector3.UnitX); // 面朝向量在 +X 方向的投影
        var projectionZNegative = Vector3.Dot(forward, -Vector3.UnitZ); // 面朝向量在 -Z 方向的投影
        var projectionXNegative = Vector3.Dot(forward, -Vector3.UnitX); // 面朝向量在 -X 方向的投影

        // 计算最大投影长度以确定门最终的朝向
        var maxProjection = MathUtils.Max(projectionZPositive, projectionXPositive, projectionZNegative, projectionXNegative);

        // 门的朝向，0-前 1-右 2-后 3-左
        //          2-back
        //          +----+
        //  3-left  |    | 1-right
        //          +----+
        //         0-forward
        var rotation = 0;

        // 门的朝向根据 x, z 轴投影长度最大值确定
        if (maxProjection == projectionZPositive)
        {
            rotation = 2;
        }
        else if (maxProjection == projectionXPositive)
        {
            rotation = 3;
        }
        else if (maxProjection == projectionZNegative)
        {
            rotation = 0;
        }
        else if (maxProjection == projectionXNegative)
        {
            rotation = 1;
        }

        // 通过 CellFace 获取放置门方块的坐标
        var point = CellFace.FaceToPoint3(raycastResult.CellFace.Face);
        var x = raycastResult.CellFace.X + point.X;
        var y = raycastResult.CellFace.Y + point.Y;
        var z = raycastResult.CellFace.Z + point.Z;

        // 获取左边相邻方块的 x, z 坐标
        var leftNeighborX = 0;
        var leftNeighborY  = 0;
        switch (rotation)
        {
            case 0:
                leftNeighborX = x - 1;
                leftNeighborY = z;
                break;
            case 1:
                leftNeighborX = x;
                leftNeighborY = z + 1;
                break;
            case 2:
                leftNeighborX = x + 1;
                leftNeighborY = z;
                break;
            case 3:
                leftNeighborX = x;
                leftNeighborY = z - 1;
                break;
        }

        // 根据左边相邻方块是否透明设置门方块的手性，左边或者右边
        var neighborBlock = BlocksManager.Blocks[subsystemTerrain.Terrain.GetCellContents(leftNeighborX, y, leftNeighborY)];
        var rightHanded = neighborBlock is { IsTransparent: true};
        // AlphaTestCubeBlock 等透明方块例如玻璃，树叶等不受方块是否透明的限制
        if (neighborBlock is AlphaTestCubeBlock)
        {
            rightHanded = false;
        }

        var data = SetRightHanded(SetOpen(SetRotation(0, rotation), open: false), rightHanded);
        var result = new BlockPlacementData
        {
            Value = Terrain.ReplaceData(Terrain.ReplaceContents(0, BlockIndex), data),
            CellFace = raycastResult.CellFace
        };
        return result;
    }

    public override BoundingBox[] GetCustomCollisionBoxes(SubsystemTerrain terrain, int value)
    {
        int num = Terrain.ExtractData(value);
        if (num < m_collisionBoxesByData.Length)
        {
            return m_collisionBoxesByData[num];
        }
        return null;
    }

    public override bool ShouldAvoid(int value)
    {
        return !GetOpen(Terrain.ExtractData(value));
    }

    public override bool IsHeatBlocker(int value)
    {
        return !GetOpen(Terrain.ExtractData(value));
    }

    public ElectricElement CreateElectricElement(SubsystemElectricity subsystemElectricity, int value, int x, int y, int z)
    {
        int data = Terrain.ExtractData(value);
        return new DoorElectricElement(subsystemElectricity, new CellFace(x, y, z, GetHingeFace(data)));
    }

    public ElectricConnectorType? GetConnectorType(SubsystemTerrain terrain, int value, int face, int connectorFace, int x, int y, int z)
    {
        int hingeFace = GetHingeFace(Terrain.ExtractData(value));
        if (face == hingeFace)
        {
            ElectricConnectorDirection? connectorDirection = SubsystemElectricity.GetConnectorDirection(hingeFace, 0, connectorFace);
            if (connectorDirection == ElectricConnectorDirection.Right || connectorDirection == ElectricConnectorDirection.Left || connectorDirection == ElectricConnectorDirection.In)
            {
                return ElectricConnectorType.Input;
            }
        }
        return null;
    }

    public int GetConnectionMask(int value)
    {
        return int.MaxValue;
    }

    public static int GetRotation(int data)
    {
        return data & 3;
    }

    public static bool GetOpen(int data)
    {
        return (data & 4) != 0;
    }

    public static bool GetRightHanded(int data)
    {
        return (data & 8) == 0;
    }

    public static int SetRotation(int data, int rotation)
    {
        return (data & -4) | (rotation & 3);
    }

    public static int SetOpen(int data, bool open)
    {
        if (!open)
        {
            return data & -5;
        }
        return data | 4;
    }

    public static int SetRightHanded(int data, bool rightHanded)
    {
        if (rightHanded)
        {
            return data & -9;
        }
        return data | 8;
    }

    public static bool IsTopPart(Terrain terrain, int x, int y, int z)
    {
        return BlocksManager.Blocks[terrain.GetCellContents(x, y - 1, z)] is DoorBlock;
    }

    public static bool IsBottomPart(Terrain terrain, int x, int y, int z)
    {
        return BlocksManager.Blocks[terrain.GetCellContents(x, y + 1, z)] is DoorBlock;
    }

    public static int GetHingeFace(int data)
    {
        int rotation = GetRotation(data);
        int num = (rotation - 1 < 0) ? 3 : (rotation - 1);
        if (!GetRightHanded(data))
        {
            num = CellFace.OppositeFace(num);
        }
        return num;
    }
}
