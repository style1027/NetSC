using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using System.Linq;

namespace Game
{
    public class PlayerItemWidget : CanvasWidget
    {
        static Subtexture Plus = TextureAtlasManager.GetSubtexture("Textures/Atlas/Plus");
        static Subtexture Reticle = TextureAtlasManager.GetSubtexture("Textures/Gui/exit_group");
        static Subtexture Sleep = TextureAtlasManager.GetSubtexture("Textures/Atlas/Sleep");
        static Subtexture manageUser = TextureAtlasManager.GetSubtexture("Textures/Gui/manageUser");
        static Subtexture Arrow = TextureAtlasManager.GetSubtexture("Textures/Gui/Arrow");
        PlayerData Player;
        PlayerData Main;
        LabelWidget labelWidget = new LabelWidget() { FontScale = 0.7f };
        BitmapButtonWidget joinGroupBtn = new BitmapButtonWidget() { Size = new Vector2(16f), HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Center };
        BitmapButtonWidget manageUserBtn = new BitmapButtonWidget() { Size = new Vector2(14f), Margin = new Vector2(5, 0), HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Center };
        LabelWidget DistanceText = new LabelWidget() { FontScale = 0.7f };
        ImageWidget PlayerDirectionImage = new ImageWidget() { HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Center, Margin = new Vector2(5, 0) };
        ImageWidget SleepImage = new ImageWidget() { HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Center, Margin = new Vector2(5, 0) };
        RectangleWidget RectangleWhite = new RectangleWidget() { FillColor = Color.White, OutlineThickness = 0f, VerticalAlignment = WidgetAlignment.Far };
        RectangleWidget RectangleRed = new RectangleWidget() { FillColor = Color.Red, OutlineThickness = 0f, VerticalAlignment = WidgetAlignment.Far };
        StackPanelWidget Container = new StackPanelWidget() { Direction = LayoutDirection.Horizontal, HorizontalAlignment = WidgetAlignment.Far};
        double LastSendTime = 0f;
        int addFirendPeriod = 15;
        NetPlayerListWidget listWidget;
        byte m_showType;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="playerData"></param>
        /// <param name="main"></param>
        /// <param name="listWidget"></param>
        /// <param name="showType">0在线玩家列表 1队伍列表 2黑名单列表</param>
        public PlayerItemWidget(PlayerData playerData, PlayerData main, NetPlayerListWidget listWidget,byte showType)
        {
            this.listWidget = listWidget;
            Size = new Vector2(220, 30);
            Player = playerData;
            Main = main;
            RectangleWhite.Size = new Vector2(220, 1);
            RectangleRed.Size = new Vector2(220, 1);
            PlayerDirectionImage.SubTexture = Arrow;
            PlayerDirectionImage.Size = new Vector2(12f,14f);
            PlayerDirectionImage.ColorTransForm = Color.LightGreen;
            SleepImage.Size = new Vector2(14f);
            SleepImage.SubTexture = Sleep;
            joinGroupBtn.NormalSubtexture = Plus;
            joinGroupBtn.ClickedSubtexture = joinGroupBtn.NormalSubtexture;
            manageUserBtn.NormalSubtexture = manageUser;
            manageUserBtn.ClickedSubtexture = manageUser;
            DistanceText.Color = Color.Yellow;
            Children.Add(labelWidget);
            Children.Add(Container);
            switch (showType)
            {
                case 0:
                    Container.Children.Add(SleepImage);
                    Container.Children.Add(joinGroupBtn);
                    if (Main.ServerManager) Container.Children.Add(manageUserBtn);
                    RectangleRed.IsVisible = false;
                    joinGroupBtn.NormalSubtexture = Plus;
                    labelWidget.Color = Color.White;
                    DistanceText.IsVisible = false;
                    PlayerDirectionImage.IsVisible = false;
                    break;
                case 1:
                    Container.Children.Add(DistanceText);
                    Container.Children.Add(PlayerDirectionImage);
                    Container.Children.Add(SleepImage);
                    RectangleRed.IsVisible = true;
                    labelWidget.Color = Color.Green;
                    RectangleRed.IsVisible = true;
                    if (Player == Main || Main.PlayerGUID.ToString() == Player.GroupKey)
                    {
                        if (Player == Main)
                        {
                            labelWidget.Color = Color.Orange;
                            PlayerDirectionImage.IsVisible = false;
                        }
                        //退出队伍或解散
                        joinGroupBtn.NormalSubtexture = Reticle;
                    }
                    else joinGroupBtn.IsVisible = false;
                    break;
                case 2:
                    Container.Children.Add(DistanceText);
                    Container.Children.Add(manageUserBtn);
                    break;
            }
            Children.Add(RectangleWhite);
            Children.Add(RectangleRed);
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
            labelWidget.Text = Player.Name;
            if (manageUserBtn.IsClicked)
            {
                var subsystemPlayer = Main.Project.FindSubsystem<SubsystemPlayers>();
                switch (m_showType)
                {
                    case 0:
                        DialogsManager.Confirm(string.Format("是否将{0}加入黑名单?", Player.Name), (btn) =>
                        {
                            DialogsManager.HideDialog(dialog);
                            if (btn == MessageDialogButton.Button1)
                            {
                                subsystemPlayer.AddBlackList(Player);
                                Log.Information($"{Main.Name}将{Player.Name}加入黑名单");
                            }
                        });
                        break;
                    case 1:
                        //退出或解散队伍
                        break;
                    case 2:
                        if (subsystemPlayer.BlackPlayerGuidList.Contains(Player.PlayerGUID.ToString()))
                        {
                            DialogsManager.Confirm(string.Format("是否将{0}移出黑名单?", Player.Name), (btn) =>
                            {
                                DialogsManager.HideDialog(dialog);
                                if (btn == MessageDialogButton.Button1)
                                {
                                    subsystemPlayer.BlackPlayerGuidList.Remove(Player.PlayerGUID.ToString());
                                    listWidget.SortPlayerList();
                                    Log.Information($"{Main.Name}将{Player.Name}移出黑名单");
                                }
                            });

                        }
                        break;
                }
            }

            if (Player.ComponentPlayer == null || Main.ComponentPlayer == null)
            {
                labelWidget.Color = Color.DarkGray;
                return;
            }

            if (joinGroupBtn.IsClicked)
            {
                if (Main.GroupKey == string.Empty && Player.GroupKey == string.Empty)
                {
                    DialogsManager.Alert("请先创建队伍后再邀请加入");
                }
                else {
                    byte type = Player.GroupKey == string.Empty ? (byte)0 : (byte)1;
                    bool IsInGroup = Main.IsInGroup(Player.PlayerGUID);
                    if (IsInGroup) type = 2;
                    switch (type)
                    {
                        case 0:
                            DialogsManager.Confirm(string.Format("邀请{0}加入队伍?", Player.Name), btn => {
                                if (btn == MessageDialogButton.Button1)
                                {
                                    int time = (int)(Time.RealTime - LastSendTime);
                                    if (Time.RealTime >= addFirendPeriod && time <= addFirendPeriod)
                                    {
                                        DialogsManager.Alert(string.Format("你已经发送过请求了，{0}s后可再次发送", (addFirendPeriod - time)));
                                    }
                                    else
                                    {
                                        LastSendTime = Time.RealTime;
                                        CommonLib.Net.QueuePackage(new GroupManagePackage());
                                        CommonLib.Net.SendPackage(PackageFlag.AddFriendReuqest, w => { w.Put(IsInGroup); w.Put(Main.ClientId.Value); w.Put(Player.ClientId.Value); LastSendTime = Time.RealTime; });
                                        DialogsManager.Alert($"邀请加入请求已发送");
                                    }
                                }
                            });
                            break;
                        case 1:
                            DialogsManager.Confirm(string.Format("请求加入{0}的队伍?", Player.Name), btn => {
                                if (btn == MessageDialogButton.Button1)
                                {
                                    int time = (int)(Time.RealTime - LastSendTime);
                                    if (Time.RealTime >= addFirendPeriod && time <= addFirendPeriod)
                                    {
                                        DialogsManager.Alert(string.Format("你已经发送过请求了，{0}s后可再次发送", (addFirendPeriod - time)));
                                    }
                                    else
                                    {
                                        LastSendTime = Time.RealTime;
                                        CommonLib.Net.QueuePackage(new GroupManagePackage());
                                        CommonLib.Net.SendPackage(PackageFlag.AddFriendReuqest, w => { w.Put(IsInGroup); w.Put(Main.ClientId.Value); w.Put(Player.ClientId.Value); LastSendTime = Time.RealTime; });
                                        DialogsManager.Alert($"加入请求已发送");
                                    }
                                }
                            });
                            break;
                        case 2:
                            DialogsManager.Confirm(string.Format("退出{0}的队伍?", Player.Name), btn => {
                                if (btn == MessageDialogButton.Button1)
                                {
                                    int time = (int)(Time.RealTime - LastSendTime);
                                    if (Time.RealTime >= addFirendPeriod && time <= addFirendPeriod)
                                    {
                                        DialogsManager.Alert(string.Format("你已经发送过请求了，{0}s后可再次发送", (addFirendPeriod - time)));
                                    }
                                    else
                                    {
                                        LastSendTime = Time.RealTime;
                                        CommonLib.Net.QueuePackage(new GroupManagePackage());
                                        CommonLib.Net.SendPackage(PackageFlag.AddFriendReuqest, w => { w.Put(IsInGroup); w.Put(Main.ClientId.Value); w.Put(Player.ClientId.Value); LastSendTime = Time.RealTime; });
                                        DialogsManager.Alert($"退出请求已发送");
                                    }
                                }
                            });
                            break;
                    }
                }
            }
            SleepImage.IsVisible = Player.ComponentPlayer.ComponentSleep.IsSleeping;
            if (SleepImage.IsVisible)
            {
                joinGroupBtn.IsVisible = false;
                SleepImage.Padding = new Vector2(2);
                SleepImage.IsVisible = true;
                SleepImage.Background = Color.White;
                DistanceText.IsVisible = false;
            }
            else
            {
                switch (m_showType)
                {
                    case 1:
                        float dis = Vector2.Distance(Main.ComponentPlayer.ComponentBody.Position.XZ, Player.ComponentPlayer.ComponentBody.Position.XZ);
                        float angle = GetAngle(Main.ComponentPlayer.GameWidget.ActiveCamera.ViewDirection, Main.ComponentPlayer.ComponentBody.Position, Player.ComponentPlayer.ComponentBody.Position);
                        PlayerDirectionImage.RotateAngle = angle;
                        DistanceText.Text = $"{dis:0.0}m";
                        RectangleRed.Size = new Vector2(220f * Player.ComponentPlayer.ComponentHealth.Health, 1f);
                        break;
                }
            }
        }
    }
}
