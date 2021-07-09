using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{

    public class Item {
        //前置内容
        public string BeforeText;
        //标签
        public string Name;
        //内容
        public string Content;
        //缓存
        public StringBuilder Caches=new StringBuilder();
        //属性
        public string Value;

        public void SetName(string name) {
            string[] vs = name.Split(new char[] { '=' }, StringSplitOptions.None);
            if (vs.Length == 2)
            {
                Name = vs[0];
                Value = vs[1];
            }
            else {
                Name = name;
            }
        }

        public void SetContent(string text) {
            Content = Format(text);
        }
        public void SetBeforeText(string text) {
            BeforeText = Format(text);

        }

        public string Format(string text) {
            if (text == null) return string.Empty;
            return text.Replace("\\<","<").Replace("\\>", ">").Replace("\\\\","\\");
        
        }
    }



    public class SimpleTextParse
    {
        public static Dictionary<string, Engine.Color> colorMap = new Dictionary<string, Engine.Color>();
        public static void Parse(string text, List<Item> items = null)
        {
            bool EnteBefore = false;
            bool EnterContent = false;
            bool EnterEnd = false;
            bool EnterEndEnd = false;
            int BP = 0;
            if (items == null) items = new List<Item>();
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
                                item.SetContent (item.Caches.ToString());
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
                item.SetBeforeText(text.Substring(BP, text.Length - BP));
                items.Add(item);
            }

        }

        static SimpleTextParse() {
            Type type = typeof(Engine.Color);
            Engine.Color color = new Engine.Color();
            foreach (System.Reflection.FieldInfo fieldInfo in type.GetFields()) {
                if (fieldInfo.IsStatic) {
                    colorMap.Add(fieldInfo.Name,(Engine.Color)fieldInfo.GetValue(color));
                }
            }
        
        }
        public static AutoCanvasWidget ToWidget(List<Item> items) {
            AutoCanvasWidget autoCanvasWidget = new AutoCanvasWidget();
            foreach (Item item in items) {
                LabelWidget labelWidget = new LabelWidget() { Text = item.BeforeText, FontScale = 0.5f };
                autoCanvasWidget.Children.Add(labelWidget);
                if (string.IsNullOrEmpty(item.Name)) {
                    switch (item.Name) {
                        case "color":
                            LabelWidget labelWidget2 = new LabelWidget() { Text = item.Content, Color = Engine.Color.White, FontScale = 0.5f };
                            if (colorMap.TryGetValue(item.Value.ToLower(), out Engine.Color color)) {
                                labelWidget2.Color = color;
                            }
                            autoCanvasWidget.Children.Add(labelWidget2);
                            break;
                        case "emoji": 
                            
                            break;                    
                    }
                }
            
            }
            return autoCanvasWidget;
        }

        public static void Test() {
            string t = "第\\<\\>阿萨还是<color=red>暗杀</color>niuasahg<color=green>img</color>panjhugasd<test>比较卡视角</test>克拉斯卡";
            List<Item> items = new List<Item>();
            Parse(t,items);
        }
    }
}
