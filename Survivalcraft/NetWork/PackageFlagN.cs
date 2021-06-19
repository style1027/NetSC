using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork
{
    public enum PackageFlagN : byte
    {
        // client
        //Hello,
        EntityRequest,
        ServerInfoRequest,
        ChunkRequest,
        PlayerInput,
        Hit,
        Interact,
        Throw,
        RemovePickableRequest,
        ChangeInventoryRequest,
        ChangeEditableRequest,
        ChangeCellRequest,
        Sleep,
        CreatePlayer,
        PlayerMsg,
        ClientReady,

        // server
        AddClient,
        AddPlayer,
        NetProject,
        BlockTexture,
        ServerInfoReply,
        ChunkReply,
        AddEntity,
        RemoveEntity,
        AddPickable,
        RemovePickable,
        ChangeInventory,
        ChangeBody,
        ChangeEditable,
        ChangeCell
    }
}
