using System;
using System.Collections.Generic;
using System.Text;
using Engine;
using Engine.Graphics;
namespace Game
{


    public class SimpleTextParse
    {
        public class Item
        {
            //前置内容
            public string BeforeText;
            //标签
            public string Name;
            //内容
            public string Content;
            //缓存
            public StringBuilder Caches = new StringBuilder();
            //属性
            public string Value;

            public void SetName(string name)
            {
                string[] vs = name.Split(new char[] { '=' }, StringSplitOptions.None);
                if (vs.Length == 2)
                {
                    Name = vs[0];
                    Value = vs[1];
                }
                else
                {
                    Name = name;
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
        }

        public static Dictionary<string, Engine.Color> colorMap = new Dictionary<string, Engine.Color>();

        public static AutoCanvasWidget Parse(string text)
        {
            var autoCanvasWidget = new AutoCanvasWidget();
            autoCanvasWidget.Size = new Vector2(660, 180);
            try
            {
                bool EnteBefore = false;
                bool EnterContent = false;
                bool EnterEnd = false;
                bool EnterEndEnd = false;
                int BP = 0;
                var items = new List<Item>();
                Item item = null;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    switch (c)
                    {
                        case '<':
                            if (EnteBefore == false)
                            {
                                if (EnterContent)
                                {
                                    item.SetContent(item.Caches.ToString());
                                    EnterContent = false;
                                    EnterEnd = true;
                                    item.Caches.Clear();
                                }
                                else
                                {
                                    //开始提取标签
                                    EnteBefore = true;
                                    item = new Item();
                                    //提取之前的内容
                                    string tmpa = text.Substring(BP, i - BP);
                                    BP = i + 1;
                                    item.SetBeforeText(tmpa);

                                }
                            }
                            else
                            {
                                throw new Exception("invalid char " + c + " at position " + i);
                            }
                            break;
                        case '\\'://转移<>字符
                            i += 1;
                            break;
                        case '>'://提取标签里面的内容
                            if (EnteBefore)
                            {
                                string tmpa = text.Substring(BP, i - BP);
                                item.SetName(tmpa);
                                EnteBefore = false;
                                EnterContent = true;
                            }
                            else
                            {
                                if (EnterEndEnd)
                                {
                                    string check = item.Caches.ToString();
                                    item.Caches.Clear();
                                    items.Add(item);
                                    EnterEnd = false;
                                    EnterEndEnd = false;
                                    BP = i + 1;
                                    if (item.Name != check)
                                    {
                                        throw new Exception("invalid element " + check + " <> " + item.Name);
                                    }
                                    item = new Item();

                                }
                                else
                                {

                                    throw new Exception("invalid char " + c + " at position " + i);
                                }

                            }
                            break;
                        default:
                            if (EnterContent)
                            {
                                item.Caches.Append(c);
                            }
                            if (EnterEnd)
                            {
                                if (EnterEndEnd)
                                {
                                    item.Caches.Append(c);
                                }
                                else
                                {
                                    if (c != '/')
                                    {
                                        throw new Exception("invalid char " + c + " at position " + i);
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
                if (BP != text.Length)
                {
                    item = new Item();
                    item.SetBeforeText(text.Substring(BP, text.Length - BP));
                    items.Add(item);
                }
                foreach (Item item2 in items)
                {
                    var labelWidget = new LabelWidget() { Text = item2.BeforeText, FontScale = 1f, WordWrap = true };
                    autoCanvasWidget.Add(labelWidget);
                    if (!string.IsNullOrEmpty(item2.Name))
                    {
                        switch (item2.Name)
                        {
                            case "c":
                                var labelWidget2 = new LabelWidget() { Text = item2.Content, Color = Color.White, FontScale = 1f, WordWrap = true ,VerticalAlignment=WidgetAlignment.Center};
                                if (colorMap.TryGetValue(item2.Value.ToLower(), out Color color))
                                {
                                    labelWidget2.Color = color;
                                }
                                else {
                                    Engine.Serialization.HumanReadableConverter.TryConvertFromString(typeof(Color),item2.Content,out object result);                                    
                                    Color color1 = (Color)result;
                                    labelWidget2.Color = color1;
                                }
                                autoCanvasWidget.Add(labelWidget2);
                                break;
                            case "em":
                                int.TryParse(item2.Content, out int id);
                                id = MathUtils.Clamp(id, 10, 90);
                                var rectangle = new RectangleWidget();
                                rectangle.Size = new Vector2(28f);
                                rectangle.VerticalAlignment = WidgetAlignment.Far;
                                rectangle.HorizontalAlignment = WidgetAlignment.Center;
                                rectangle.FillColor = Color.White;
                                rectangle.OutlineColor = Color.Transparent;
                                rectangle.Subtexture = new Subtexture(ContentManager.Get<Texture2D>("Textures/emojis/" + id), Vector2.Zero, Vector2.One);
                                autoCanvasWidget.Add(rectangle);
                                break;
                            case "b":
                                int.TryParse(item2.Content, out int id2);
                                var block = new BlockIconWidget();
                                block.Size = new Vector2(24f);
                                block.Value = id2;
                                autoCanvasWidget.Children.Add(block);
                                break;
                            case "position":

                                break;
                        }
                    }

                }
            }
            catch  {
                autoCanvasWidget.Children.Add(new LabelWidget() { FontScale = 1f, Text = text, WordWrap = true ,HorizontalAlignment=WidgetAlignment.Center});
            }
            return autoCanvasWidget;
        }

        static SimpleTextParse()
        {
            Type type = typeof(Engine.Color);
            var color = new Engine.Color();
            foreach (System.Reflection.FieldInfo fieldInfo in type.GetFields())
            {
                if (fieldInfo.IsStatic)
                {
                    colorMap.Add(fieldInfo.Name.ToLower(), (Engine.Color)fieldInfo.GetValue(color));
                }
            }

        }

        public static void Test()
        {
        }
    }


}
