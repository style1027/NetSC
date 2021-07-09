using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public class AutoCanvasWidget:CanvasWidget
    {
        public float startX;
        public float startY;
        public ScrollPanelWidget Scroll = new ScrollPanelWidget();
        public CanvasWidget Canvas = new CanvasWidget();
        public AutoCanvasWidget() {
            Children.Add(Scroll);
            Scroll.Children.Add(Canvas);            
        }

        public void Add(Widget widget) {
            Canvas.Size = Size;
            Canvas.Children.Add(widget);
            SortWidget();
        }

        public void Remove(Widget widget)
        {
            Canvas.Size = Size;
            Canvas.Children.Remove(widget);
            SortWidget();
        }
        public void SortWidget() {
            startX = 0f;
            startY = 0f;
            foreach(Widget widget in Canvas.Children) {
                if (widget.ActualSize.X + startX > Size.X)
                {//屏幕宽度不足，换到下一行
                    startY += widget.ActualSize.Y;
                }
                else {
                    SetWidgetPosition(widget,new Engine.Vector2(startX,startY));
                    startX += widget.ActualSize.X;
                }            
            }
        }










    }
}
