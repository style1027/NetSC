using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

using Engine;

namespace TerminalEntry
{
	public class TerminalLogSink : ILogSink
	{
		private const string lineStart = "> ";
		private StringBuilder consoleIn = new StringBuilder();
		private bool isInputHidden = false;
		private Queue<Task> tasks = new Queue<Task>();

		private Action<string> ProcessLine;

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

        public LogType MinimumLogType
		{
			get;
			set;
		}

		public TerminalLogSink(Action<string> line)
        {
			ProcessLine = line;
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

		public void ClearIntputLine()
        {
			int left = Console.CursorLeft;
			Console.CursorLeft = 0;
			Console.Write(new string(' ', left));
			Console.CursorLeft = 0;
		}

		public void RestoreInputLine()
        {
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
					ClearIntputLine();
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
			if (Console.KeyAvailable)
			{
				ConsoleKeyInfo c = Console.ReadKey(true);
				switch (c.Key)
                {
					case ConsoleKey.Enter:
						Console.WriteLine();
						QueueEvent(() =>
						{
							ProcessLine?.Invoke(consoleIn.ToString());
							consoleIn.Clear();
						});
						break;
					case ConsoleKey.Backspace:
						if (consoleIn.Length > 0)
						{
							QueueEvent(() => consoleIn.Remove(consoleIn.Length - 1, 1));
						}
						break;
					default:
						consoleIn.Append(c.KeyChar);
						Console.Write(c.KeyChar);
						break;
				}
			}
		}

		public void Dispose()
		{
			Window.Frame -= ReadLineAsync;
		}
	}
}
