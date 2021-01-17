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

            string[] args;
            switch (cmd.Name)
            {
                case "click":
                    args = new string[1];
                    if (cmd.ReadArgs(args))
                    {
                        var widget = ScreensManager.CurrentScreen.Children.Find<Widget>(args[0], false);
                        if (widget == null)
                        {
                            Console.WriteLine("cannot find button with name: " + args[0]);
                        }
                        else
                        {
                            if (widget is BevelledButtonWidget)
                            {
                                var button = widget as BevelledButtonWidget;
                                button.m_clickableWidget.IsClicked = true;
                            } 
                            else if (widget is BitmapButtonWidget)
                            {
                                var button = widget as BitmapButtonWidget;
                                button.m_clickableWidget.IsClicked = true;
                            }
                            else if (widget is CheckboxWidget)
                            {
                                var checkbox = widget as CheckboxWidget;
                                checkbox.m_clickableWidget.IsClicked = true;
                            }
                            else
                            {
                                Console.WriteLine("failed");
                            }

                            Console.WriteLine("success");
                            ScreensManager.CurrentScreen.Update();
                        }
                    }
                    break;
                case "press":
                    args = new string[1];
                    if (cmd.ReadArgs(args))
                    {

                    }
                    break;
                case "pws":
                    Console.WriteLine(ScreensManager.GetScreenName(ScreensManager.CurrentScreen));
                    break;
                case "ls":
                    foreach (var b in AllChildern(ScreensManager.CurrentScreen.Children))
                    {
                        if (b is ButtonWidget || b is CheckboxWidget)
                        {
                            Console.WriteLine(b.Name);
                        }
                    }
                    break;
                default:
                    Console.WriteLine("unknown command: " + cmd.Name);
                    break;
            }
        }

        private static IEnumerable<Widget> AllChildern(WidgetsList widgets)
        {
            foreach (var w in widgets)
            {
                if (w.Name != null)
                    yield return w;
                var container = w as ContainerWidget;
                if (container != null)
                {
                    foreach (var w2 in AllChildern(container.Children))
                    {
                        yield return w2;
                    }
                }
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
                Name = name;
            }

            public bool ReadArg(ref string res)
            {
                if (currentIndex < args.Length)
                {
                    res = args[currentIndex];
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
