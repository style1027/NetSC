using Engine;
using Game.NetWork;

namespace Game
{
    public class PlayerItemWidget : CanvasWidget
    {
        static Subtexture Plus = TextureAtlasManager.GetSubtexture("Textures/Atlas/Plus");
        static Subtexture Reticle = TextureAtlasManager.GetSubtexture("Textures/Atlas/Reticle");
        static Subtexture Sleep = TextureAtlasManager.GetSubtexture("Textures/Atlas/Sleep");
        static Subtexture manageUser = TextureAtlasManager.GetSubtexture("Textures/Gui/manageUser");
        PlayerData Player;
        PlayerData Main;
        Subtexture Arrow = TextureAtlasManager.GetSubtexture("Textures/Gui/Arrow");
        LabelWidget labelWidget = new LabelWidget() { FontScale = 0.7f };
        BitmapButtonWidget addFirendBtn = new BitmapButtonWidget() { Size = new Vector2(20f), HorizontalAlignment = WidgetAlignment.Far, VerticalAlignment = WidgetAlignment.Center };
        BitmapButtonWidget manageUserBtn = new BitmapButtonWidget() { Size = new Vector2(20f), HorizontalAlignment = WidgetAlignment.Far, VerticalAlignment = WidgetAlignment.Center };
        RectangleWidget addFirendBackground = new RectangleWidget() { FillColor = Color.White, Size = new Vector2(20f), HorizontalAlignment = WidgetAlignment.Far, VerticalAlignment = WidgetAlignment.Center };
        LabelWidget distance = new LabelWidget() { FontScale = 0.7f, VerticalAlignment = WidgetAlignment.Center, HorizontalAlignment = WidgetAlignment.Center };
        ImageWidget PlayerDirectionImage = new ImageWidget() { HorizontalAlignment = WidgetAlignment.Far, VerticalAlignment = WidgetAlignment.Center };
        RectangleWidget RectangleWhite = new RectangleWidget() { FillColor = Color.White, OutlineThickness = 0f, VerticalAlignment = WidgetAlignment.Far };
        RectangleWidget RectangleRed = new RectangleWidget() { FillColor = Color.Red, OutlineThickness = 0f, VerticalAlignment = WidgetAlignment.Far };
        double LastSendTime = 0f;
        int addFirendPeriod = 15;
        public PlayerItemWidget(PlayerData playerData, PlayerData main)
        {
            Size = new Vector2(220, 30);
            Player = playerData;
            Main = main;
            RectangleWhite.Size = new Vector2(220, 1);
            RectangleRed.Size = new Vector2(220, 1);
            PlayerDirectionImage.Texture = Arrow.Texture;
            PlayerDirectionImage.Size = new Vector2(12f, 16f);
            PlayerDirectionImage.ColorTransForm = Color.LightGreen;
            addFirendBtn.NormalSubtexture = Plus;
            addFirendBtn.ClickedSubtexture = addFirendBtn.NormalSubtexture;
            Children.Add(labelWidget);
            Children.Add(PlayerDirectionImage);
            Children.Add(distance);
            Children.Add(addFirendBackground);
            Children.Add(addFirendBtn);
            if (main.IsMainPlayer && CommonLib.WorkType == WorkType.Server)
            {
                addFirendBtn.Margin = new Vector2(22,0);
                manageUserBtn.NormalSubtexture = manageUser;
                manageUserBtn.ClickedSubtexture = manageUser;
                Children.Add(manageUserBtn);
            }
            Children.Add(RectangleWhite);
            Children.Add(RectangleRed);
            distance.Color = Color.Yellow;
            PlayerDirectionImage.Margin = new Vector2(24f, 0f);
            distance.Margin = new Vector2(35f, 0f);
        }

        public override void Draw(DrawContext dc)
        {
        }

        public float GetAngle(Vector3 direction, Vector3 start, Vector3 desc)
        {
            Vector2 e = new Vector2(desc.X, desc.Z);
            Vector2 s = new Vector2(start.X, start.Z);
            return (float)Vector2.Angle(new Vector2(direction.X, direction.Z), e - s);
        }
        Dialog dialog = null;
        public override void Update()
        {
            if (Player.ComponentPlayer == null || Main.ComponentPlayer == null) return;
            labelWidget.Text = Player.Name;
            if (addFirendBtn.IsClicked)
            {
                string opr = "邀请或加入";
                bool IsInGroup = Main.Friends.Contains(Player.PlayerGUID);
                if (IsInGroup)
                {
                    opr = "退出";
                }
                dialog = new MessageDialog("提示", string.Format("是否{0}{1}的队伍?", opr, Player.Name), LanguageControl.Yes, LanguageControl.No, (btn) => {
                    DialogsManager.HideDialog(dialog);
                    if (btn == MessageDialogButton.Button1)
                    {
                        int time = (int)(Time.RealTime - LastSendTime);
                        if (Time.RealTime >= addFirendPeriod && time <= addFirendPeriod)
                        {
                            Main.ComponentPlayer?.ComponentGui.DisplaySmallMessage(string.Format("你已经发送过请求了，{0}s后可再次发送", (addFirendPeriod - time)), Color.White, false, true);
                        }
                        else
                        {
                            LastSendTime = Time.RealTime;
                            CommonLib.Net.SendPackage(PackageFlag.AddFriendReuqest, w => { w.Put(IsInGroup); w.Put(Main.ClientId.Value); w.Put(Player.ClientId.Value); LastSendTime = Time.RealTime; });
                            Main.ComponentPlayer?.ComponentGui.DisplaySmallMessage($"{opr}请求已发送", Color.White, false, true);
                        }
                    }
                });
                DialogsManager.ShowDialog(null, dialog);
            }
            if (manageUserBtn.IsClicked)
            {
                dialog = new MessageDialog("提示", string.Format("是否将{0}拉入黑名单?",Player.Name), LanguageControl.Yes, LanguageControl.No, (btn) => {
                    DialogsManager.HideDialog(dialog);
                    if (btn == MessageDialogButton.Button1)
                    {
                        var sp = Main.Project.FindSubsystem<SubsystemPlayers>();
                        sp.BlackPlayerGuidList.Add(Player.PlayerGUID.ToString());
                        if (Player.Client != null) CommonLib.Net.RemoveClientImmediate(Player.Client, "服务器管理已将你拉入黑名单");
                    }
                });
                DialogsManager.ShowDialog(null,dialog);
            }
            if (Player.ComponentPlayer.ComponentSleep.IsSleeping)
            {
                addFirendBackground.IsVisible = true;
                addFirendBtn.NormalSubtexture = Sleep;
                addFirendBtn.Color = Color.SkyBlue;
                PlayerDirectionImage.IsVisible = false;
            }
            else
            {
                addFirendBackground.IsVisible = false;
                addFirendBtn.Color = Color.White;
                if (Main.Friends.Contains(Player.PlayerGUID))
                {
                    RectangleRed.IsVisible = true;
                    RectangleRed.Size = new Vector2(220f * Player.ComponentPlayer.ComponentHealth.Health, 1f);
                    addFirendBtn.NormalSubtexture = Reticle;
                    labelWidget.Color = Color.Green;
                    PlayerDirectionImage.IsVisible = true;
                    distance.IsVisible = true;
                    float dis = Vector2.Distance(Main.ComponentPlayer.ComponentBody.Position.XZ, Player.ComponentPlayer.ComponentBody.Position.XZ);
                    float angle = GetAngle(Main.ComponentPlayer.GameWidget.ActiveCamera.ViewDirection, Main.ComponentPlayer.ComponentBody.Position, Player.ComponentPlayer.ComponentBody.Position);
                    distance.Text = $"{dis:0.0}m";
                    PlayerDirectionImage.RotateAngle = angle;
                }
                else
                {
                    RectangleRed.IsVisible = false;
                    addFirendBtn.NormalSubtexture = Plus;
                    labelWidget.Color = Color.White;
                    distance.IsVisible = false;
                    PlayerDirectionImage.IsVisible = false;
                }
            }
        }
    }
}
