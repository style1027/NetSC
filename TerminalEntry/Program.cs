using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using Game;
using Engine;
using Engine.Input;
using System.Runtime.InteropServices;

namespace TerminalEntry
{
    class Program
    {
        private static TerminalLogSink term;
        private static List<Widget> interactives = new List<Widget>();
        private static int last_ls = -1;
        public delegate bool ControlCtrlDelegate(int CtrlType);
        [DllImport("kernel32.dll")]
        private static extern bool SetConsoleCtrlHandler(ControlCtrlDelegate HandlerRoutine, bool Add);
        private static ControlCtrlDelegate cancelHandler = new ControlCtrlDelegate(HandlerRoutine);
        public static bool IsWindows() {
            string os = Environment.OSVersion.Platform.ToString();
            if (os.ToLower().Contains("win")) return true;
            return false;
        }
        public static bool HandlerRoutine(int CtrlType)
        {
            ProcessExit();
            return false;
        }

        static void Main(string[] args)
        {
            if (IsWindows())
            {
                SetConsoleCtrlHandler(cancelHandler, true);
            }
            else
            {
                Console.CancelKeyPress += new ConsoleCancelEventHandler((a,b)=> { ProcessExit(); });
            }
            ScreensManager.OnEnterScreen += OnEnterScreen;
            Window.Frame += Initialize;
            Game.Program.Main();
        }

        private static void ProcessExit()
        {
            Console.WriteLine("stopping server...");
            if (ScreensManager.CurrentScreen != null)
            {
                ScreensManager.CurrentScreen.Leave();
            }
            Window.Close();
        }

        private static void Initialize()
        {
            int frameNum = Time.FrameIndex;
            if (frameNum == 0)
            {
                Log.RemoveAllLogSinks();
                Log.AddLogSink(new GameLogSink());
                term = new TerminalLogSink(ProcessLine, ProcessExit);
                Log.AddLogSink(term);
                Window.Frame -= Initialize;
            }
        }

        private static void OnEnterScreen()
        {
            term.DropTask(last_ls);
            last_ls = term.TriggerCmd("ls", 20);
        }

        private static void ProcessLine(string line)
        {
            if (int.TryParse(line, out int res))
            {
                line = $"click {line}";
            }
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
                            term.QueueEvent(() => Click(widget));
                            Console.WriteLine("success");
                            last_ls = term.TriggerCmd("ls", 6);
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
                        Widget widget;
                        if (int.TryParse(args[0], out int i))
                        {
                            if (i < 0 || i >= interactives.Count)
                            {
                                Console.WriteLine("cannot find widget with index: " + i);
                                return;
                            }
                            else
                            {
                                widget = interactives[i];
                            }
                        }
                        else
                        {
                            widget = FindContainerInFocus().Children.Find<Widget>(args[0], false);
                            if (widget == null)
                            {
                                Console.WriteLine("cannot find text box with name: " + args[0]);
                                return;
                            }
                        }
                        if (widget is TextBoxWidget)
                        {
                            (widget as TextBoxWidget).Text = args[1];
                        }
                        else
                        {
                            Console.WriteLine("failed");
                        }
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
                case "stop":
                    ProcessExit();
                    break;
                case "say":
                    var msg = cmd.GetRest();
                    if (!string.IsNullOrEmpty(msg))
                    {
                        if (GameManager.Project != null)
                        {
                            GameManager.Project.FindSubsystem<SubsystemGameWidgets>().AddMessage("[Server] " + msg);
                        }
                    }
                    break;
                case "players":
                    if (GameManager.Project != null)
                    {
                        foreach (var pd in GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData)
                        {
                            Console.WriteLine(pd.Name);
                        }
                    }
                    break;
#if NETSTAT
                case "netstat":
                    {
                        int cycles;
                        if (!cmd.ReadArg(out cycles) || cycles < 1)
                        {
                            cycles = 1;
                        }
                        Game.NetWork.CommonLib.Net.CollectNetStat((uint)cycles);
                        Log.Information("Collecting net status...");
                        break;
                    }
#endif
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
            Touch.NextBeforeFrame = () => Touch.ProcessTouchReleased(0, pos);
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
                        Console.WriteLine("  [√]");
                    }
                    else
                    {
                        Console.WriteLine("  [ ]");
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
                            Console.WriteLine("  [√]");
                        }
                        else
                        {
                            Console.WriteLine("  [ ]");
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

            public string GetRest()
            {
                var res = new StringBuilder();
                while (currentIndex < args.Length)
                {
                    res.Append(args[currentIndex].Trim());
                    res.Append(' ');
                    currentIndex++;
                }
                return res.ToString();
            }
        }
    }
}
