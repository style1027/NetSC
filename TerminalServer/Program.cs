using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;

using Game;
using Engine;

namespace TerminalEntry
{
    class Program
    {
        private static StringBuilder consoleIn = new StringBuilder();

        static void Main(string[] args)
        {
            Window.Frame += ReadLineAsync;
            Window.Frame += Initialize;
            Game.Program.Main();
        }

        private static void Initialize()
        {
            int frameNum = Time.FrameIndex;
            if (frameNum == 0)
            {
                Log.AddLogSink(new ConsoleLogSink());
                Window.Frame -= Initialize;
            }
        }

        private static void ReadLineAsync()
        {
            if (Console.KeyAvailable)
            {
                ConsoleKeyInfo c = Console.ReadKey();
                if (c.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    ProcessLine(consoleIn.ToString());
                    consoleIn.Clear();
                    Console.Write("> ");
                }
                if (c.Key == ConsoleKey.Backspace)
                {
                    if (consoleIn.Length > 0)
                    {
                        Console.Write(' ');
                        Console.SetCursorPosition(Console.CursorLeft - 1, Console.CursorTop);
                        consoleIn.Remove(consoleIn.Length - 1, 1);
                    }
                }
                else
                {
                    consoleIn.Append(c.KeyChar);
                }
            }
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
                    args = new string[1];
                    if (cmd.ReadArgs(args))
                    {
                        var widget = FindContainerInFocus().Children.Find<Widget>(args[0], false);
                        if (widget == null)
                        {
                            Console.WriteLine("cannot find button with name: " + args[0]);
                        }
                        else
                        {
                            if (SetButtonClicked(widget, true))
                            {
                            }
                            else if (widget is CheckboxWidget)
                            {
                                var checkbox = widget as CheckboxWidget;
                                checkbox.m_clickableWidget.IsClicked = true;
                                checkbox.Update();
                            }
                            else
                            {
                                Console.WriteLine("failed");
                            }

                            FindContainerInFocus().Update();
                            Console.WriteLine("success");
                        }
                    }
                    break;
                case "select":
                    args = new string[1];
                    if (cmd.ReadArgs(args))
                    {
                        var widget = FindContainerInFocus().Children.Find<Widget>(args[0], false);
                        if (widget == null)
                        {
                            Console.WriteLine("cannot find list with name: " + args[0]);
                        }
                        if (widget is ListPanelWidget)
                        {
                            var list = widget as ListPanelWidget;
                            int num;
                            if (cmd.ReadArg(out num))
                            {
                                if (num >= 0 && num < list.m_items.Count)
                                {
                                    FireEvent(list, "ItemClicked", list.Items[num]);
                                }
                                list.SelectedIndex = num;

                                FindContainerInFocus().Update();
                                Console.WriteLine("success");
                                return;
                            }
                        }
                        Console.WriteLine("failed");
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
                case "yes":
                    if (FindDialog(out d))
                    {
                        var alert = d as AlertDialog;
                        if (alert != null)
                        {
                            SetButtonClicked(alert.m_button1Widget, true);
                            alert.Update();
                            Console.WriteLine("success");
                        }
                        Console.WriteLine("failed");
                    }
                    break;
                case "no":
                    if (FindDialog(out d))
                    {
                        var alert = d as AlertDialog;
                        if (alert != null)
                        {
                            SetButtonClicked(alert.m_button2Widget, true);
                            alert.Update();
                            Console.WriteLine("success");
                        }
                        Console.WriteLine("failed");
                    }
                    break;
                case "stop":
                    Window.Close();
                    break;
                default:
                    Console.WriteLine("unknown command: " + cmd.Name);
                    break;
            }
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
            foreach (var b in AllChildern(children))
            {
                if (!b.IsEnabled || !b.IsVisible) continue;
                if (b is ButtonWidget)
                {
                    Console.WriteLine("{0} ({1}) : Button", b.Name, FindAllText(b));
                }
                else if (b is CheckboxWidget)
                {
                    Console.Write("{0} ({1}) : Checkbox", b.Name, FindAllText(b));
                    if ((b as CheckboxWidget).IsChecked)
                    {
                        Console.WriteLine(" (Selected)");
                    }
                    else
                    {
                        Console.WriteLine();
                    }
                }
                else if (b is ListPanelWidget)
                {
                    Console.WriteLine("{0} : ListPanel", b.Name);
                    var list = b as ListPanelWidget;
                    foreach (var c in list.m_widgetsByIndex)
                    {
                        Console.WriteLine("{0}:\n{1}", c.Key, FindAllText(c.Value));
                        if (list.SelectedIndex == c.Key)
                        {
                            Console.WriteLine(" (Selected)");
                        }
                        else
                        {
                            Console.WriteLine();
                        }
                    }
                }
                else if (b is TextBoxWidget)
                {
                    Console.WriteLine("{0} ({1}) : TextBox", b.Name, (b as TextBoxWidget).Text);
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
                string name = null;
                ReadArg(ref name);
                if (name == null)
                {
                    Name = null;
                }
                else
                {
                    Name = name.Trim();
                }
            }

            public bool ReadArg(out int res)
            {
                string str = null;
                if (ReadArg(ref str))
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

            public bool ReadArg(ref string res)
            {
                if (currentIndex < args.Length)
                {
                    res = args[currentIndex].Trim();
                    currentIndex++;
                    return true;
                }
                return false;
            }

            public bool ReadArgs(string[] ress, bool printError = true)
            {
                for (int i = 0; i < ress.Length; i++)
                {
                    if (!ReadArg(ref ress[i]))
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
