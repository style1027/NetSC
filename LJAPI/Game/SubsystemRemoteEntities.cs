using System;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Linq;

using TemplatesDatabase;
using GameEntitySystem;
using LiteNetLib;

namespace Game
{
    public class SubsystemRemoteEntities : Subsystem
    {
        private class SyncPlayerEntityIdPacket
        {
            public string PlayerIdMap { get; set; }
        }

        private class AddEntityPacket
        {
            public string EntityData { get; set; }
        }

        private class RemoveEntityPacket
        {
            public int EntityIndex { get; set; }
        }

        private SubsystemPlayers players_;
        private SubsystemRemotePlayers remotePlayers_;

        private int nextId_ = 0;
        private Dictionary<int, Entity> entityIdMap_ = new Dictionary<int, Entity>();
        private Dictionary<Entity, int> idEntityMap_ = new Dictionary<Entity, int>();

        private Dictionary<int, int> playerEntityIds_ = new Dictionary<int, int>();

        public event Action<int, Entity> EntityRecordAdded;
        public event Action<int> EntityRecordRemoved;

        public int GetEntityId(Entity e)
        {
            if (idEntityMap_.ContainsKey(e))
            {
                return idEntityMap_[e];
            }
            return -1;
        }

        public Entity GetEntity(int id)
        {
            if (entityIdMap_.ContainsKey(id))
            {
                return entityIdMap_[id];
            }
            return null;
        }

        public void SendEntities(NetPeer peer, List<Entity> entities)
        {
            var list = Project.SaveEntities(entities);
            for (int i = 0; i < entities.Count; i++)
            {
                list.EntitiesData[i].Id = idEntityMap_[entities[i]];
            }
            var node = new XElement("Entities");
            list.Save(node);
            NetworkManager.SendPacket(peer, new AddEntityPacket
            {
                EntityData = XmlUtilities.XmlUtils.SaveXmlToString(node, true)
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }

        protected override void OnEntityAdded(Entity entity)
        {
            if (remotePlayers_.HasAuthority)
            {
                AddEntityRecord(entity);
                if (entity.FindComponent<ComponentPlayer>() == null)
                {
                    var list = Project.SaveEntities(new Entity[] { entity });
                    list.EntitiesData[0].Id = idEntityMap_[entity];
                    var node = new XElement("Entities");
                    list.Save(node);
                    NetworkManager.SendPacketToAll(new AddEntityPacket
                    {
                        EntityData = XmlUtilities.XmlUtils.SaveXmlToString(node, true)
                    }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
                }
                else
                {
                    SyncPlayerEntityId();
                }
            }
            else if (!idEntityMap_.ContainsKey(entity))
            {
                var player = entity.FindComponent<ComponentPlayer>();
                if (player != null)
                {
                    if (!remotePlayers_.IsNewPlayer(player.PlayerData.PlayerIndex))
                    {
                        if (!playerEntityIds_.ContainsKey(player.PlayerData.PlayerIndex))
                        {
                            Engine.Log.Information("Cannot find player entity id for " + player.PlayerData.Name);
                        }
                        else
                        {
                            SetEntityRecord(playerEntityIds_[player.PlayerData.PlayerIndex], entity);
                        }
                    }
                }
                else
                {
                    Engine.Log.Error("found out of sync entity: " + entity.ValuesDictionary.DatabaseObject.Name);
                }
            }
        }

        protected override void OnEntityRemoved(Entity entity)
        {
            if (remotePlayers_.HasAuthority)
            {
                int id = idEntityMap_[entity];
                RemoveEntityRecord(id);
                NetworkManager.SendPacketToAll(new RemoveEntityPacket
                {
                    EntityIndex = id
                }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
            }
            else if (players_.IsPlayer(entity))
            {
                int id = playerEntityIds_[entity.FindComponent<ComponentPlayer>().PlayerData.PlayerIndex];
                RemoveEntityRecord(id);
            }
            else if (idEntityMap_.ContainsKey(entity))
            {
                Engine.Log.Error("found out of sync entity: " + entity.ValuesDictionary.DatabaseObject.Name);
            }
        }

        protected override void Load(ValuesDictionary valuesDictionary)
        {
            players_ = Project.FindSubsystem<SubsystemPlayers>(true);
            remotePlayers_ = Project.FindSubsystem<SubsystemRemotePlayers>(true);
            if (!remotePlayers_.HasAuthority)
            {
                var ids = valuesDictionary.GetValue<ValuesDictionary>("PlayerEntityIds", null);
                if (ids != null)
                {
                    foreach (var pair in ids)
                    {
                        playerEntityIds_[int.Parse(pair.Key)] = (int)pair.Value;
                    }
                }
            }

            NetworkManager.SubscribeReusablePacket<AddEntityPacket>(OnReciveAddEntity);
            NetworkManager.SubscribeReusablePacket<RemoveEntityPacket>(OnReciveRemoveEntity);
            NetworkManager.SubscribeReusablePacket<SyncPlayerEntityIdPacket>(OnSyncPlayerEntityIdPacket);
        }

        protected override void Save(ValuesDictionary valuesDictionary)
        {
            var ids = new ValuesDictionary();
            foreach (var e in idEntityMap_)
            {
                if (players_.IsPlayer(e.Key))
                {
                    ids.Add(e.Key.FindComponent<ComponentPlayer>().PlayerData.PlayerIndex.ToString(), e.Value);
                }
            }
            valuesDictionary.Add("PlayerEntityIds", ids);
        }

        public override void Dispose()
        {
            NetworkManager.RemoveSubscribtion<AddEntityPacket>();
            NetworkManager.RemoveSubscribtion<RemoveEntityPacket>();
            NetworkManager.RemoveSubscribtion<SyncPlayerEntityIdPacket>();
        }

        private void SetEntityRecord(int id, Entity entity)
        {
            entityIdMap_[id] = entity;
            idEntityMap_[entity] = id;
            EntityRecordAdded?.Invoke(id, entity);
        }

        private void AddEntityRecord(Entity entity)
        {
            SetEntityRecord(nextId_, entity);
            nextId_++;
        }

        private void RemoveEntityRecord(int id)
        {
            idEntityMap_.Remove(entityIdMap_[id]);
            entityIdMap_.Remove(id);
            EntityRecordRemoved?.Invoke(id);
        }

        private void OnReciveAddEntity(AddEntityPacket packet, NetPeer peer)
        {
            var elem = XmlUtilities.XmlUtils.LoadXmlFromString(packet.EntityData, true);
            var data = new EntityDataList(DatabaseManager.GameDatabase, elem, false);
            var entities = Project.LoadEntities(data);
            for (int i = 0; i < entities.Count; i++)
            {
                SetEntityRecord(data.EntitiesData[i].Id, entities[i]);
            }
            Project.AddEntities(entities);
        }

        private void OnReciveRemoveEntity(RemoveEntityPacket packet, NetPeer peer)
        {
            var entity = entityIdMap_[packet.EntityIndex];
            RemoveEntityRecord(packet.EntityIndex);
            Project.RemoveEntity(entity, true);
        }

        private void SyncPlayerEntityId()
        {
            var dict = new ValuesDictionary();
            if (remotePlayers_.HasAuthority)
            {
                foreach (var data in players_.PlayersData)
                {
                    if (data.ComponentPlayer != null)
                    {
                        dict.Add(data.PlayerIndex.ToString(), GetEntityId(data.ComponentPlayer.Entity));
                    }
                }
            }
            XElement elem = new XElement("PlayerEntityIds");
            dict.Save(elem);
            NetworkManager.SendPacketToAll(new SyncPlayerEntityIdPacket
            {
                PlayerIdMap = XmlUtilities.XmlUtils.SaveXmlToString(elem, true)
            }, DeliveryMethod.ReliableOrdered, NetworkManager.PeerStage.Ready);
        }

        private void OnSyncPlayerEntityIdPacket(SyncPlayerEntityIdPacket packet, NetPeer peer)
        {
            XElement elem = XmlUtilities.XmlUtils.LoadXmlFromString(packet.PlayerIdMap, true);
            ValuesDictionary dict = new ValuesDictionary();
            dict.ApplyOverrides(elem);

            foreach (var pair in dict)
            {
                int index = int.Parse(pair.Key);
                var data = players_.PlayersData.FirstOrDefault((d) => d.PlayerIndex == index);
                if (data != null && data.ComponentPlayer != null)
                {
                    RemoveEntityRecord(idEntityMap_[data.ComponentPlayer.Entity]);
                    SetEntityRecord((int)pair.Value, data.ComponentPlayer.Entity);
                }
            }
        }
    }
}
