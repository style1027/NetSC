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
        public CanvasWidget canvas_msglist = new CanvasWidget();
        public PlayerData PlayerData { get; private set; }
        public SubsystemGameWidgets m_subsystemGameWidgets;

        public CanvasWidget canvas_inputerea = new CanvasWidget() { VerticalAlignment=WidgetAlignment.Far};
        public BevelledRectangleWidget Bevelled = new BevelledRectangleWidget() { CenterColor=new Color(0,0,0,124),BevelColor=Color.White,Margin=new Vector2(3,0),HorizontalAlignment=WidgetAlignment.Near,VerticalAlignment=WidgetAlignment.Center,BevelSize=1f};
        public TextBoxWidget BoxWidget = new TextBoxWidget() { FontScale = 0.5f ,Margin=new Vector2(5,0)};
        public LabelWidget Hint = new LabelWidget() { FontScale=0.5f,VerticalAlignment=WidgetAlignment.Center,Text="输入...",Color=new Color(125,125,125),Margin=new Vector2(5,0)};
        public BevelledButtonWidget Button = new BevelledButtonWidget() { CenterColor = Color.SkyBlue, BevelColor = Color.White, HorizontalAlignment = WidgetAlignment.Far,VerticalAlignment=WidgetAlignment.Center, FontScale = 0.5f, Text = "发送" };
        public BevelledButtonWidget ButtonMore = new BevelledButtonWidget() { CenterColor = Color.SkyBlue, BevelColor = Color.White, HorizontalAlignment = WidgetAlignment.Far, VerticalAlignment = WidgetAlignment.Center, FontScale = 0.5f, Text = "+" };

        public ListPanelWidget HLine = new ListPanelWidget() { Direction=LayoutDirection.Horizontal};
        public ListPanelWidget VLine = new ListPanelWidget() { Direction = LayoutDirection.Vertical };


        //更多内容选项
        public CanvasWidget MoreCanvas = new CanvasWidget() {IsVisible=false };


        public NetMessageWidget(PlayerData playerData) {
            PlayerData = playerData;
            Size = new Vector2(330,150);
            MoreCanvas.Size = new Vector2(330,150);
            canvas_msglist.Size = new Vector2(Size.X, 90);
            canvas_inputerea.Size = new Vector2(Size.X,48);
            Bevelled.Size = new Vector2(Size.X-120,36);
            BoxWidget.Size = Bevelled.Size;
            Button.Size = new Vector2(60, 48);
            ButtonMore.Size = new Vector2(48,48);
            ButtonMore.Margin = new Vector2(66,0f);
            HorizontalAlignment = WidgetAlignment.Center;
            VerticalAlignment = WidgetAlignment.Near;
            MoreCanvas.Children.Add(VLine);            
            Children.Add(rectangleWidget);
            Children.Add(canvas_inputerea);
            canvas_inputerea.Children.Add(Bevelled);
            canvas_inputerea.Children.Add(BoxWidget);
            canvas_inputerea.Children.Add(Hint);
            canvas_inputerea.Children.Add(Button);
            canvas_inputerea.Children.Add(ButtonMore);
            Children.Add(canvas_msglist);
            Children.Add(MoreCanvas);
            canvas_msglist.Children.Add(msglist);
            msglist.ScrollPosition = 0f;
            msglist.SelectedIndex = 0;
            msglist.ItemSize = 30;
            VLine.ItemWidgetFactory = (obj) => {
                int id = (int)obj;
                RectangleWidget rectangle = new RectangleWidget();
                rectangle.Size = new Vector2(24f);
                rectangle.TextureLinearFilter = false;
                rectangle.OutlineThickness = 1f;
                rectangle.Subtexture = new Subtexture(ContentManager.Get<Engine.Graphics.Texture2D>("Textures/emojis/"+id), Vector2.Zero,Vector2.One);
                return rectangle;
            };
            msglist.ItemWidgetFactory += (obj) => {
                string s = obj as string;
                return SimpleTextParse.Parse(s);
            };
            m_subsystemGameWidgets = playerData.SubsystemGameWidgets;
            m_subsystemGameWidgets.OnMessageRecieved += AddNetMsg;
            for (int i=10;i<=90;i++) {
                VLine.AddItem(i);
            }
        }

        private void AddNetMsg(string msg)
        {
            if (msglist.Items.Count > MaxMassageCount)msglist.RemoveItemAt(0);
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
            if (ButtonMore.IsClicked) {
                MoreCanvas.IsVisible = true;
            
            }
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
