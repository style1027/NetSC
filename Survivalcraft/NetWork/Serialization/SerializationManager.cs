using Engine;
using LiteNetLib.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;

using GameEntitySystem;

namespace Game.NetWork
{
    public static class SerializationManager
    {
        //public static T GetEnum<T>(this NetDataReader r) where T : Enum
        //{
        //    return (T)Enum.ToObject(typeof(T), (int)r.GetByte());
        //}

        //public static void PutEnum<T>(this NetDataWriter w, T t) where T : Enum
        //{
        //    w.Put(Convert.ToByte(t));
        //}

        public static void PutIntNullable(this NetDataWriter w, int? num) {
            w.Put(num.HasValue);
            if(num.HasValue)w.Put(num.Value);
        }
        public static int? GetIntNullable(this NetDataReader r)
        {
            if (r.GetBool()) return r.GetInt();
            return null;
        }

        public static void PutGuid(this NetDataWriter w, Guid guid)
        {
            w.Put(guid.ToByteArray());
        }

        public static Guid GetGuid(this NetDataReader r)
        {
            byte[] buffer = new byte[16];
            r.GetBytes(buffer, 16);
            return new Guid(buffer);
        }

        public static void PutSmallFloat(this NetDataWriter w, float f)
        {
            w.Put((short)(f * 32768f));
        }

        public static float GetSmallFloat(this NetDataReader r)
        {
            return r.GetShort() / 32768f;
        }

        public static void PutNormalizedVector2(this NetDataWriter w, Vector2 vector)
        {
            w.PutVector2(vector);
        }

        public static Vector2 GetNormalizedVector2(this NetDataReader r)
        {
            return r.GetVector2();
        }
        public static void PutNormalizedVector3(this NetDataWriter w, Vector3 vector)
        {
            w.PutVector3(vector);
        }
        public static Vector3 GetNormalizedVector3(this NetDataReader r)
        {
            return r.GetVector3();
        }
        public static void PutVector2(this NetDataWriter w, Vector2 vector)
        {
            w.Put(vector.X);
            w.Put(vector.Y);
        }
        public static Vector2 GetVector2(this NetDataReader r)
        {
            Vector2 vector = Vector2.Zero;
            vector.X = r.GetFloat();
            vector.Y = r.GetFloat();
            return vector;
        }
        public static void PutVector3(this NetDataWriter w, Vector3 vector)
        {
            w.Put(vector.X);
            w.Put(vector.Y);
            w.Put(vector.Z);
        }
        public static Vector3 GetVector3(this NetDataReader r)
        {
            Vector3 vector = Vector3.Zero;
            vector.X = r.GetFloat();
            vector.Y = r.GetFloat();
            vector.Z = r.GetFloat();
            return vector;
        }
        public static void PutVector3Nullable(this NetDataWriter w, Vector3? vector)
        {
            w.Put(vector.HasValue);
            if (vector.HasValue)
            {
                w.Put(vector.Value.X);
                w.Put(vector.Value.Y);
                w.Put(vector.Value.Z);
            }
        }
        public static Vector3? GetVector3Nullable(this NetDataReader r)
        {
            if (r.GetBool())
            {
                return new Vector3(r.GetFloat(), r.GetFloat(), r.GetFloat());
            }
            return null;
        }
        public static void PutPoint2(this NetDataWriter w, Point2 point)
        {
            w.Put(point.X);
            w.Put(point.Y);
        }
        public static Point2 GetPoint2(this NetDataReader r)
        {
            Point2 point = Point2.Zero;
            point.X = r.GetInt();
            point.Y = r.GetInt();
            return point;
        }
        public static void PutPoint3(this NetDataWriter w, Point3 point)
        {
            w.Put(point.X);
            w.Put(point.Y);
            w.Put(point.Z);
        }

        public static Point3 GetPoint3(this NetDataReader r)
        {
            Point3 point = Point3.Zero;
            point.X = r.GetInt();
            point.Y = r.GetInt();
            point.Z = r.GetInt();
            return point;
        }

        public static void PutTerrainPoint3(this NetDataWriter w, Point3 point)
        {
            w.Put(point.X);
            w.Put((byte)point.Y);
            w.Put(point.Z);
        }

        public static Point3 GetTerrainPoint3(this NetDataReader r)
        {
            Point3 point = Point3.Zero;
            point.X = r.GetInt();
            point.Y = r.GetByte();
            point.Z = r.GetInt();
            return point;
        }

        public static void PutQuaternion(this NetDataWriter w, Quaternion quaternion)
        {
            w.PutSmallFloat(quaternion.X);
            w.PutSmallFloat(quaternion.Y);
            w.PutSmallFloat(quaternion.Z);
        }
        public static Quaternion GetQuaternion(this NetDataReader r)
        {
            float x = r.GetSmallFloat();
            float y = r.GetSmallFloat();
            float z = r.GetSmallFloat();
            return new Quaternion(x, y, z, MathUtils.Sqrt(1 - x * x - y * y - z * z));
        }
        public static void PutRay3(this NetDataWriter w, Ray3 ray3)
        {
            w.PutVector3(ray3.Position);
            w.PutNormalizedVector3(ray3.Direction);
        }
        public static Ray3 GetRay3(this NetDataReader r)
        {
            return new Ray3(r.GetVector3(), r.GetNormalizedVector3());
        }
        public static void PutCellFace(this NetDataWriter w, CellFace cellFace)
        {
            w.Put(cellFace.X);
            w.Put(cellFace.Y);
            w.Put(cellFace.Z);
            w.Put((byte)cellFace.Face);
        }
        public static CellFace GetCellFace(this NetDataReader r)
        {
            return new CellFace(r.GetInt(), r.GetInt(), r.GetInt(), r.GetByte());
        }

        public static void PutTerrainRayCast(this NetDataWriter w, TerrainRaycastResult terrainRaycastResult)
        {
            w.PutCellFace(terrainRaycastResult.CellFace);
            w.PutRay3(terrainRaycastResult.Ray);
            w.Put(terrainRaycastResult.CollisionBoxIndex);
            w.Put(terrainRaycastResult.Distance);
            w.Put(terrainRaycastResult.Value);
        }
        public static TerrainRaycastResult GetTerrainRayCast(this NetDataReader r)
        {
            return new TerrainRaycastResult()
            {
                CellFace = r.GetCellFace(),
                Ray = r.GetRay3(),
                CollisionBoxIndex = r.GetInt(),
                Distance = r.GetFloat(),
                Value = r.GetInt()
            };
        }

        public static void PutBlockPlaceMentData(this NetDataWriter w, BlockPlacementData blockPlacementData)
        {
            w.PutCellFace(blockPlacementData.CellFace);
            w.Put(blockPlacementData.Value);
        }

        public static BlockPlacementData GetBlockPlaceMentData(this NetDataReader r)
        {
            return new BlockPlacementData() { CellFace = r.GetCellFace(), Value = r.GetInt() };
        }

        public static void PutTerrainChunk(this NetDataWriter w, TerrainChunk chunk)
        {
            using (var ms = new MemoryStream())
            {
                var cs = CommonLib.StreamCompress(ms);
                var bw = new BinaryWriter(cs);
                for (int i = 0; i < chunk.Cells.Length; i++)
                {
                    bw.Write(chunk.Cells[i]);
                }
                for (int i = 0; i < chunk.Shafts.Length; i++)
                {
                    bw.Write(chunk.Shafts[i]);
                }
                cs.Close();
                w.PutBytesWithLength(ms.GetBuffer(), 0, (int)ms.Position);
            }
        }

        public static void GetTerrainChunk(this NetDataReader r, TerrainChunk terrainChunk)
        {
            using (var ms = new MemoryStream(r.GetBytesWithLength()))
            {
                var br = new BinaryReader(CommonLib.StreamDecompress(ms));
                for (int i = 0; i < terrainChunk.Cells.Length; i++)
                {
                    terrainChunk.Cells[i]= br.ReadInt32();
                }
                for (int i = 0; i < terrainChunk.Shafts.Length; i++)
                {
                    terrainChunk.Shafts[i] = br.ReadInt32();
                }
            }
        }

        public static void PutEntity(this NetDataWriter w, Entity entity)
        {
            var elem = new XElement("Values");
            var data = GameManager.Project.SaveEntities(new Entity[] { entity });
            data.EntitiesData[0].Save(elem);
            var tag = entity.FindComponent<ComponentNetworkTag>();
            if (tag != null)
            {
                elem.SetAttributeValue("NetworkId", tag.Id.ToString());
            }
            else
            {
                throw new Exception("sending entity without network id\n" + XmlUtilities.XmlUtils.SaveXmlToString(elem, true));
            }
            string str = XmlUtilities.XmlUtils.SaveXmlToString(elem, true);
            using (var ms = new MemoryStream())
            {
                var cs = CommonLib.StreamCompress(ms);
                var bw = new BinaryWriter(cs);
                bw.Write(str);
                cs.Close();
                w.PutBytesWithLength(ms.GetBuffer(), 0, (int)ms.Position);
            }
        }

        public static Entity GetEntity(this NetDataReader r)
        {
            string str;
            using (var ms = new MemoryStream(r.GetBytesWithLength()))
            {
                var br = new BinaryReader(CommonLib.StreamDecompress(ms));
                str = br.ReadString();
            }
            Entity entity;
            var elem = XmlUtilities.XmlUtils.LoadXmlFromString(str, true);
            var data = new EntityDataList
            {
                EntitiesData = new List<EntityData>(1)
            };
            data.EntitiesData.Add(new EntityData(DatabaseManager.GameDatabase, elem));
            entity = GameManager.Project.LoadEntities(data)[0];
            if (elem.Attribute("NetworkId") != null)
            {
                SubsystemInventories.AddNetworkTag(entity, ushort.Parse(elem.Attribute("NetworkId").Value));
            }
            return entity;
        }

        public static void PutCellFaceNullable(this NetDataWriter w, CellFace? cellFace)
        {
            w.Put(cellFace.HasValue);
            w.PutCellFace(cellFace.Value);
        }

        public static CellFace? GetCellFaceNullable(this NetDataReader r)
        {
            if (r.GetBool())
            {
                return r.GetCellFace();
            }
            return null;
        }

        //public static void PutTexture2D(this NetDataWriter w, Texture2D render)
        //{
        //    using (MemoryStream stream = new MemoryStream())
        //    {
        //        Image image = new Image(render.Width, render.Height);
        //        render.GetData(image.Pixels, 0, new Rectangle(0, 0, render.Width, render.Height));
        //        Image.Save(image, stream, ImageFileFormat.Bmp, true);
        //        WriteBytes(stream.ToArray());
        //    }
        //}

        //public static Texture2D GetTexture2D(this NetDataReader r)
        //{
        //    using (var stream = new MemoryStream(r.GetBytes()))
        //    {
        //        Image image = Image.Load(stream, ImageFileFormat.Bmp);
        //        return Texture2D.Load(image);
        //    }
        //}

        public static void PutStreamWithLength(this NetDataWriter w, Stream s)
        {
            w.PutBytesWithLength(ModsManager.StreamToBytes(s));
        }
        public static void PutValuesDictionary(this NetDataWriter w, TemplatesDatabase.ValuesDictionary values)
        {
            w.PutBytesWithLength(values.DatabaseObject.Guid.ToByteArray());
            w.Put(values.DatabaseObject.Name);
            w.Put(CommonLib.SerializeVDict(values));
        }
        public static TemplatesDatabase.ValuesDictionary GetValuesDictionary(this NetDataReader r)
        {
            TemplatesDatabase.DatabaseObjectType type = DatabaseManager.GameDatabase.Database.FindDatabaseObjectType(r.GetString(), true);
            byte[] guid = r.GetBytesWithLength();
            TemplatesDatabase.DatabaseObject databaseObject = DatabaseManager.GameDatabase.Database.FindDatabaseObject(new Guid(guid),type,true);
            TemplatesDatabase.ValuesDictionary values = CommonLib.ReadVDict(r.GetString());
            values.DatabaseObject = databaseObject;
            return values;
        }

        public static void PutColor(this NetDataWriter w, Color color)
        {
            w.Put(color.R);
            w.Put(color.G);
            w.Put(color.B);
            w.Put(color.A);
        }

        public static Color GetColor(this NetDataReader r)
        {
            return new Color(r.GetByte(), r.GetByte(), r.GetByte(), r.GetByte());
        }
    }
}
