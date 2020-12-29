using System;
using System.Collections.Generic;
using System.Text;

using LiteNetLib;
using LiteNetLib.Utils;

using Engine;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game
{
    #region InventoryPacket
    public enum InventoryChangeType : byte
    {
        set_ActiveSlotIndex = 0,
        AddSlotItems = 1,
        DropAllItems = 2,
        ProcessSlotItems = 3,
        RemoveSlotItems = 4
    }

    public class InventoryChangePacket
    {
        public int Index { get; set; }
        public InventoryChangeData Change { get; set; }
    }

    public class InventoryChangeData : INetSerializable
    {
        public InventoryChangeType ChangeType;
        public object[] Arguments;

        public void Record(InventoryChangeType type, params object[] args)
        {
            ChangeType = type;
            Arguments = args;
        }

        public void Invoke(IInventory inv)
        {
            switch (ChangeType)
            {
                case InventoryChangeType.set_ActiveSlotIndex:
                    inv.ActiveSlotIndex = (int)Arguments[0];
                    break;
                case InventoryChangeType.AddSlotItems:
                    inv.AddSlotItems((int)Arguments[0], (int)Arguments[1], (int)Arguments[2]);
                    break;
                case InventoryChangeType.DropAllItems:
                    inv.DropAllItems((Vector3)Arguments[0]);
                    break;
                case InventoryChangeType.ProcessSlotItems:
                    inv.ProcessSlotItems((int)Arguments[0], (int)Arguments[1], (int)Arguments[2], (int)Arguments[3], out _, out _);
                    break;
                case InventoryChangeType.RemoveSlotItems:
                    inv.RemoveSlotItems((int)Arguments[0], (int)Arguments[1]);
                    break;
            }
        }

        public void Deserialize(NetDataReader reader)
        {
            ChangeType = (InventoryChangeType)reader.GetByte();
            switch (ChangeType)
            {
                case InventoryChangeType.set_ActiveSlotIndex:
                    Arguments = new object[] { reader.GetInt() };
                    break;
                case InventoryChangeType.AddSlotItems:
                    Arguments = new object[] { reader.GetInt(), reader.GetInt(), reader.GetInt() };
                    break;
                case InventoryChangeType.DropAllItems:
                    Arguments = new object[] { new Vector3(reader.GetFloat(), reader.GetFloat(), reader.GetFloat()) };
                    break;
                case InventoryChangeType.ProcessSlotItems:
                    Arguments = new object[] { reader.GetInt(), reader.GetInt(), reader.GetInt(), reader.GetInt() };
                    break;
                case InventoryChangeType.RemoveSlotItems:
                    Arguments = new object[] { reader.GetInt(), reader.GetInt() };
                    break;
            }
        }

        public void Serialize(NetDataWriter writer)
        {
            writer.Put((byte)ChangeType);
            switch (ChangeType)
            {
                case InventoryChangeType.set_ActiveSlotIndex:
                case InventoryChangeType.AddSlotItems:
                case InventoryChangeType.ProcessSlotItems:
                case InventoryChangeType.RemoveSlotItems:
                    foreach (object obj in Arguments)
                    {
                        writer.Put((int)obj);
                    }
                    break;
                case InventoryChangeType.DropAllItems:
                    var vec = (Vector3)Arguments[0];
                    writer.Put(vec.X);
                    writer.Put(vec.Y);
                    writer.Put(vec.Z);
                    break;
            }
        }
    }

    public class InventoryListener : IInventoryListener
    {
        int playerIndex;

        public InventoryListener(int playerIndex)
        {
            this.playerIndex = playerIndex;
        }

        public void SetActiveSlotIndex(int value)
        {
            var p = new InventoryChangeData();
            p.Record(InventoryChangeType.set_ActiveSlotIndex, value);
            SendPacket(p);
        }

        public void AddSlotItems(int slotIndex, int value, int count)
        {
            var p = new InventoryChangeData();
            p.Record(InventoryChangeType.AddSlotItems, slotIndex, value, count);
            SendPacket(p);
        }

        public void DropAllItems(Vector3 position)
        {
            var p = new InventoryChangeData();
            p.Record(InventoryChangeType.DropAllItems, position);
            SendPacket(p);
        }
        public void ProcessSlotItems(int slotIndex, int value, int count, int processCount)
        {
            var p = new InventoryChangeData();
            p.Record(InventoryChangeType.ProcessSlotItems, slotIndex, value, count, processCount);
            SendPacket(p);
        }

        public void RemoveSlotItems(int slotIndex, int count)
        {
            var p = new InventoryChangeData();
            p.Record(InventoryChangeType.RemoveSlotItems, slotIndex, count);
            SendPacket(p);
        }

        private void SendPacket(InventoryChangeData data)
        {
            NetworkManager.SendPacketToAll(new InventoryChangePacket
            {
                Index = playerIndex,
                Change = data
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }
    }
    #endregion

    #region PlayerEventPackets
    public class PlayerHitPacket
    {
        public int Index { get; set; }
        public int BodyEntityIndex { get; set; }
        public Vector3 Direction { get; set; }
    }

    public class PlayerUsePacket
    {
        public int Index { get; set; }
        public Vector3 ViewPosition { get; set; }
        public Vector3 Direction { get; set; }
    }

    public class PlayerBeginAimPacket
    {
        public int Index { get; set; }
        public Vector3 ViewPosition { get; set; }
        public Vector3 Direction { get; set; }
    }

    public class PlayerEndAimPacket
    {
        public int Index { get; set; }
    }

    public class PlayerBeginDigPacket
    {
        public int Index { get; set; }
        public Vector3 ViewPosition { get; set; }
        public Vector3 Direction { get; set; }
    }

    public class PlayerEndDigPacket
    {
        public int Index { get; set; }
    }

    public class PlayerEventSender : IPlayerEventListener
    {
        private SubsystemRemoteEntities entities;
        private int playerIndex;

        public PlayerEventSender(int index, Project project)
        {
            entities = project.FindSubsystem<SubsystemRemoteEntities>();
            playerIndex = index;
        }

        public void BeginAim(Vector3 viewPosition, Vector3 direction)
        {
            NetworkManager.SendPacketToAll(new PlayerBeginAimPacket
            {
                Index = playerIndex,
                ViewPosition = viewPosition,
                Direction = direction
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }

        public void BeginDig(Vector3 viewPosition, Vector3 direction)
        {
            NetworkManager.SendPacketToAll(new PlayerBeginDigPacket
            {
                Index = playerIndex,
                ViewPosition = viewPosition,
                Direction = direction
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }

        public void EndAim()
        {
            NetworkManager.SendPacketToAll(new PlayerEndAimPacket
            {
                Index = playerIndex
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }

        public void EndDig()
        {
            NetworkManager.SendPacketToAll(new PlayerEndDigPacket
            {
                Index = playerIndex
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }

        public void OnHit(ComponentBody body, Vector3 direction)
        {
            NetworkManager.SendPacketToAll(new PlayerHitPacket
            {
                Index = playerIndex,
                BodyEntityIndex = entities.GetEntityId(body.Entity),
                Direction = direction
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }

        public void OnUse(Vector3 viewPosition, Vector3 direction)
        {
            NetworkManager.SendPacketToAll(new PlayerUsePacket
            {
                Index = playerIndex,
                ViewPosition = viewPosition,
                Direction = direction
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }
    }
    #endregion

    // client only
    public class SubsystemPlayerInputs : Subsystem, IUpdateable
    {
        private SubsystemRemotePlayers remotePlayers_;
        private PlayerInputCollector mainPlayerInput_;

        public int UpdateOrder => -20;

        public void Update(float dt)
        {
            if (mainPlayerInput_ != null)
            {
                try
                {
                    mainPlayerInput_.Update(dt);
                }
                catch (Exception e)
                {
                    Log.Error(e);
                }
            }
        }

        protected override void Load(ValuesDictionary valuesDictionary)
        {
            remotePlayers_ = Project.FindSubsystem<SubsystemRemotePlayers>(true);
        }

        protected override void OnEntityAdded(Entity entity)
        {
            var p = entity.FindComponent<ComponentPlayer>();
            if (p != null)
            {
                if (remotePlayers_.IsMainPlayer(p.PlayerData) && mainPlayerInput_ == null)
                {
                    Log.Information("creating new player slave");
                    mainPlayerInput_ = new PlayerInputCollector(p, Project,
                        new PlayerEventSender(p.PlayerData.PlayerIndex, Project),
                        new InventoryListener(p.PlayerData.PlayerIndex));
                }
            }
        }
    }
}
