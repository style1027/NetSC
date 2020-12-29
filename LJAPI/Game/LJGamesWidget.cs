using Engine;
using Engine.Graphics;
using System;
using System.Collections.Generic;

namespace Game
{
	public class LJGamesWidget : GamesWidget
	{
		public override void MeasureOverride(Vector2 parentAvailableSize)
		{
			base.MeasureOverride(parentAvailableSize);
			base.IsOverdrawRequired = false;
		}

		public override void ArrangeOverride()
		{
			if (Children.Count == 1)
			{
				ArrangeChildWidgetInCell(Vector2.Zero, base.ActualSize, Children[0]);
				Children[0].LayoutTransform = Matrix.Identity;
			}
			else if (Children.Count > 1)
			{
				ArrangeChildWidgetInCell(Vector2.Zero, base.ActualSize, Children[0]);
				Children[0].LayoutTransform = Matrix.Identity;
				for (int i = 1; i < Children.Count; i++)
				{
					//Children[i].IsHitTestVisible = false;
					Children[i].IsVisible = false;
					ArrangeChildWidgetInCell(Vector2.Zero, ActualSize, Children[i]);
					Children[i].LayoutTransform = Matrix.Identity;
				}
			}
		}

		public override void Overdraw()
		{
		}
	}
}
