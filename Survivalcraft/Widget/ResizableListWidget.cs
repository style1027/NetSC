using Engine;
using Engine.Graphics;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Game;

public class ResizableListWidget : ScrollPanelWidget
{
    public List<object> m_items = new List<object>();

    private List<float> m_itemWidgetSize = new List<float>();

    public int? m_selectedItemIndex;

    public Dictionary<int, Widget> m_widgetsByIndex = new Dictionary<int, Widget>();

    public int m_firstVisibleIndex;

    public int m_lastVisibleIndex;

    public float m_itemSize;

    public bool m_widgetsDirty;

    public bool m_clickAllowed;

    public Vector2 lastActualSize = new Vector2(-1f);

    public Func<object, Widget> ItemWidgetFactory
    {
        get;
        set;
    }

    public override LayoutDirection Direction
    {
        get
        {
            return base.Direction;
        }
        set
        {
            if (value != Direction)
            {
                base.Direction = value;
                m_widgetsDirty = true;
            }
        }
    }

    public override float ScrollPosition
    {
        get
        {
            return base.ScrollPosition;
        }
        set
        {
            if (value != ScrollPosition)
            {
                base.ScrollPosition = value;
                m_widgetsDirty = true;
            }
        }
    }

    public int? SelectedIndex
    {
        get
        {
            return m_selectedItemIndex;
        }
        set
        {
            if (value.HasValue && (value.Value < 0 || value.Value >= m_items.Count))
            {
                value = null;
            }
            if (value != m_selectedItemIndex)
            {
                m_selectedItemIndex = value;
                this.SelectionChanged?.Invoke();
            }
        }
    }

    public object SelectedItem
    {
        get
        {
            if (!m_selectedItemIndex.HasValue)
            {
                return null;
            }
            return m_items[m_selectedItemIndex.Value];
        }
        set
        {
            int num = m_items.IndexOf(value);
            SelectedIndex = (num >= 0) ? new int?(num) : null;
        }
    }

    public ReadOnlyList<object> Items => new ReadOnlyList<object>(m_items);

    public Color SelectionColor
    {
        get;
        set;
    }

    public event Action<object> ItemClicked;

    public event Action SelectionChanged;

    public ResizableListWidget()
    {
        SelectionColor = Color.Gray;
        ItemWidgetFactory = (object item) => new LabelWidget
        {
            Text = (item != null) ? item.ToString() : string.Empty,
            HorizontalAlignment = WidgetAlignment.Center,
            VerticalAlignment = WidgetAlignment.Center
        };
    }

    public void AddItem(object item)
    {
        m_items.Add(item);
        var w = ItemWidgetFactory.Invoke(item);
        if (Direction == LayoutDirection.Horizontal)
        {
            w.Measure(new Vector2(0f, ActualSize.Y));
        }
        else
        {
            w.Measure(new Vector2(ActualSize.X, 0f));
        }
        var previous = m_itemWidgetSize.Count == 0 ? 0f : m_itemWidgetSize[m_itemWidgetSize.Count - 1];
        m_itemWidgetSize.Add(previous + (Direction == LayoutDirection.Horizontal ? w.ParentDesiredSize.X : w.ParentDesiredSize.Y));
        m_widgetsDirty = true;
    }

    public void RemoveItem(object item)
    {
        int num = m_items.IndexOf(item);
        if (num >= 0)
        {
            RemoveItemAt(num);
        }
    }

    public void RemoveItemAt(int index)
    {
        var item = m_items[index];
        m_items.RemoveAt(index);
        Widget w;
        if (m_widgetsByIndex.ContainsKey(index))
        {
            w = m_widgetsByIndex[index];
        }
        else
        {
            w = ItemWidgetFactory.Invoke(item);
            w.Measure(Vector2.Zero);
        }
        m_itemWidgetSize.RemoveAt(index);
        for (int i = index; i < m_itemWidgetSize.Count; i++)
        {
            m_itemWidgetSize[i] -= Direction == LayoutDirection.Horizontal ? w.DesiredSize.X : w.DesiredSize.Y;
        }
        m_widgetsByIndex.Clear();
        m_widgetsDirty = true;
        if (index == SelectedIndex)
        {
            SelectedIndex = null;
        }
    }

    public void ClearItems()
    {
        m_items.Clear();
        m_itemWidgetSize.Clear();
        m_widgetsByIndex.Clear();
        m_widgetsDirty = true;
        SelectedIndex = null;
    }

    public override float CalculateScrollAreaLength()
    {
        return m_itemWidgetSize.Count == 0 ? 0 : m_itemWidgetSize[m_itemWidgetSize.Count - 1];
    }

    private float GetItemPosition(int num)
    {
        return num == 0 ? 0 : m_itemWidgetSize[num - 1];
    }

    private float GetItemSize(int num)
    {
        return m_itemWidgetSize[num] - (num == 0 ? 0f : m_itemWidgetSize[num - 1]);
    }

    public void ScrollToPosition(int num)
    {
        if (num >= 0 && num < m_items.Count)
        {
            float num2 = GetItemPosition(num);
            float num3 = (Direction == LayoutDirection.Horizontal) ? base.ActualSize.X : base.ActualSize.Y;
            if (num2 < ScrollPosition)
            {
                ScrollPosition = num2;
            }
            else
            {
                var itemSize = GetItemSize(num);
                if (num2 > ScrollPosition + num3 - itemSize)
                {
                    ScrollPosition = num2 - num3 + itemSize;
                }
            }
        }
    }

    public void ScrollToItem(object item)
    {
        int num = m_items.IndexOf(item);
        ScrollToPosition(num);
    }

    public override void MeasureOverride(Vector2 parentAvailableSize)
    {
        base.IsDrawRequired = true;
        foreach (Widget child in Children)
        {
            if (child.IsVisible)
            {
                if (Direction == LayoutDirection.Horizontal)
                {
                    child.Measure(new Vector2(0f, MathUtils.Max(parentAvailableSize.Y - 2f * child.Margin.Y, 0f)));
                }
                else
                {
                    child.Measure(new Vector2(MathUtils.Max(parentAvailableSize.X - 2f * child.Margin.X, 0f), 0f));
                }
            }
        }
        if (m_widgetsDirty)
        {
            m_widgetsDirty = false;
            m_itemWidgetSize.Clear();
            for (int i = 0; i < m_items.Count; i++)
            {
                Widget w;
                if (m_widgetsByIndex.ContainsKey(i))
                {
                    w = m_widgetsByIndex[i];
                }
                else
                {
                    w = ItemWidgetFactory.Invoke(m_items[i]);
                    w.Measure(Vector2.Zero);
                }
                if (Direction == LayoutDirection.Horizontal)
                {
                    w.Measure(new Vector2(0f, ActualSize.Y));
                }
                else
                {
                    w.Measure(new Vector2(ActualSize.X, 0f));
                }
                var previous = m_itemWidgetSize.Count == 0 ? 0f : m_itemWidgetSize[m_itemWidgetSize.Count - 1];
                m_itemWidgetSize.Add(previous + (Direction == LayoutDirection.Horizontal ? w.ParentDesiredSize.X : w.ParentDesiredSize.Y));
            }
            CreateListWidgets((Direction == LayoutDirection.Horizontal) ? base.ActualSize.X : base.ActualSize.Y);
        }
    }

    public override void ArrangeOverride()
    {
        if (base.ActualSize != lastActualSize)
        {
            m_widgetsDirty = true;
        }
        lastActualSize = base.ActualSize;
        int num = m_firstVisibleIndex;
        foreach (Widget child in Children)
        {
            var itemSize = GetItemSize(num);
            var itemPos = GetItemPosition(num);
            if (Direction == LayoutDirection.Horizontal)
            {
                var vector = new Vector2(itemPos - ScrollPosition, 0f);
                ContainerWidget.ArrangeChildWidgetInCell(vector, vector + new Vector2(itemSize, base.ActualSize.Y), child);
            }
            else
            {
                var vector2 = new Vector2(0f, itemPos - ScrollPosition);
                ContainerWidget.ArrangeChildWidgetInCell(vector2, vector2 + new Vector2(base.ActualSize.X, itemSize), child);
            }
            num++;
        }
    }

    public override void Update()
    {
        bool flag = ScrollSpeed != 0f;
        base.Update();
        if (base.Input.Tap.HasValue && HitTestPanel(base.Input.Tap.Value))
        {
            m_clickAllowed = !flag;
        }
        if (base.Input.Click.HasValue && m_clickAllowed && HitTestPanel(base.Input.Click.Value.Start) && HitTestPanel(base.Input.Click.Value.End))
        {
            int num = PositionToItemIndex(base.Input.Click.Value.End);
            if (this.ItemClicked != null && num >= 0 && num < m_items.Count)
            {
                this.ItemClicked(Items[num]);
            }
            SelectedIndex = num;
            if (SelectedIndex.HasValue)
            {
                AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
            }
        }
    }

    public override void Draw(DrawContext dc)
    {
        if (SelectedIndex.HasValue && SelectedIndex.Value >= m_firstVisibleIndex && SelectedIndex.Value <= m_lastVisibleIndex)
        {
            var itemSize = GetItemSize(SelectedIndex.Value);
            Vector2 vector = (Direction == LayoutDirection.Horizontal) ? new Vector2((float)GetItemPosition(SelectedIndex.Value) - ScrollPosition, 0f) : new Vector2(0f, (float)GetItemPosition(SelectedIndex.Value) - ScrollPosition);
            FlatBatch2D flatBatch2D = dc.PrimitivesRenderer2D.FlatBatch(0, DepthStencilState.None);
            int count = flatBatch2D.TriangleVertices.Count;
            Vector2 v = (Direction == LayoutDirection.Horizontal) ? new Vector2(itemSize, base.ActualSize.Y) : new Vector2(base.ActualSize.X, itemSize);
            flatBatch2D.QueueQuad(vector, vector + v, 0f, SelectionColor * base.GlobalColorTransform);
            flatBatch2D.TransformTriangles(base.GlobalTransform, count);
        }
        base.Draw(dc);
    }

    public int PositionToItemIndexInternal(float value)
    {
        int low = 0;
        int high = m_itemWidgetSize.Count - 1;
        int middle = (low + high + 1) / 2;
        int location = -1;
        if (value < 0 || low >= m_itemWidgetSize.Count || high >= m_itemWidgetSize.Count) return -1;
        if (value < m_itemWidgetSize[low]) return 0;
        if (value > m_itemWidgetSize[high]) return m_itemWidgetSize.Count;

        do
        {
            if (value < (middle == 0 ? 0 : m_itemWidgetSize[middle - 1]))
            {
                high = MathUtils.Max(middle - 1, 0);
            }
            else if (value > m_itemWidgetSize[middle])
            {
                low = middle;
            }
            else
            {
                location = middle;
            }
            middle = (low + high + 1) / 2;  
        } while ((low <= high) && (location == -1));

        return location;
    }

    public int PositionToItemIndex(Vector2 position)
    {
        Vector2 vector = ScreenToWidget(position);
        if (Direction == LayoutDirection.Horizontal)
        {
            return PositionToItemIndexInternal(vector.X + ScrollPosition);
        }
        return PositionToItemIndexInternal(vector.Y + ScrollPosition);
    }

    public void CreateListWidgets(float size)
    {
        Children.Clear();
        if (m_items.Count <= 0)
        {
            return;
        }
        int x = PositionToItemIndexInternal(ScrollPosition);
        int x2 = PositionToItemIndexInternal(ScrollPosition + size);
        m_firstVisibleIndex = MathUtils.Max(x, 0);
        m_lastVisibleIndex = MathUtils.Min(x2, m_items.Count - 1);
        for (int i = m_firstVisibleIndex; i <= m_lastVisibleIndex; i++)
        {
            object obj = m_items[i];
            if (!m_widgetsByIndex.TryGetValue(i, out Widget value))
            {
                value = ItemWidgetFactory(obj);
                value.Tag = obj;
                m_widgetsByIndex.Add(i, value);
            }
            Children.Add(value);
        }
    }
}
