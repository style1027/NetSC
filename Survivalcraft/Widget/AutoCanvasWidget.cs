using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public class AutoCanvasWidget : CanvasWidget
    {
        public void Add(Widget widget)
        {
            Children.Add(widget);
        }

        public void Remove(Widget widget)
        {
            Children.Remove(widget);
        }

        public override void MeasureOverride(Vector2 parentAvailableSize)
        {
            float currentX = 0f;
            float currentY = 0f;
            float currentLineHeight = 0f;
            foreach (Widget child in Children)
            {
                if (child.IsVisible)
                {
                    child.Measure(new Vector2(parentAvailableSize.X, 0f));
                    currentLineHeight = MathUtils.Max(currentLineHeight, child.DesiredSize.Y);

                    if (currentX + child.DesiredSize.X > MathUtils.Min(parentAvailableSize.X, DesiredSize.X))
                    {
                        currentY += currentLineHeight;
                        currentX = 0f;
                        currentLineHeight = MathUtils.Max(0f, child.DesiredSize.Y);
                    }
                    currentX += child.DesiredSize.X;
                }
            }
            DesiredSize = new Vector2(DesiredSize.X, currentY + currentLineHeight);
        }

        public override void ArrangeOverride()
        {
            float startX = 0f;
            float startY = 0f;
            float currentLineHeight = 0f;

            for (int i = 0; i < Children.Count; i++)
            {
                var widget = Children[i];
                if (widget.IsVisible)
                {
                    widget.Arrange(new Vector2(startX, startY), new Vector2(widget.DesiredSize.X, widget.DesiredSize.Y));
                    currentLineHeight = MathUtils.Max(currentLineHeight, widget.ActualSize.Y);
                    if (widget.ActualSize.X + startX > ActualSize.X)
                    {
                        //屏幕宽度不足，换到下一行
                        startY += currentLineHeight;
                        startX = 0f;
                        currentLineHeight = MathUtils.Max(0f, widget.ActualSize.Y);
                        widget.Arrange(new Vector2(startX, startY) + widget.Margin, widget.ActualSize);
                    }
                    startX += widget.ActualSize.X;
                }
            }
        }
    }
}
