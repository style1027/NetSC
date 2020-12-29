using System;
using System.Collections.Generic;
using System.Text;

using Engine;

namespace Game
{
    [Flags]
    public enum PlayerInteractType
    {
        None = 0,
        Interact = 1,
        Hit = 2,
        Aim = 4,
        Dig = 8
    }

    public struct RemotePlayerInput
    {
        public Vector2? PickBlockType;
        public PlayerInteractType InteractType;
        public Vector3? InteractDirection;
        public bool Lighting;
        public bool TimeOfDay;
        public bool Drop;
        public bool Jump;
        //public int ScrollInventory;
        //public Vector3 CameraSneakMove;
        //public Vector3 CameraMove;
        //public Vector2 CameraLook;
        //public Vector3 SneakMove;
        //public Vector3 Move;
        //public int? SelectInventorySlot;
        public bool IsSneaking;
        public bool IsCreativeFlying;
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;
        public Vector2 LookAngles;
        public float Health;

        public RemotePlayerInput(ComponentPlayer player)
        {
            var i = player.ComponentInput.PlayerInput;
            PickBlockType = i.PickBlockType;
            InteractType =
                (i.Interact.HasValue ? PlayerInteractType.Interact : PlayerInteractType.None) |
                (i.Hit.HasValue ? PlayerInteractType.Hit : PlayerInteractType.None) |
                (i.Aim.HasValue ? PlayerInteractType.Aim : PlayerInteractType.None) |
                (i.Dig.HasValue ? PlayerInteractType.Dig : PlayerInteractType.None);

            Vector2? touch = i.Interact ?? i.Hit ?? i.Aim ?? i.Dig;
            if (touch.HasValue)
                InteractDirection = player.View.ActiveCamera.ScreenToWorld(new Vector3(i.Dig.Value, 1f), Matrix.Identity);
            else
                InteractDirection = null;

            Lighting = i.Lighting;
            TimeOfDay = i.TimeOfDay;
            Drop = i.Drop;
            Jump = i.Jump;
            //ScrollInventory = i.ScrollInventory;
            //CameraSneakMove = i.CameraSneakMove;
            //CameraMove = i.CameraMove;
            //CameraLook = i.CameraLook;
            //SneakMove = i.SneakMove;
            //Move = i.Move;
            //SelectInventorySlot = i.SelectInventorySlot;

            IsSneaking = player.ComponentBody.IsSneaking;
            IsCreativeFlying = player.ComponentLocomotion.IsCreativeFlyEnabled;
            Position = player.ComponentBody.Position;
            Velocity = player.ComponentBody.Velocity;
            Rotation = player.ComponentBody.Rotation;
            LookAngles = player.ComponentLocomotion.LookAngles;
            Health = player.ComponentHealth.Health;
        }

        public void Reset()
        {

        }
    }
}
