using System.Collections.Generic;
using Engine;
using Game.NetWork;

namespace Game
{
    public class NetMessageWidget : CanvasWidget
    {
        public const int MaxMassageCount = 200;
        public BevelledRectangleWidget rectangleWidget = new BevelledRectangleWidget() { CenterColor=new Color(0,0,0,75),BevelColor=Color.White,BevelSize=1f};
        public ResizableListWidget msgList = new ResizableListWidget { Direction = LayoutDirection.Vertical };
        public CanvasWidget canvas_msglist = new CanvasWidget { HorizontalAlignment = WidgetAlignment.Center };
        public PlayerData PlayerData { get; private set; }
        public SubsystemGameWidgets m_subsystemGameWidgets;

        public CanvasWidget canvas_inputerea = new CanvasWidget() { VerticalAlignment=WidgetAlignment.Far};
        public BevelledRectangleWidget Bevelled = new BevelledRectangleWidget() { CenterColor=new Color(0,0,0,124),BevelColor=Color.White,VerticalAlignment=WidgetAlignment.Center,BevelSize=2f};
        public TextBoxWidget BoxWidget = new TextBoxWidget() { FontScale = 1f ,Margin=new Vector2(5,0)};
        public LabelWidget Hint = new LabelWidget() { FontScale= 1f,VerticalAlignment=WidgetAlignment.Center,Text="输入...",Color=new Color(125,125,125),Margin=new Vector2(5,0)};
        public BevelledButtonWidget Button = new BevelledButtonWidget() { CenterColor = Color.SkyBlue, BevelColor = Color.White, HorizontalAlignment = WidgetAlignment.Far, VerticalAlignment=WidgetAlignment.Center, Text = "发送" };

        public NetMessageWidget(PlayerData playerData)
        {
            PlayerData = playerData;
            Size = new Vector2(660, 240);
            canvas_msglist.Size = new Vector2(Size.X, 180);
            canvas_msglist.Margin = new Vector2(5, 0);
            canvas_inputerea.Size = new Vector2(Size.X - 130, 48);
            canvas_inputerea.VerticalAlignment = WidgetAlignment.Center;
            BoxWidget.Size = canvas_inputerea.Size;
            Button.Size = new Vector2(120, 60);
            HorizontalAlignment = WidgetAlignment.Center;
            VerticalAlignment = WidgetAlignment.Near;
            Children.Add(rectangleWidget);
            canvas_inputerea.Children.Add(Bevelled);
            canvas_inputerea.Children.Add(BoxWidget);
            canvas_inputerea.Children.Add(Hint);
            var lower = new StackPanelWidget { Direction = LayoutDirection.Horizontal, HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Far };
            lower.Children.Add(canvas_inputerea);
            lower.Children.Add(Button);
            Children.Add(lower);
            Children.Add(canvas_msglist);
            canvas_msglist.Children.Add(msgList);
            msgList.ScrollPosition = 0f;
            msgList.SelectedIndex = 0;
            //msgList.ItemSize = 30;
            msgList.ItemWidgetFactory = obj => ProduceMessageWidget(obj as string);
            m_subsystemGameWidgets = playerData.SubsystemGameWidgets;
            m_subsystemGameWidgets.OnMessageRecieved += AddNetMsg;
        }

        private void AddNetMsg(string msg)
        {
            if (msgList.Items.Count > MaxMassageCount) msgList.RemoveItemAt(0);
            msgList.AddItem(msg);
            msgList.ScrollToPosition(msgList.Items.Count - 1);
            PlayerData.ComponentPlayer?.ComponentGui.DisplaySmallMessage(msg, Color.White, true, false);
        }

        private Widget ProduceMessageWidget(string msg)
        {
            LabelWidget labelWidget = new LabelWidget()
            {
                FontScale = 1f,
                Text = msg,
                Size = new Vector2(float.PositiveInfinity, -1f),
                WordWrap = true,
                Color = msg.StartsWith("[Server]") ? Color.Red : Color.White
            };
            var canvas = new CanvasWidget() { Size = new Vector2(Size.X, -1f) };
            canvas.Children.Add(labelWidget);
            return canvas;
        }

        public override void Update()
        {
            if (Button.IsClicked)
            {
                if (!string.IsNullOrEmpty(BoxWidget.Text))
                {
                    m_subsystemGameWidgets.AddMessage(BoxWidget.Text, CommonLib.Net.Self.ID);
                    BoxWidget.Text = string.Empty;
                }
            }
            Hint.IsVisible = BoxWidget.Text == string.Empty;
        }
    }
}
