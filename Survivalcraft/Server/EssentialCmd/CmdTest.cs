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

        public override void ProcessCmd()
        {
            /*            ComponentPlayerPackage();
                        var player = m_client.PlayerData.ComponentPlayer;
                        ComponentPlayer componentPlayer = new ComponentPlayer();


             */
            /*            var player = m_client.PlayerData.ComponentPlayer;
                        player.ComponentBody.Position = new Vector3(0,-10,0);
                        CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.PositionSet));*/

            SendMessage("test", "\n测试001");
            if (m_messageDatas.Length > 1)
            {
                if (m_messageDatas[1] == "1")
                {
                    var player = m_client.PlayerData.ComponentPlayer;
                    player.ComponentBody.Position = new Vector3(0, -10, 0);
                    CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.BodyUpdate));
                }
                else if (m_messageDatas[1] == "2")
                {
                    var player = m_client.PlayerData.ComponentPlayer;
                    Log.Information("Guid : " + player.PlayerGuid.ToString());
                    player.ComponentBody.Position = new Vector3(0, -10, 0);
                    Log.Information("Set Position");
                    CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.PositionSet));
                    Log.Information("Send pack");
                }
            }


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