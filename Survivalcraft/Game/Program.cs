using Engine;
using Engine.Graphics;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Runtime.InteropServices;

namespace Game
{
	public static class Program
	{
		public static double m_frameBeginTime;

		public static double m_cpuEndTime;

		public static List<Uri> m_urisToHandle = new List<Uri>();

		public static float LastFrameTime { get; set; }

		public static float LastCpuFrameTime { get; set; }

		public static event Action<Uri> HandleUri;

		[STAThread]
		public static void Main()
		{
			CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
			CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
#if !DEBUG
			Log.AddLogSink(new GameLogSink());
#endif
            Window.HandleUri += HandleUriHandler;
			Window.Deactivated += DeactivatedHandler;
			Window.Frame += FrameHandler;
			Window.Closed += Closed;


			Display.DeviceReset += ContentManager.Display_DeviceReset;
			Window.UnhandledException += delegate (UnhandledExceptionInfo e)
			{
				DialogsManager.Alert("未处理的异常" + e.Exception.Message, e.Exception.StackTrace);
				Log.Error(e.Exception.Message);
				e.IsHandled = true;
			};
#if DEBUG
			Window.Run(1440, 960, WindowMode.Resizable, "[Debug]生存战争2.3API联机 Beta" + ProjectNet.Server_Version);
#elif NOGUI
            Window.Run(600, 1400, WindowMode.Resizable, "[NOGUI]生存战争2.3API联机 Beta" + ProjectNet.Server_Version);
#else
			Window.Run(1440, 960, WindowMode.Resizable, "生存战争2.3API联机 Beta" + ProjectNet.Server_Version);
#endif
        }

        public static void HandleUriHandler(Uri uri)
		{
			m_urisToHandle.Add(uri);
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
#else
            GameManager.ClientCheck();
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
					while (m_urisToHandle.Count > 0)
					{
						Uri obj = m_urisToHandle[0];
						m_urisToHandle.RemoveAt(0);
                        HandleUri?.Invoke(obj);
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
