using System;
using Engine;

namespace Game
{
    public class AddServerDialog:Dialog
    {
        public CanvasWidget canvasWidget = new CanvasWidget() {Size=new Vector2(600,240),ClampToBounds=true,HorizontalAlignment=WidgetAlignment.Center,VerticalAlignment=WidgetAlignment.Center };

        public RectangleWidget rectangleWidget = new RectangleWidget() { FillColor=Color.Black,OutlineColor=Color.White};

        public StackPanelWidget panelWidget = new StackPanelWidget() { Direction=LayoutDirection.Vertical,HorizontalAlignment=WidgetAlignment.Center,VerticalAlignment=WidgetAlignment.Center};

        public BevelledButtonWidget add = new BevelledButtonWidget() { Text="添加",Margin=new Vector2(20,10),Size=new Vector2(80,40)};
        public BevelledButtonWidget cancel = new BevelledButtonWidget() { Text="取消", Margin = new Vector2(20, 10), Size = new Vector2(80, 40) };
        public TextBoxWidget name1, ip1;
        public Action<string, string> succ;

        public AddServerDialog(Action<string, string> succd) {
            succ = succd;
            canvasWidget.Children.Add(rectangleWidget);

            CanvasWidget canvasWidget2 = new CanvasWidget() { Size=new Vector2(1000,50)};
            CanvasWidget canvasWidget3 = new CanvasWidget() { Size = new Vector2(1000, 50) };
            StackPanelWidget stackPanelWidget = new StackPanelWidget() { Direction=LayoutDirection.Horizontal,HorizontalAlignment=WidgetAlignment.Center};
            stackPanelWidget.Children.Add(new LabelWidget() {Text="名称",Margin=new Vector2(15,2)});
            stackPanelWidget.Children.Add(EditText(new Vector2(400,40),"name"));

            StackPanelWidget stackPanelWidget2 = new StackPanelWidget() { Direction = LayoutDirection.Horizontal,HorizontalAlignment=WidgetAlignment.Center };
            stackPanelWidget2.Children.Add(new LabelWidget() { Text = "I P ", Margin = new Vector2(15, 2) });
            stackPanelWidget2.Children.Add(EditText(new Vector2(400, 40),"ip"));

            StackPanelWidget stackPanelWidget3 = new StackPanelWidget() { Direction = LayoutDirection.Horizontal,VerticalAlignment=WidgetAlignment.Far,HorizontalAlignment=WidgetAlignment.Center };
            stackPanelWidget3.Children.Add(add);
            stackPanelWidget3.Children.Add(cancel);
            canvasWidget2.Children.Add(stackPanelWidget);
            canvasWidget3.Children.Add(stackPanelWidget2);
            panelWidget.Children.Add(canvasWidget2);
            panelWidget.Children.Add(canvasWidget3);
            panelWidget.Children.Add(stackPanelWidget3);
            canvasWidget.Children.Add(panelWidget);

            Children.Add(canvasWidget);

            name1 = Children.Find<TextBoxWidget>("name");
            ip1 = Children.Find<TextBoxWidget>("ip");
        }
        public Widget EditText(Vector2 size,string name) {
            CanvasWidget canvasWidget = new CanvasWidget() { Size=size, HorizontalAlignment = WidgetAlignment.Center };
            RectangleWidget rectangle = new RectangleWidget() { OutlineColor=Color.White};
            canvasWidget.Children.Add(rectangle);
            TextBoxWidget textBoxWidget = new TextBoxWidget() {Name=name,Size=size,HorizontalAlignment = WidgetAlignment.Center};
            canvasWidget.Children.Add(textBoxWidget);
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
