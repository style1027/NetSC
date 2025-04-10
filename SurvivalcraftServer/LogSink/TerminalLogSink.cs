using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Engine;
using SurvivalcraftServer.Utils;

namespace SurvivalcraftServer.LogSink;

public class TerminalLogSink : ILogSink
{
    private const string lineStart = "> ";
    private StringBuilder consoleIn = new StringBuilder();
    private bool isInputHidden = false;
    private Queue<Task> tasks = new Queue<Task>();

    private Action<string> ProcessLine;
    private Action OnInputClosed;
    private DropOutList<string> history = new DropOutList<string>(20);
    private bool isViewingHistory = false;

    public abstract class Task
    {
        public int Tag;
        public bool Done { get; protected set; } = false;

        public void Drop()
        {
            Done = true;
        }

        public virtual void Update()
        {
        }
    }

    public class WaitFrames : Task
    {
        private int n;

        public WaitFrames(int n)
        {
            this.n = n;
        }

        public override void Update()
        {
            if (n > 0) n--;
            else Done = true;
        }
    }

    private class SimpleTask : Task
    {
        private Action a;

        public SimpleTask(Action a)
        {
            this.a = a;
        }

        public override void Update()
        {
            a?.Invoke();
            Done = true;
        }
    }

    private class MultiTask : Task
    {
        private Func<IEnumerator<Task>> func;
        private Task currentTask;
        private IEnumerator<Task> subTasks;

        public MultiTask(Func<IEnumerator<Task>> func)
        {
            this.func = func;
        }

        public override void Update()
        {
            if (subTasks == null)
            {
                subTasks = func.Invoke();
            }
            else if (currentTask == null || currentTask.Done)
            {
                if (subTasks.MoveNext())
                {
                    currentTask = subTasks.Current;
                }
                else
                {
                    Done = true;
                }
            }
            else
            {
                currentTask.Update();
            }
        }
    }

    public LogType MinimumLogType { get; set; }

    public TerminalLogSink(Action<string> line, Action onClose)
    {
        ProcessLine = line;
        OnInputClosed = onClose;
        Console.CancelKeyPress += (sender, e) => onClose();
        Window.Frame += ReadLineAsync;
    }

    public void Log(LogType logType, string message)
    {
        if (logType >= MinimumLogType)
        {
            string value;
            TextWriter textWriter;
            switch (logType)
            {
                case LogType.Debug:
                    value = "DEBUG: ";
                    textWriter = Console.Out;
                    break;
                case LogType.Verbose:
                    value = "INFO: ";
                    textWriter = Console.Out;
                    break;
                case LogType.Information:
                    value = "INFO: ";
                    textWriter = Console.Out;
                    break;
                case LogType.Warning:
                    value = "WARNING: ";
                    textWriter = Console.Out;
                    break;
                case LogType.Error:
                    value = "ERROR: ";
                    textWriter = Console.Error;
                    break;
                default:
                    value = string.Empty;
                    textWriter = Console.Out;
                    break;
            }

            QueueEvent(() =>
            {
                textWriter.Write(DateTime.Now.ToString("HH:mm:ss.fff"));
                textWriter.Write(" ");
                textWriter.Write(value);
                textWriter.WriteLine(message);
            });
        }
    }

    public int QueueEvent(Action a)
    {
        return QueueEvent(new SimpleTask(a));
    }

    public int QueueEvent(Func<IEnumerator<Task>> a)
    {
        return QueueEvent(new MultiTask(a));
    }

    public int QueueEvent(Task t)
    {
        int tag = 0;
        foreach (Task tt in tasks)
        {
            if (tt.Tag > tag)
            {
                tag = tt.Tag + 1;
            }
        }

        t.Tag = tag;
        tasks.Enqueue(t);
        return t.Tag;
    }

    public void DropTask(int tag)
    {
        foreach (Task t in tasks)
        {
            if (t.Tag == tag)
            {
                t.Drop();
            }
        }
    }

    public void ClearInputLine()
    {
        if (Console.IsOutputRedirected)
        {
            return;
        }

        Console.CursorLeft = 0;
    }

    public void RestoreInputLine()
    {
        if (Console.IsOutputRedirected)
        {
            return;
        }

        Console.Write(lineStart);
        Console.Write(consoleIn);
    }

    public int TriggerCmd(string line, int delay = 0)
    {
        if (ProcessLine != null)
        {
            if (delay > 0)
            {
                return QueueEvent(() =>
                {
                    Console.WriteLine(lineStart + line);
                    List<Task> ls = new List<Task>();
                    ls.Add(new WaitFrames(delay));
                    ls.Add(new SimpleTask(() => ProcessLine(line)));
                    return ls.GetEnumerator();
                });
            }
            else
            {
                return QueueEvent(() =>
                {
                    Console.WriteLine(lineStart + line);
                    ProcessLine(line);
                });
            }
        }

        return -1;
    }

    private void ReadLineAsync()
    {
        if (tasks.Count > 0)
        {
            if (!isInputHidden)
            {
                isInputHidden = true;
                ClearInputLine();
                tasks.Peek().Update();
            }
            else if (tasks.Peek().Done)
            {
                tasks.Dequeue();
                RestoreInputLine();
                isInputHidden = false;
            }
            else
            {
                tasks.Peek().Update();
            }
        }

        // 如果输出被重定向，则输入从 Fifo 中读取
        if (Console.IsOutputRedirected)
        {
            // 如果命令监视器未启动，则启动
            if (!FifoCommandMonitor.Start)
            {
                FifoCommandMonitor.StartMonitor();
            }

            // 如果有未处理的命令，则进行处理
            while (FifoCommandMonitor.TryDequeue(out var commandStr))
            {
                QueueEvent(() =>
                {
                    ProcessLine?.Invoke(commandStr);
                });
            }

            return;
        }

        if (!isInputHidden && Console.KeyAvailable)
        {
            ConsoleKeyInfo c = Console.ReadKey(true);
            if (c.Modifiers.HasFlag(ConsoleModifiers.Control))
            {
                switch (c.Key)
                {
                    case ConsoleKey.D:
                    case ConsoleKey.C:
                        OnInputClosed?.Invoke();
                        break;
                }
            }
            else
            {
                switch (c.Key)
                {
                    case ConsoleKey.Enter:
                        Console.WriteLine();
                        isViewingHistory = false;
                        QueueEvent(() =>
                        {
                            ProcessLine?.Invoke(consoleIn.ToString());
                            history.Put(consoleIn.ToString());
                            consoleIn.Clear();
                        });
                        break;
                    case ConsoleKey.Backspace:
                        if (consoleIn.Length > 0)
                        {
                            consoleIn.Remove(consoleIn.Length - 1, 1);
                            Console.CursorLeft = Math.Max(0, Console.CursorLeft - 1);
                            Console.Write(' ');
                            Console.CursorLeft = Math.Max(0, Console.CursorLeft - 1);
                        }

                        break;
                    case ConsoleKey.LeftArrow:
                    case ConsoleKey.RightArrow:
                        break;
                    case ConsoleKey.UpArrow:
                        if (!isViewingHistory)
                        {
                            if (history.Current(out string res))
                            {
                                ClearInputLine();
                                consoleIn.Clear();
                                consoleIn.Append(res);
                                RestoreInputLine();
                                isViewingHistory = true;
                            }
                        }
                        else
                        {
                            if (history.Backward(out string res))
                            {
                                ClearInputLine();
                                consoleIn.Clear();
                                consoleIn.Append(res);
                                RestoreInputLine();
                            }
                        }

                        break;
                    case ConsoleKey.DownArrow:
                        if (!isViewingHistory)
                        {
                            if (history.Current(out string res))
                            {
                                ClearInputLine();
                                consoleIn.Clear();
                                consoleIn.Append(res);
                                RestoreInputLine();
                                isViewingHistory = true;
                            }
                        }
                        else
                        {
                            if (history.Forward(out string res))
                            {
                                ClearInputLine();
                                consoleIn.Clear();
                                consoleIn.Append(res);
                                RestoreInputLine();
                            }
                        }

                        break;
                    default:
                        consoleIn.Append(c.KeyChar);
                        Console.Write(c.KeyChar);
                        break;
                }
            }
        }
    }

    public void Dispose()
    {
        Window.Frame -= ReadLineAsync;
    }
}
