using Engine;
using Engine.Graphics;
using Engine.Serialization;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Text;

namespace Game
{
    public class AutoCanvasWidget : CanvasWidget
    {
        public static Dictionary<string, Color> colorMap = new Dictionary<string, Color>();

        static AutoCanvasWidget()
        {
            Type type = typeof(Color);
            var color = new Color();
            foreach (System.Reflection.FieldInfo fieldInfo in type.GetFields())
            {
                if (fieldInfo.IsStatic)
                {
                    colorMap.Add(fieldInfo.Name.ToLower(), (Color)fieldInfo.GetValue(color));
                }
            }
        }

        public string Text;
        //缓存
        private StringBuilder Caches = new StringBuilder();

        public string ContentText
        {
            get
            {
                return Text;
            }
            set
            {

                RenderItems.Clear();
                Caches.Clear();
                Text = value;
                try
                {
                    bool EnteBefore = false;
                    bool EnterContent = false;
                    bool EnterEnd = false;
                    bool EnterEndEnd = false;
                    int BP = 0;
                    Item item = null;
                    for (int i = 0; i < Text.Length; i++)
                    {
                        char c = Text[i];
                        switch (c)
                        {
                            case '<':
                                if (EnteBefore == false)
                                {
                                    if (EnterContent)
                                    {
                                        item.SetContent(Caches.ToString());
                                        EnterContent = false;
                                        EnterEnd = true;
                                        Caches.Clear();
                                    }
                                    else
                                    {
                                        //开始提取标签
                                        EnteBefore = true;
                                        item = new Item();
                                        //提取之前的内容
                                        string tmpa = Text.Substring(BP, i - BP);
                                        BP = i + 1;
                                        item.SetBeforeText(tmpa);

                                    }
                                }
                                else
                                {
                                    throw new Exception("Invalid char " + c + " at position " + i);
                                }
                                break;
                            case '\\'://转移<>字符
                                i += 1;
                                break;
                            case '>'://提取标签里面的内容
                                if (EnteBefore)
                                {
                                    string tmpa = Text.Substring(BP, i - BP);
                                    item.SetName(tmpa);
                                    EnteBefore = false;
                                    EnterContent = true;
                                }
                                else
                                {
                                    if (EnterEndEnd)
                                    {
                                        string check = Caches.ToString();
                                        Caches.Clear();
                                        RenderItems.Add(item);
                                        EnterEnd = false;
                                        EnterEndEnd = false;
                                        BP = i + 1;
                                        if (item.TagName != check)
                                        {
                                            throw new Exception("Invalid element " + check + " <> " + item.TagName);
                                        }
                                        item = new Item();

                                    }
                                    else
                                    {

                                        throw new Exception("Invalid char " + c + " at position " + i);
                                    }

                                }
                                break;
                            default:
                                if (EnterContent)
                                {
                                    Caches.Append(c);
                                }
                                if (EnterEnd)
                                {
                                    if (EnterEndEnd)
                                    {
                                        Caches.Append(c);
                                    }
                                    else
                                    {
                                        if (c != '/')
                                        {
                                            throw new Exception("Invalid char " + c + " at position " + i);
                                        }
                                        else
                                        {
                                            BP = i + 1;
                                            EnterEndEnd = true;
                                        }
                                    }
                                }
                                break;
                        }
                    }
                    if (BP != Text.Length)
                    {
                        item = new Item();
                        item.SetBeforeText(Text.Substring(BP, Text.Length - BP));
                        RenderItems.Add(item);
                    }
                    if (EnteBefore || EnterContent || EnterEnd || EnterEndEnd)
                    {
                        throw new Exception("Invalid element start or end");
                    }
                    ParseSuccess = true;
                }
                catch
                {
                    RenderItems.Clear();
                    ParseSuccess = false;
                    RenderItems.Add(new Item() { BeforeText = Text });
                }
                ApplyRenderItems();

            }
        }

        public class Item
        {
            //前置内容
            public string BeforeText = string.Empty;
            //标签
            public string TagName = string.Empty;
            //内容
            public string Content = string.Empty;
            //属性值
            public string Value = string.Empty;

            public void SetName(string name)
            {
                string[] vs = name.Split(new char[] { '=' }, StringSplitOptions.None);
                if (vs.Length == 2)
                {
                    TagName = vs[0];
                    Value = vs[1];
                }
                else
                {
                    TagName = name;
                }
            }

            public void SetContent(string text)
            {
                Content = Format(text);
            }
            public void SetBeforeText(string text)
            {
                BeforeText = Format(text);

            }

            public string Format(string text)
            {
                if (text == null) return string.Empty;
                return text.Replace("\\<", "<").Replace("\\>", ">").Replace("\\\\", "\\");

            }

            public override string ToString()
            {
                if (string.IsNullOrEmpty(TagName))
                {
                    return BeforeText;
                }
                else
                {
                    if (string.IsNullOrEmpty(Value))
                    {
                        return string.Format("{3}<{0}>{1}</{2}>", TagName, Content, TagName, BeforeText);
                    }
                    else return string.Format("{4}<{0}={3}>{1}</{2}>", TagName, Content, TagName, Value, BeforeText);
                }
            }
        }

        public List<Item> RenderItems = new List<Item>();

        public bool ParseSuccess { get; set; }

        public AutoCanvasWidget()
        {
        }
        public void Add(Widget widget)
        {
            Children.Add(widget);
        }

        public void Remove(Widget widget)
        {
            Children.Remove(widget);
        }

        public string RemoveEndChar()
        {
            if (RenderItems.Count > 0)
            {
                var item = RenderItems[RenderItems.Count - 1];
                if (string.IsNullOrEmpty(item.TagName))
                {
                    item.BeforeText = item.BeforeText.Remove(item.BeforeText.Length - 1, 1);
                    if (item.BeforeText.Length == 0) RenderItems.Remove(item);
                }
                else
                {
                    if (!string.IsNullOrEmpty(item.BeforeText))
                    {
                        item.TagName = string.Empty;
                        item.Content = string.Empty;
                        item.Value = string.Empty;
                    }
                    else RenderItems.Remove(item);
                }
            }
            Caches.Clear();
            foreach (var c in RenderItems) Caches.Append(c.ToString());
            ApplyRenderItems();
            return Caches.ToString();
        }

        public void ApplyRenderItems()
        {
            Children.Clear();
            foreach (Item item2 in RenderItems)
            {
                var labelWidget = new LabelWidget() { Text = item2.BeforeText, Margin = new Vector2(0, -5), FontScale = 1f, WordWrap = true, };
                AddChildren(labelWidget);
                if (!string.IsNullOrEmpty(item2.TagName))
                {
                    switch (item2.TagName)
                    {
                        case "c":
                            var labelWidget2 = new LabelWidget() { Text = item2.Content, Margin = new Vector2(0, -5), Color = Color.White, FontScale = 1f, WordWrap = true };
                            if (colorMap.TryGetValue(item2.Value.ToLower(), out Color color))
                            {
                                labelWidget2.Color = color;
                            }
                            else
                            {
                                Engine.Serialization.HumanReadableConverter.TryConvertFromString(typeof(Color), item2.Content, out object result);
                                if (result != null)
                                {
                                    Color color1 = (Color)result;
                                    labelWidget2.Color = color1;
                                }
                            }
                            AddChildren(labelWidget2);
                            break;
                        case "em":
                            int.TryParse(item2.Content, out int id);
                            id = MathUtils.Clamp(id, 10, 90);
                            var rectangle = new RectangleWidget();
                            rectangle.Size = new Vector2(24f);
                            rectangle.VerticalAlignment = WidgetAlignment.Far;
                            rectangle.HorizontalAlignment = WidgetAlignment.Center;
                            rectangle.FillColor = Color.White;
                            rectangle.OutlineColor = Color.Transparent;
                            rectangle.Subtexture = new Subtexture(ContentManager.Get<Texture2D>("Textures/emojis/" + id), Vector2.Zero, Vector2.One);
                            AddChildren(rectangle);
                            break;
                        case "b":
                            int id2 = 0;
                            int.TryParse(item2.Content, out id2);
                            //修正会被方块遮挡问题
                            var block = new BlockIconWidget() { VerticalAlignment = WidgetAlignment.Center, Depth = 0 };
                            block.Size = new Vector2(24f);
                            block.Value = Terrain.ExtractContents(id2);
                            AddChildren(block);
                            break;
                            /*
                        case "p":
                            labelWidget2 = new LabelWidget() { Text = $"*位置*", Margin = new Vector2(0, -5), Color = Color.SkyBlue, FontScale = 1f, WordWrap = true };
                            var clickWidget = new ClickableWidget();
                            var c = new CanvasWidget() { Size = new Vector2(82                     , 32) };
                            c.AddChildren(clickWidget);
                            c.AddChildren(labelWidget2);
                            events.Add(clickWidget, () => {
                                var pp = HumanReadableConverter.ConvertFromString<Vector3>(item2.Content);
                                if (CommonLib.MainPlayer != null) CommonLib.MainPlayer.ComponentBody.Position = pp;
                            });
                            AddChildren(c);
                            break;
                            */
                        default:
                            labelWidget2 = new LabelWidget() { Text = item2.Content, Margin = new Vector2(0, -5), Color = Color.White, FontScale = 1f, WordWrap = true };
                            AddChildren(labelWidget2);
                            break;
                    }
                }

            }

        }
        public Dictionary<ClickableWidget, Action> events = new Dictionary<ClickableWidget, Action>();
        public override void Update()
        {
            foreach (var item in events)
            {
                if (item.Key.IsClicked)
                {
                    item.Value?.Invoke();
                }
            }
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
                    if (currentX + child.DesiredSize.X > parentAvailableSize.X)
                    {
                        currentY += currentLineHeight;
                        currentX = 0f;
                        currentLineHeight = MathUtils.Max(0f, child.DesiredSize.Y);
                    }
                    currentX += child.DesiredSize.X;
                }
            }
            DesiredSize = new Vector2(currentX, currentY + currentLineHeight);
            Size = DesiredSize;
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
