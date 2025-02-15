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
        private int addFirendPeriod = 30;
        public NetGroupPanelWidget(PlayerData playerData)
        {
            PlayerData = playerData;
            Subtexture st2 = new Subtexture(ContentManager.Get<Texture2D>("Textures/Gui/Server_Group_Btn"), Vector2.Zero, Vector2.One);
            Create = new BitmapButtonWidget() { Text = "创建队伍", ClickedSubtexture = st2, NormalSubtexture = st2, Margin = new Vector2(10, 0) };
            Join = new BitmapButtonWidget() { Text = "加入队伍", ClickedSubtexture = st2, NormalSubtexture = st2, Margin = new Vector2(10, 0) };
            Create.m_rectangleWidget.VerticalAlignment = WidgetAlignment.Center;
            Join.m_rectangleWidget.VerticalAlignment = WidgetAlignment.Center;
            InitPanel();
            Size = new Vector2(220, 120);
        }
        private void InitPanel()
        {
            StackPanelWidget vertical_panel = new StackPanelWidget() { Direction = LayoutDirection.Vertical };
            AddChildren(vertical_panel);
            vertical_panel.AddChildren(Create);
            vertical_panel.AddChildren(new RectangleWidget() { Size = new Vector2(float.PositiveInfinity, 1), FillColor = Color.White });
            vertical_panel.AddChildren(Join);
            Create.SetImageSize(new Vector2(16));
            Join.SetImageSize(new Vector2(16));
            Create.SetFontScale(0.7f);
            Join.SetFontScale(0.7f);
        }
        public override void Update()
        {
            if (Create.IsClicked)
            {
                DialogsManager.Promit("输入队伍名称", string.Empty, text => {
                    if (text == null) return;
                    if (string.IsNullOrEmpty(text))
                    {
                        DialogsManager.Alert("队伍名称不能为空");
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(PlayerData.GroupKey))
                        {
                            DialogsManager.Alert("你已在队伍中");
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
                                GroupManagePackage.CreateGroup(true, PlayerData.SubsystemPlayers, CommonLib.Net, PlayerData.PlayerGUID, text);
                            }
                        }
                    }
                });
            }
            if (Join.IsClicked)
            {
                var list = new ListSelectionDialog("选择队伍", PlayerData.SubsystemPlayers.ServerGroups.Keys, 48f, obj => {
                    if (PlayerData.SubsystemPlayers.ServerGroups.TryGetValue(obj.ToString(), out var group))
                    {
                        return group.Name;
                    }
                    return "oops!不存在的队伍";
                }, obj => {
                    if (PlayerData.SubsystemPlayers.ServerGroups.TryGetValue(obj.ToString(), out var group))
                    {
                        DialogsManager.Confirm(string.Format("请求加入{0}的队伍?", group.Name), btn => {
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
                                    var g = new System.Guid(obj.ToString());
                                    CommonLib.Net.QueuePackage(new GroupManagePackage(g, PlayerData.PlayerGUID, g, false));
                                    DialogsManager.Alert($"加入请求已发送");
                                }
                            }
                        });
                    }
                });
                DialogsManager.ShowDialog(null, list);
            }
        }
    }
}
