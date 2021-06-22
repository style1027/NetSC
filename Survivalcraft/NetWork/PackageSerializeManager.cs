using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Engine;
using Game;
using GameEntitySystem;

namespace Game.NetWork
{
    public class PackageSerializeManager
    {
        //#region 获取服务器信息相关


        //public static void SetServerHello(Package package)
        //{
        //    int AllFileCount = ModsManager.quickAddModsFileList.Count;
        //    package.WriteString(ProjectNet.Server_Version);//服务器版本
        //    package.WriteInt(AllFileCount);//Mod数量
        //    foreach (FileEntry fileEntry in ModsManager.quickAddModsFileList)
        //    {
        //        package.WriteString(fileEntry.Filename);//每个Mod文件
        //    }
        //}
        //public static void DeServerHello(Package package)
        //{
        //    int AllFileCount = ModsManager.quickAddModsFileList.Count;
        //    string checkVer = package.ReadString();
        //    int AllCount = package.ReadInt();
        //    string msg = ""; string clienmodList = "";
        //    for (int i = 0; i < AllCount; i++)
        //    {
        //        string name = package.ReadString();
        //        bool check1 = ModsManager.quickAddModsFileList.Where(pa => pa.Filename == name).FirstOrDefault() != null;
        //        clienmodList += name + "\n";
        //        if (!check1)
        //        {
        //            msg = "false";
        //        }
        //    }
        //    string modlist = "";
        //    foreach (FileEntry fileEntry in ModsManager.quickAddModsFileList)
        //    {
        //        modlist += fileEntry.Filename;//每个Mod文件
        //        modlist += "\n";
        //    }
        //    string reason = "";
        //    byte[] data = null;
        //    con.GUID = p.Guid;
        //    bool allow = true;
        //    if (checkVer != ProjectNet.Server_Version)
        //    {
        //        reason = ("服务器与客户端版本不一致，连接失败");
        //        allow = false;
        //    }
        //    foreach (PlayerData playerData in ProjectNet.subsystemPlayers.PlayersData)
        //    {
        //        if (playerData.PlayerGUID == p.Guid)
        //        {
        //            reason = "服务器已存在和你相同ID的玩家，请先退出游戏断开连接后重试";
        //            var client = NetWorkServer.Clients.FirstOrDefault(c => c.ID != p.FromClientID && c.GUID == p.Guid);
        //            if (client != null)
        //            {
        //                if (!NetWorkServer.IsConnected(client) && Time.RealTime - client.lastRecived > 1.5f)
        //                {
        //                    NetWorkServer.RemoveClient(client);
        //                    reason = "服务器存在和你相同ID的幽灵玩家，已经尝试移除；请等待一会后重试";
        //                }
        //            }
        //            else
        //            {
        //                ProjectNet.subsystemPlayers.MakePlayerOffline(playerData);
        //                break;
        //            }
        //            allow = false;
        //            break;
        //        }
        //    }
        //    if (AllFileCount != AllCount || !string.IsNullOrEmpty(msg))
        //    {
        //        if (string.IsNullOrEmpty(modlist)) modlist = "\n[无]";
        //        if (string.IsNullOrEmpty(clienmodList)) clienmodList = "\n[无]";
        //        reason =("服务器安装Mod与客户端安装Mod不一致\n服务器安装Mod列表\n" + modlist + "客户端安装Mod列表\n" + clienmodList);
        //        allow = false;
        //    }
        //    if (allow)
        //    {
        //        package.WriteString(reason);
        //    }
        //    Package package1 = NetWorkServer.MakePackage(PackageFlag.Hello, data);
        //}


//        #endregion

//        #region PlayerData相关
//        public static byte[] SetPlayerData(string nickname, string CharacterSkinName, PlayerClass playerClass,Package package)
//        {
//            package.WriteString(nickname);
//            package.WriteString(CharacterSkinName);
//            package.WriteEnum(playerClass);
//        }

//        public static void DePlayerData(Package package)
//        {
//            string nickname = package.ReadString();
//            string CharacterSkinName = package.ReadString();
//            PlayerClass playerClass = package.GetEnum<PlayerClass>();
//            PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(p => p.PlayerGUID == PlayerGuid).FirstOrDefault();
//            if (playerData != null)
//            {
//                playerData.Name = nickname;
//                playerData.CharacterSkinName = CharacterSkinName;
//            }
//        }


//        #endregion

//        #region 发送和处理TerrainChunk逻辑


//        public static void SetTerrainChunk(TerrainChunk chunk, Package package, bool IsRequest = true)
//        {
//            package.WritePoint2(chunk.Coords);
//            package.WriteBool(IsRequest);
//            if (!IsRequest) package.WriteTerrainChunk(chunk);
//        }

//#if CHUNK_TIMER
//        static System.Diagnostics.Stopwatch chunkStopwatch = new System.Diagnostics.Stopwatch();
//#endif

//        public static void DeSerializeTerrainChunk(Package package)
//        {
//            Point2 point2 = package.ReadPoint2();
//            bool IsRequest = package.ReadBool();
//            if (!IsRequest)
//            {
//                if (TerrainUpdater.waitUpdateFromNetChunks.TryGetValue(point2, out TerrainChunk terrainChunk))
//                {
//                    package.ReadTerrainChunk(terrainChunk);
//                    terrainChunk.ThreadState = TerrainChunkState.InvalidLight;
//                    terrainChunk.ModificationCounter = 65535;
//                    ProjectNet.subsystemTerrain.TerrainSerializer.SaveChunk(terrainChunk);
//                    TerrainUpdater.waitUpdateFromNetChunks.Remove(point2);
//                }
//            }
//            else
//            {
//                ProjectNet.QueQueList.Enqueue(() =>
//                {
//                    TerrainUpdater terrainUpdater = ProjectNet.subsystemTerrain.TerrainUpdater;
//                    TerrainChunk terrainChunk = ProjectNet.subsystemTerrain.Terrain.GetChunkAtCoords(point2.X, point2.Y);
//                    if (terrainChunk == null)
//                    {
//                        terrainChunk = ProjectNet.subsystemTerrain.Terrain.AllocateChunk(point2.X, point2.Y);
//                        terrainChunk.StartTime = CommonLib.GetMicroSeconds();
//                        terrainUpdater.UpdateChunkSingleStep(terrainChunk, ProjectNet.subsystemSky.SkyLightValue);
//                    }
//                    else
//                    {
//                        if (terrainChunk.ThreadState == TerrainChunkState.InvalidLight || terrainChunk.ThreadState == TerrainChunkState.Valid)
//                        {
//#if CHUNK_TIMER
//                            chunkStopwatch.Restart();
//#endif
//                            Package package2 = CommonLib.NetWorkServer.CreatePackage(PackageFlag.TerrainChunk);
//                            package2.WriteTerrainChunk(terrainChunk);
//#if CHUNK_TIMER
//                            Log.Information($"compressed chunk size: {package.PackageSize}");
//#endif
//                            PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(p => p.PlayerGUID == package.FromClient.GUID).FirstOrDefault();
//                            if (playerData != null)
//                            {
//                                //更新该区块
//                                ProjectNet.subsystemTerrain.TerrainUpdater.SetUpdateLocation(playerData.PlayerIndex, playerData.GameWidget.ActiveCamera.ViewPosition.XZ, ProjectNet.subsystemSky.VisibilityRange, 64f);
//                            }
//#if CHUNK_TIMER
//                            chunkStopwatch.Stop();
//                            Log.Information($"Serialize chunk {chunkStopwatch.ElapsedMilliseconds} ms");
//#endif
//                            return true;
//                        }
//                        if (terrainChunk.ThreadState < TerrainChunkState.Valid) terrainUpdater.UpdateChunkSingleStep(terrainChunk, ProjectNet.subsystemSky.SkyLightValue);
//                    }
//                    return false;
//                });
//            }
//        }
//        #endregion

//        #region 拖拽方块并丢弃

//        public static void SetDragDrop(int inventoryId, int slotIndex, int count, Vector3 position, Vector3 velocity, Package package)
//        {
//            package.WriteInt(inventoryId);//4
//            package.WriteInt(slotIndex);//8
//            package.WriteInt(count);//12
//            package.WriteVector3(position);//24
//            package.WriteVector3(velocity);//36
//        }
//        public static void DeDragDrop(Package package)
//        {
//            int invId = package.ReadInt();
//            int slotIndex = package.ReadInt();
//            int count = package.ReadInt();
//            var position = package.ReadVector3();
//            var velocity = package.ReadVector3();
//            if (ProjectNet.inventories.FindInventoryById(invId, out IInventory inventory))
//            {
//                int slotValue = inventory.GetSlotValue(slotIndex);
//                int num = inventory.RemoveSlotItems(slotIndex, count);
//                if (num > 0)
//                {
//                    ProjectNet.subsystemPickables.AddPickable(slotValue, num, position, velocity, null);
//                }

//            }
//        }
//        #endregion

//        #region PlayerInput 玩家输入
//        public static void SetPlayerInput(ComponentPlayer player, Package package)
//        {
//            int flags = 0;
//            flags |= CommonLib.WorkType_ == WorkType.Server ? 1 : 0;
//            flags |= player.ComponentBody.ParentBody != null ? 2 : 0;
//            flags |= player.ComponentLocomotion.WalkOrder.HasValue ? 4 : 0;
//            flags |= player.ComponentLocomotion.IsCreativeFlyEnabled ? 8 : 0;
//            flags |= player.ComponentInput.PlayerInput.Drop ? 16 : 0;
//            flags |= player.ComponentInput.PlayerInput.Dig.HasValue ? 32 : 0;
//            package.WriteByte((byte)flags);
//            //数据包头固定37字节
//            if (CommonLib.WorkType_ == WorkType.Server)
//            {
//                package.WriteDouble(ProjectNet.subsystemTimeOfDay.TimeOfDayOffset);
//            }
//            package.WriteInt(player.ComponentBody.CreatetureID);
//            if (player.ComponentBody.ParentBody != null)
//            {
//                package.WriteVector3(player.ComponentBody.ParentBody.Position);
//                package.WriteQuaternion(player.ComponentBody.Rotation);
//                package.WriteVector3(player.ComponentBody.ParentBody.Velocity);
//            }
//            else
//            {
//                package.WriteVector3(player.ComponentBody.Position);//12字节
//                package.WriteQuaternion(player.ComponentBody.Rotation);//12字节
//                package.WriteVector3(player.ComponentBody.Velocity);//12字节
//            }
//            package.WriteVector2(player.ComponentLocomotion.LookAngles);//8字节
//            package.WriteVector2(player.ComponentLocomotion.LookOrder);//8字节
//            if (player.ComponentLocomotion.WalkOrder.HasValue) package.WriteVector2(player.ComponentLocomotion.WalkOrder.Value);//8字节
//            package.WriteFloat(player.ComponentLocomotion.WalkSpeed);//4字节
//            package.WriteVector2(player.ComponentLocomotion.TurnOrder);//8字节
//            package.WriteInt((byte)player.ComponentMiner.Inventory.ActiveSlotIndex);//1字节
//            package.WriteFloat(player.ComponentVitalStats.Temperature);//4字节
//            package.WriteFloat(player.ComponentVitalStats.Stamina);//4字节
//            package.WriteFloat(player.ComponentVitalStats.Sleep);//4字节
//            package.WriteFloat(player.ComponentVitalStats.Wetness);//4字节
//            package.WriteFloat(player.ComponentVitalStats.Food);//4字节
//        }
//        public static void DePlayerInput(Package package)
//        {
//            byte flags = package.ReadByte();
//            if ((flags & 1) != 0)
//            {
//                ProjectNet.subsystemTimeOfDay.TimeOfDayOffset = package.ReadDouble();
//            }
//            int CreatureID = package.ReadInt();
//            ComponentPlayer player = ProjectNet.subsystemPlayers.ComponentPlayers.Where(p => p.ComponentBody.CreatetureID == CreatureID).FirstOrDefault();
//            if (player == null) return;//防止主机死亡报错
//            if ((flags & 2) != 0)
//            {//骑乘状态
//                if (player.ComponentBody.ParentBody != null)
//                {
//                    player.ComponentBody.ParentBody.netPosition.Value = package.ReadVector3();
//                    player.ComponentBody.ParentBody.netRotation.Value = package.ReadQuaternion();
//                    player.ComponentBody.ParentBody.Velocity = package.ReadVector3();
//                }
//                else
//                {
//                    package.ReadVector3();
//                    package.ReadQuaternion();
//                    package.ReadVector3();
//                    player.ComponentRider.StartNetDismounting();
//                }
//            }
//            else
//            {
//                player.ComponentBody.netPosition.Value = package.ReadVector3();
//                player.ComponentBody.netRotation.Value = package.ReadQuaternion();
//                player.ComponentBody.Velocity = package.ReadVector3();
//            }

//            player.ComponentLocomotion.LookAngles = package.ReadVector2();
//            player.ComponentLocomotion.LookOrder = package.ReadVector2();

//            if ((flags & 4) != 0) player.ComponentLocomotion.WalkOrder = package.ReadVector2();
//            player.ComponentLocomotion.IsCreativeFlyEnabled = (flags & 8) != 0;
//            player.ComponentLocomotion.WalkSpeed = package.ReadFloat();
//            player.ComponentLocomotion.TurnOrder = package.ReadVector2();
//            player.ComponentMiner.Inventory.ActiveSlotIndex = package.ReadByte();
//            if ((flags & 32) == 0 && player.ComponentMiner.NetDigCellFace != null)
//            {
//                player.m_isDigBlocked = false;
//                player.ComponentMiner.m_digProgress = 0f;
//                player.ComponentMiner.NetDigProgress = 0f;
//                player.ComponentMiner.NetDigCellFace = null;
//                player.ComponentMiner.DigCellFace = null;
//            }
//            player.ComponentVitalStats.Temperature = package.ReadFloat();
//            player.ComponentVitalStats.Stamina = package.ReadFloat();
//            player.ComponentVitalStats.Sleep = package.ReadFloat();
//            player.ComponentVitalStats.Wetness = package.ReadFloat();
//            player.ComponentVitalStats.Food = package.ReadFloat();
//        }

//        #endregion

//        #region 服务器响应创建实体

//        public static void SetEntityResponse(Entity entity, Package package)
//        {
//            SetSerializeEntity(entity, package);
//        }
//        public static void DeEntityResponse(Package package)
//        {
//            var entity = DeSerializeEntity(package);
//            GameManager.Project.AddEntity(entity);
//        }
//        #endregion

//        #region 创建实体逻辑

//        public static void SetSerializeEntity(Entity entity, Package package)
//        {
//            var elem = new XElement("Value");
//            var data = GameManager.Project.SaveEntities(new Entity[] { entity });
//            data.EntitiesData[0].Save(elem);
//            package.WriteString(XmlUtilities.XmlUtils.SaveXmlToString(elem, true));
//        }
//        public static Entity DeSerializeEntity(Package package)
//        {
//            var elem = XmlUtilities.XmlUtils.LoadXmlFromString(package.ReadString(), true);
//            var data = new EntityDataList();
//            data.EntitiesData = new List<EntityData>(1);
//            data.EntitiesData.Add(new EntityData(DatabaseManager.GameDatabase, elem));
//            return GameManager.Project.LoadEntities(data)[0];
//        }
//        #endregion

//        #region ComponentMiner的所有行为


//        public static void SetDig(ComponentPlayer player, TerrainRaycastResult terrainRaycastResult, Package package, bool finished = false)
//        {
//            package.WriteCellFaceNullable(player.ComponentMiner.DigCellFace);
//            if (!finished && player.ComponentMiner.DigProgress < 1f) package.WriteFloat(player.ComponentMiner.DigProgress);
//            else if (!finished && player.ComponentMiner.DigProgress >= 1f) package.WriteFloat(0.99f);
//            else if (finished) package.WriteFloat(1f);
//            package.WriteFloat(player.ComponentMiner.m_lastPokingPhase);
//            package.WriteFloat(player.ComponentMiner.PokingPhase);
//            package.WriteTerrainRayCast(terrainRaycastResult);
//        }
//        public static void DeDig(Package package)
//        {
//            if (ProjectNet.subsystemPlayers.FindPlayerByClient(package.FromClient, out ComponentPlayer componentPlayer))
//            {
//                ComponentMiner componentMiner = componentPlayer.ComponentMiner;
//                componentMiner.NetDigCellFace = package.ReadCellFaceNullable();
//                componentMiner.DigCellFace = componentMiner.NetDigCellFace;
//                componentMiner.NetDigProgress = package.ReadFloat();
//                componentMiner.m_netlastPokingPhase = package.ReadFloat();
//                componentMiner.NetPokingPhase = package.ReadFloat();
//                componentMiner.NetDig(package.ReadTerrainRayCast(), componentMiner.NetDigProgress);
//            }
//        }
//        public static void SetPlace(BlockPlacementData blockPlacementData, int blockvalue, Package package)
//        {
//            package.WriteBlockPlaceMentData(blockPlacementData);
//            package.WriteInt(blockvalue);
//        }
//        public static void DePlace(Package package)
//        {
//            if (ProjectNet.subsystemPlayers.FindPlayerByClient(package.FromClient, out ComponentPlayer componentPlayer))
//            {
//                BlockPlacementData blockPlacementData = package.ReadBlockPlaceMentData();
//                int blockvalue = package.ReadInt();
//                Point3 point = CellFace.FaceToPoint3(blockPlacementData.CellFace.Face);
//                int num2 = blockPlacementData.CellFace.X + point.X;
//                int num3 = blockPlacementData.CellFace.Y + point.Y;
//                int num4 = blockPlacementData.CellFace.Z + point.Z;
//                if (!SubsystemTerrain.IsChunkAllowToModify(new Vector3(num2, num3, num4), package.FromClient.GUID)) return;
//                ProjectNet.subsystemTerrain.DestroyCell(0, num2, num3, num4, blockPlacementData.Value, noDrop: false, noParticleSystem: false);
//                ProjectNet.subsystemAudio.PlaySound("Audio/BlockPlaced", 1f, 0f, new Vector3(blockPlacementData.CellFace.X, blockPlacementData.CellFace.Y, blockPlacementData.CellFace.Z), 5f, autoDelay: false);
//                SubsystemBlockBehavior[] blockBehaviors = ProjectNet.subsystemBlockBehaviors.GetBlockBehaviors(Terrain.ExtractContents(blockvalue));
//                for (int i = 0; i < blockBehaviors.Length; i++)
//                {
//                    blockBehaviors[i].OnItemPlaced(num2, num3, num4, ref blockPlacementData, blockvalue);
//                }
//            }
//        }
//        public static void SerializePlayerUse(Ray3 ray, Package package)
//        {
//            package.WriteRay3(ray);
//        }
//        public static void DeSerializePlayerUse(Package package)
//        {
//            if (ProjectNet.subsystemPlayers.FindPlayerByClient(package.FromClient, out ComponentPlayer componentPlayer))
//            {
//                Ray3 ray = package.ReadRay3();
//                componentPlayer.ComponentMiner.NetUse(ray);
//            }
//        }
//        public static void SerializePlayerHit(int toID, Vector3 hitPoint, Vector3 hitDirection, Package package)
//        {
//            package.WriteInt(toID);
//            package.WriteVector3(hitPoint);
//            package.WriteVector3(hitDirection);
//        }
//        public static void DeSerializePlayerHit(Package package)
//        {
//            if (ProjectNet.subsystemPlayers.FindPlayerByClient(package.FromClient, out ComponentPlayer componentPlayer))
//            {
//                int cid = package.ReadInt();
//                ComponentCreature componentCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(cid);
//                if (componentCreature != null && componentPlayer != null)
//                {//防止null报错
//                    componentPlayer.ComponentMiner.NetHit(componentCreature.ComponentBody, package.ReadVector3(), package.ReadVector3());
//                }
//            }
//        }
//        public static void SerializePlayerInteract(int PlayerID, TerrainRaycastResult raycastResult, Package package)
//        {
//            package.WriteInt(PlayerID);
//            package.WriteTerrainRayCast(raycastResult);
//        }
//        public static void DeSerializePlayerInteract(Package package)
//        {
//            string guid = package.ReadString();
//            TerrainRaycastResult raycastResult = package.ReadTerrainRayCast();
//            ComponentPlayer componentPlayer = ProjectNet.subsystemPlayers.ComponentPlayers.Where(cp => cp.PlayerData.PlayerGUID == guid).FirstOrDefault();
//            Log.Debug("Interact " + guid);
//            if (componentPlayer != null) componentPlayer.ComponentMiner.NetInteract(raycastResult);
//        }
//        public static void SetPlayerAim(int PlayerID, Ray3 aim, AimState state, Package package)
//        {
//            package.WriteInt(PlayerID);
//            package.WriteRay3(aim);
//            package.WriteEnum(state);
//        }
//        public static void DePlayerAim(Package package)
//        {
//            int playerid = package.ReadInt();
//            if (ProjectNet.subsystemPlayers.FindPlayerByClient(package.FromClient, out ComponentPlayer componentPlayer))
//            {
//                Ray3 ray = package.ReadRay3();
//                AimState state = package.GetEnum<AimState>();
//                componentPlayer.ComponentMiner.NetAim(ray, state);
//            }
//        }
//        public static void SetAttackBody(int toID, int FromID, Vector3 hitPoint, Vector3 hitDirection, float attackPower, bool isMeleeAttack, bool IsMiss,Package package)
//        {
//            int flags = 0;
//            flags |= IsMiss ? 1 : 0;
//            flags |= isMeleeAttack ? 2 : 0;
//            package.WriteByte((byte)flags);
//            package.WriteInt(toID);
//            package.WriteInt(FromID);
//            package.WriteVector3(hitPoint);
//            package.WriteVector3(hitDirection);
//            package.WriteFloat(attackPower);
//        }
//        public static void DeAttackBody(Package package)
//        {
//            byte flags = package.ReadByte();
//            bool IsMiss = (flags & 1) > 0;
//            bool isMeleeAttack = (flags & 2) > 0;
//            int toID = package.ReadInt32();
//            int FromID = package.ReadInt32();
//            Vector3 hitPoint = package.ReadVector3(binaryReader);
//            Vector3 hitDirection = package.ReadVector3(binaryReader);
//            float attackPower = package.ReadFloat();
//            ComponentCreature componentCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(FromID);
//            ComponentBody componentBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(toID);
//            if (!IsMiss)
//            {
//                if (componentBody != null)
//                {
//                    HitValueParticleSystem particleSystem = new HitValueParticleSystem(hitPoint + 0.75f * hitDirection, 1f * hitDirection + componentBody.Velocity, Color.White, (0f - attackPower).ToString("0", CultureInfo.InvariantCulture));
//                    ProjectNet.subsystemParticles.AddParticleSystem(particleSystem);
//                    ProjectNet.subsystemAudio.PlayRandomSound("Audio/Impacts/Body", 1f, new Random().Float(-0.3f, 0.3f), componentBody.Position, 4f, autoDelay: false);
//                }
//            }
//            else
//            {//未命中
//                HitValueParticleSystem particleSystem = new HitValueParticleSystem(hitPoint + 0.75f * hitDirection, 1f * hitDirection + componentCreature.ComponentBody.Velocity, Color.White, LanguageControl.Get(ComponentMiner.fName, 2));
//                ProjectNet.subsystemParticles.AddParticleSystem(particleSystem);
//            }
//        }

//        #endregion

//        #region Inventory相关
//        public static void SetInventoryAdd(int ID, int slotIndex, int value, int count, Package package)
//        {
//            package.WriteInt(ID);
//            package.WriteInt(slotIndex);
//            package.WriteInt(value);
//            package.WriteInt(count);
//        }
//        public static void DeInventoryAdd(Package package)
//        {
//            int ID = package.ReadInt();
//            int slotindex = package.ReadInt();
//            int value = package.ReadInt();
//            int count = package.ReadInt();
//            if (ProjectNet.inventories.FindInventoryById(ID, out IInventory inventory))
//            {
//                Log.Debug($"添加物品{slotindex}, {value}, {count}");
//                inventory.AddNetSlotItems(slotindex, value, count);
//            }
//        }

//        public static void SetAcquireItems(int ID, int value, int count, Package package)
//        {
//            package.WriteInt(ID);
//            package.WriteInt(value);
//            package.WriteInt(count);
//        }
//        public static void DeAcquireItems(Package package)
//        {
//            int ID = package.ReadInt();
//            int value = package.ReadInt();
//            int count = package.ReadInt();
//            if (ProjectNet.inventories.FindInventoryById(ID, out IInventory inventory))
//            {
//                Log.Debug($"添加物品2 {ID}, {value}, {count}, {inventory == null}");
//                ComponentInventoryBase.AcquireItemsLogic(inventory, value, count);
//            }
//        }

//        public static void SetProcessSlotItems(int ID, int slotIndex, int value, int count, int processCount, Package package)
//        {
//            package.WriteInt(ID);
//            package.WriteInt(slotIndex);
//            package.WriteInt(value);
//            package.WriteInt(count);
//            package.WriteInt(processCount);
//        }
//        public static void DeProcessSlotItems(Package package)
//        {
//            int ID = package.ReadInt();
//            int slotindex = package.ReadInt();
//            int value = package.ReadInt();
//            int count = package.ReadInt();
//            int processCount = package.ReadInt();
//            if (ProjectNet.inventories.FindInventoryById(ID, out IInventory inventory))
//            {
//                inventory.ProcessNetSlotItems(slotindex, value, count, processCount);
//            }
//        }
//        public static void SetInventoryRemove(int ID, int slotIndex, int count, Package package)
//        {
//            package.WriteInt(ID);
//            package.WriteInt(slotIndex);
//            package.WriteInt(count);
//        }
//        public static void DeInventoryRemove(Package package)
//        {
//            int ID = package.ReadInt();
//            int slotindex = package.ReadInt();
//            int count = package.ReadInt();
//            if (ProjectNet.inventories.FindInventoryById(ID, out IInventory inventory))
//            {
//                inventory.RemoveNetSlotItems(slotindex, count);
//            }
//        }
//        public static void SetInventoryDropItem(int slotIndex, Vector3 position, Vector3 velocity, Package package)
//        {
//            package.WriteInt(slotIndex);
//            package.WriteVector3(position);
//            package.WriteVector3(velocity);
//        }
//        public static void DeInventoryDropItem(Package package)
//        {
//            if (ProjectNet.inventories.FindInventoryById(package.ReadInt(), out IInventory inventory))
//            {
//                inventory.DropNetSlotItems(package.ReadInt(), package.ReadVector3(), package.ReadVector3());
//            }
//        }


//        #endregion

//        #region SubsystemPickables相关
//        public static void SetRequestPickableRemove(int PickableID, Package package)
//        {
//            package.WriteInt(PickableID);
//        }
//        public static void DeRequestPickableRemove(Package package)
//        {

//        }
//        public static void SerializePickableAdd(ushort id, int value, int count, Vector3 position, Vector3? velocity, double CreationTime, Package package)
//        {
//            package.WriteInt(value);
//            package.WriteInt(count);
//            package.WriteUshort(id);
//            package.WriteVector3(position);
//            package.WriteVector3Nullable(velocity);
//        }
//        public static void DeSerializePickableAdd(Package package)
//        {
//            int value = package.ReadInt();
//            int count = package.ReadInt();
//            ushort id = package.ReadUshort();
//            Vector3 position = package.ReadVector3();
//            Vector3? velocity = package.ReadVector3Nullable();
//            ProjectNet.subsystemPickables.AddNetPickable(id, value, count, position, velocity, null, ProjectNet.subsystemGameInfo.TotalElapsedGameTime);
//        }
//        public static void SerializePickableRemove(List<Pickable> pickables, Package package)
//        {
//            package.WriteInt(pickables.Count);
//            for (int i = 0; i < pickables.Count; i++)
//            {
//                package.WriteUshort(pickables[i].Id);
//                package.WriteBool(pickables[i].PlayPickupSound);
//            }
//        }
//        public static void DeSerializePickableRemove(Package package)
//        {
//            int len = package.ReadInt();
//            for (int i = 0; i < len; i++)
//            {
//                ushort l = package.ReadUshort();
//                bool playSound = package.ReadBool();
//                ProjectNet.subsystemPickables.RemoveNetPickable(l, playSound);
//            }
//        }
//        #endregion

//        #region 玩家消息相关

//        public static void SetPlayerMsg(string msg, Package package)
//        {
//            package.WriteString(msg);
//        }
//        public static void DePlayerMsg(Package package)
//        {
//            if (ProjectNet.subsystemPlayers.FindPlayerByClient(package.FromClient, out ComponentPlayer componentPlayer))
//            {
//                componentPlayer.PlayerData.GameWidget.messageWidget.AddNetMsg(package.ReadString());
//            }

//        }
//        public static void SetPlayerMsgList(List<string> msgs, Package package)
//        {
//            package.WriteInt(msgs.Count);
//            foreach (string msg in msgs)
//            {
//                package.WriteString(msg);
//            }
//        }
//        public static void DePlayerMsgList(Package package)
//        {
//            if (ProjectNet.subsystemPlayers.FindPlayerByClient(package.FromClient, out ComponentPlayer componentPlayer))
//            {
//                int count = package.ReadInt();
//                for (int i = 0; i < count; i++)
//                {
//                    componentPlayer.PlayerData.GameWidget.messageWidget.AddNetMsg(package.ReadString());
//                }
//            }
//        }
//        #endregion

//        #region ComponentBody
//        public static void SerializeComponentbody(ComponentBody[] Bodies, Package package)
//        {
//            package.WriteInt(Bodies.Length);
//            for (int i = 0; i < Bodies.Length; i++)
//            {
//                ComponentBody body = Bodies[i];
//                ComponentBirdModel componentBirdModel = body.Entity.FindComponent<ComponentBirdModel>();
//                package.WriteInt(body.CreatetureID);//4字节
//                package.WriteVector3(body.Position);//12字节
//                package.WriteQuaternion(body.Rotation);//16字节
//                package.WriteVector3(body.Velocity);//12字节
//                package.WriteBool(componentBirdModel != null);
//                if (componentBirdModel != null)
//                {
//                    package.WriteFloat(componentBirdModel.FlyPhase);
//                    package.WriteFloat(componentBirdModel.HeadShakeOrder);
//                    package.WriteFloat(componentBirdModel.MovementAnimationPhase);
//                }

//            }
//        }
//        public static void DeSerializeComponentbody(Package package)
//        {
//            Dictionary<int, ComponentBody> ServerCreatures = new Dictionary<int, ComponentBody>();
//            int len = package.ReadInt();
//            for (int i = 0; i < len; i++)
//            {
//                int CreatureID = package.ReadInt();
//                ComponentBody componentBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(CreatureID);
//                if (componentBody != null)
//                {
//                    componentBody.netPosition.Value = package.ReadVector3();
//                    componentBody.netRotation.Value = package.ReadQuaternion();
//                    componentBody.Velocity = package.ReadVector3();
//                    if (package.ReadBool())
//                    {
//                        ComponentBirdModel componentBirdModel = componentBody.Entity.FindComponent<ComponentBirdModel>();
//                        if (componentBody != null)
//                        {
//                            componentBirdModel.netFlyPhase.Value = package.ReadFloat();
//                            componentBirdModel.HeadShakeOrder = package.ReadFloat();
//                            componentBirdModel.MovementAnimationPhase = package.ReadFloat();
//                        }
//                    }
//                    ServerCreatures.Add(CreatureID, componentBody);
//                }
//                else
//                {
//                    // 保证后面的数据读取正常
//                    package.ReadVector3();
//                    package.ReadQuaternion();
//                    package.ReadVector3();
//                    if (package.ReadBool())
//                    {
//                        package.ReadFloat();
//                        package.ReadFloat();
//                        package.ReadFloat();
//                    }
//                }
//            }
//            foreach (var componentCreature in ProjectNet.subsystemCreatureSpawn.Creatures.Where((c) => c.Entity.FindComponent<ComponentPlayer>() == null))
//            {
//                if (!ServerCreatures.ContainsKey(componentCreature.ComponentBody.CreatetureID))
//                {
//                    ComponentSpawn spawn = componentCreature.Entity.FindComponent<ComponentSpawn>();
//                    if (spawn != null)
//                    {
//                        spawn.Despawn();
//                        Log.Debug("删除失去同步的生物" + componentCreature);
//                    }
//                }
//            }
//        }


//        #endregion

//        #region ComponentHealth相关



//        public static void SetInjure(bool hasAttacker, int fromCreature, int toCreature, float amount, string msg, bool dead, Package package)
//        {
//            package.WriteBool(hasAttacker);
//            if (hasAttacker) package.WriteInt(fromCreature);
//            package.WriteInt(toCreature);
//            package.WriteFloat(amount);
//            package.WriteString(msg);
//            package.WriteBool(dead);
//        }
//        public static void DeSerializeInjure(Package package)
//        {
//            bool hasAttacker = package.ReadBool();
//            ComponentCreature fromComponentCreature = null;
//            if (hasAttacker)
//            {
//                int fromCreature = package.ReadInt();
//                fromComponentCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(fromCreature);
//            }
//            int toCreature = package.ReadInt();
//            ComponentCreature toComponentCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(toCreature);
//            float amount = package.ReadFloat();
//            string cuase = package.ReadString();
//            bool dead = package.ReadBool();
//            if (toComponentCreature != null)
//            {
//                toComponentCreature.ComponentHealth.NetInjure(amount, fromComponentCreature, cuase, dead);
//            }
//        }

//        #endregion

//        #region 获取服务器信息

//        public static void SerializeServerInfo(Package package)
//        {
//            package.WriteString(ProjectNet.Server_Version);
//            package.WriteByte((byte)ProjectNet.subsystemPlayers.PlayersData.Count);
//            package.WriteEnum(ProjectNet.subsystemGameInfo.WorldSettings.GameMode);
//        }

//        public static void DeSerializeServerInfo(Package package, NetPlayScreen.Connect connect)
//        {
//            connect.version = package.ReadString();
//            connect.playerCount = package.ReadByte();
//            connect.gameMode = package.GetEnum<GameMode>();
//        }
//        #endregion

//        #region 获取PlayerData

//        public static void SerializePlayerData(Package package)
//        {
//            List<PlayerData> players = new List<PlayerData>();
//            //序列化除主机的其它玩家
//            foreach (PlayerData data in ProjectNet.subsystemPlayers.PlayersData)
//            {
//                players.Add(data);
//            }
//            package.WriteByte((byte)players.Count);
//            foreach (PlayerData data in players)
//            {
//                package.WriteString(data.PlayerGUID);
//                package.WriteByte((byte)data.PlayerIndex);
//                package.WriteInt(data.CreatureID);
//                package.WriteString(data.Name);
//                package.WriteByte((byte)data.PlayerClass);
//                package.WriteString(data.CharacterSkinName);
//                package.WriteDouble(data.FirstSpawnTime);
//                package.WriteDouble(data.LastSpawnTime);
//                package.WriteFloat(data.Level);
//                package.WriteVector3( data.SpawnPosition);
//                package.WriteInt(data.slots.Count);
//                for (int i = 0; i < data.slots.Count; i++)
//                {
//                    ComponentInventoryBase.Slot slot = data.slots[i];
//                    package.WriteInt(slot.Count);
//                    package.WriteInt(slot.Value);
//                }
//            }
//        }

//        public static void DeSerializePlayerData(Package package)
//        {
//            Log.Information($"my guid: {SettingsManager.UserId}");
//            int count = package.ReadByte();
//            for (int i = 0; i < count; i++)
//            {
//                PlayerData playerData = new PlayerData(ProjectNet.project);
//                playerData.PlayerGUID = package.ReadString();
//                playerData.PlayerIndex = package.ReadByte();
//                playerData.CreatureID = package.ReadInt();
//                playerData.Name = package.ReadString();
//                playerData.NeedResetPosition = false;
//                playerData.PlayerClass = (PlayerClass)package.ReadByte();
//                playerData.CharacterSkinName = package.ReadString();
//                playerData.FirstSpawnTime = package.ReadDouble();
//                playerData.SpawnsCount = 1;
//                playerData.LastSpawnTime = package.ReadDouble();
//                playerData.Level = package.ReadFloat();
//                playerData.SpawnPosition = package.ReadVector3();

//                int len = package.ReadInt();
//                for (int j = 0; j < len; j++)
//                {
//                    playerData.slots.Add(new ComponentInventoryBase.Slot() { Count = package.ReadInt(), Value = package.ReadInt() });
//                }
//                if (ProjectNet.subsystemPlayers.PlayersData.All(pa => pa.PlayerGUID != playerData.PlayerGUID))
//                {
//                    ProjectNet.subsystemPlayers.AddPlayerData(playerData);
//                }
//                var dict = new TemplatesDatabase.ValuesDictionary();
//                playerData.Save(dict);
//                XElement node = new XElement("Values");
//                dict.Save(node);
//                Log.Information(node.ToString());
//            }
//            if (!CommonLib.ReadyToPlay)
//            {
//                ProjectNet.project.PlayNet();
//                DialogsManager.HideAllDialogs();
//                CommonLib.ReadyToPlay = true;
//                Package package2 = CommonLib.NetWorkClient.CreatePackage(PackageFlag.PlayerMsgList);
//            }
//        }
//        #endregion

//        #region ComponentMount相关

//        public static void SetComponentMount(int fromID, int toID, bool IsMount,Package package)
//        {
//            package.WriteBool(IsMount);
//            package.WriteInt(fromID);
//            package.WriteInt(toID);
//        }
//        public static void DeSerializeComponentMount(Package package)
//        {
//            bool IsMount = package.ReadBool();
//            int fromID = package.ReadInt();
//            int toID = package.ReadInt();
//            ComponentCreature fromCreature = ProjectNet.subsystemCreatureSpawn.FindBodyByCreatureID(fromID);
//            if (fromCreature == null) return;
//            ComponentRider fromRider = fromCreature.Entity.FindComponent<ComponentRider>();
//            if (IsMount)
//            {
//                ComponentBody toBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(toID);
//                if (toBody != null)
//                {
//                    ComponentMount toMount = toBody.Entity.FindComponent<ComponentMount>();
//                    if (fromRider.Mount == null) fromRider.StartNetMounting(toMount);
//                }
//            }
//            else if (fromRider.Mount != null) fromRider.StartNetDismounting();
//        }
//        #endregion

//        #region SubsystemProjectiles相关
//        public static void WriteProjectile(Projectile projectile,Package package)
//        {
//            package.WriteVector3(projectile.AngularVelocity);
//            package.WriteVector3(projectile.Position);
//            package.WriteVector3(projectile.Rotation);
//            package.WriteVector3(projectile.TrailOffset);
//            package.WriteVector3(projectile.Velocity);
//            package.WriteBool(projectile.IsIncendiary);
//            package.WriteBool(projectile.IsInWater);
//            package.WriteDouble(projectile.LastNoiseTime);
//            package.WriteInt(projectile.Light);
//            package.WriteBool(projectile.NoChunk);
//            package.WriteByte((byte)projectile.ProjectileStoppedAction);
//            package.WriteInt(projectile.Value);
//        }
//        public static Projectile ReadProjectile(Package package)
//        {
//            Projectile projectile = new Projectile();
//            projectile.AngularVelocity = package.ReadVector3();
//            projectile.Position = package.ReadVector3();
//            projectile.Rotation = package.ReadVector3();
//            projectile.TrailOffset = package.ReadVector3();
//            projectile.Velocity = package.ReadVector3();
//            projectile.IsIncendiary = package.ReadBool();
//            projectile.IsInWater = package.ReadBool();
//            projectile.LastNoiseTime = package.ReadDouble();
//            projectile.Light = package.ReadInt();
//            projectile.NoChunk = package.ReadBool();
//            projectile.ProjectileStoppedAction = package.GetEnum<ProjectileStoppedAction>();
//            projectile.Value = package.ReadInt();
//            return projectile;
//        }
//        #endregion

//        #region 告示牌同步

//        public static byte[] SerializeSignData(Point3 point3, string[] lines, Color[] colors, string url)
//        {
//            MemoryStream memoryStream = new MemoryStream();
//            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
//            WritePoint3(binaryWriter, point3);
//            binaryWriter.Write(url);
//            binaryWriter.Write((byte)colors.Length);
//            foreach (Color color in colors)
//            {
//                WriteColor(binaryWriter, color);
//            }
//            binaryWriter.Write((byte)lines.Length);
//            foreach (string s in lines)
//            {
//                binaryWriter.Write(s);
//            }
//            return memoryStream.ToArray();
//        }
//        public static void DeSerializeSignData(byte[] data)
//        {
//            MemoryStream memoryStream = new MemoryStream(data);
//            BinaryReader binaryReader = new BinaryReader(memoryStream);
//            Point3 point3 = ReadPoint3(binaryReader);
//            string url = binaryReader.ReadString();
//            int clen = binaryReader.ReadByte();
//            Color[] colors = new Color[clen];
//            for (int i = 0; i < clen; i++)
//            {
//                colors[i] = ReadColor(binaryReader);
//            }
//            int llen = binaryReader.ReadByte();
//            string[] lines = new string[llen];
//            for (int i = 0; i < clen; i++)
//            {
//                lines[i] = binaryReader.ReadString();
//            }
//            SubsystemSignBlockBehavior signBlockBehavior = ProjectNet.project.FindSubsystem<SubsystemSignBlockBehavior>();
//            signBlockBehavior.SetSignData(point3, lines, colors, url);
//        }
//        #endregion

//        #region 发射器界面同步
//        public static void SetDispenserModeChange(Point3 point3, byte mode,Package package)
//        {
//            package.WritePoint3(point3);
//            package.WriteByte(mode);
//        }
//        public static void DeDispenserModeChange(Package package)
//        {
//            Point3 point3 = package.ReadPoint3();
//            byte mode = package.ReadByte();
//            int v = ProjectNet.subsystemTerrain.Terrain.GetCellValueFast(point3.X, point3.Y, point3.Z);
//            v = Terrain.ReplaceData(v, mode);
//            ProjectNet.subsystemTerrain.ChangeCell(point3.X, point3.Y, point3.Z, v);
//        }

//        public static void SetDispenser(Point3 point, int face, int value, DispenserBlock.Mode mod,Package package)
//        {
//            package.WritePoint3(point);
//            package.WriteInt(face);
//            package.WriteInt(value);
//            package.WriteEnum(mod);
//        }

//        public static void DeDispenser(Package package)
//        {
//            int face = package.ReadInt();
//            int value = package.ReadInt();
//            DispenserBlock.Mode mode = (DispenserBlock.Mode)package.GetEnum<DispenserBlock.Mode>();
//            ComponentBlockEntity blockEntity = ProjectNet.subsystemBlockEntities.GetBlockEntity(point.X, point.Y, point.Z);
//            if (blockEntity != null)
//            {
//                ComponentDispenser dispenser = blockEntity.Entity.FindComponent<ComponentDispenser>();
//                dispenser.DispenseItem(point, face, value, mode);
//            }

//        }
//        #endregion

//        #region 爆炸相关

//        public static void SerializeExplode(BlockPlacementData data, uint s1, uint s2,Package package)
//        {
//            package.WriteBlockPlaceMentData(data);
//            package.WriteUInt(s1);
//            package.WriteUInt(s2);
//        }
//        public static void DeSerializeExplode(Package package)
//        {
//            BlockPlacementData place = package.ReadBlockPlaceMentData();
//            uint s1 = package.ReadUInt();
//            uint s2 = package.ReadUInt();
//            SubsystemExplosions.m_random.m_s0 = s1;
//            SubsystemExplosions.m_random.m_s1 = s2;
//            ProjectNet.subsystemExplosions.TryNetExplodeBlock(place.CellFace.X, place.CellFace.Y, place.CellFace.Z, place.Value);
//        }

//        #endregion

//        #region 圈地相关
//        public static byte[] SerializeOwnChunk(string guid, Point2 point2, bool DelOrAdd,Package package)
//        {
//            MemoryStream memoryStream = new MemoryStream();
//            BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
//            binaryWriter.Write(guid);
//            WritePoint2(binaryWriter, point2);
//            binaryWriter.Write(DelOrAdd);
//            return memoryStream.ToArray();
//        }
//        public static void DeSerializeOwnChunk(byte[] data)
//        {
//            MemoryStream memoryStream = new MemoryStream(data);
//            BinaryReader binaryReader = new BinaryReader(memoryStream);
//            string playerGuid = binaryReader.ReadString();
//            Point2 point = ReadPoint2(binaryReader);
//            bool DelOrAdd = binaryReader.ReadBoolean();
//            List<Point2> points = SubsystemTerrain.GetAllUserOwnChunks(playerGuid);
//            if (DelOrAdd)
//            {//删除
//                if (points.Contains(point)) points.Remove(point);
//            }
//            else
//            {//添加
//                if (!SubsystemTerrain.UserChunks.ContainsKey(playerGuid))
//                {
//                    points.Add(point);
//                    SubsystemTerrain.UserChunks.Add(playerGuid, points);
//                }
//                else
//                {
//                    points.Add(point);
//                }
//            }
//        }



//        #endregion

//        #region SetOnFire相关
//        public static void SetSetOnFire(int toID, Point3 point, float duration,Package package)
//        {
//            package.WriteInt(toID);
//            package.WritePoint3(binaryWriter, point);
//            package.WriteFloat(duration);
//        }
//        public static void DeSetOnFire(Package package)
//        {
//            int toID = package.ReadInt32();
//            Point3 point = package.ReadPoint3(binaryReader);
//            float duration = package.ReadFloat();
//            if (toID == 0)
//            {
//                ProjectNet.project.FindSubsystem<SubsystemFireBlockBehavior>().SetCellOnFire(point.X, point.Y, point.Z, duration);
//            }
//            else
//            {
//                ComponentBody componentBody = ProjectNet.subsystemBodies.FindBodyByCreatureID(toID);
//                if (componentBody != null)
//                {
//                    ComponentOnFire componentOnFire = componentBody.Entity.FindComponent<ComponentOnFire>();
//                    if (componentOnFire != null) componentOnFire.SetOnFire(null, duration);
//                }
//            }
//        }
//        #endregion

//        #region SubsystemSpawn相关

//        public static void SetSpawnEntity(List<ComponentSpawn> cids,Package package)
//        {
//            binaryWriter.Write(cids.Count);
//            for (int i = 0; i < cids.Count; i++)
//            {
//                binaryWriter.Write(cids[i].ComponentCreature.ComponentBody.CreatetureID);
//            }
//        }
//        public static void DeSpawnEntity(Package package)
//        {
//            int len = package.ReadInt();
//            for (int i = 0; i < len; i++)
//            {
//                int cid = package.ReadInt();
//                ProjectNet.subsystemSpawn.NetDespawn(cid);
//            }
//        }

//        #endregion

//        #region ComponentVitals相关
//        public static void DeStartFlu(byte[] data, ComponentPlayer componentPlayer)
//        {
//            componentPlayer.ComponentFlu.StartFlu();
//        }
//        public static void DeSneeze(byte[] data, ComponentPlayer componentPlayer)
//        {
//            componentPlayer.ComponentFlu.Sneeze();
//        }
//        public static void DeFluEffect(byte[] data, ComponentPlayer componentPlayer)
//        {
//            componentPlayer.ComponentFlu.FluEffect();
//        }

//        #endregion

//        #region SubsystemSky相关


//        public static void SetMakeLightningStrike(Vector3 hitDirection,Package package)
//        {
//            package.WriteVector3(hitDirection);
//        }
//        public static void DeMakeLightningStrike(Package package)
//        {
//            ProjectNet.subsystemsky.NetMakeLightingStrike(package.ReadVector3());
//        }
//        #endregion

//        #region 可编辑的界面同步

//        public static byte[] SetEditableItem(EditableItemType editableItemType, bool isEditAsItem, int slotIndex, int id, CellFace cellFace, object obj, string guid,Package package)
//        {
//            package.WriteByte((byte)editableItemType);
//            package.WriteBool(isEditAsItem);
//            package.WriteInt(slotIndex);
//            package.WriteInt(id);
//            package.WriteString(guid);
//            package.WriteCellFace(cellFace);
//            switch (editableItemType)
//            {
//                case EditableItemType.MemoryBank:
//                    {
//                        MemoryBankData memoryBankData = (MemoryBankData)obj;
//                        package.WriteBytes(memoryBankData.Data.Array);
//                        break;
//                    }
//                case EditableItemType.AdjustableDelayGate:
//                    {
//                        int delay = (int)obj;
//                        package.WriteInt(delay);
//                        break;
//                    }
//                case EditableItemType.Battery:
//                    {
//                        int delay = (int)obj;
//                        package.WriteInt(delay);
//                        break;
//                    }
//                case EditableItemType.Piston:
//                    {
//                        int delay = (int)obj;
//                        package.WriteInt(delay);
//                        break;
//                    }
//                case EditableItemType.TruthTable:
//                    {
//                        TruthTableData truthTableData = (TruthTableData)obj;
//                        package.WriteBytes(truthTableData.Data);
//                        break;
//                    }
//                default: break;
//            }
//            return memoryStream.ToArray();
//        }
//        public static void DeEditableItem(Package package)
//        {
//            EditableItemType editableItemType = package.GetEnum<EditableItemType>();
//            bool isEditAsItem = package.ReadBool();
//            int slotIndex = package.ReadInt();
//            int ID = package.ReadInt();
//            string guid = package.ReadString();
//            PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(p => p.PlayerGUID == guid).FirstOrDefault();
//            IInventory inventory = playerData.ComponentPlayer.ComponentMiner.Inventory;
//            CellFace cellFace = ReadCellFace(binaryReader);
//            switch (editableItemType)
//            {
//                case EditableItemType.MemoryBank:
//                    {
//                        MemoryBankData memoryBankData = new MemoryBankData();
//                        byte[] mdata = package.ReadBytes();
//                        for (int i = 0; i < readLen; i++) memoryBankData.Write(i, mdata[i]);
//                        SubsystemMemoryBankBlockBehavior memoryBankBlockBehavior = ProjectNet.project.FindSubsystem<SubsystemMemoryBankBlockBehavior>();
//                        if (!isEditAsItem)
//                        {
//                            if (memoryBankBlockBehavior.m_blocksData.TryGetValue(cellFace.Point, out MemoryBankData bankData))
//                            {
//                                memoryBankBlockBehavior.m_blocksData[cellFace.Point] = memoryBankData;
//                            }
//                            else
//                            {
//                                memoryBankBlockBehavior.m_blocksData.Add(cellFace.Point, memoryBankData);
//                            }
//                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
//                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
//                        }
//                        else
//                        {
//                            MemoryBankData memoryBank = memoryBankBlockBehavior.GetItemData(ID);
//                            if (memoryBank != null)
//                            {
//                                memoryBank = (MemoryBankData)memoryBankData.Copy();
//                                int value2 = Terrain.ReplaceData(inventory.GetSlotValue(slotIndex), ID);
//                                inventory.RemoveSlotItems(slotIndex, 1);
//                                inventory.AddSlotItems(slotIndex, value2, 1);
//                            }
//                            else
//                            {
//                                int newID = memoryBankBlockBehavior.StoreItemDataAtUniqueId(memoryBankData);
//                                int value2 = Terrain.ReplaceData(inventory.GetSlotValue(slotIndex), newID);
//                                inventory.RemoveSlotItems(slotIndex, 1);
//                                inventory.AddSlotItems(slotIndex, value2, 1);

//                            }
//                        }


//                        break;
//                    }
//                case EditableItemType.AdjustableDelayGate:
//                    {
//                        if (!isEditAsItem)
//                        {
//                            ProjectNet.subsystemTerrain.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, ID);
//                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
//                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
//                        }
//                        else
//                        {
//                            inventory.RemoveSlotItems(slotIndex, 1);
//                            inventory.AddSlotItems(slotIndex, ID, 1);
//                        }

//                        break;
//                    }
//                case EditableItemType.Battery:
//                    {
//                        if (!isEditAsItem)
//                        {
//                            ProjectNet.subsystemTerrain.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, ID);
//                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
//                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
//                        }
//                        else
//                        {
//                            inventory.RemoveSlotItems(slotIndex, 1);
//                            inventory.AddSlotItems(slotIndex, ID, 1);
//                        }

//                        break;
//                    }
//                case EditableItemType.Piston:
//                    {
//                        if (!isEditAsItem)
//                        {
//                            ProjectNet.subsystemTerrain.ChangeCell(cellFace.X, cellFace.Y, cellFace.Z, ID);
//                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
//                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
//                        }
//                        else
//                        {
//                            inventory.RemoveSlotItems(slotIndex, 1);
//                            inventory.AddSlotItems(slotIndex, ID, 1);
//                        }

//                        break;
//                    }

//                case EditableItemType.TruthTable:
//                    {
//                        TruthTableData truthTableData = new TruthTableData();
//                        byte[] mdata = binaryReader.ReadBytes();
//                        for (int i = 0; i < readLen; i++) truthTableData.Data = mdata;
//                        SubsystemTruthTableCircuitBlockBehavior truthTableCircuitBlockBehavior = ProjectNet.project.FindSubsystem<SubsystemTruthTableCircuitBlockBehavior>();
//                        if (!isEditAsItem)
//                        {
//                            if (truthTableCircuitBlockBehavior.m_blocksData.TryGetValue(cellFace.Point, out TruthTableData bankData))
//                            {
//                                truthTableCircuitBlockBehavior.m_blocksData[cellFace.Point] = truthTableData;
//                            }
//                            else
//                            {
//                                truthTableCircuitBlockBehavior.m_blocksData.Add(cellFace.Point, truthTableData);
//                            }
//                            ElectricElement electricElement = ProjectNet.subsystemElectricity.GetElectricElement(cellFace.Point.X, cellFace.Point.Y, cellFace.Point.Z, cellFace.Face);
//                            ProjectNet.subsystemElectricity.QueueElectricElementForSimulation(electricElement, ProjectNet.subsystemElectricity.CircuitStep + 1);
//                        }
//                        else
//                        {
//                            TruthTableData truth = truthTableCircuitBlockBehavior.GetItemData(ID);
//                            if (truth != null)
//                            {
//                                truth = (TruthTableData)truthTableData.Copy();
//                                int value2 = Terrain.ReplaceData(inventory.GetSlotValue(slotIndex), ID);
//                                inventory.RemoveSlotItems(slotIndex, 1);
//                                inventory.AddSlotItems(slotIndex, value2, 1);
//                            }
//                            else
//                            {
//                                int newID = truthTableCircuitBlockBehavior.StoreItemDataAtUniqueId(truthTableData);
//                                int value2 = Terrain.ReplaceData(inventory.GetSlotValue(slotIndex), newID);
//                                inventory.RemoveSlotItems(slotIndex, 1);
//                                inventory.AddSlotItems(slotIndex, value2, 1);

//                            }
//                        }


//                        break;
//                    }
//                default: break;
//            }
//        }


//        #endregion
    }

}
