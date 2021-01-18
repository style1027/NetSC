using System.Collections.Generic;
using Engine;
using Game.NetWork;

namespace Game
{
    public class NetMessageWidget:CanvasWidget
    {
        public BevelledRectangleWidget rectangleWidget = new BevelledRectangleWidget() { CenterColor=new Color(0,0,0,75),BevelColor=Color.White,BevelSize=1f};
        public ListPanelWidget msglist = new ListPanelWidget() { Direction=LayoutDirection.Vertical};
        public StackPanelWidget panelWidget = new StackPanelWidget() { Direction=LayoutDirection.Horizontal};
        public CanvasWidget canvasWidget = new CanvasWidget();
        public BevelledButtonWidget buttonWidget = new BevelledButtonWidget() { Size=new Vector2(40,30),FontScale=0.5f,Text="发送",BevelSize=1f,BevelColor=Color.White};
        public bool NeedShow = false;
        public PlayerData PlayerData { get; set; }
        public NetMessageWidget() {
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
                CanvasWidget canvas = new CanvasWidget() { Size = new Vector2(290, 20) };
                canvas.Children.Add(new LabelWidget() { FontScale = 0.6f, Text = (string)obj, Size = new Vector2(290, 20)});
                return canvas;
            };
        }
        public void AddMsg(string name,string msg) {
            NeedShow = true;
            if (msglist.Items.Count > 2000) msglist.ClearItems();
            string text = $"{name}: {msg}";
            CommonLib.SendOpratePackage(CommonLib.SerializePlayerMsg(text), CommonLib.PackageFlag.PlayerMsg);
            msglist.AddItem(text);
            msglist.ScrollToPosition(msglist.Items.Count-1);
        }
        public void AddMsg(string msg)
        {
            NeedShow = true;
            if (msglist.Items.Count > 2000) msglist.ClearItems();
            CommonLib.SendOpratePackage(CommonLib.SerializePlayerMsg(msg), CommonLib.PackageFlag.PlayerMsg);
            msglist.AddItem($"{msg}");
            msglist.ScrollToPosition(msglist.Items.Count - 1);
        }

        public void AddNetMsg(string name, string msg)
        {
            NeedShow = true;
            if (msglist.Items.Count > 2000) msglist.ClearItems();
            string text = $"{name}: {msg}";
            msglist.AddItem(text);
            msglist.ScrollToPosition(msglist.Items.Count - 1);
        }
        public void AddNetMsg(string msg)
        {
            NeedShow = true;
            if (msglist.Items.Count > 2000) msglist.ClearItems();
            msglist.AddItem($"{msg}");
            msglist.ScrollToPosition(msglist.Items.Count - 1);
        }
        public List<string> GetMsgList(int count=40) {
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
                DialogsManager.ShowDialog(PlayerData.ComponentPlayer.GuiWidget, new TextBoxDialog("输入要发送的消息", "", 1024, (text) =>
                {
                    if (!string.IsNullOrEmpty(text))
                    {
                        AddMsg(PlayerData.Name, text);
                    }
                }));
            }
        }
    }
}
