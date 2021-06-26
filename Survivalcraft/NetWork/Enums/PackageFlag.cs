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
        RemovePickableRequest,
        ChangeInventorySlotRequest,
        ChangeEditableRequest,
        BeginDig,
        EndDig,
        Place,
        Sleep,
        CreatePlayer,
        PlayerMsg,
        DragDropRequest,
        InventoryDragDropRequest,
        InventoryMoveItemRequest,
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
        ChangPickableId,
        RemovePickable,
        ChangeBody,
        ChangeEditable,
        ChangeCell,
        ChangeCellMulti,
        ChangeInventorySlot
    }
}
