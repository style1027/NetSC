using Engine;
using Engine.Graphics;
using Game.NetWork;
using System;

namespace Game;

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
            m_subsystemDrawing = GameWidget.SubsystemGameWidgets.Project.FindSubsystem<SubsystemDrawing>(true);
            base.ChangeParent(parentWidget);
            return;
        }
        throw new InvalidOperationException("ViewWidget must be a child of GameWidget.");
    }

    public override void MeasureOverride(Vector2 parentAvailableSize)
    {
        IsDrawRequired = true;
        base.MeasureOverride(parentAvailableSize);
    }

    public override void Draw(DrawContext dc)
    {
        if (GameWidget.PlayerData.ComponentPlayer != null && GameWidget.PlayerData.IsReadyForPlaying)
        {
            if (CommonLib.WorkType == WorkType.Local) DrawToScreen(dc);
            else
            {
                if (GameWidget.PlayerData.IsMainPlayer) DrawToScreen(dc);
            }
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

    public void NetDragDrop(Vector3 worldPos, InventoryDragData inventoryDragData,int count)
    {
        SubsystemPickables subsystemPickables = GameManager.Project.FindSubsystem<SubsystemPickables>(throwOnError: true);
        int slotValue = inventoryDragData.Inventory.GetSlotValue(inventoryDragData.SlotIndex);
        int num = inventoryDragData.Inventory.RemoveSlotItems(inventoryDragData.SlotIndex, count);
        if (num > 0)
        {
            subsystemPickables.AddPickable(slotValue, num, GameWidget.ActiveCamera.ViewPosition, worldPos, null);
        }
    }

    public void DragDrop(Widget dragWidget, object data)
    {
        var inventoryDragData = data as InventoryDragData;
        Vector2 screenPos = dragWidget.WidgetToScreen(dragWidget.ActualSize / 2f);
        Vector3 worldPos = Vector3.Normalize(GameWidget.ActiveCamera.ScreenToWorld(new Vector3(screenPos.X, screenPos.Y, 1f), Matrix.Identity) - GameWidget.ActiveCamera.ViewPosition) * 12f;
        ComponentPlayer componentPlayer = GameWidget.PlayerData.ComponentPlayer;
        int count = (componentPlayer != null && componentPlayer.ComponentInput.SplitSourceInventory == inventoryDragData.Inventory && componentPlayer.ComponentInput.SplitSourceSlotIndex == inventoryDragData.SlotIndex) ? 1 : ((inventoryDragData.DragMode != DragMode.SingleItem) ? inventoryDragData.Inventory.GetSlotCount(inventoryDragData.SlotIndex) : MathUtils.Min(inventoryDragData.Inventory.GetSlotCount(inventoryDragData.SlotIndex), 1));
        if (inventoryDragData != null && GameManager.Project != null)
        {
            if (CommonLib.WorkType == WorkType.Client)
            {
                CommonLib.Net.QueuePackage(new NetWork.Packages.ComponentPlayerPackage(GameWidget.PlayerData,inventoryDragData.Inventory.Id, inventoryDragData.SlotIndex, worldPos,count));
            }
            else
            {
                NetDragDrop(worldPos, inventoryDragData, count);
            }
        }
    }

    public void SetupScalingRenderTarget()
    {
        float num = (SettingsManager.ResolutionMode == ResolutionMode.Low) ? 0.5f : ((SettingsManager.ResolutionMode != ResolutionMode.Medium) ? 1f : 0.75f);
        float num2 = GlobalTransform.Right.Length();
        float num3 = GlobalTransform.Up.Length();
        var vector = new Vector2(ActualSize.X * num2, ActualSize.Y * num3);
        Point2 point = default;
        point.X = (int)MathUtils.Round(vector.X * num);
        point.Y = (int)MathUtils.Round(vector.Y * num);
        Point2 point2 = point;
        if ((num < 1f || GlobalColorTransform != Color.White) && point2.X > 0 && point2.Y > 0)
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
            BlendState blendState = (GlobalColorTransform.A < byte.MaxValue) ? BlendState.AlphaBlend : BlendState.Opaque;
            TexturedBatch2D texturedBatch2D = dc.PrimitivesRenderer2D.TexturedBatch(m_scalingRenderTarget, useAlphaTest: false, 0, DepthStencilState.None, RasterizerState.CullNoneScissor, blendState, SamplerState.PointClamp);
            int count = texturedBatch2D.TriangleVertices.Count;
            texturedBatch2D.QueueQuad(Vector2.Zero, ActualSize, 0f, Vector2.Zero, Vector2.One, GlobalColorTransform);
            texturedBatch2D.TransformTriangles(GlobalTransform, count);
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
        ModsManager.HookAction("DrawToScreen", loader => { loader.DrawToScreen(this, dc); return false; });
    }

    public void DragOut(Widget dragWidget, object data)
    {
    }

    public void DragIn(Widget dragWidget, object data)
    {
    }
}
