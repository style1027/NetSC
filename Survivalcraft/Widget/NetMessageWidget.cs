using System.Collections.Generic;
using Engine;
using Game.NetWork;

namespace Game
{
    public class NetMessageWidget : CanvasWidget
    {
        public const int MaxMassageCount = 200;

        public BevelledRectangleWidget rectangleWidget = new BevelledRectangleWidget() { CenterColor=new Color(0,0,0,75),BevelColor=Color.White,BevelSize=1f};
        public ListPanelWidget msglist = new ListPanelWidget() { Direction=LayoutDirection.Vertical};
        public StackPanelWidget panelWidget = new StackPanelWidget() { Direction=LayoutDirection.Horizontal};
        public CanvasWidget canvasWidget = new CanvasWidget();
        public BevelledButtonWidget buttonWidget = new BevelledButtonWidget() { Size=new Vector2(60,30),FontScale=0.5f,Text="发送",BevelSize=1f,BevelColor=Color.White};
        public bool NeedShow = false;
        public PlayerData PlayerData { get; private set; }

        private SubsystemGameWidgets m_subsystemGameWidgets;

        public NetMessageWidget(PlayerData playerData) {
            PlayerData = playerData;
            Size = new Vector2(330,30);
            canvasWidget.Size = Size;
            HorizontalAlignment = WidgetAlignment.Center;
            VerticalAlignment = WidgetAlignment.Near;
            Children.Add(rectangleWidget);
            Children.Add(panelWidget);
            panelWidget.Children.Add(canvasWidget);
            panelWidget.Children.Add(buttonWidget);
            canvasWidget.Children.Add(msglist);
            msglist.ScrollPosition = 0f;
            msglist.SelectedIndex = 0;
            msglist.ItemSize = 30;
            msglist.ItemWidgetFactory += (obj) => {
                var canvas = new CanvasWidget() { Size = new Vector2(290, 20) };
                canvas.Children.Add(new LabelWidget() { FontScale = 0.6f, Text = (string)obj, Size = new Vector2(290, 20)});
                return canvas;
            };
            m_subsystemGameWidgets = playerData.SubsystemGameWidgets;
            m_subsystemGameWidgets.OnMessageRecieved += AddNetMsg;
        }

        private void AddNetMsg(string msg)
        {
            NeedShow = true;
            if (msglist.Items.Count > MaxMassageCount)
                msglist.RemoveItemAt(0);
            msglist.AddItem($"{msg}");
            msglist.ScrollToPosition(msglist.Items.Count - 1);
            PlayerData.ComponentPlayer?.ComponentGui.DisplaySmallMessage(msg, Color.White, true, false);
        }

        public List<string> GetMsgList(int count = 40)
        {
            var list = new List<string>();
            foreach (string msg in msglist.Items) {
                list.Add(msg);
                if (list.Count > count) break;
            }
            return list;
        }

        public override void Update()
        {
            if (buttonWidget.IsClicked)
            {
                DialogsManager.ShowDialog(PlayerData.ComponentPlayer.GuiWidget, new TextBoxDialog("输入要发送的消息", "", 1024, (text) =>
                {
                    if (!string.IsNullOrEmpty(text))
                    {
                        m_subsystemGameWidgets.AddMessage(text, CommonLib.Net.Self.ID);
                    }
                }));
            }
        }
    }
}
