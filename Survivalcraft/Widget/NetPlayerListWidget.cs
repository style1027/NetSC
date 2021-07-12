using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine.Graphics;
using Game.NetWork;
using Engine;
namespace Game
{
    public class NetPlayerListWidget:CanvasWidget
    {
        public class PlayerItemWidget : CanvasWidget {
            PlayerData Player;
            PlayerData Main;
            LabelWidget labelWidget = new LabelWidget() { FontScale = 0.7f };
            LabelWidget distance = new LabelWidget() { FontScale = 0.7f ,HorizontalAlignment=WidgetAlignment.Far };
            ImageWidget PlayerDirectionImage = new ImageWidget() { HorizontalAlignment = WidgetAlignment.Far,VerticalAlignment=WidgetAlignment.Center };
            RectangleWidget Rectangle = new RectangleWidget() { FillColor=Color.White,OutlineThickness=0f,VerticalAlignment=WidgetAlignment.Far};
            public PlayerItemWidget(PlayerData playerData,PlayerData main) {
                Size = new Vector2(220,30);
                Player = playerData;
                Main = main;
                Rectangle.Size = new Vector2(220,1);
                PlayerDirectionImage.Texture = ContentManager.Get<Texture2D>("Textures/Gui/Arrow");
                PlayerDirectionImage.Size = new Vector2(12f,16f);
                PlayerDirectionImage.ColorTransForm = Color.LightGreen;
                Children.Add(labelWidget);
                Children.Add(PlayerDirectionImage);
                Children.Add(distance);
                Children.Add(Rectangle);
                labelWidget.Text=Player.Name;
                distance.Color = Color.Yellow;
                distance.Margin = new Vector2(30f,0f);
                PlayerDirectionImage.Margin = new Vector2(5f, 0f);
            }

            public float GetAngle(Vector3 direction, Vector3 start, Vector3 desc) {
                Vector2 e = new Vector2(desc.X, desc.Z);
                Vector2 s = new Vector2(start.X, start.Z);
                return (float)Vector2.Angle(new Vector2(direction.X,direction.Z), e - s);
            }
            public override void Update()
            {
                if (Player.ComponentPlayer == null || Main.ComponentPlayer == null) return;
                float dis = Vector3.Distance(Main.ComponentPlayer.ComponentBody.Position,Player.ComponentPlayer.ComponentBody.Position);
                float angle = GetAngle(Main.ComponentPlayer.GameWidget.ActiveCamera.ViewDirection, Main.ComponentPlayer.ComponentBody.Position, Player.ComponentPlayer.ComponentBody.Position);
                distance.Text = $"{dis:0.0}m";
                PlayerDirectionImage.RotateAngle = angle;
            }
        }
        public ListPanelWidget players = new ListPanelWidget() { Direction=LayoutDirection.Vertical};
        public RectangleWidget Rectangle = new RectangleWidget() { FillColor=new Color(0,0,0,125),OutlineThickness=1f};
        public PlayerData MainPlayer;
        public NetPlayerListWidget(PlayerData Main) {
            MainPlayer = Main;
            Size = new Vector2(220, 120);
            //Children.Add(Rectangle);
            Children.Add(players);
            VerticalAlignment = WidgetAlignment.Near;
            HorizontalAlignment = WidgetAlignment.Near;
            players.ItemSize = 30f;
            players.ItemWidgetFactory = (obj) => {
                return new PlayerItemWidget(obj as PlayerData,MainPlayer);
            };
            foreach (PlayerData playerData in ProjectNet.subsystemPlayers.PlayersData)
            {
                if (playerData.IsMainPlayer)
                {
                    continue;
                }
                players.AddItem(playerData);
            }
            ProjectNet.subsystemPlayers.PlayerAdded += PlayerAdded;
            ProjectNet.subsystemPlayers.PlayerRemoved += PlayerRemoved;
        }
        public override void Dispose()
        {
            ProjectNet.subsystemPlayers.PlayerAdded -= PlayerAdded;
            ProjectNet.subsystemPlayers.PlayerRemoved -= PlayerRemoved;
        }
        public void PlayerAdded(PlayerData playerData)
        {
            players.AddItem(playerData);
        }
        public void PlayerRemoved(PlayerData playerData)
        {
            players.RemoveItem(playerData);

        }
    }
}
