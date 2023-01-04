using System;
using System.Diagnostics;
using System.IO;

namespace Engine
{
	public class ConsoleLogSink : ILogSink
	{
		public LogType MinimumLogType
		{
			get;
			set;
		}

		public void Log(LogType logType, string message)
		{
			if (logType >= MinimumLogType)
			{
				string value;
				switch (logType)
				{
				case LogType.Debug:
					value = "DEBUG: ";
					break;
				case LogType.Verbose:
					value = "INFO: ";
					break;
				case LogType.Information:
					value = "INFO: ";
					break;
				case LogType.Warning:
					value = "WARNING: ";
					break;
				case LogType.Error:
					value = "ERROR: ";
					break;
				default:
					value = string.Empty;
					break;
				}
				Trace.Write(DateTime.Now.ToString("HH:mm:ss.fff"));
                Trace.Write(" ");
                Trace.Write(value);
                Trace.WriteLine(message);
			}
		}

		public void Dispose()
		{
		}
	}
}
