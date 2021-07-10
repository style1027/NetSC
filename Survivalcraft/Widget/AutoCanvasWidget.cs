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
        public AutoCanvasWidget() {
        }
        public void Add(Widget widget) {
            Children.Add(widget);
        }

        public void Remove(Widget widget)
        {
            Children.Remove(widget);
        }

        public override void Update()
        {
            SortWidget();
        }
        public void SortWidget() {
            startX = 0f;
            startY = 0f;
            foreach(Widget widget in Children) {
                if (widget.ActualSize.X + startX > Size.X)
                {//屏幕宽度不足，换到下一行
                    startY += widget.ActualSize.Y;
                    startX = 0f;
                    SetWidgetPosition(widget, new Engine.Vector2(startX, startY));
                }
                else {
                    SetWidgetPosition(widget,new Engine.Vector2(startX,startY));
                    startX += widget.ActualSize.X;
                }
            }
        }










    }
}
