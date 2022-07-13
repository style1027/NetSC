using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork
{
    public enum PackageFlag : byte
    {
        // 只用于握手
        ClientList,
        // 拒绝客户端连接
        ConnectionReject,

        // client
        //Hello,
        //PlayerEntityRequest,
        //BodyEntityRequest,
        DiscoveryRequest,
        ClientKnowPlayer,
        ServerInfoRequest,
        ChangeEditableRequest,
        ClientState,
        EatRequest,
        ChangeSignBlockRequest,
        ChangeDispenserRequest,
        ChangeTimeOfDayRequest,
        AddFurnitureRequest,
        NewFurnitureSetRequest,
        DeleteFurnitureSetRequest,
        RenameFurnitureSetRequest,
        MoveFurnitureSetRequest,
        ImportFurnitureSetRequest,
        AddToFurnitureSetRequest,
        SetCharacterSkinsRequest,
        SendCharacterSkinsRequest,
        AddFriendReuqest,
        AdventureRestart,
        // server
        DiscoveryReply,
        AddClient,
        RemoveClient,
        NetProject,
        ServerInfoReply,
        ChangeEditableItemData,
        ExplodeCells,
        ChangeSignBlock,
        AddMessage,
        AddFurniture,
        RemoveFurniture,
        NewFurnitureSet,
        DeleteFurnitureSet,
        RenameFurnitureSet,
        MoveFurnitureSet,
        AddToFurnitureSet,
        ResetPiston,
        AddFriendReply,
        Package,
    }
}
