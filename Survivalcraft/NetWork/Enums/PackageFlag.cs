
namespace Game.NetWork
{
    public enum PackageFlag : byte
    {
        Hello, GetPlayer, PlayerInput, PlayerDig, Place, InventoryAdd, InventoryRemove, ProcessSlotItems,
        Pickable, PickableRemove, PlayerMsg, PlayerMsgList, ComponentBody, PlayerUse, PlayerHit, SpawnEntity, DeSpawnEntity,
        SubsystemGrass, SubsystemPlantUpdate, SubsystemPlantOnPoll, PlayerAim, MakeLightningStrike, ServerInfo, PlayerQuit, Injure,
        EditableItem, StartFlu, Sneeze, FluEffect, Dispenser, SetPlayerData, Sleep, AttackBody, SetOnFire, GetBlockTexture, SignData, SetOwnChunk,
        FurnitureDesign, ComponentMount, TerrainChunk, Explode, BlockEntity, AcquireItems, DispenserModeChange, PlayerInteract,
        PlayerRestart, RequestPickableRemove, DragDrop, RequestPlayerEntity, RequestBodyEntity, RequestEntityResponse,
        ClientJoin
    }
}
