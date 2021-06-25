using Engine;
using Engine.Graphics;
using Game.NetWork;
using System;

namespace Game
{
	public class ViewWidget : TouchInputWidget, IDragTargetWidget
	{
		public SubsystemDrawing m_subsystemDrawing;

		public RenderTarget2D m_scalingRenderTarget;

		public GameWidget GameWidget
		{
			get;
			set;
		}

		public Point2? ScalingRenderTargetSize
		{
			get
			{
				if (m_scalingRenderTarget == null)
				{
					return null;
				}
				return new Point2(m_scalingRenderTarget.Width, m_scalingRenderTarget.Height);
			}
		}

		public override void ChangeParent(ContainerWidget parentWidget)
		{
			if (parentWidget is GameWidget)
			{
				GameWidget = (GameWidget)parentWidget;
				m_subsystemDrawing = GameWidget.SubsystemGameWidgets.Project.FindSubsystem<SubsystemDrawing>(throwOnError: true);
				base.ChangeParent(parentWidget);
				return;
			}
			throw new InvalidOperationException("ViewWidget must be a child of GameWidget.");
		}

		public override void MeasureOverride(Vector2 parentAvailableSize)
		{
			base.IsDrawRequired = true;
			base.MeasureOverride(parentAvailableSize);
		}

		public override void Draw(DrawContext dc)
		{
			if (GameWidget.PlayerData.ComponentPlayer != null && GameWidget.PlayerData.IsReadyForPlaying && !GameWidget.PlayerData.ComponentPlayer.ComponentInput.IsControlledByVr)
			{
				if (CommonLib.WorkType == WorkType.Local) DrawToScreen(dc);
				else if (GameWidget.PlayerData.IsMainPlayer) DrawToScreen(dc);
			}
		}

		public override void Dispose()
		{
			base.Dispose();
			Utilities.Dispose(ref m_scalingRenderTarget);
		}

		public void DragOver(Widget dragWidget, object data)
		{
		}

		public static void DragDropRequest(Package p)
        {
			Log.Information("drag drop request");
			if (GameManager.Project != null)
            {
				var r = p.Reader;
				if (GameManager.Project.FindSubsystem<SubsystemInventories>().FindInventoryById(r.GetInt(), out IInventory inv))
				{
					var cam = GameManager.Project.FindSubsystem<SubsystemPlayers>().FindPlayerData(pl => pl.PlayerGUID == p.FromClient.GUID)?.GameWidget.ActiveCamera;
					if (cam != null)
					{
						var count = r.GetInt();
						var slotIndex = r.GetInt();
						var worldPos = r.GetVector3();
						int slotValue = inv.GetSlotValue(slotIndex);
						int num = inv.RemoveSlotItems(slotIndex, count);
						if (num > 0)
						{
							var pickables = GameManager.Project.FindSubsystem<SubsystemPickables>();
							pickables.AddPickable(slotValue, num, cam.ViewPosition, worldPos, null);
						}
					}
                }
            }
        }

		public void NetDragDrop(Vector3 worldPos, InventoryDragData inventoryDragData)
		{
			SubsystemPickables subsystemPickables = GameManager.Project.FindSubsystem<SubsystemPickables>(throwOnError: true);
			ComponentPlayer componentPlayer = GameWidget.PlayerData.ComponentPlayer;
			int slotValue = inventoryDragData.Inventory.GetSlotValue(inventoryDragData.SlotIndex);
			int count = (componentPlayer != null && componentPlayer.ComponentInput.SplitSourceInventory == inventoryDragData.Inventory && componentPlayer.ComponentInput.SplitSourceSlotIndex == inventoryDragData.SlotIndex) ? 1 : ((inventoryDragData.DragMode != DragMode.SingleItem) ? inventoryDragData.Inventory.GetSlotCount(inventoryDragData.SlotIndex) : MathUtils.Min(inventoryDragData.Inventory.GetSlotCount(inventoryDragData.SlotIndex), 1));

			int num = inventoryDragData.Inventory.RemoveSlotItems(inventoryDragData.SlotIndex, count);
			if (num > 0)
			{
				subsystemPickables.AddPickable(slotValue, num, GameWidget.ActiveCamera.ViewPosition, worldPos, null);
			}
		}

		public void DragDrop(Widget dragWidget, object data)
		{
			InventoryDragData inventoryDragData = data as InventoryDragData;
			Vector2 screenPos = dragWidget.WidgetToScreen(dragWidget.ActualSize / 2f);
			Vector3 worldPos = Vector3.Normalize(GameWidget.ActiveCamera.ScreenToWorld(new Vector3(screenPos.X, screenPos.Y, 1f), Matrix.Identity) - GameWidget.ActiveCamera.ViewPosition) * 12f;
			if (inventoryDragData != null && GameManager.Project != null)
			{
				if (CommonLib.WorkType == WorkType.Client)
				{
					ComponentPlayer componentPlayer = GameWidget.PlayerData.ComponentPlayer;
					int count = (componentPlayer != null && componentPlayer.ComponentInput.SplitSourceInventory == inventoryDragData.Inventory && componentPlayer.ComponentInput.SplitSourceSlotIndex == inventoryDragData.SlotIndex) ? 1 : ((inventoryDragData.DragMode != DragMode.SingleItem) ? inventoryDragData.Inventory.GetSlotCount(inventoryDragData.SlotIndex) : MathUtils.Min(inventoryDragData.Inventory.GetSlotCount(inventoryDragData.SlotIndex), 1));
					CommonLib.Net.SendPackage(PackageFlag.DragDropRequest, w =>
					{
						w.Put(inventoryDragData.Inventory.Id);
						w.Put(count);
						w.Put(inventoryDragData.SlotIndex);
						w.PutVector3(worldPos);
					});
				}
				else
				{
					NetDragDrop(worldPos, inventoryDragData);
				}
			}
		}

		public void SetupScalingRenderTarget()
		{
			float num = (SettingsManager.ResolutionMode == ResolutionMode.Low) ? 0.5f : ((SettingsManager.ResolutionMode != ResolutionMode.Medium) ? 1f : 0.75f);
			float num2 = base.GlobalTransform.Right.Length();
			float num3 = base.GlobalTransform.Up.Length();
			Vector2 vector = new Vector2(base.ActualSize.X * num2, base.ActualSize.Y * num3);
			Point2 point = default(Point2);
			point.X = (int)MathUtils.Round(vector.X * num);
			point.Y = (int)MathUtils.Round(vector.Y * num);
			Point2 point2 = point;
			if ((num < 1f || base.GlobalColorTransform != Color.White) && point2.X > 0 && point2.Y > 0)
			{
				if (m_scalingRenderTarget == null || m_scalingRenderTarget.Width != point2.X || m_scalingRenderTarget.Height != point2.Y)
				{
					Utilities.Dispose(ref m_scalingRenderTarget);
					m_scalingRenderTarget = new RenderTarget2D(point2.X, point2.Y, 1, ColorFormat.Rgba8888, DepthFormat.Depth24Stencil8);
				}
				Display.RenderTarget = m_scalingRenderTarget;
				Display.Clear(Color.Black, 1f, 0);
			}
			else
			{
				Utilities.Dispose(ref m_scalingRenderTarget);
			}
		}

		public void ApplyScalingRenderTarget(DrawContext dc)
		{
			if (m_scalingRenderTarget != null)
			{
				BlendState blendState = (base.GlobalColorTransform.A < byte.MaxValue) ? BlendState.AlphaBlend : BlendState.Opaque;
				TexturedBatch2D texturedBatch2D = dc.PrimitivesRenderer2D.TexturedBatch(m_scalingRenderTarget, useAlphaTest: false, 0, DepthStencilState.None, RasterizerState.CullNoneScissor, blendState, SamplerState.PointClamp);
				int count = texturedBatch2D.TriangleVertices.Count;
				texturedBatch2D.QueueQuad(Vector2.Zero, base.ActualSize, 0f, Vector2.Zero, Vector2.One, base.GlobalColorTransform);
				texturedBatch2D.TransformTriangles(base.GlobalTransform, count);
				dc.PrimitivesRenderer2D.Flush();
			}
		}

		public void DrawToScreen(DrawContext dc)
		{
			GameWidget.ActiveCamera.PrepareForDrawing(null);
			RenderTarget2D renderTarget = Display.RenderTarget;
			SetupScalingRenderTarget();
			try
			{
				m_subsystemDrawing.Draw(GameWidget.ActiveCamera);
			}
			finally
			{
				Display.RenderTarget = renderTarget;
			}
			ApplyScalingRenderTarget(dc);
		}
	}
}
