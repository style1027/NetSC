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

        // client
        //Hello,
        //PlayerEntityRequest,
        //BodyEntityRequest,
        DiscoveryRequest,
        ClientKnowPlayer,
        ServerInfoRequest,
        ChunkRequest,
        PlayerInput,
        Interact,
        Restart,
        RemovePickableRequest,
        ChangeInventorySlotRequest,
        ChangeEditableRequest,
        SleepRequest,
        WakeUpRequest,
        ChokeRequest,
        CreatePlayer,
        PlayerMsg,
        DragDropRequest,
        InventoryDragDropRequest,
        InventoryMoveItemRequest,
        ClientState,
        EatRequest,
        ClientInjure,
        ChangeSignBlockRequest,
        ChangePlayerDataRequest,
        MountRequest,
        DismountRequest,
        ClientAddMessage,
        ChangeDispenserRequest,
        ChangeTimeOfDayRequest,

        // server
        DiscoveryReply,
        AddClient,
        RemoveClient,
        AddPlayer,
        ChangePlayerData,
        NetProject,
        BlockTexture,
        ServerInfoReply,
        ChunkReply,
        AddEntity,
        RemoveEntity,
        AddProjectile,
        AddPickable,
        ChangPickableId,
        RemovePickable,
        ChangeBody,
        ChangeEditableItemData,
        UpdateElectricBlock,
        ChangeCell,
        ChangeCellMulti,
        ChangeInventorySlot,
        Injure,
        AttackResult,
        AttackMissResult,
        StartFlu,
        Sneeze,
        Cough,
        StartSickness,
        Puke,
        Eat,
        Sleep,
        SleepAllowWakeUp,
        WakeUp,
        ExplodeCells,
        AimHandAngle,
        PlayerImpulse,
        Sound,
        ChangeSignBlock,
        SetOnFire,
        Mount,
        Dismount,
        AddMessage,
        AddSandMovingBlocks,
        AddPistonMovingBlocks,
        ChangeTimeOfDay
    }
}
