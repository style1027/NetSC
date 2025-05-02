using Engine;
using Game.NetWork;
using Game.NetWork.Packages;

namespace Game
{
    /// <summary>
    /// 单个玩家条目组件
    /// </summary>
    public class PlayerItemWidget : CanvasWidget
    {
        /// <summary>
        /// + 纹理
        /// </summary>
        private static readonly Subtexture Plus = TextureAtlasManager.GetSubtexture("Textures/Atlas/Plus");

        /// <summary>
        /// 退出组队纹理
        /// </summary>
        private static readonly Subtexture ExitGroup = TextureAtlasManager.GetSubtexture("Textures/Gui/exit_group");

        /// <summary>
        /// 睡觉图标
        /// </summary>
        private static readonly Subtexture Sleep = TextureAtlasManager.GetSubtexture("Textures/Atlas/Sleep");

        /// <summary>
        /// 用户管理图标
        /// </summary>
        private static readonly Subtexture ManageUser = TextureAtlasManager.GetSubtexture("Textures/Gui/manageUser");

        /// <summary>
        ///  箭头图标
        /// </summary>
        private static readonly Subtexture Arrow = TextureAtlasManager.GetSubtexture("Textures/Gui/Arrow");

        /// <summary>
        /// 玩家
        /// </summary>
        public readonly PlayerData m_player;

        /// <summary>
        /// ??
        /// </summary>
        public readonly PlayerData m_main;

        /// <summary>
        ///
        /// </summary>
        private readonly LabelWidget _labelWidget = new LabelWidget() { FontScale = 0.7f };

        /// <summary>
        /// 加入队伍按钮
        /// </summary>
        private readonly BitmapButtonWidget _joinGroupBtn = new BitmapButtonWidget()
        {
            Size = new Vector2(16f),
            HorizontalAlignment = WidgetAlignment.Center,
            VerticalAlignment = WidgetAlignment.Center
        };

        /// <summary>
        /// 用户管理按钮
        /// </summary>
        private readonly BitmapButtonWidget _manageUserBtn = new BitmapButtonWidget()
        {
            Size = new Vector2(14f),
            Margin = new Vector2(5, 0),
            HorizontalAlignment = WidgetAlignment.Center,
            VerticalAlignment = WidgetAlignment.Center
        };

        /// <summary>
        /// 距离标签
        /// </summary>
        private readonly LabelWidget _distanceText = new LabelWidget() { FontScale = 0.7f };

        /// <summary>
        /// 玩家方位图像
        /// </summary>
        private readonly ImageWidget _playerDirectionImage = new ImageWidget()
        {
            HorizontalAlignment = WidgetAlignment.Center,
            VerticalAlignment = WidgetAlignment.Center,
            Margin = new Vector2(5, 0)
        };

        /// <summary>
        /// 睡觉图片
        /// </summary>
        private readonly ImageWidget _sleepImage = new ImageWidget()
        {
            HorizontalAlignment = WidgetAlignment.Center,
            VerticalAlignment = WidgetAlignment.Center,
            Margin = new Vector2(5, 0)
        };

        /// <summary>
        /// 白色矩形
        /// </summary>
        private readonly RectangleWidget _rectangleWhite = new RectangleWidget()
        { FillColor = Color.White, OutlineThickness = 0f, VerticalAlignment = WidgetAlignment.Far };

        /// <summary>
        /// 红色矩形
        /// </summary>
        private readonly RectangleWidget _rectangleRed = new RectangleWidget()
        { FillColor = Color.Red, OutlineThickness = 0f, VerticalAlignment = WidgetAlignment.Far };

        /// <summary>
        /// 组件容器
        /// </summary>
        private readonly StackPanelWidget _container = new StackPanelWidget()
        {
            Direction = LayoutDirection.Horizontal,
            HorizontalAlignment = WidgetAlignment.Far,
            VerticalAlignment = WidgetAlignment.Stretch
        };

        /// <summary>
        /// ??
        /// </summary>
        private double _lastSendTime;

        /// <summary>
        /// 加入队伍的间隔
        /// </summary>
        private const int AddFriendPeriod = 15;

        /// <summary>
        /// 联机玩家列表组件
        /// </summary>
        private readonly NetPlayerListWidget _listWidget;

        /// <summary>
        /// 展示类型
        /// </summary>
        private readonly NetPanelWidget.ShowType _showType;

        /// <summary>
        /// 玩家子系统
        /// </summary>
        private readonly SubsystemPlayers _subsystemPlayers;

        /// <summary>
        /// 是否离开队伍
        /// </summary>
        private bool _leaveTeam;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="playerData"></param>
        /// <param name="main"></param>
        /// <param name="listWidget">列表组件，父容器对象</param>
        /// <param name="showType">展示类型</param>
        public PlayerItemWidget(PlayerData playerData, PlayerData main, NetPlayerListWidget listWidget,
            NetPanelWidget.ShowType showType)
        {
            Size = new Vector2(220, 30);

            _listWidget = listWidget;

            _rectangleWhite.Size = new Vector2(220, 1);
            _rectangleRed.Size = new Vector2(220, 1);

            m_main = main;
            m_player = playerData;
            _playerDirectionImage.SubTexture = Arrow;
            _playerDirectionImage.Size = new Vector2(12f, 14f);
            _playerDirectionImage.ColorTransForm = Color.LightGreen;

            _sleepImage.Size = new Vector2(14f);
            _sleepImage.SubTexture = Sleep;

            _joinGroupBtn.NormalSubtexture = Plus;
            _joinGroupBtn.ClickedSubtexture = _joinGroupBtn.NormalSubtexture;

            _manageUserBtn.NormalSubtexture = ManageUser;
            _manageUserBtn.ClickedSubtexture = ManageUser;

            _distanceText.Color = Color.Yellow;
            _subsystemPlayers = m_main.Project.FindSubsystem<SubsystemPlayers>();


            _showType = showType;
            switch (showType)
            {
                case NetPanelWidget.ShowType.OnlinePlayers:
                    _container.Children.Add(_sleepImage);
                    if (m_main.ServerManager)
                    {
                        _container.Children.Add(_manageUserBtn);
                    }

                    _rectangleRed.IsVisible = false;
                    _joinGroupBtn.NormalSubtexture = Plus;
                    _labelWidget.Color = Color.White;
                    _distanceText.IsVisible = false;
                    _playerDirectionImage.IsVisible = false;
                    if (m_player.GroupKey == string.Empty)
                    {
                        _container.Children.Add(_joinGroupBtn);
                    }

                    break;
                case NetPanelWidget.ShowType.Team:
                    _container.Children.Add(_distanceText);
                    _container.Children.Add(_playerDirectionImage);
                    _container.Children.Add(_sleepImage);
                    _rectangleRed.IsVisible = true;
                    _rectangleRed.IsVisible = true;
                    if (m_player == m_main)
                    {
                        //退出队伍或解散
                        _joinGroupBtn.NormalSubtexture = ExitGroup;
                        _joinGroupBtn.ClickedSubtexture = ExitGroup;
                        _container.Children.Add(_joinGroupBtn);
                    }

                    break;
                case NetPanelWidget.ShowType.BlackList:
                    _container.Children.Add(_distanceText);
                    _container.Children.Add(_manageUserBtn);
                    break;
            }

            Children.Add(_rectangleWhite);
            Children.Add(_rectangleRed);
            Children.Add(_labelWidget);
            Children.Add(_container);
        }

        public float GetAngle(Vector3 direction, Vector3 start, Vector3 desc)
        {
            var e = new Vector2(desc.X, desc.Z);
            var s = new Vector2(start.X, start.Z);
            return (float)Vector2.Angle(new Vector2(direction.X, direction.Z), e - s);
        }

        Dialog dialog = null;
        string[] opt_list = new string[] { "移动视角到该玩家(再次点击恢复)", "拉黑" };

        /// <summary>
        /// 离开队伍
        /// </summary>
        public void LeaveTeam()
        {
            _leaveTeam = true;
        }

        public override void Update()
        {
            _labelWidget.Text = m_player.Name;
            if (_manageUserBtn.IsClicked)
            {
                switch (_showType)
                {
                    case NetPanelWidget.ShowType.OnlinePlayers:
                        var listSelection = new ListSelectionDialog(
                            title: "操作",
                            items: new[] { 0, 1 },
                            itemSize: 48f,
                            itemWidgetFactory: obj => new LabelWidget { Text = opt_list[(int)obj] },
                            selectionHandler: obj =>
                            {
                                var p = (int)obj;
                                var text = opt_list[p];
                                switch (p)
                                {
                                    case 0:
                                        if (m_main.GameWidget.ActiveCamera is DebugCamera)
                                        {
                                            m_main.GameWidget.ActiveCamera = m_main.GameWidget.FindCamera<FppCamera>();
                                        }
                                        else
                                        {
                                            var debugCamera = m_main.GameWidget.FindCamera<DebugCamera>();
                                            m_main.GameWidget.ActiveCamera = debugCamera;
                                            debugCamera.m_position = m_player.ComponentPlayer.ComponentBody.Position;
                                        }

                                        break;
                                    case 1:
                                        DialogsManager.Confirm(
                                            msg: $"是否将{m_player.Name}加入黑名单?",
                                            clickEvent: btn =>
                                            {
                                                DialogsManager.HideDialog(dialog);
                                                if (btn == MessageDialogButton.Button1)
                                                {
                                                    _subsystemPlayers.AddBlackList(m_player);
                                                    Log.Information($"{m_main.Name}将{m_player.Name}加入黑名单");
                                                }
                                            },
                                            parentWidget: m_main.GameWidget.GuiWidget
                                        );
                                        break;
                                }
                            });
                        DialogsManager.ShowDialog(m_main.GameWidget.GuiWidget, listSelection);
                        break;
                    case NetPanelWidget.ShowType.Team:
                        //退出或解散队伍
                        if (m_main.GroupKey == string.Empty)
                        {
                            DialogsManager.Alert("你不在队伍中!", m_main.GameWidget.GuiWidget);
                        }
                        else
                        {
                            if (_subsystemPlayers.ServerGroups.TryGetValue(m_main.GroupKey, out var g))
                            {
                                DialogsManager.Confirm(
                                    msg: $"是否将[{g.Name}]加入黑名单?",
                                    clickEvent: btn =>
                                    {
                                        DialogsManager.HideDialog(dialog);
                                        if (btn != MessageDialogButton.Button1)
                                        {
                                            return;
                                        }

                                        _subsystemPlayers.AddBlackList(m_player);
                                        Log.Information($"{m_main.Name}将{m_player.Name}加入黑名单");
                                    },
                                    parentWidget: m_main.GameWidget.GuiWidget
                                );
                            }
                        }

                        break;
                    case NetPanelWidget.ShowType.BlackList:
                        if (_subsystemPlayers.BlackPlayerGuidList.ContainsKey(m_player.PlayerGUID.ToString()))
                        {
                            DialogsManager.Confirm(
                                msg: $"是否将{m_player.Name}移出黑名单?",
                                clickEvent: btn =>
                                {
                                    DialogsManager.HideDialog(dialog);
                                    if (btn != MessageDialogButton.Button1)
                                    {
                                        return;
                                    }

                                    _subsystemPlayers.BlackPlayerGuidList.Remove(m_player.PlayerGUID.ToString());
                                    _listWidget.RefreshList();
                                    Log.Information($"{m_main.Name}将{m_player.Name}移出黑名单");
                                }
                            );
                        }

                        break;
                }
            }

            if (_leaveTeam)
            {
                //退出或解散队伍
                if (m_main.SubsystemPlayers.ServerGroups.TryGetValue(m_main.GroupKey, out var group))
                {
                    DialogsManager.Confirm(
                        msg: $"退出{group.Name}的队伍?",
                        clickEvent: btn =>
                        {
                            if (btn != MessageDialogButton.Button1)
                            {
                                return;
                            }

                            var time = (int)(Time.RealTime - _lastSendTime);
                            if (Time.RealTime >= AddFriendPeriod && time <= AddFriendPeriod)
                            {
                                DialogsManager.Alert(
                                    msg: $"你已经发送过请求了，{AddFriendPeriod - time}s后可再次发送",
                                    parentWidget: m_main.GameWidget.GuiWidget
                                );
                            }
                            else
                            {
                                DialogsManager.Loading("退出中...");
                                _lastSendTime = Time.RealTime;
                                if (CommonLib.WorkType == WorkType.Client)
                                {
                                    CommonLib.Net.QueuePackage(new GroupManagePackage(
                                        groupKey: new System.Guid(m_main.GroupKey),
                                        from: m_main.PlayerGUID,
                                        joinOrExit: false
                                    ));
                                }
                                else
                                {
                                    GroupManagePackage.ExitGroup(
                                        isServer: CommonLib.WorkType != WorkType.Client,
                                        subsystemPlayers: m_main.SubsystemPlayers,
                                        netNode: CommonLib.Net,
                                        fromPlayer: m_main.PlayerGUID,
                                        groupKey: new System.Guid(m_main.GroupKey)
                                    );
                                }
                            }
                        },
                        parentWidget: m_main.GameWidget.GuiWidget
                    );
                }

                _leaveTeam = false;
            }

            if (m_player.ComponentPlayer == null || m_main.ComponentPlayer == null)
            {
                if (_subsystemPlayers.BlackPlayerGuidList.ContainsKey(m_player.PlayerGUID.ToString()))
                {
                    _labelWidget.Color = Color.Purple;
                }
                else
                {
                    _labelWidget.Color = Color.DarkGray;
                }

                return;
            }

            if (_joinGroupBtn.IsClicked)
            {
                if (m_main.GroupKey == string.Empty && m_player.GroupKey == string.Empty)
                {
                    DialogsManager.Alert("请先创建队伍后再邀请加入", m_main.GameWidget.GuiWidget);
                }
                else
                {
                    var type = m_player.GroupKey == string.Empty ? (byte)0 : (byte)1;

                    var isInGroup = m_main.IsInGroup(m_player.PlayerGUID);
                    if (isInGroup)
                    {
                        type = 2;
                    }

                    switch (type)
                    {
                        case 0:
                            DialogsManager.Confirm(
                                msg: $"邀请{m_player.Name}加入队伍?",
                                clickEvent: btn =>
                                {
                                    if (btn != MessageDialogButton.Button1)
                                    {
                                        return;
                                    }

                                    var time = (int)(Time.RealTime - _lastSendTime);
                                    if (Time.RealTime >= AddFriendPeriod && time <= AddFriendPeriod)
                                    {
                                        DialogsManager.Alert(
                                            msg: $"你已经发送过请求了，{AddFriendPeriod - time}s后可再次发送",
                                            parentWidget: m_main.GameWidget.GuiWidget
                                        );
                                    }
                                    else
                                    {
                                        _lastSendTime = Time.RealTime;
                                        CommonLib.Net.QueuePackage(new GroupManagePackage(
                                            groupKey: new System.Guid(m_main.GroupKey),
                                            from: m_main.PlayerGUID,
                                            to: m_player.PlayerGUID
                                        ));
                                        DialogsManager.Alert($"邀请加入请求已发送", m_main.GameWidget.GuiWidget);
                                    }
                                },
                                parentWidget: m_main.GameWidget.GuiWidget
                            );
                            break;
                        case 1:
                            if (m_player.GroupKey == string.Empty)
                            {
                                DialogsManager.Alert("该玩家不在队伍中，不能申请加入", m_main.GameWidget.GuiWidget);
                            }
                            else
                            {
                                if (m_main.SubsystemPlayers.ServerGroups.TryGetValue(m_player.GroupKey, out var group))
                                {
                                    DialogsManager.Confirm(
                                        msg: $"请求加入{group.Name}的队伍?",
                                        clickEvent: btn =>
                                        {
                                            if (btn != MessageDialogButton.Button1)
                                            {
                                                return;
                                            }

                                            var time = (int)(Time.RealTime - _lastSendTime);
                                            if (Time.RealTime >= AddFriendPeriod && time <= AddFriendPeriod)
                                            {
                                                DialogsManager.Alert(
                                                    msg: $"你已经发送过请求了，{AddFriendPeriod - time}s后可再次发送",
                                                    parentWidget: m_main.GameWidget.GuiWidget
                                                );
                                            }
                                            else
                                            {
                                                _lastSendTime = Time.RealTime;
                                                CommonLib.Net.QueuePackage(new GroupManagePackage(
                                                    groupKey: new System.Guid(m_player.GroupKey),
                                                    from: m_main.PlayerGUID,
                                                    to: m_player.PlayerGUID
                                                ));
                                                DialogsManager.Alert($"加入请求已发送", m_main.GameWidget.GuiWidget);
                                            }
                                        },
                                        parentWidget: m_main.GameWidget.GuiWidget
                                    );
                                }
                            }

                            break;
                        case 2:
                            if (m_main.GroupKey == string.Empty)
                            {
                                DialogsManager.Alert("你不在队伍中", m_main.GameWidget.GuiWidget);
                            }
                            else
                            {
                                if (m_main.SubsystemPlayers.ServerGroups.TryGetValue(m_main.GroupKey, out var group))
                                {
                                    DialogsManager.Confirm(
                                        msg: $"退出{group.Name}的队伍?",
                                        clickEvent: btn =>
                                        {
                                            if (btn != MessageDialogButton.Button1)
                                            {
                                                return;
                                            }

                                            var time = (int)(Time.RealTime - _lastSendTime);
                                            if (Time.RealTime >= AddFriendPeriod && time <= AddFriendPeriod)
                                            {
                                                DialogsManager.Alert(
                                                    msg: $"你已经发送过请求了，{AddFriendPeriod - time}s后可再次发送",
                                                    parentWidget: m_main.GameWidget.GuiWidget
                                                );
                                            }
                                            else
                                            {
                                                DialogsManager.Loading("退出中...");
                                                _lastSendTime = Time.RealTime;
                                                if (CommonLib.WorkType == WorkType.Client)
                                                {
                                                    CommonLib.Net.QueuePackage(new GroupManagePackage(
                                                        groupKey: new System.Guid(m_main.GroupKey),
                                                        from: m_main.PlayerGUID,
                                                        joinOrExit: false)
                                                    );
                                                }
                                                else
                                                {
                                                    GroupManagePackage.ExitGroup(
                                                        isServer: CommonLib.WorkType != WorkType.Client,
                                                        subsystemPlayers: m_main.SubsystemPlayers,
                                                        netNode: CommonLib.Net, m_main.PlayerGUID,
                                                        groupKey: new System.Guid(m_main.GroupKey)
                                                    );
                                                }
                                            }
                                        });
                                }
                            }

                            break;
                    }
                }
            }

            _sleepImage.IsVisible = m_player.ComponentPlayer.ComponentSleep.IsSleeping;
            if (_sleepImage.IsVisible)
            {
                _sleepImage.Padding = new Vector2(2);
                _sleepImage.IsVisible = true;
                _sleepImage.Background = Color.White;
                _distanceText.IsVisible = false;
            }
            else
            {
                switch (_showType)
                {
                    case NetPanelWidget.ShowType.OnlinePlayers:
                        _labelWidget.Color = Color.White;
                        if (m_player.GroupKey != string.Empty && m_player.GroupKey == m_main.GroupKey)
                        {
                            _labelWidget.Color = Color.Green;
                        }

                        break;
                    case NetPanelWidget.ShowType.Team:
                        float dis = Vector2.Distance(m_main.ComponentPlayer.ComponentBody.Position.XZ,
                            m_player.ComponentPlayer.ComponentBody.Position.XZ);
                        float angle = GetAngle(m_main.ComponentPlayer.GameWidget.ActiveCamera.ViewDirection,
                            m_main.ComponentPlayer.ComponentBody.Position, m_player.ComponentPlayer.ComponentBody.Position);
                        if (m_player == m_main)
                        {
                            _labelWidget.Color = Color.Orange;
                            _playerDirectionImage.IsVisible = false;
                            _distanceText.IsVisible = false;
                        }
                        else
                        {
                            _labelWidget.Color = Color.Green;
                            _playerDirectionImage.IsVisible = true;
                            _playerDirectionImage.RotateAngle = angle;
                            _distanceText.IsVisible = true;
                            _distanceText.Text = $"{dis:0.0}m";
                        }

                        _rectangleRed.Size = new Vector2(220f * m_player.ComponentPlayer.ComponentHealth.Health, 1f);
                        break;
                    case NetPanelWidget.ShowType.BlackList:
                    {
                        _labelWidget.Color = Color.Purple;
                    }
                        break;
                }
            }
        }
    }
}
