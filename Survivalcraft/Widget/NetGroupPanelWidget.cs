using Engine;
using Engine.Graphics;
using Game.NetWork;
using Game.NetWork.Packages;
using System.Security.Cryptography;

namespace Game
{
    public class NetGroupPanelWidget : CanvasWidget
    {
        private BitmapButtonWidget Create, Join;
        private PlayerData PlayerData;
        private double LastSendTime;

        /// <summary>
        /// 是否创建队伍
        /// </summary>
        private bool _createTeam;

        /// <summary>
        /// 是否加入队伍
        /// </summary>
        private bool _joinTeam;

        /// <summary>
        /// 加入队伍的间隔
        /// </summary>
        private const int AddFriendPeriod = 30;

        public NetGroupPanelWidget(PlayerData playerData)
        {
            PlayerData = playerData;
            Subtexture st2 = new Subtexture(ContentManager.Get<Texture2D>("Textures/Gui/Server_Group_Btn"), Vector2.Zero,
                Vector2.One);
            Create = new BitmapButtonWidget()
                { Text = "创建队伍", ClickedSubtexture = st2, NormalSubtexture = st2, Margin = new Vector2(10, 0) };
            Join = new BitmapButtonWidget()
                { Text = "加入队伍", ClickedSubtexture = st2, NormalSubtexture = st2, Margin = new Vector2(10, 0) };
            Create.m_rectangleWidget.VerticalAlignment = WidgetAlignment.Center;
            Join.m_rectangleWidget.VerticalAlignment = WidgetAlignment.Center;
            InitPanel();
            Size = new Vector2(220, 120);
        }

        private void InitPanel()
        {
            var verticalPanel = new StackPanelWidget { Direction = LayoutDirection.Vertical };
            AddChildren(verticalPanel);
            verticalPanel.AddChildren(Create);
            verticalPanel.AddChildren(new RectangleWidget
            {
                Size = new Vector2(float.PositiveInfinity, 1),
                FillColor = Color.White
            });
            verticalPanel.AddChildren(Join);

            Create.SetImageSize(new Vector2(16));
            Join.SetImageSize(new Vector2(16));
            Create.SetFontScale(0.7f);
            Join.SetFontScale(0.7f);
        }

        /// <summary>
        /// 创建队伍
        /// </summary>
        public void CreateTeam()
        {
            _createTeam = true;
        }

        /// <summary>
        /// 加入队伍
        /// </summary>
        public void JoinTeam()
        {
            _joinTeam = true;
        }

        public override void Update()
        {
            if (Create.IsClicked || _createTeam)
            {
                DialogsManager.Promit(
                    title: "输入队伍名称",
                    defaultValue: string.Empty,
                    Ok: text =>
                    {
                        if (text == null) return;
                        if (string.IsNullOrEmpty(text))
                        {
                            DialogsManager.Alert("队伍名称不能为空", PlayerData.GameWidget.GuiWidget);
                        }
                        else
                        {
                            if (!string.IsNullOrEmpty(PlayerData.GroupKey))
                            {
                                DialogsManager.Alert("你已在队伍中", PlayerData.GameWidget.GuiWidget);
                            }
                            else
                            {
                                DialogsManager.Loading("创建中...");
                                if (CommonLib.WorkType == WorkType.Client)
                                {
                                    CommonLib.Net.QueuePackage(new GroupManagePackage(PlayerData.PlayerGUID, text, false));
                                }
                                else
                                {
                                    GroupManagePackage.CreateGroup(true, PlayerData.SubsystemPlayers, CommonLib.Net,
                                        PlayerData.PlayerGUID, text);
                                }
                            }
                        }
                    },
                    parentWidget: PlayerData.GameWidget.GuiWidget
                );
            }

            if (Join.IsClicked || _joinTeam)
            {
                var list = new ListSelectionDialog(
                    title: "选择队伍", PlayerData.SubsystemPlayers.ServerGroups.Keys,
                    itemSize: 48f,
                    itemToStringConverter: obj =>
                    {
                        if (PlayerData.SubsystemPlayers.ServerGroups.TryGetValue(obj.ToString() ?? string.Empty,
                                out var group))
                        {
                            return group.Name;
                        }

                        return "oops!不存在的队伍";
                    },
                    selectionHandler: obj =>
                    {
                        if (PlayerData.SubsystemPlayers.ServerGroups.TryGetValue(obj.ToString() ?? string.Empty,
                                out var group))
                        {
                            DialogsManager.Confirm(
                                msg: $"请求加入{group.Name}的队伍?",
                                clickEvent: button =>
                                {
                                    if (button == MessageDialogButton.Button1)
                                    {
                                        int time = (int)(Time.RealTime - LastSendTime);
                                        if (Time.RealTime >= AddFriendPeriod && time <= AddFriendPeriod)
                                        {
                                            DialogsManager.Alert(
                                                msg: $"你已经发送过请求了，{AddFriendPeriod - time}s后可再次发送",
                                                parentWidget: PlayerData.GameWidget.GuiWidget
                                            );
                                        }
                                        else
                                        {
                                            LastSendTime = Time.RealTime;
                                            var g = new System.Guid(obj.ToString() ?? string.Empty);
                                            CommonLib.Net.QueuePackage(new GroupManagePackage(g, PlayerData.PlayerGUID, g,
                                                false));
                                            DialogsManager.Alert($"加入请求已发送", PlayerData.GameWidget.GuiWidget);
                                        }
                                    }
                                },
                                parentWidget: PlayerData.GameWidget.GuiWidget
                            );
                        }
                    });
                DialogsManager.ShowDialog(PlayerData.GameWidget.GuiWidget, list);
            }

            _createTeam = false;
            _joinTeam = false;
        }
    }
}
