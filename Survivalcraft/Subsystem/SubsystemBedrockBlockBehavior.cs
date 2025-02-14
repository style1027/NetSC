using System;
using System.Collections.Generic;
using TemplatesDatabase;
using Engine.Graphics;
using Engine;
using Game.NetWork;
using GameEntitySystem;
using System.Linq;

namespace Game
{
    public class Territoriy
    {
        public Point3 OwnChunkCoord;
        public Point2 Origin;
        public Guid OwnerGuid;
        public bool AllowPlace;
        public bool AllowDig;
        public readonly bool AllowBlockBehavior = true;
        public bool IsVisible;
        public bool ApplyToFirend;
        public BoundingBox BoundBox;
        public BoundingBox ViewBoundBox;
        private const int height = 32;//范围高度
        private const int rangeFix = 16;//显示范围修正

        public void CalculateBox(int TerritoriySize)
        {
            BoundBox = new BoundingBox(new Vector3(Origin.X - 16 * TerritoriySize, OwnChunkCoord.Y, Origin.Y - 16 * TerritoriySize), new Vector3(Origin.X + 16 * TerritoriySize + 1, OwnChunkCoord.Y + height, Origin.Y + 16 * TerritoriySize+1));
            ViewBoundBox = new BoundingBox(new Vector3(Origin.X - 16 * TerritoriySize - rangeFix, OwnChunkCoord.Y, Origin.Y - 16 * TerritoriySize - rangeFix), new Vector3(Origin.X + 16 * TerritoriySize + rangeFix + 1, OwnChunkCoord.Y + height, Origin.Y + 16 * TerritoriySize + rangeFix+1));
        }
    }



    public class SubsystemBedrockBlockBehavior : SubsystemBlockBehavior, IDrawable
    {
        public static int TerritoriySize = 1;
        //所有的领地
        public static Dictionary<Guid, Territoriy> Territories = new Dictionary<Guid, Territoriy>();
        public override int[] HandledBlocks => new int[] { 1 };
        public PrimitivesRenderer3D primitives = new PrimitivesRenderer3D();
        public int[] DrawOrders => new int[] { 2 };

        public SubsystemTerrain m_subsystemTerrain;

        public override bool OnInteract(TerrainRaycastResult raycastResult, ComponentMiner componentMiner)
        {
            if (Terrain.ExtractData(raycastResult.Value) == 0) return false;
            if (DrawText != null)
            {
                Project.FindSubsystem<SubsystemModelsRenderer>().RemoveDrawText(DrawText);
                DrawText = null;
            }
            if ((Terrain.ExtractData(raycastResult.Value) & 0x1) == 1)
            {
                if (CheckIsInTerritoriy(raycastResult.CellFace.X, raycastResult.CellFace.Z, out Territoriy territoriy))
                {
                    if (territoriy.OwnerGuid == componentMiner.ComponentPlayer.PlayerData.PlayerGUID)
                    {
                        CanvasWidget canvasWidget = new CanvasWidget() { Size = new Vector2(360, 180), HorizontalAlignment = WidgetAlignment.Near };
                        RectangleWidget rectangle = new RectangleWidget() { FillColor = Color.Black, OutlineColor = Color.White, OutlineThickness = 2f };
                        StackPanelWidget stackPanel = new StackPanelWidget() { Margin = new Vector2(10, 0), HorizontalAlignment = WidgetAlignment.Near, VerticalAlignment = WidgetAlignment.Center, Direction = LayoutDirection.Vertical };
                        CheckboxWidget show = new CheckboxWidget() { Text = "显示范围", Size = new Vector2(36f) };
                        //CheckboxWidget dig = new CheckboxWidget() { Text = "允许挖掘", Size = new Vector2(36f) };
                        //CheckboxWidget place = new CheckboxWidget() { Text = "允许放置", Size = new Vector2(36f) };
                        //CheckboxWidget behavior = new CheckboxWidget() { Text = "允许方块行为", Size = new Vector2(36f) };
                        CheckboxWidget applyToFriend = new CheckboxWidget() { Text = "队友开放", Size = new Vector2(36f) };
                        territoriy.AllowDig = false;
                        territoriy.AllowPlace = false;
                        show.CheckStatusChanged += (flag) =>
                        {
                            territoriy.IsVisible = flag;
                            CommonLib.Net.QueuePackage(new NetWork.Packages.TerritoriyPackage(territoriy));
                        };
                        //dig.CheckStatusChanged += (flag) =>
                        //{
                        //    territoriy.AllowDig = flag;
                        //    NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.TerritoriyPackage(territoriy));
                        //};
                        //place.CheckStatusChanged += (flag) =>
                        //{
                        //    territoriy.AllowPlace = flag;
                        //    NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.TerritoriyPackage(territoriy));
                        //};
                        //behavior.CheckStatusChanged += (flag) =>
                        //{
                        //  territoriy.AllowBlockBehavior = flag;
                        //  NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.TerritoriyPackage(territoriy));
                        //};
                        applyToFriend.CheckStatusChanged += (flag) =>
                        {
                            territoriy.ApplyToFirend = flag;
                            NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.TerritoriyPackage(territoriy));
                        };
                        show.IsChecked = territoriy.IsVisible;
                        //dig.IsChecked = territoriy.AllowDig;
                        //place.IsChecked = territoriy.AllowPlace;
                        //behavior.IsChecked = territoriy.AllowBlockBehavior;
                        applyToFriend.IsChecked = territoriy.ApplyToFirend;
                        canvasWidget.Children.Add(rectangle);
                        canvasWidget.Children.Add(stackPanel);
                        stackPanel.Children.Add(show);
                        //stackPanel.Children.Add(dig);
                        //stackPanel.Children.Add(place);
                        //stackPanel.Children.Add(behavior);
                        stackPanel.Children.Add(applyToFriend);
                        componentMiner.ComponentPlayer.ComponentGui.ModalPanelWidget = componentMiner.ComponentPlayer.ComponentGui.ModalPanelWidget == null ? canvasWidget : null;
                    }
                    else componentMiner.ComponentPlayer.ComponentGui.DisplaySmallMessage("你没有该领地石使用权限", Color.Yellow, false, true);
                }
                else componentMiner.ComponentPlayer.ComponentGui.DisplaySmallMessage("该领地石未生效", Color.Yellow, false, true);
            }
            return base.OnInteract(raycastResult, componentMiner);
        }

        SubsystemModelsRenderer.DrawText DrawText = null;

        public override void OnHitByProjectile(CellFace cellFace, WorldItem worldItem)
        {
            int value = m_subsystemTerrain.Terrain.GetCellValue(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z);
            if (Terrain.ExtractData(value) == 0) return;
            if (NetWork.CommonLib.WorkType != NetWork.WorkType.Client)
            {
                int v = worldItem.Value;
                if (v != 0)
                {
                    Block b = BlocksManager.Blocks[Terrain.ExtractContents(v)];
                    int data = Terrain.ExtractData(v);
                    string tmp = $"{b.CraftingId}:{data}";
                    string t = $"禁用方块ID {tmp}";
                    //try
                    //{
                    //    ClipboardManager.ClipboardString = tmp;
                    //}
                    //catch
                    //{

                    //}
                    if (DrawText == null)
                    {
                        DrawText = Project.FindSubsystem<SubsystemModelsRenderer>().AddDrawText(new Vector3(cellFace.Point) + new Vector3(0.5f), t, Color.White);
                    }
                    else
                    {
                        DrawText.Text = t;
                    }
                }
            }
        }

        public static bool CheckIsInTerritoriy(int x, int z, out Guid Owner)
        {
            foreach (var item in Territories)
            {
                var territoriy = item.Value;
                if ((x >= territoriy.Origin.X - 16 * TerritoriySize && z >= territoriy.Origin.Y - 16 * TerritoriySize) && (x <= territoriy.Origin.X + 16 * TerritoriySize && z <= territoriy.Origin.Y + 16 * TerritoriySize))
                {
                    Owner = item.Key;
                    return true;
                }
            }
            Owner = Guid.Empty;
            return false;
        }

        public static bool CheckIsInTerritoriy(int x, int z, out Territoriy territoriy)
        {
            foreach (var item in Territories)
            {
                territoriy = item.Value;
                if ((x >= territoriy.Origin.X - 16 * TerritoriySize && z >= territoriy.Origin.Y - 16 * TerritoriySize) && (x <= territoriy.Origin.X + 16 * TerritoriySize && z <= territoriy.Origin.Y + 16 * TerritoriySize))
                {
                    return true;
                }
            }
            territoriy = null;
            return false;
        }

        public static bool CheckIsInTerritoriyInnerCircle(int x, int z, out Territoriy territoriy)
        {
            foreach (var item in Territories)
            {
                territoriy = item.Value;
                if ((x >= territoriy.Origin.X - 16 * TerritoriySize + 1 && z >= territoriy.Origin.Y - 16 * TerritoriySize + 1)  && (x <= territoriy.Origin.X + 16 * TerritoriySize - 1 && z <= territoriy.Origin.Y + 16 * TerritoriySize - 1))
                {
                    return true;
                }
            }
            territoriy = null;
            return false;
        }

        public static bool CheckIsInTerritoriyBorder(int x, int z, out Territoriy territoriy)
        {
            foreach (var item in Territories)
            {
                territoriy = item.Value;
                if ((x >= territoriy.Origin.X - 16 * TerritoriySize && z >= territoriy.Origin.Y - 16 * TerritoriySize) && (x <= territoriy.Origin.X + 16 * TerritoriySize && z <= territoriy.Origin.Y + 16 * TerritoriySize))
                {
                    if(!((x >= territoriy.Origin.X - 16 * TerritoriySize + 1 && z >= territoriy.Origin.Y - 16 * TerritoriySize + 1) && (x <= territoriy.Origin.X + 16 * TerritoriySize - 1 && z <= territoriy.Origin.Y + 16 * TerritoriySize - 1)))
                    {
                        return true;
                    }
                }
            }
            territoriy = null;
            return false;
        }

        public static bool IsInTerritoriyBorder(Territoriy territoriy, int x, int z)
        {
            if ((x >= territoriy.Origin.X - 16 * TerritoriySize && z >= territoriy.Origin.Y - 16 * TerritoriySize) && (x <= territoriy.Origin.X + 16 * TerritoriySize && z <= territoriy.Origin.Y + 16 * TerritoriySize))
            {
                if (!((x >= territoriy.Origin.X - 16 * TerritoriySize + 1 && z >= territoriy.Origin.Y - 16 * TerritoriySize + 1) && (x <= territoriy.Origin.X + 16 * TerritoriySize - 1 && z <= territoriy.Origin.Y + 16 * TerritoriySize - 1)))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool AllowPlayerAction(ComponentPlayer componentPlayer, Territoriy territoriy)
        {
            if(componentPlayer != null)
            {
                //在队伍里面
                bool IsInGroup = componentPlayer.PlayerData.IsInGroup(territoriy.OwnerGuid);
                //是所有者
                bool IsSelf = componentPlayer.PlayerData.PlayerGUID == territoriy.OwnerGuid;
                //是服管理
                bool IsAdmin = componentPlayer.PlayerData.ServerManager || componentPlayer.PlayerData.ServerMaster;
                return (IsSelf || IsAdmin || (IsInGroup && territoriy.ApplyToFirend));
            }
            return true;
        }

        public override void OnBlockPlaced(ComponentMiner miner, int x, int y, int z, ref BlockPlacementData placementData, int itemValue)
        {
            int data = Terrain.ExtractData(itemValue);
            var player = miner.ComponentPlayer;
            var orign = Terrain.ToChunk(x, z) * 16;
            if (player != null && data == 1)
            {
                if (!Territories.TryGetValue(player.PlayerData.PlayerGUID, out Territoriy territoriy))
                {
                    territoriy = new Territoriy() { IsVisible = true, /*AllowBlockBehavior = true,*/ AllowDig = true, AllowPlace = true };
                    territoriy.OwnerGuid = player.PlayerData.PlayerGUID;
                    territoriy.OwnChunkCoord = new Point3(x, y, z);
                    territoriy.Origin = orign;
                    territoriy.CalculateBox(TerritoriySize);
                    //检测是否会碰撞
                    foreach (var item in Territories)
                    {
                        if (territoriy.BoundBox.Intersection(item.Value.BoundBox))
                        {
                            miner.ComponentPlayer.ComponentGui.DisplaySmallMessage("范围内有其它玩家领地，生效失败!", Color.Red, false, true);
                            return;
                        }
                    }
                    Territories.Add(player.PlayerData.PlayerGUID, territoriy);
                }
            }
        }
        public override void OnBlockRemoved(int value, int newValue, int x, int y, int z)
        {
            if (Terrain.ExtractData(value) == 0) return;
            if (CheckIsInTerritoriy(x, z, out Territoriy territoriy))
            {
                Territories.Remove(territoriy.OwnerGuid);
            }
            if (DrawText != null)
            {
                Project.FindSubsystem<SubsystemModelsRenderer>().RemoveDrawText(DrawText);
                DrawText = null;
            }
        }
        public override void Dispose()
        {
            Territories.Clear();
        }
        public override void Load(ValuesDictionary valuesDictionary)
        {
            base.Load(valuesDictionary);
            m_subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>();
            foreach (ValuesDictionary items in valuesDictionary.GetValue<ValuesDictionary>("Territoriy").Values)
            {
                Territoriy territoriy = new Territoriy()
                {
                    //AllowBlockBehavior = items.GetValue<bool>("AllowBlockBehavior"),
                    AllowDig = items.GetValue<bool>("AllowDig"),
                    AllowPlace = items.GetValue<bool>("AllowPlace"),
                    OwnChunkCoord = items.GetValue<Point3>("OwnChunkCoord"),
                    IsVisible = items.GetValue<bool>("IsVisible"),
                    ApplyToFirend = items.GetValue<bool>("ApplyToFirend"),
                    OwnerGuid = items.GetValue<Guid>("Guid")
                };
                territoriy.Origin = Terrain.ToChunk(territoriy.OwnChunkCoord.X, territoriy.OwnChunkCoord.Z) * 16;
                territoriy.CalculateBox(TerritoriySize);
                Territories.Add(items.GetValue<Guid>("Guid"), territoriy);
            }
        }
        public override void Save(ValuesDictionary valuesDictionary)
        {
            ValuesDictionary keys = new ValuesDictionary();
            int i = 0;
            foreach (var item in Territories)
            {
                ValuesDictionary valuePairs = new ValuesDictionary();
                valuePairs.SetValue("Guid", item.Key);
                valuePairs.SetValue("OwnChunkCoord", item.Value.OwnChunkCoord);
                valuePairs.SetValue("AllowDig", item.Value.AllowDig);
                valuePairs.SetValue("AllowPlace", item.Value.AllowPlace);
                valuePairs.SetValue("AllowBlockBehavior", item.Value.AllowBlockBehavior);
                valuePairs.SetValue("ApplyToFirend", item.Value.ApplyToFirend);
                valuePairs.SetValue("IsVisible", item.Value.IsVisible);
                keys.SetValue(i++.ToString(), valuePairs);
            }
            valuesDictionary.SetValue("Territoriy", keys);
        }
        public void Draw(Camera camera, int drawOrder)
        {
            foreach (var c in Territories.Values)
            {
                bool drawFlag = true;
                if (c.OwnerGuid == camera.GameWidget.PlayerData.PlayerGUID)
                {
                    drawFlag = c.IsVisible;
                }
                if (drawFlag && c.ViewBoundBox.Contains(camera.ViewPosition))
                {
                    FlatBatch3D flatBatch = primitives.FlatBatch();
                    flatBatch.QueueBoundingBox(c.BoundBox, c.OwnerGuid == camera.GameWidget.PlayerData.PlayerGUID ? Color.Green : Color.Yellow);
                    primitives.Flush(camera.ViewProjectionMatrix);
                    break;
                }
            }
        }
    }
}
