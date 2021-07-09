using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
            bool EnteBefore = false;
            bool EnterContent = false;
            bool EnterEnd = false;
            bool EnterEndEnd = false;
            int BP = 0;
            List<Item> items = new List<Item>();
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
                if (item != null) {
                    item.SetBeforeText(text.Substring(BP, text.Length - BP));
                    items.Add(item);
                }
            }


            AutoCanvasWidget autoCanvasWidget = new AutoCanvasWidget();
            foreach (Item item2 in items)
            {
                LabelWidget labelWidget = new LabelWidget() { Text = item2.BeforeText, FontScale = 0.5f };
                autoCanvasWidget.Add(labelWidget);
                if (!string.IsNullOrEmpty(item2.Name))
                {
                    switch (item2.Name)
                    {
                        case "color":
                            LabelWidget labelWidget2 = new LabelWidget() { Text = item2.Content, Color = Engine.Color.White, FontScale = 0.5f };
                            if (colorMap.TryGetValue(item2.Value.ToLower(), out Engine.Color color))
                            {
                                labelWidget2.Color = color;
                            }
                            autoCanvasWidget.Add(labelWidget2);
                            break;
                        case "emoji":

                            break;
                    }
                }

            }
            return autoCanvasWidget;
        }

        static SimpleTextParse()
        {
            Type type = typeof(Engine.Color);
            Engine.Color color = new Engine.Color();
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
