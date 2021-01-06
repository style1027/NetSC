using System.Collections.Generic;
using Engine;
using Game.NetWork;

namespace Game
{
    public class NetMessageWidget:CanvasWidget
    {
        public BevelledRectangleWidget rectangleWidget = new BevelledRectangleWidget() { CenterColor=new Color(0,0,0,125),BevelColor=Color.White,BevelSize=1f};
        public BevelledRectangleWidget rectangleWidget2 = new BevelledRectangleWidget() { CenterColor = new Color(0, 0, 0, 125), BevelColor = Color.White, BevelSize = 1f };
        public ListPanelWidget msglist = new ListPanelWidget() { Direction=LayoutDirection.Vertical};
        public StackPanelWidget panelWidget = new StackPanelWidget() { Direction=LayoutDirection.Vertical};
        public CanvasWidget canvasWidget = new CanvasWidget() { Size=new Vector2(300,120)};
        public BevelledButtonWidget buttonWidget = new BevelledButtonWidget() { Size=new Vector2(50,30),FontScale=0.5f,Text="发送",HorizontalAlignment=WidgetAlignment.Far,VerticalAlignment=WidgetAlignment.Center};
        public TextBoxWidget inputText = new TextBoxWidget() { Size=new Vector2(220,30),Margin=new Vector2(10,0)};
        public CanvasWidget canvasWidget2 = new CanvasWidget() { Size=new Vector2(300,30)};
        public CanvasWidget canvasWidget3 = new CanvasWidget() { Size = new Vector2(220, 30)};
        public PlayerData PlayerData { get; set; }
        public bool AlwaysShow = false;
        public NetMessageWidget() {
            Size = new Vector2(300,150);
            IsHitTestVisible = false;
            HorizontalAlignment = WidgetAlignment.Near;
            VerticalAlignment = WidgetAlignment.Center;
            Children.Add(rectangleWidget);
            Children.Add(panelWidget);
            panelWidget.Children.Add(canvasWidget);
            panelWidget.Children.Add(canvasWidget2);
            canvasWidget.Children.Add(msglist);
            canvasWidget2.Children.Add(canvasWidget3);
            canvasWidget3.Children.Add(rectangleWidget2);
            canvasWidget3.Children.Add(inputText);
            canvasWidget2.Children.Add(buttonWidget);
            msglist.ScrollPosition = 0f;
            msglist.SelectedIndex = 0;
            msglist.ItemWidgetFactory += (obj) => {
                CanvasWidget canvas = new CanvasWidget() { Size = new Vector2(290, 20) };
                canvas.Children.Add(new LabelWidget() { FontScale = 0.6f, Text = (string)obj, Size = new Vector2(290, 20)});
                return canvas;
            };
        }
        public void AddMsg(string name,string msg) {
            IsVisible = true;
            if (msglist.Items.Count > 2000) msglist.ClearItems();
            string text = $"{name}: {msg}";
            CommonLib.SendOpratePackage(CommonLib.SerializePlayerMsg(text), CommonLib.PackageFlag.PlayerMsg);
            msglist.AddItem(text);
            msglist.ScrollToPosition(msglist.Items.Count-1);
        }
        public void AddMsg(string msg)
        {
            IsVisible = true;
            if (msglist.Items.Count > 2000) msglist.ClearItems();
            CommonLib.SendOpratePackage(CommonLib.SerializePlayerMsg(msg), CommonLib.PackageFlag.PlayerMsg);
            msglist.AddItem($"{msg}");
            msglist.ScrollToPosition(msglist.Items.Count - 1);
        }

        public void AddNetMsg(string name, string msg)
        {
            IsVisible = true;
            if (msglist.Items.Count > 2000) msglist.ClearItems();
            string text = $"{name}: {msg}";
            msglist.AddItem(text);
            msglist.ScrollToPosition(msglist.Items.Count - 1);
        }
        public void AddNetMsg(string msg)
        {
            IsVisible = true;
            if (msglist.Items.Count > 2000) msglist.ClearItems();
            msglist.AddItem($"{msg}");
            msglist.ScrollToPosition(msglist.Items.Count - 1);
        }
        public List<string> GetMsgList(int count=20) {
            List<string> list = new List<string>();
            foreach (string msg in msglist.Items) {
                list.Add(msg);
                if (list.Count > count) break;
            }
            return list;
        }
        public override void Update()
        {
            if (buttonWidget.IsClicked) {
                if (!string.IsNullOrEmpty(inputText.Text)) {
                    AddMsg(PlayerData.Name,inputText.Text);
                    inputText.Text = "";
                }
            }

        }
    }
}
