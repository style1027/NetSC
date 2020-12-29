using System;
using System.Collections.Generic;
using System.Text;

using Engine;
using Game;
using GameEntitySystem;
using LiteNetLib;
using TemplatesDatabase;

namespace Game
{
    public class SubsystemRemoteTransmitter : Subsystem, IUpdateable
    {
        private const float EntityUpdatePeriod = 0.02f;

        #region RemoteDataPacketWrapper
        private class RemoteDataPacketWrapper
        {
            public Action Subscribe;
            public Action Unsubscribe;
            public Action<float> Update;

            public void LoadActions<T>(IRemoteDataInfo<T> info, bool isSender) where T : class, new()
            {
                if (isSender)
                {
                    var sender = new RemoteDataSender<T>(info);
                    Update = (dt) => sender.PollEvents(dt);
                }
                else
                {
                    var reciver = new RemoteDataReciver<T>(info);
                    Subscribe = () => NetworkManager.SubscribePacket<T>(reciver.OnRecive);
                    Unsubscribe = () => NetworkManager.RemoveSubscribtion<T>();
                    Update = (dt) => reciver.PollEvents(dt);
                }
            }
        }

        private class RemoteDataSender<T> where T : class, new()
        {
            private IRemoteDataInfo<T> info;

            public RemoteDataSender(IRemoteDataInfo<T> info)
            {
                this.info = info;
            }

            public void PollEvents(float dt)
            {
                if (Engine.Time.PeriodicEvent(info.UpdatePeriod, dt))
                {
                    foreach (T p in info.ProducePackets())
                    {
                        NetworkManager.SendPacketToAll(p, LiteNetLib.DeliveryMethod.ReliableUnordered, NetworkManager.PeerStage.Ready);
                    }
                }
            }
        }

        private class RemoteDataReciver<T> where T : class, new()
        {
            private Queue<T> pendingPackets = new Queue<T>();
            private IRemoteDataInfo<T> info;

            public RemoteDataReciver(IRemoteDataInfo<T> info)
            {
                this.info = info;
            }

            public void OnRecive(T packet, NetPeer peer)
            {
                pendingPackets.Enqueue(packet);
            }

            public void PollEvents(float dt)
            {
                if (Time.PeriodicEvent(info.UpdatePeriod, dt))
                {
                    while (pendingPackets.Count > 0)
                    {
                        info.ApplyPacket(pendingPackets.Dequeue());
                    }
                }
            }
        }

        public interface IRemoteDataInfo<T> where T : class, new()
        {
            float UpdatePeriod { get; }
            DeliveryMethod DeliveryMethod { get; }
            IEnumerable<T> ProducePackets();
            void ApplyPacket(T packet);
        }
        #endregion

        private abstract class EntityDataInfo<T, P> : IRemoteDataInfo<EntityDataInfo<T, P>.DataPacket>, IUpdateable where T : class where P : struct
        {
            private SubsystemRemotePlayers remotePlayers_;

            private Dictionary<int, T> entityDatas = new Dictionary<int, T>();
            private Dictionary<int, P> latestPackets = new Dictionary<int, P>();

            protected bool IsSender;

            public float UpdatePeriod => EntityUpdatePeriod;
            public DeliveryMethod DeliveryMethod => DeliveryMethod.Sequenced;

            public int UpdateOrder => -1;

            public class DataPacket
            {
                public int Index { get; set; }
                public P Packet { get; set; }
            }

            public virtual void Load(SubsystemRemoteEntities entities, bool isSender)
            {
                remotePlayers_ = entities.Project.FindSubsystem<SubsystemRemotePlayers>();
                IsSender = isSender;

                NetworkManager.RegisterPacket((w, p) => NetworkSerializer.Write(w, p), (r) => NetworkSerializer.Read<P>(r));
                entities.EntityRecordAdded += EntityRecordAdded;
                entities.EntityRecordRemoved += EntityRecordRemoved;
            }

            private void EntityRecordRemoved(int obj)
            {
                entityDatas.Remove(obj);
            }

            private void EntityRecordAdded(int arg1, Entity arg2)
            {
                if (TryGetComponent(arg2, out T result))
                {
                    entityDatas.Add(arg1, result);
                }
            }

            public IEnumerable<DataPacket> ProducePackets()
            {
                foreach (var pair in entityDatas)
                {
                    yield return new DataPacket
                    {
                        Index = pair.Key,
                        Packet = ProducePacket(pair.Value)
                    };
                }
            }

            public void ApplyPacket(DataPacket packet)
            {
                if (entityDatas.ContainsKey(packet.Index))
                {
                    ApplyPacket(entityDatas[packet.Index], packet.Packet);
                    latestPackets[packet.Index] = packet.Packet;
                }
            }

            protected bool IsEntityToSync(Entity e)
            {
                var p = e.FindComponent<ComponentPlayer>();
                if (p != null)
                {
                    if (!IsSender)
                    {
                        if (remotePlayers_.IsMainPlayer(p.PlayerData))
                        {
                            return false;
                        }
                    }
                    else
                    {
                        if (!remotePlayers_.IsMainPlayer(p.PlayerData))
                        {
                            return false;
                        }
                    }
                }
                return true;
            }

            protected abstract bool TryGetComponent(Entity e, out T result);
            protected abstract P ProducePacket(T component);
            protected abstract void ApplyPacket(T component, P packet);

            public void Update(float dt)
            {
                foreach (int i in entityDatas.Keys)
                {
                    ApplyPacket(entityDatas[i], latestPackets[i]);
                }
            }
        }

        private class LocomotionInfo : EntityDataInfo<ComponentLocomotion, LocomotionInfo.LocPacket>
        {
            protected override void ApplyPacket(ComponentLocomotion component, LocPacket packet)
            {
                component.SetField("m_lookAngles", packet.LookAngles);
                //component.LookOrder = packet.LookAngles;
            }

            protected override LocPacket ProducePacket(ComponentLocomotion component)
            {
                return new LocPacket
                {
                    LookAngles = component.LookAngles
                };
            }

            protected override bool TryGetComponent(Entity e, out ComponentLocomotion result)
            {
                if (IsEntityToSync(e))
                {
                    result = e.FindComponent<ComponentLocomotion>();
                    return result != null;
                }
                result = null;
                return false;
            }

            public struct LocPacket
            {
                public Vector2 LookAngles;
            }
        }

        private class BodyInfo : EntityDataInfo<ComponentBody, BodyInfo.BodyData>
        {
            protected override void ApplyPacket(ComponentBody body, BodyData data)
            {
                body.Position = data.Position;
                body.Rotation = data.Rotation;
                body.Velocity = data.Velocity;
            }

            protected override BodyData ProducePacket(ComponentBody body)
            {
                return new BodyData
                {
                    Position = body.Position,
                    Rotation = body.Rotation,
                    Velocity = body.Velocity
                };
            }

            protected override bool TryGetComponent(Entity e, out ComponentBody result)
            {
                if (IsEntityToSync(e))
                {
                    result = e.FindComponent<ComponentBody>();
                    return result != null;
                }
                result = null;
                return false;
            }

            public struct BodyData
            {
                public Vector3 Position;
                public Quaternion Rotation;
                public Vector3 Velocity;
            }
        }

        public struct RemotePlayerState
        {
            public bool IsSneaking;
            public bool IsCreativeFlying;
            public Vector3 Position;
            public Vector3 Velocity;
            public Quaternion Rotation;
            public Vector2 LookAngles;
            public float Health;
            public bool IsPoking;

            public RemotePlayerState(ComponentPlayer player)
            {
                IsSneaking = player.ComponentBody.IsSneaking;
                IsCreativeFlying = player.ComponentLocomotion.IsCreativeFlyEnabled;
                Position = player.ComponentBody.Position;
                Velocity = player.ComponentBody.Velocity;
                Rotation = player.ComponentBody.Rotation;
                LookAngles = player.ComponentLocomotion.LookAngles;
                Health = player.ComponentHealth.Health;
                IsPoking = player.ComponentMiner.PokingPhase > 0f;
            }

            public void Apply(ComponentPlayer player)
            {
                player.ComponentBody.IsSneaking = IsSneaking;
                player.ComponentLocomotion.IsCreativeFlyEnabled = IsCreativeFlying;
                player.ComponentBody.Position = Position;
                player.ComponentBody.Velocity = Velocity;
                player.ComponentBody.Rotation = Rotation;
                player.ComponentLocomotion.SetField("m_lookAngles", LookAngles);
                player.ComponentHealth.SetProperty("Health", Health);
                if (IsPoking)
                    player.ComponentMiner.Poke(false);
            }
        }

        private class PlayerStatesInfo : EntityDataInfo<ComponentPlayer, RemotePlayerState>
        {
            protected override void ApplyPacket(ComponentPlayer player, RemotePlayerState packet)
            {
                packet.Apply(player);
            }

            protected override RemotePlayerState ProducePacket(ComponentPlayer component)
            {
                return new RemotePlayerState(component);
            }

            protected override bool TryGetComponent(Entity e, out ComponentPlayer result)
            {
                var p = e.FindComponent<ComponentPlayer>();
                if (p != null)
                {
                    if (IsSender)
                    {
                        if (e.Project.FindSubsystem<SubsystemRemotePlayers>().IsMainPlayer(p.PlayerData))
                        {
                            result = p;
                            return true;
                        }
                    }
                    else
                    {
                        if (!e.Project.FindSubsystem<SubsystemRemotePlayers>().IsMainPlayer(p.PlayerData))
                        {
                            result = p;
                            return true;
                        }
                    }
                }
                result = null;
                return false;
            }
        }

        private List<RemoteDataPacketWrapper> wrappers = new List<RemoteDataPacketWrapper>();

        public int UpdateOrder => -5;

        public void Update(float dt)
        {
            try
            {
                foreach (var w in wrappers)
                {
                    w.Update(dt);
                }
            }
            catch (Exception e)
            {
                Engine.Log.Error("Error on packet:\n" + e);
            }
        }

        protected override void Load(ValuesDictionary valuesDictionary)
        {
            var entities = Project.FindSubsystem<SubsystemRemoteEntities>();
            bool isClient = !Project.FindSubsystem<SubsystemRemotePlayers>().HasAuthority;

            AddPacketWrapper(new BodyInfo(), entities, !isClient);
            AddPacketWrapper(new LocomotionInfo(), entities, !isClient);
            AddPacketWrapper(new PlayerStatesInfo(), entities, isClient);

            foreach (var w in wrappers)
            {
                w.Subscribe?.Invoke();
            }
        }

        public override void Dispose()
        {
            foreach (var w in wrappers)
            {
                w.Unsubscribe?.Invoke();
            }
        }

        private void AddPacketWrapper<T, P>(EntityDataInfo<T, P> info, SubsystemRemoteEntities entities, bool isSender) where T : Component where P : struct
        {
            Project.FindSubsystem<SubsystemUpdate>().AddUpdateable(info);
            info.Load(entities, isSender);
            var w = new RemoteDataPacketWrapper();
            w.LoadActions(info, isSender);
            wrappers.Add(w);
        }
    }
}
