using Engine;
using Engine.Audio;
using Engine.Graphics;
using Game.NetWork;
using LiteNetLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

#if DESKTOP
// using ImeSharp;
#endif

namespace Game
{
	public static class Program
	{
        public class HandleUriItem
        {
            public Uri m_uri;
            public bool IsHandle;
            public HandleUriItem(Uri uri)
            {
                m_uri = uri;
				IsHandle = false;
            }
        }

        public static double m_frameBeginTime;

		public static double m_cpuEndTime;

		public static List<HandleUriItem> m_urisToHandle = new List<HandleUriItem>();

		public static float LastFrameTime { get; set; }
		public static float LastCpuFrameTime { get; set; }

        public static event Action<HandleUriItem> HandleUri;

        public static Action<string, string> RamDataChangeException;//内存数值被修改事件

        public const string Scheme = "com.candy.survivalcraft";
        private class LiteNetLog : INetLogger
        {
            public void WriteNet(NetLogLevel level, string str, params object[] args)
            {
				string s = level.ToString();
                if (SettingsManager.LiteNetLibLogLevel.Split(new char[] { ',' }, StringSplitOptions.None).Contains(s))
                {
                    StringBuilder builder = new StringBuilder();
                    builder.Append("[LiteNetLib]");
                    builder.Append(s);
                    builder.Append(str);
                    foreach (var obj in args)
                    {
                        if (obj != null)
                        {
                            builder.Append(obj.ToString());
                            builder.Append(' ');
                        }
                    }
                    Log.Information(builder.ToString());
                }
            }
        }
        [STAThread]
		public static void Main(string[] args=null)
		{
#if DESKTOP && !NOGUI
			AppDomain.CurrentDomain.AssemblyResolve += (sender, _) =>
			{
				// 部分设备可能会无法定位到 Microsoft.Win32.SystemEvents.dll，所以需要定义此方法
				var name = sender?.ToString();
				if (name is null)
				{
					return null;
				}

				var location = new FileInfo(typeof(Program).Assembly.Location).Directory!.FullName;
				var asm = Assembly.LoadFrom(Path.Combine(location, name));
				return asm;
			};
			Window.Created += () =>
			{
				// InputMethod.Initialize(Process.GetCurrentProcess().MainWindowHandle, true);
				// InputMethod.Enabled = false;
			};	
#endif
            if (args != null)
            {
                foreach (var c in args)
                {
					if (c.StartsWith(Scheme)) HandleUriHandler(new Uri(c));
                }
            }
			NetDebug.Logger = new LiteNetLog();
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
			CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
#if !DEBUG || ANDROID
            Log.AddLogSink(new GameLogSink());
#elif !NOGUI
            Log.AddLogSink(new ConsoleLogSink());
#endif
            Window.HandleUri += HandleUriHandler;
			Window.Deactivated += DeactivatedHandler;
			Window.Frame += FrameHandler;
			Window.Closed += Closed;
            RamDataChangeException += (name, prop) => {
                Log.Warning("no zuo no die");
                try
				{
					if(GameManager.Project != null)
					{
						ComponentPlayer player = GameManager.Project.FindSubsystem<SubsystemPlayers>().MainPlayer;
						if(player != null)
						{
                            player.ComponentHealth.Injure(1.0f, null, true, " 尝试作弊被审判死神带走");
                        }
                    }
                }
				catch
				{
				}
                var Header = new Dictionary<string, string>
                {
                    { "Content-Type", "application/x-www-form-urlencoded" }
                };
				var param = new Dictionary<string, string>() { { "name", name }, { "prop", prop }, { "user", SettingsManager.CommunityAccessUser } };
                WebManager.Post(SchubExternalContentProvider.m_redirectUri + "/admin/check_log",null, Header, WebManager.UrlParametersToStream(param), new CancellableProgress(), (data) => {
                    Environment.Exit(0);
                }, (e) => {
                    Environment.Exit(0);
                });
            };
            Display.DeviceReset += ContentManager.Display_DeviceReset;
			Window.UnhandledException += delegate (UnhandledExceptionInfo e)
			{
				DialogsManager.Alert("未处理的异常" + e.Exception.Message, e.Exception.StackTrace);
				Log.Error(e.Exception.Message);
				e.IsHandled = true;
			};
#if DEBUG
			Window.Run(480, 320, WindowMode.Resizable, "[Debug]生存战争2.3API联机 Beta" + ProjectNet.Server_Version);
#elif NOGUI
            Window.Run(600, 1400, WindowMode.Resizable, "[NOGUI]生存战争2.3API联机 Beta" + ProjectNet.Server_Version);
#else
			Window.Run(1440, 960, WindowMode.Resizable, "生存战争2.3API联机 Beta" + ProjectNet.Server_Version);
#endif
        }

        public static void HandleUriHandler(Uri uri)
		{
            m_urisToHandle.Add(new HandleUriItem(uri));
        }

        public static void DeactivatedHandler()
		{
			GC.Collect();
		}

		public static void FrameHandler()
		{
			if (Time.FrameIndex < 0)
			{
				Display.Clear(Vector4.Zero, 1f);
			}
			else if (Time.FrameIndex == 0)
			{
				Initialize();
			}
			else
			{
				Run();
			}
		}

		public static void Closed()
		{
        }
        public static void Initialize()
		{
			Log.Information($"Survivalcraft starting up at {DateTime.Now}, Version={VersionsManager.Version}, BuildConfiguration={VersionsManager.BuildConfiguration}, Platform={VersionsManager.Platform}, Storage.AvailableFreeSpace={Storage.FreeSpace / 1024 / 1024}MB, ApproximateScreenDpi={ScreenResolutionManager.ApproximateScreenDpi:0.0}, ApproxScreenInches={ScreenResolutionManager.ApproximateScreenInches:0.0}, ScreenResolution={Window.Size}, ProcessorsCount={Environment.ProcessorCount}, RAM={Utilities.GetTotalAvailableMemory() / 1024 / 1024}MB, 64bit={Marshal.SizeOf<IntPtr>() == 8}");
			SettingsManager.Initialize();
			AnalyticsManager.Initialize();
			VersionsManager.Initialize();
			ExternalContentManager.Initialize();
			ContentManager.Initialize();
			ScreensManager.Initialize();

#if NOGUI
            Game.Server.ServerManager.Initialize();
#endif
        }

        public static void Run()
		{
			double realTime = Time.RealTime;
			LastFrameTime = (float)(realTime - m_frameBeginTime);
			LastCpuFrameTime = (float)(m_cpuEndTime - m_frameBeginTime);
			m_frameBeginTime = realTime;
			if (Engine.Input.Keyboard.IsKeyDown(Engine.Input.Key.F11))
			{
				SettingsManager.WindowMode = SettingsManager.WindowMode == WindowMode.Fullscreen ? WindowMode.Resizable : WindowMode.Fullscreen;
            }

			Window.PresentationInterval = (!VrManager.IsVrStarted) ? SettingsManager.PresentationInterval : 0;
			try
			{
				if (ExceptionManager.Error == null)
				{
                    if (m_urisToHandle.Count > 0)
                    {
                        var list = new List<HandleUriItem>();
                        foreach (var obj in m_urisToHandle)
                        {
                            HandleUri?.Invoke(obj);
                            if (obj.IsHandle) list.Add(obj);
                        }
                        foreach (var obj in list)
                        {
                            m_urisToHandle.Remove(obj);
                        }
                    }
                    PerformanceManager.Update();
					MotdManager.Update();
					MusicManager.Update();
					ScreensManager.Update();
					DialogsManager.Update();
					AsyncDispatcher.Update();
				}
				else
				{
					ExceptionManager.UpdateExceptionScreen();
				}
			}
			catch (Exception e)
			{
				ExceptionManager.ReportExceptionToUser(null, e);
				ScreensManager.SwitchScreen("MainMenu");
			}
			try
			{
				Display.RenderTarget = null;
				if (ExceptionManager.Error == null)
				{
					ScreensManager.Draw();
					PerformanceManager.Draw();
					ScreenCaptureManager.Run();
				}
				else
				{
					ExceptionManager.DrawExceptionScreen();
				}
				m_cpuEndTime = Time.RealTime;
			}
			catch (Exception e2)
			{
				ExceptionManager.ReportExceptionToUser(null, e2);
				ScreensManager.SwitchScreen("MainMenu");
			}
		}
	}
}
