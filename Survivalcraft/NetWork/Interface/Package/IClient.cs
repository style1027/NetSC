using System;
using GameEntitySystem;
using LiteNetLib;

namespace Game.NetWork
{
    public interface IClient
    {
        ProjectNet ProjectNet { get; }

        NetPeer Peer { get; }

        PlayerData PlayerData { get; }

        PlayerData CachePlayerData { get; set; }

        Entity CachePlayerEntity { get; set; }

        byte ID { get; }

        Guid GUID { get; }

        bool Granted { get; }

        bool IsConnected { get; }

        ClientState State { get; set; }

        string dataId { get; }

        void OnGranteStateChange(bool state);

        void SetPeer(NetPeer peer);

        void UpdateKnowsPlayer(Guid playerGuid);
    }
}
