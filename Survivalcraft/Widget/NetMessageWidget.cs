using System.Collections.Generic;
using Engine;
using Game.NetWork;

namespace Game
{
    public class NetMessageWidget : CanvasWidget,IDragTargetWidget
    {
        public const int MaxMassageCount = 200;
        public BevelledRectangleWidget rectangleWidget = new BevelledRectangleWidget() { CenterColor=new Color(0,0,0,75),BevelColor=Color.White,BevelSize=1f};
        public ResizableListWidget msglist = new ResizableListWidget() { Direction = LayoutDirection.Vertical };
        public CanvasWidget canvas_msglist = new CanvasWidget { HorizontalAlignment = WidgetAlignment.Center };
        public PlayerData PlayerData { get; private set; }
        public SubsystemGameWidgets m_subsystemGameWidgets;

        public CanvasWidget canvas_inputerea = new CanvasWidget() { VerticalAlignment=WidgetAlignment.Far};
        public BevelledButtonWidget ButtonMore = new BevelledButtonWidget() { CenterColor = Color.SkyBlue, BevelColor = Color.White, HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment = WidgetAlignment.Far, Text = "+" };
        public BevelledRectangleWidget Bevelled = new BevelledRectangleWidget() { CenterColor=new Color(0,0,0,124),BevelColor=Color.White,VerticalAlignment=WidgetAlignment.Center,BevelSize=2f};
        public TextBoxWidget EditText = new TextBoxWidget() { FontScale = 1f ,Margin=new Vector2(5,0)};
        public LabelWidget Hint = new LabelWidget() { FontScale= 1f,VerticalAlignment=WidgetAlignment.Center,Text="输入...",Color=new Color(125,125,125),Margin=new Vector2(5,0)};
        public BevelledButtonWidget Button = new BevelledButtonWidget() { CenterColor = Color.SkyBlue, BevelColor = Color.White, HorizontalAlignment = WidgetAlignment.Center, VerticalAlignment=WidgetAlignment.Far, Text = "发送" };

        public ListPanelWidget VLine = new ListPanelWidget() { Direction = LayoutDirection.Vertical };

        //更多内容选项
        public CanvasWidget MoreCanvas = new CanvasWidget() { IsVisible = false };

        public NetMessageWidget(PlayerData playerData)
        {
            PlayerData = playerData;
            Size = new Vector2(660,240);
            canvas_msglist.Size = new Vector2(Size.X,180);
            MoreCanvas.Size = canvas_msglist.Size;
            canvas_msglist.Margin = new Vector2(5, 0);
            canvas_inputerea.Size = new Vector2(Size.X-130,48);
            Bevelled.Size = new Vector2(Size.X-130,48);
            EditText.Size = Bevelled.Size;
            Button.Size = new Vector2(94,60);
            Button.Margin = new Vector2(-6f);
            ButtonMore.Size = new Vector2(60,60);
            ButtonMore.Margin = new Vector2(-6f);
            //ButtonMore.Margin = new Vector2(66, 0f);
            HorizontalAlignment = WidgetAlignment.Center;
            VerticalAlignment = WidgetAlignment.Near;
            MoreCanvas.Children.Add(VLine);            
            Children.Add(rectangleWidget);

            canvas_inputerea.Children.Add(Bevelled);
            canvas_inputerea.Children.Add(EditText);
            canvas_inputerea.Children.Add(Hint);
            var stackP = new StackPanelWidget();
            stackP.Margin = Vector2.Zero;
            stackP.VerticalAlignment = WidgetAlignment.Far;
            stackP.Direction = LayoutDirection.Horizontal;
            stackP.Children.Add(canvas_inputerea);
            stackP.Children.Add(ButtonMore);
            stackP.Children.Add(Button);
            Children.Add(canvas_msglist);
            Children.Add(stackP);
            Children.Add(MoreCanvas);
            canvas_msglist.Children.Add(msglist);
            msglist.ScrollPosition = 0f;
            msglist.SelectedIndex = 0;
            VLine.ItemWidgetFactory = (obj) => {
                return obj as Widget;
            };
            msglist.ItemWidgetFactory += (obj) => {
                string s = obj as string;
                return SimpleTextParse.Parse(s);
            };

            for (int i = 1; i < 9; i++)
            {
                var HLine = new StackPanelWidget() { Direction = LayoutDirection.Horizontal };
                for (int j = 0; j < 11; j++)
                {
                    int id = j + i * 10;
                    if (id > 90) break;
                    var bitmap = new BitmapButtonWidget();
                    bitmap.Size = new Vector2(54f);
                    bitmap.NormalSubtexture = new Subtexture(ContentManager.Get<Engine.Graphics.Texture2D>("Textures/emojis/" + id), Vector2.Zero, Vector2.One);
                    bitmap.ClickedSubtexture = bitmap.NormalSubtexture;
                    bitmap.m_clickableWidget.OnClick = () =>
                    {
                        EditText.Text += "<em>" + id + "</em>";
                        EditText.HasFocus = false;
                        MoreCanvas.IsVisible = false;
                    };
                    HLine.Children.Add(bitmap);
                }
                VLine.AddItem(HLine);
            }

            m_subsystemGameWidgets = playerData.SubsystemGameWidgets;
            m_subsystemGameWidgets.OnMessageRecieved += AddNetMsg;
        }

        private void AddNetMsg(string msg)
        {
            if (msglist.Items.Count > MaxMassageCount) msglist.RemoveItemAt(0);
            //系统消息标红
            if (msg.StartsWith("[Server]")) {
                msg = "<c=red>[Server]</c>" + msg.Substring(8, msg.Length - 8);
            }
            msglist.AddItem(msg);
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
            if (ButtonMore.IsClicked)
            {
                MoreCanvas.IsVisible = !MoreCanvas.IsVisible;
            }
            if (Button.IsClicked)
            {
                if (!string.IsNullOrEmpty(EditText.Text))
                {
                    m_subsystemGameWidgets.AddMessage(EditText.Text, CommonLib.Net.Self.ID);
                    EditText.Text = string.Empty;
                }
            }
            Hint.IsVisible = EditText.Text == string.Empty;
        }

        public void DragOver(Widget dragWidget, object data)
        {


        }

        public void DragDrop(Widget dragWidget, object data)
        {
            var inventoryDragData = data as InventoryDragData;
            if (inventoryDragData != null) {
                int value = inventoryDragData.Inventory.GetSlotValue(inventoryDragData.SlotIndex);
                EditText.Text += $"<b>{value}</b>";            
            }
        }
    }
}
