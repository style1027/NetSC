using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;

using Game;
using Engine;
using Engine.Input;

namespace TerminalEntry
{
    class Program
    {
        private static TerminalLogSink logsink;
        private static List<Widget> interactives = new List<Widget>();
        private static int last_ls = -1;

        static void Main(string[] args)
        {
            Window.Frame += Initialize;
            Game.Program.Main();
        }

        private static void Initialize()
        {
            int frameNum = Time.FrameIndex;
            if (frameNum == 0)
            {
                Log.RemoveAllLogSinks();
                Log.AddLogSink(new GameLogSink());
                logsink = new TerminalLogSink(ProcessLine);
                Log.AddLogSink(logsink);
                ScreensManager.OnEnterScreen += OnEnterScreen;
                Window.Frame -= Initialize;
            }
        }

        private static void OnEnterScreen()
        {
            logsink.DropTask(last_ls);
            last_ls = logsink.TriggerCmd("ls", 6);
        }

        private static void ProcessLine(string line)
        {
            Command cmd = new Command(line);
            if (cmd.Name == null) return;

            Dialog d;
            string[] args;
            switch (cmd.Name)
            {
                case "click":
                    int first;
                    if (cmd.ReadArg(out first))
                    {
                        if (first < 0 || first >= interactives.Count)
                        {
                            Console.WriteLine("cannot find widget with index: " + first);
                        }
                        else
                        {
                            var widget = interactives[first];
                            logsink.QueueEvent(() => Click(widget));
                            //if (SetButtonClicked(widget, true))
                            //{
                            //}
                            //else if (widget is CheckboxWidget)
                            //{
                            //    var checkbox = widget as CheckboxWidget;
                            //    checkbox.m_clickableWidget.IsClicked = true;
                            //    checkbox.Update();
                            //}
                            //else if (cmd.ReadArg(out string s) && s.Length == 1 && SetListItemSelected(widget, s[0] - 'a'))
                            //{
                            //}
                            //else
                            //{
                            //    Console.WriteLine("failed");
                            //    return;
                            //}

                            //FindContainerInFocus().Update();
                            Console.WriteLine("success");
                            last_ls = logsink.TriggerCmd("ls", 6);
                        }
                    }
                    break;
                case "touch":
                    if (cmd.ReadArg(out first))
                    {
                        if (first < 0 || first >= interactives.Count)
                        {
                            Console.WriteLine("cannot find widget with index: " + first);
                        }
                        else
                        {
                            var widget = interactives[first];
                            Console.WriteLine(widget.ActualSize);
                            Console.WriteLine(widget.GlobalTransform.Translation);
                        }
                    }
                    break;
                case "text":
                    args = new string[2];
                    if (cmd.ReadArgs(args))
                    {
                        var widget = FindContainerInFocus().Children.Find<Widget>(args[0], false);
                        if (widget == null)
                        {
                            Console.WriteLine("cannot find text box with name: " + args[0]);
                        }
                        if (widget is TextBoxWidget)
                        {
                            (widget as TextBoxWidget).Text = args[1];
                            return;
                        }
                        Console.WriteLine("failed");
                    }
                    break;
                case "back":
                    FindContainerInFocus().Input.Back = true;
                    FindContainerInFocus().Update();
                    Console.WriteLine("success");
                    break;
                case "pws":
                    Console.WriteLine(ScreensManager.GetScreenName(ScreensManager.CurrentScreen));
                    break;
                case "ls":
                    if (FindDialog(out d))
                    {
                        Console.WriteLine(FindAllText(d));
                        ListInteractive(d.Children);
                    }
                    else
                    {
                        ListInteractive(FindContainerInFocus().Children);
                    }
                    break;
                //case "yes":
                //    if (FindDialog(out d))
                //    {
                //        var alert = d as AlertDialog;
                //        if (alert != null)
                //        {
                //            SetButtonClicked(alert.m_button1Widget, true);
                //            alert.Update();
                //            Console.WriteLine("success");
                //        }
                //        Console.WriteLine("failed");
                //    }
                //    break;
                //case "no":
                //    if (FindDialog(out d))
                //    {
                //        var alert = d as AlertDialog;
                //        if (alert != null)
                //        {
                //            SetButtonClicked(alert.m_button2Widget, true);
                //            alert.Update();
                //            Console.WriteLine("success");
                //        }
                //        Console.WriteLine("failed");
                //    }
                //    break;
                case "stop":
                    Window.Close();
                    break;
                default:
                    Console.WriteLine("unknown command: " + cmd.Name);
                    break;
            }
        }

        private static IEnumerator<TerminalLogSink.Task> Click(Widget widget)
        {
            var pos = widget.GlobalTransform.Translation.XY + widget.ActualSize / 2f;
            Touch.NextBeforeFrame = () => Touch.ProcessTouchPressed(0, pos);
            yield return null;
            Touch.NextBeforeFrame = () => Touch.ProcessTouchPressed(0, pos);
            yield return null;
            Touch.NextBeforeFrame = () => Touch.ProcessTouchReleased(0, pos);
        }

        private static bool SetListItemSelected(Widget widget, int num)
        {
            if (widget is ListPanelWidget)
            {
                var list = widget as ListPanelWidget;
                if (num >= 0 && num < list.m_items.Count)
                {
                    FireEvent(list, "ItemClicked", list.Items[num]);
                }
                list.SelectedIndex = num;
                return true;
            }
            return false;
        }

        private static ContainerWidget FindContainerInFocus()
        {
            if (FindDialog(out Dialog d))
            {
                return d;
            }
            if (ScreensManager.CurrentScreen != null)
            {
                return ScreensManager.CurrentScreen;
            }
            return ScreensManager.RootWidget;
        }

        private static bool SetButtonClicked(Widget widget, bool clicked)
        {
            if (widget is BevelledButtonWidget)
            {
                var button = widget as BevelledButtonWidget;
                button.m_clickableWidget.IsClicked = clicked;
                return true;
            }
            else if (widget is BitmapButtonWidget)
            {
                var button = widget as BitmapButtonWidget;
                button.m_clickableWidget.IsClicked = clicked;
                return true;
            }
            return false;
        }

        private static void ListInteractive(WidgetsList children)
        {
            interactives.Clear();
            foreach (var b in AllChildern(children))
            {
                if (!b.IsEnabled || !b.IsVisible) continue;
                if (b is ButtonWidget)
                {
                    Console.WriteLine($"[{interactives.Count}] {FindAllText(b)} : Button");
                    interactives.Add(b);
                }
                else if (b is CheckboxWidget)
                {
                    Console.Write($"[{interactives.Count}] {FindAllText(b)} : Checkbox");
                    if ((b as CheckboxWidget).IsChecked)
                    {
                        Console.WriteLine(" (Selected)");
                    }
                    else
                    {
                        Console.WriteLine();
                    }
                    interactives.Add((b as CheckboxWidget).m_clickableWidget);
                }
                else if (b is ListPanelWidget)
                {
                    Console.WriteLine($"{b.Name} : ListPanel");
                    var list = b as ListPanelWidget;
                    int i = 0;
                    foreach (var c in list.m_widgetsByIndex)
                    {
                        Console.WriteLine($"[{interactives.Count}]:\n{FindAllText(c.Value)}");
                        if (list.SelectedIndex == c.Key)
                        {
                            Console.WriteLine(" (Selected)");
                        }
                        else
                        {
                            Console.WriteLine();
                        }
                        i++;
                        interactives.Add(c.Value);
                    }
                }
                else if (b is TextBoxWidget)
                {
                    Console.WriteLine($"[{interactives.Count}] {FindAllText(b)} ({(b as TextBoxWidget).Text}) : TextBox");
                    interactives.Add(b);
                }
            }
        }

        private static bool FindDialog(out Dialog dialog)
        {
            dialog = DialogsManager.Dialogs.LastOrDefault();
            return dialog != null;
        }

        private static IEnumerable<Widget> AllChildern(WidgetsList widgets)
        {
            int num = 0;
            foreach (var w in widgets)
            {
                num++;
                if (w.Name == null)
                    w.Name = w.ParentWidget.Name == null ? "" : w.ParentWidget.Name + num;
                yield return w;
                var container = w as ContainerWidget;
                if (container != null)
                {
                    foreach (var w2 in container.AllChildren)
                    {
                        num++;
                        if (w2.Name == null)
                            w2.Name = w2.ParentWidget.Name == null ? "" : w2.ParentWidget.Name + num;
                        yield return w2;
                    }
                }
            }
        }

        private static string FindAllText(Widget w)
        {
            if (w is LabelWidget)
            {
                return (w as LabelWidget).Text;
            }
            bool flag = false;
            string res = "";
            if (w is ContainerWidget)
            {
                foreach (var w2 in (w as ContainerWidget).AllChildren)
                {
                    if (w2 is LabelWidget)
                    {
                        if (flag) res += '\n';
                        res += (w2 as LabelWidget).Text;
                        flag = true;
                    }
                }
            }
            if (string.IsNullOrEmpty(res) || res == "...") return w.Name;
            return res;
        }

        public static void FireEvent(object obj, string eventName, params object[] eventParams)
        {
            MulticastDelegate eventDelagate =
                  (MulticastDelegate)obj.GetType().GetField(eventName,
                   BindingFlags.Instance | BindingFlags.Public |
                   BindingFlags.NonPublic).GetValue(obj);

            Delegate[] delegates = eventDelagate.GetInvocationList();

            foreach (Delegate dlg in delegates)
            {
                dlg.Method.Invoke(dlg.Target, eventParams);
            }
        }

        private class Command
        {
            int currentIndex = 0;
            string[] args;

            public readonly string Name;

            public Command(string str)
            {
                args = str.Split(new char[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                ReadArg(out Name);
            }

            public bool ReadArg(out int res)
            {
                string str;
                if (ReadArg(out str))
                {
                    try
                    {
                        res = int.Parse(str);
                        return true;
                    }
                    catch
                    {
                    }
                }
                res = 0;
                return false;
            }

            public bool ReadArg(out string res)
            {
                if (currentIndex < args.Length)
                {
                    res = args[currentIndex].Trim();
                    currentIndex++;
                    return true;
                }
                res = null;
                return false;
            }

            public bool ReadArgs(string[] ress, bool printError = true)
            {
                for (int i = 0; i < ress.Length; i++)
                {
                    if (!ReadArg(out ress[i]))
                    {
                        if (printError) Console.WriteLine("{0} expected {1} arguments", Name, ress.Length);
                        return false;
                    }
                }
                return true;
            }
        }
    }
}
