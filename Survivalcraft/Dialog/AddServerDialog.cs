using System;
using Engine;

namespace Game
{
    public class AddServerDialog:Dialog
    {
        public CanvasWidget canvasWidget = new CanvasWidget() {ClampToBounds=true,HorizontalAlignment=WidgetAlignment.Center,VerticalAlignment=WidgetAlignment.Center };
        public RectangleWidget rectangleWidget = new RectangleWidget() { FillColor = Color.Black, OutlineColor = Color.White, OutlineThickness = 2f };
        public StackPanelWidget panelWidget = new StackPanelWidget() { Direction = LayoutDirection.Vertical};
        public BevelledButtonWidget add = new BevelledButtonWidget() { Text = "添加", Margin = new Vector2(180, 0), Size = new Vector2(120, 66) ,HorizontalAlignment=WidgetAlignment.Near};
        public BevelledButtonWidget cancel = new BevelledButtonWidget() { Text = "取消", Margin = new Vector2(140, 0), Size = new Vector2(120, 66),HorizontalAlignment=WidgetAlignment.Far };
        public CanvasWidget autoCanvas = new CanvasWidget() {  Margin = new Vector2(0, 10f) };
        public TextBoxWidget name1, ip1;
        public Action<string, string> succ;
        public AddServerDialog(Action<string, string> succd) {
            succ = succd;
            canvasWidget.Size = new Vector2(600, 240);
            autoCanvas.Size = new Vector2(canvasWidget.Size.X, 60);
            canvasWidget.Children.Add(rectangleWidget);
            canvasWidget.Children.Add(panelWidget);
            Children.Add(canvasWidget);
            autoCanvas.Children.Add(add);
            autoCanvas.Children.Add(cancel);
            panelWidget.Children.Add(EditText(new Vector2(550, 60), "服务器名称:", "name", new Vector2(0f, 10f)));
            panelWidget.Children.Add(EditText(new Vector2(550, 60), "服务器IP:", "ip", new Vector2(0f, 10f)));
            panelWidget.Children.Add(autoCanvas);
            name1 = Children.Find<TextBoxWidget>("name");
            ip1 = Children.Find<TextBoxWidget>("ip");
        }
        public Widget EditText(Vector2 size,string title,string name,Vector2 margin) {
            var canvasWidget = new CanvasWidget() { Size = size, HorizontalAlignment = WidgetAlignment.Center, Margin = margin };
            var canvasWidget2 = new CanvasWidget() { Size = size - new Vector2(160, 0), HorizontalAlignment = WidgetAlignment.Far };
            var rectangle = new RectangleWidget() { OutlineColor = Color.White };
            var label = new LabelWidget() { Text = title };
            var textBoxWidget = new TextBoxWidget() { Name = name, Size = size, HorizontalAlignment = WidgetAlignment.Center, Margin = new Vector2(3f, 0f) };
            canvasWidget2.Children.Add(rectangle);
            canvasWidget2.Children.Add(textBoxWidget);
            canvasWidget.Children.Add(label);
            canvasWidget.Children.Add(canvasWidget2);
            return canvasWidget;
        }
        public override void Update()
        {
            if (cancel.IsClicked) {
                DialogsManager.HideDialog(this);
            }
            
            if (add.IsClicked) {
                if (string.IsNullOrEmpty(ip1.Text) || string.IsNullOrEmpty(name1.Text))
                {
                    DialogsManager.HideAllDialogs();
                    DialogsManager.ShowDialog(null, new MessageDialog("请输入IP或名称", "", "确定", "确定", (a) => { DialogsManager.HideAllDialogs(); }));
                }
                else {
                    DialogsManager.HideDialog(this);
                    succ?.Invoke(name1.Text,ip1.Text);                    
                }
            }
        }
    }
}
