using Engine;
using Engine.Graphics;
using System;
using System.Collections.Generic;

namespace Game
{
    public class ListPanelWidget : ScrollPanelWidget
    {
        public List<object> m_items = new List<object>();

        public int? m_selectedItemIndex;

        public Dictionary<int, Widget> m_widgetsByIndex = new Dictionary<int, Widget>();

        public int m_firstVisibleIndex;

        public int m_lastVisibleIndex;

        public bool PlayClickSound = true;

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

        public float ItemSize
        {
            get
            {
                return m_itemSize;
            }
            set
            {
                if (value != m_itemSize)
                {
                    m_itemSize = value;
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
                    SelectionChanged?.Invoke();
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
                SelectedIndex = ((num >= 0) ? new int?(num) : null);
            }
        }

        public ReadOnlyList<object> Items => new ReadOnlyList<object>(m_items);

        public Color SelectionColor
        {
            get;
            set;
        }

        public virtual Action<object> ItemClicked { get; set; }

        public virtual Action SelectionChanged { get; set; }

        public ListPanelWidget()
        {
            SelectionColor = Color.Gray;
            ItemWidgetFactory = ((object item) => new LabelWidget
            {
                Text = ((item != null) ? item.ToString() : string.Empty),
                HorizontalAlignment = WidgetAlignment.Center,
                VerticalAlignment = WidgetAlignment.Center
            });
            ItemSize = 48f;
        }

        public void AddItem(object item)
        {
            m_items.Add(item);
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
            _ = m_items[index];
            m_items.RemoveAt(index);
            m_widgetsByIndex.Clear();
            m_widgetsDirty = true;
            if (index == SelectedIndex)
            {
                SelectedIndex = null;
            }
        }

        public void ClearItems()
        {
            // 检查 m_items 是否为 null
            if (m_items != null)
            {
                m_items.Clear();
            }

            // 检查 m_widgetsByIndex 是否为 null
            if (m_widgetsByIndex != null)
            {
                m_widgetsByIndex.Clear();
            }

            // 设置标志位，表示需要重新布局或更新
            m_widgetsDirty = true;

            // 清空选中项
            SelectedIndex = null;
        }

        /// <summary>
        /// 批量更新列表项，减少重绘次数
        /// </summary>
        public void UpdateItemsBatch(IEnumerable<object> newItems)
        {
            // 保存当前选中项
            var selectedItem = SelectedItem;

            // 清空现有项目
            m_items.Clear();
            m_widgetsByIndex.Clear();

            // 添加新项目
            foreach (var item in newItems)
            {
                m_items.Add(item);
            }

            // 只设置一次脏标志
            m_widgetsDirty = true;

            // 尝试恢复选中项
            if (selectedItem != null)
            {
                SelectedItem = selectedItem;
            }
        }

        public override float CalculateScrollAreaLength()
        {
            return Items.Count * ItemSize;
        }

        public void ScrollToItem(object item)
        {
            int num = m_items.IndexOf(item);
            if (num >= 0)
            {
                float num2 = num * ItemSize;
                float num3 = (Direction == LayoutDirection.Horizontal) ? ActualSize.X : ActualSize.Y;
                if (num2 < ScrollPosition)
                {
                    ScrollPosition = num2;
                }
                else if (num2 > ScrollPosition + num3 - ItemSize)
                {
                    ScrollPosition = num2 - num3 + ItemSize;
                }
            }
        }

        public override void MeasureOverride(Vector2 parentAvailableSize)
        {
            IsDrawRequired = true;
            foreach (Widget child in Children)
            {
                if (child.IsVisible)
                {
                    if (Direction == LayoutDirection.Horizontal)
                    {
                        child.Measure(new Vector2(ItemSize, MathUtils.Max(parentAvailableSize.Y - 2f * child.Margin.Y, 0f)));
                    }
                    else
                    {
                        child.Measure(new Vector2(MathUtils.Max(parentAvailableSize.X - 2f * child.Margin.X, 0f), ItemSize));
                    }
                }
            }
            if (m_widgetsDirty)
            {
                m_widgetsDirty = false;
                CreateListWidgets((Direction == LayoutDirection.Horizontal) ? ActualSize.X : ActualSize.Y);
            }
        }

        public override void ArrangeOverride()
        {
            if (ActualSize != lastActualSize)
            {
                m_widgetsDirty = true;
            }
            lastActualSize = ActualSize;
            int num = m_firstVisibleIndex;
            foreach (Widget child in Children)
            {
                if (Direction == LayoutDirection.Horizontal)
                {
                    var vector = new Vector2(num * ItemSize - ScrollPosition, 0f);
                    ArrangeChildWidgetInCell(vector, vector + new Vector2(ItemSize, ActualSize.Y), child);
                }
                else
                {
                    var vector2 = new Vector2(0f, num * ItemSize - ScrollPosition);
                    ArrangeChildWidgetInCell(vector2, vector2 + new Vector2(ActualSize.X, ItemSize), child);
                }
                num++;
            }
        }

        public override void Update()
        {
            bool flag = ScrollSpeed != 0f;
            base.Update();
            if (Input.Tap.HasValue && HitTestPanel(Input.Tap.Value))
            {
                m_clickAllowed = !flag;
            }
            if (Input.Click.HasValue && m_clickAllowed && HitTestPanel(Input.Click.Value.Start) && HitTestPanel(Input.Click.Value.End))
            {
                int num = PositionToItemIndex(Input.Click.Value.End);
                if (ItemClicked != null && num >= 0 && num < m_items.Count)
                {
                    ItemClicked(Items[num]);
                }
                SelectedIndex = num;
                if (SelectedIndex.HasValue && PlayClickSound)
                {
                    AudioManager.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f);
                }
            }
        }

        public override void Draw(DrawContext dc)
        {
            if (SelectedIndex.HasValue && SelectedIndex.Value >= m_firstVisibleIndex && SelectedIndex.Value <= m_lastVisibleIndex)
            {
                Vector2 vector = (Direction == LayoutDirection.Horizontal) ? new Vector2(SelectedIndex.Value * ItemSize - ScrollPosition, 0f) : new Vector2(0f, SelectedIndex.Value * ItemSize - ScrollPosition);
                FlatBatch2D flatBatch2D = dc.PrimitivesRenderer2D.FlatBatch(0, DepthStencilState.None);
                int count = flatBatch2D.TriangleVertices.Count;
                Vector2 v = (Direction == LayoutDirection.Horizontal) ? new Vector2(ItemSize, ActualSize.Y) : new Vector2(ActualSize.X, ItemSize);
                flatBatch2D.QueueQuad(vector, vector + v, 0f, SelectionColor * GlobalColorTransform);
                flatBatch2D.TransformTriangles(GlobalTransform, count);
            }
            base.Draw(dc);
        }

        public int PositionToItemIndex(Vector2 position)
        {
            Vector2 vector = ScreenToWidget(position);
            if (Direction == LayoutDirection.Horizontal)
            {
                return (int)((vector.X + ScrollPosition) / ItemSize);
            }
            return (int)((vector.Y + ScrollPosition) / ItemSize);
        }

        public void CreateListWidgets(float size)
        {
            // 优化版本：避免不必要的Children.Clear()
            CreateListWidgetsOptimized(size);
        }

        /// <summary>
        /// 优化的列表控件创建方法，避免闪烁
        /// </summary>
        private void CreateListWidgetsOptimized(float size)
        {
            if (m_items.Count <= 0)
            {
                if (Children.Count > 0)
                {
                    Children.Clear();
                }
                return;
            }

            // 计算可见范围
            int x = (int)MathUtils.Floor(ScrollPosition / ItemSize);
            int x2 = (int)MathUtils.Floor((ScrollPosition + size) / ItemSize);
            int newFirstVisibleIndex = MathUtils.Max(x, 0);
            int newLastVisibleIndex = MathUtils.Min(x2, m_items.Count - 1);

            // 暂时禁用这个优化，因为它会阻止服务器信息的更新
            // 对于服务器列表，我们需要确保状态、延迟等信息能够及时更新
            // 如果可见范围没有变化，尝试只更新内容而不重建
            /*
            if (newFirstVisibleIndex == m_firstVisibleIndex &&
                newLastVisibleIndex == m_lastVisibleIndex &&
                Children.Count == (m_lastVisibleIndex - m_firstVisibleIndex + 1))
            {
                // 检查是否需要更新控件内容
                bool needsContentUpdate = false;
                for (int i = 0; i < Children.Count; i++)
                {
                    int itemIndex = m_firstVisibleIndex + i;
                    if (itemIndex < m_items.Count)
                    {
                        var widget = Children[i];
                        var item = m_items[itemIndex];

                        // 如果Tag不匹配，说明数据已更改
                        if (widget.Tag != item)
                        {
                            needsContentUpdate = true;
                            break;
                        }
                    }
                }

                if (!needsContentUpdate)
                {
                    return; // 无需任何更新
                }

                // 只更新内容，不重建列表
                UpdateExistingWidgets();
                return;
            }
            */

            // 需要重建列表
            RebuildVisibleWidgets(newFirstVisibleIndex, newLastVisibleIndex);
        }

        /// <summary>
        /// 重建可见的控件
        /// </summary>
        private void RebuildVisibleWidgets(int newFirstVisibleIndex, int newLastVisibleIndex)
        {
            // 尝试重用现有控件以减少闪烁
            var existingWidgets = new Dictionary<object, Widget>();
            foreach (Widget child in Children)
            {
                if (child.Tag != null)
                {
                    existingWidgets[child.Tag] = child;
                }
            }

            Children.Clear();

            m_firstVisibleIndex = newFirstVisibleIndex;
            m_lastVisibleIndex = newLastVisibleIndex;

            // 重新添加需要显示的控件
            for (int i = m_firstVisibleIndex; i <= m_lastVisibleIndex; i++)
            {
                object obj = m_items[i];
                Widget value;

                // 首先尝试从现有控件中找到
                if (existingWidgets.TryGetValue(obj, out value))
                {
                    // 重用现有控件
                    existingWidgets.Remove(obj);
                }
                else if (!m_widgetsByIndex.TryGetValue(i, out value))
                {
                    // 创建新控件
                    value = ItemWidgetFactory(obj);
                    value.Tag = obj;
                    m_widgetsByIndex.Add(i, value);
                }

                Children.Add(value);
            }

#if NOGUI
            // 添加前 30 个控件到 Children（如果不在当前可见范围内）
            for (int i = 0; i < Math.Min(m_items.Count, 30); i++)
            {
                if (!Children.Contains(m_widgetsByIndex[i]))
                {
                    Children.Add(m_widgetsByIndex[i]);
                }
            }
#endif
        }

        /// <summary>
        /// 更新现有控件的内容而不重建列表
        /// </summary>
        private void UpdateExistingWidgets()
        {
            for (int i = 0; i < Children.Count; i++)
            {
                int itemIndex = m_firstVisibleIndex + i;
                if (itemIndex < m_items.Count)
                {
                    var widget = Children[i];
                    var item = m_items[itemIndex];

                    // 更新控件的Tag以反映新的数据
                    widget.Tag = item;

                    // 如果控件有更新方法，可以在这里调用
                    // 这里可以根据具体的控件类型进行更新
                }
            }
        }
    }
}
