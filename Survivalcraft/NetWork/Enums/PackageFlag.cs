using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork
{
    public enum PackageFlag : byte
    {
        // client
        //Hello,
        PlayerEntityRequest,
        BodyEntityRequest,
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
        RequestPickableRemove,
        RequestHandleDragDrop,
        RequestHandleMoveItem,
        RequestDragDrop,
        ClientState,

        // server
        AddClient,
        RemoveClient,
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
        ChangeCell,
        AddPickableReply,
        RemovePickableReply,
        AddSlotItemsReply,
        RemoveSlotItemsReply
    }
}
