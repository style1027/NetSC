using System;
using System.Collections.Generic;
using GameEntitySystem;
using TemplatesDatabase;
using Engine.Graphics;
using Engine;
namespace Game
{
    public class Territoriy
    {
        public Point3 OwnChunkCoord;
        public Point2 Origin;
        public bool AllowPlace;
        public bool AllowDig;
        public bool AllowBlockBehavior;
        public bool IsVisible;
    }



    public class SubsystemBedrockBlockBehavior : SubsystemBlockBehavior,IDrawable
    {
        public static int TerritoriySize = 2;
        //所有的领地
        public static Dictionary<Guid, Territoriy> Territories = new Dictionary<Guid, Territoriy>();
        public override int[] HandledBlocks => new int[] { 1 };
        public PrimitivesRenderer3D primitives = new PrimitivesRenderer3D();
        public int[] DrawOrders => new int[] { 2 };
        public override bool OnInteract(TerrainRaycastResult raycastResult, ComponentMiner componentMiner)
        {
            if (CheckIsInTerritoriy(raycastResult.CellFace.X, raycastResult.CellFace.Z, out Guid guid)) {
                if (guid == componentMiner.ComponentPlayer.PlayerData.PlayerGUID) {
                    Territoriy territoriy = Territories[guid];
                    territoriy.IsVisible = !territoriy.IsVisible;
                }                       
            }
            return base.OnInteract(raycastResult, componentMiner);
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

        public override void OnBlockRemoved(int value, int newValue, int x, int y, int z)
        {
            if (CheckIsInTerritoriy(x, z, out Guid owner)) {
                Territories.Remove(owner);
            }

        }
        public override void Dispose()
        {
            Territories.Clear();
        }
        public override void Load(ValuesDictionary valuesDictionary)
        {
            base.Load(valuesDictionary);
            foreach (ValuesDictionary items in valuesDictionary.GetValue<ValuesDictionary>("Territoriy").Values)
            {
                Territoriy territoriy = new Territoriy()
                {
                    AllowBlockBehavior = items.GetValue<bool>("AllowBlockBehavior"),
                    AllowDig = items.GetValue<bool>("AllowDig"),
                    AllowPlace = items.GetValue<bool>("AllowPlace"),
                    OwnChunkCoord = items.GetValue<Point3>("OwnChunkCoord"),
                };
                territoriy.Origin = Terrain.ToChunk(territoriy.OwnChunkCoord.X, territoriy.OwnChunkCoord.Z) * 16;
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
                keys.SetValue(i++.ToString(), valuePairs);
            }
            valuesDictionary.SetValue("Territoriy", keys);
        }

        public void Draw(Camera camera, int drawOrder)
        {
            foreach (var c in Territories.Values) {
                if (c.IsVisible) {
                    FlatBatch3D flatBatch = primitives.FlatBatch();
                    flatBatch.QueueBoundingBox(new BoundingBox(new Vector3(c.Origin.X - 16, c.OwnChunkCoord.Y, c.Origin.Y - 16), new Vector3(c.Origin.X + 16, 256, c.Origin.Y + 16)), Color.Green);
                    primitives.Flush(camera.ViewProjectionMatrix);
                    break;
                }
            }
        }
    }
}
