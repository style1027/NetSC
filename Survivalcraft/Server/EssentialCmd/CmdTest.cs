#if NOGUI

using Game.NetWork.Packages;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine;
using System.Threading;

namespace Game.Server.EssentialCmd
{
    public class CmdTest : AbstractProcessCmd
    {

        public override string Cmd => "test";

        public override string Introduce => "/test    -测试专用2";

        public override int AuthLevel => 100;

        public override DisplayType Display => DisplayType.All;

        public override void Close()
        {
        }

        public override void Load()
        {
        }
        /*
                private void SendHelpMessage()
                {
                    string message = "\n" +
                        "/tp to (玩家)    -传送到该玩家的位置上\n" +
                        "/tp to (玩家1) (玩家2)    -将玩家1传送到玩家2的位置\n" +
                        "/tp to (x) (y) (x)    -传送至对应的位置\n" +
                        "/tp to (玩家) (x) (y) (z)    -传送玩家到对应的位置\n" +
                        "/tp replace (玩家1) (玩家2)    -玩家1和玩家2替换位置";
                    SendMessage("tp", message);
                }*/

        /*        public Pickable AddPickable(int value, int count, Vector3 position, Vector3? velocity, Matrix? stuckMatrix)
                {
                    if (CommonLib.WorkType == WorkType.Client) return null;
                    //服务器广播pickable
                    var pickable = CreatePickable(null, value, count, position, velocity, stuckMatrix);
                    pickable.Net_ToRemove = true;
                    CommonLib.Net.QueuePackage(new PickablePackage(pickable, PickablePackage.PickType.Create));
                    return pickable;
                }*/

        private static ushort thdId = 0;
        public Pickable CreatePickable(ushort? id, int value, int count, Vector3 position, Vector3? velocity, Matrix? stuckMatrix)
        {
            thdId++;
            Random m_random = new Random();
            Pickable pickable = new Pickable();
            pickable.Id = id.HasValue ? id.Value : thdId;
            pickable.Value = value;
            pickable.Count = count;
            pickable.Position = position;
            pickable.StuckMatrix = stuckMatrix;
            pickable.CreationTime = 0;
            if (velocity.HasValue)
            {
                pickable.Velocity = velocity.Value;
            }
            else if (Terrain.ExtractContents(value) == ExperienceBlock.Index)
            {
                Vector2 vector = m_random.Vector2(1.5f, 2f);
                pickable.Velocity = new Vector3(vector.X, 3f, vector.Y);
            }
            else
            {
                pickable.Velocity = new Vector3(m_random.Float(-0.5f, 0.5f), m_random.Float(1f, 1.2f), m_random.Float(-0.5f, 0.5f));
            }
            return pickable;
        }

        public override void ProcessCmd()
        {
            /*            ComponentPlayerPackage();
                        var player = m_client.PlayerData.ComponentPlayer;
                        ComponentPlayer componentPlayer = new ComponentPlayer();


             */
            /*            var player = m_client.PlayerData.ComponentPlayer;
                        player.ComponentBody.Position = new Vector3(0,-10,0);
                        CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.PositionSet));*/

            var player = m_client.PlayerData.ComponentPlayer;
            player.ComponentBody.Position = new Vector3(0, -10, 0);
            CommonLib.Net.RemoveClient(m_client, "");


            /*            Task.Run(delegate
                        {
                            var player = m_client.PlayerData.ComponentPlayer;
                            while (true)
                            {
                                *//*                    List<ComponentBody> componentBodies = new List<ComponentBody>();
                                                    componentBodies.Add(player.ComponentBody);
                                                    CommonLib.Net.QueuePackage(new SubsystemBodyPackage(componentBodies));*//*

                                player.ComponentBody.Position = new Vector3(0, -10, 0);
                                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.PositionSet));


            *//*                    player.ComponentBody.Position = new Vector3(0, 128, 0);
                                player.ComponentBody.SendPosition = new Vector3(0, 128, 0);
                                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.BodyUpdate));*//*

                                Thread.Sleep(1000);

                                *//*                    player.ComponentBody.Position = new Vector3(0, 128, 0);
                                                    player.ComponentBody.SendPosition = new Vector3(0, 128, 0);
                                                    CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.BodyUpdate));

                                                    CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.BodyUpdate));
                                                    Thread.Sleep(1000);*//*
                            }
                        });*/


            /*
            player.ComponentBody.Position = new Vector3(0, 128, 0);
            player.ComponentBody.SendPosition = new Vector3(0, 128, 0);
            CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.BodyUpdate));


            Ray3 ray3 = new Ray3(player.ComponentBody.Position, player.ComponentBody.Position + new Vector3(100, 100, 100));
            player.aimEvent.NetAim = ray3;
            CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.AimEvent));


            /*            var player = m_client.PlayerData.ComponentPlayer;
                        var subsystemPickables = GameManager.Project.FindSubsystem<SubsystemPickables>();
                        Vector3 position = player.ComponentBody.Position;
                        position += new Vector3(3, 3, 3);
                        var pickable = subsystemPickables.AddPickable(1, 1, position, null, null);

                        var pickable2 = CreatePickable(null, 1, 1000, position, null, null);
                        pickable2.Id = pickable.Id;
                        CommonLib.Net.QueuePackage(new PickablePackage(pickable2, PickablePackage.PickType.Create));*/
        }

    }
}

#endif