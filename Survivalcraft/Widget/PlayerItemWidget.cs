using Engine;
using Game.NetWork;
using Game.NetWork.Packages;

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
        StackPanelWidget Container = new StackPanelWidget() { Direction = LayoutDirection.Horizontal, HorizontalAlignment = WidgetAlignment.Far, VerticalAlignment = WidgetAlignment.Stretch };
        double LastSendTime = 0f;
        int addFirendPeriod = 15;
        NetPlayerListWidget listWidget;
        byte m_showType;
        public SubsystemPlayers subsystemPlayers;


        /// <summary>
        /// 
        /// </summary>
        /// <param name="playerData"></param>
        /// <param name="main"></param>
        /// <param name="listWidget"></param>
        /// <param name="showType">0在线玩家列表 1队伍列表 2黑名单列表</param>
        public PlayerItemWidget(PlayerData playerData, PlayerData main, NetPlayerListWidget listWidget, byte showType)
        {
            this.listWidget = listWidget;
            Size = new Vector2(220, 30);
            Player = playerData;
            Main = main;
            RectangleWhite.Size = new Vector2(220, 1);
            RectangleRed.Size = new Vector2(220, 1);
            PlayerDirectionImage.SubTexture = Arrow;
            PlayerDirectionImage.Size = new Vector2(12f, 14f);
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
            m_showType = showType;
            subsystemPlayers = Main.Project.FindSubsystem<SubsystemPlayers>();
            switch (showType)
            {
                case 0:
                    Container.Children.Add(SleepImage);
                    if (Main.ServerManager)
                    {
                        Container.Children.Add(manageUserBtn);
                    }
                    RectangleRed.IsVisible = false;
                    joinGroupBtn.NormalSubtexture = Plus;
                    labelWidget.Color = Color.White;
                    DistanceText.IsVisible = false;
                    PlayerDirectionImage.IsVisible = false;
                    if (Player.GroupKey == string.Empty)
                    {
                        Container.Children.Add(joinGroupBtn);
                    }
                    break;
                case 1:
                    Container.Children.Add(DistanceText);
                    Container.Children.Add(PlayerDirectionImage);
                    Container.Children.Add(SleepImage);
                    RectangleRed.IsVisible = true;
                    RectangleRed.IsVisible = true;
                    if (Player == Main)
                    {
                        //退出队伍或解散
                        joinGroupBtn.NormalSubtexture = Reticle;
                        joinGroupBtn.ClickedSubtexture = Reticle;
                        Container.Children.Add(joinGroupBtn);
                    }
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
        string[] opt_list = new string[] { "移动视角到该玩家(再次点击恢复)", "拉黑" };
        public override void Update()
        {
            labelWidget.Text = Player.Name;
            if (manageUserBtn.IsClicked)
            {
                switch (m_showType)
                {
                    case 0:
                        ListSelectionDialog listSelection = new ListSelectionDialog("操作",new int[] { 0,1}, 48f, (obj) => { return new LabelWidget() { Text = opt_list[(int)obj] }; }, (obj) => {
                            int p = (int)obj;
                            string text = opt_list[p];
                            switch (p) {
                                case 0:
                                    if (Main.GameWidget.ActiveCamera is DebugCamera)
                                    {
                                        Main.GameWidget.ActiveCamera = Main.GameWidget.FindCamera<FppCamera>();
                                    }
                                    else
                                    {
                                        DebugCamera debugCamera = Main.GameWidget.FindCamera<DebugCamera>();
                                        Main.GameWidget.ActiveCamera = debugCamera;
                                        debugCamera.m_position = Player.ComponentPlayer.ComponentBody.Position;
                                    }
                                    break;
                                case 1:
                                    DialogsManager.Confirm(string.Format("是否将{0}加入黑名单?", Player.Name), (btn) =>
                                    {
                                        DialogsManager.HideDialog(dialog);
                                        if (btn == MessageDialogButton.Button1)
                                        {
                                            subsystemPlayers.AddBlackList(Player);
                                            Log.Information($"{Main.Name}将{Player.Name}加入黑名单");
                                        }
                                    });
                                    break;
                            }
                        });
                        DialogsManager.ShowDialog(null, listSelection);
                        break;
                    case 1:
                        //退出或解散队伍
                        if (Main.GroupKey == string.Empty)
                        {
                            DialogsManager.Alert("你不在队伍中!");
                        }
                        else
                        {
                            if (subsystemPlayers.ServerGroups.TryGetValue(Main.GroupKey.ToString(), out var g))
                            {
                                DialogsManager.Confirm(string.Format("是否退出队伍[{0}]?", g.Name), (btn) =>
                                {
                                    DialogsManager.HideDialog(dialog);
                                    if (btn == MessageDialogButton.Button1)
                                    {
                                        subsystemPlayers.AddBlackList(Player);
                                        Log.Information($"{Main.Name}将{Player.Name}加入黑名单");
                                    }
                                });
                            }
                        }
                        break;
                    case 2:
                        if (subsystemPlayers.BlackPlayerGuidList.ContainsKey(Player.PlayerGUID.ToString()))
                        {
                            DialogsManager.Confirm(string.Format("是否将{0}移出黑名单?", Player.Name), (btn) =>
                            {
                                DialogsManager.HideDialog(dialog);
                                if (btn == MessageDialogButton.Button1)
                                {
                                    subsystemPlayers.BlackPlayerGuidList.Remove(Player.PlayerGUID.ToString());
                                    listWidget.RefreshList();
                                    Log.Information($"{Main.Name}将{Player.Name}移出黑名单");
                                }
                            });

                        }
                        break;
                }
            }

            if (Player.ComponentPlayer == null || Main.ComponentPlayer == null)
            {
                if (subsystemPlayers.BlackPlayerGuidList.ContainsKey(Player.PlayerGUID.ToString()))
                {
                    labelWidget.Color = Color.Purple;
                }
                else
                {
                    labelWidget.Color = Color.DarkGray;
                }
                return;
            }

            if (joinGroupBtn.IsClicked)
            {
                if (Main.GroupKey == string.Empty && Player.GroupKey == string.Empty)
                {
                    DialogsManager.Alert("请先创建队伍后再邀请加入");
                }
                else
                {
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
                                        CommonLib.Net.QueuePackage(new GroupManagePackage(new System.Guid(Main.GroupKey), Main.PlayerGUID, Player.PlayerGUID));
                                        DialogsManager.Alert($"邀请加入请求已发送");
                                    }
                                }
                            });
                            break;
                        case 1:
                            if (Player.GroupKey == string.Empty)
                            {
                                DialogsManager.Alert("该玩家不在队伍中，不能申请加入");
                            }
                            else
                            {
                                if (Main.SubsystemPlayers.ServerGroups.TryGetValue(Player.GroupKey, out var g))
                                {
                                    DialogsManager.Confirm(string.Format("请求加入{0}的队伍?", g.Name), btn => {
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
                                                CommonLib.Net.QueuePackage(new GroupManagePackage(new System.Guid(Player.GroupKey), Main.PlayerGUID, Player.PlayerGUID));
                                                DialogsManager.Alert($"加入请求已发送");
                                            }
                                        }
                                    });
                                }
                            }
                            break;
                        case 2:
                            if (Main.GroupKey == string.Empty)
                            {
                                DialogsManager.Alert("你不在队伍中");
                            }
                            else
                            {
                                if (Main.SubsystemPlayers.ServerGroups.TryGetValue(Main.GroupKey, out var g))
                                {
                                    DialogsManager.Confirm(string.Format("退出{0}的队伍?", g.Name), btn => {
                                        if (btn == MessageDialogButton.Button1)
                                        {
                                            int time = (int)(Time.RealTime - LastSendTime);
                                            if (Time.RealTime >= addFirendPeriod && time <= addFirendPeriod)
                                            {
                                                DialogsManager.Alert(string.Format("你已经发送过请求了，{0}s后可再次发送", (addFirendPeriod - time)));
                                            }
                                            else
                                            {
                                                DialogsManager.Loading("退出中...");
                                                LastSendTime = Time.RealTime;
                                                if (CommonLib.WorkType == WorkType.Client)
                                                {
                                                    CommonLib.Net.QueuePackage(new GroupManagePackage(new System.Guid(Main.GroupKey), Main.PlayerGUID, false));
                                                }
                                                else
                                                {
                                                    GroupManagePackage.ExitGroup(CommonLib.WorkType != WorkType.Client, Main.SubsystemPlayers, CommonLib.Net, Main.PlayerGUID, new System.Guid(Main.GroupKey));
                                                }
                                            }
                                        }
                                    });
                                }
                            }
                            break;
                    }
                }
            }
            SleepImage.IsVisible = Player.ComponentPlayer.ComponentSleep.IsSleeping;
            if (SleepImage.IsVisible)
            {
                SleepImage.Padding = new Vector2(2);
                SleepImage.IsVisible = true;
                SleepImage.Background = Color.White;
                DistanceText.IsVisible = false;
            }
            else
            {
                switch (m_showType)
                {
                    case 0:
                        labelWidget.Color = Color.White;
                        if (Player.GroupKey != string.Empty && Player.GroupKey == Main.GroupKey)
                        {
                            labelWidget.Color = Color.Green;
                        }
                        break;
                    case 1:
                        float dis = Vector2.Distance(Main.ComponentPlayer.ComponentBody.Position.XZ, Player.ComponentPlayer.ComponentBody.Position.XZ);
                        float angle = GetAngle(Main.ComponentPlayer.GameWidget.ActiveCamera.ViewDirection, Main.ComponentPlayer.ComponentBody.Position, Player.ComponentPlayer.ComponentBody.Position);
                        if (Player == Main)
                        {
                            labelWidget.Color = Color.Orange;
                            PlayerDirectionImage.IsVisible = false;
                            DistanceText.IsVisible = false;
                        }
                        else
                        {
                            labelWidget.Color = Color.Green;
                            PlayerDirectionImage.IsVisible = true;
                            PlayerDirectionImage.RotateAngle = angle;
							DistanceText.IsVisible = true;
                            DistanceText.Text = $"{dis:0.0}m";
                        }
                        RectangleRed.Size = new Vector2(220f * Player.ComponentPlayer.ComponentHealth.Health, 1f);
                        break;
                    case 2:
                        {
                            labelWidget.Color = Color.Purple;
                        }
                        break;
                }
            }
        }
    }
}
