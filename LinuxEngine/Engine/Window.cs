using Engine.Audio;
using Engine.Graphics;
using Engine.Input;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;

namespace Engine
{
	public static class Window
	{
		private enum State
		{
			Uncreated,
			Inactive,
			Active
		}

		private static bool m_closing;

		private static float m_dpiScale;

		private static int? m_swapInterval;

		private static State m_state;

		public static Point2 ScreenSize
		{
			get
			{
				return new Point2(800, 600);
			}
		}

		public static WindowMode WindowMode
		{
			get
			{
				VerifyWindowOpened();
				return WindowMode.Fullscreen;
			}
			set
			{
				VerifyWindowOpened();
			}
		}

		public static Point2 Position
		{
			get
			{
				VerifyWindowOpened();
				return Point2.Zero;
			}
			set
			{
				VerifyWindowOpened();
			}
		}

		public static Point2 Size
		{
			get
			{
				VerifyWindowOpened();
				return new Point2(800, 600);
			}
			set
			{
				VerifyWindowOpened();
			}
		}

		public static string Title
		{
			get
			{
				VerifyWindowOpened();
				return "Survivalcraft";
			}
			set
			{
				VerifyWindowOpened();
			}
		}

		public static int PresentationInterval
		{
			get
			{
				VerifyWindowOpened();
				if (!m_swapInterval.HasValue)
				{
					return 0;
				}
				return m_swapInterval.Value;
			}
			set
			{
				VerifyWindowOpened();
				value = MathUtils.Clamp(value, 0, 4);
				if (value != PresentationInterval)
				{
					m_swapInterval = value;
				}
			}
		}

		public static bool IsCreated => m_state != State.Uncreated;

		public static bool IsActive => m_state == State.Active;

		public static event Action Created;

		public static event Action Resized;

		public static event Action Activated;

		public static event Action Deactivated;

		public static event Action Closed;

		public static event Action Frame;

		public static event Action<UnhandledExceptionInfo> UnhandledException;

		public static event Action<Uri> HandleUri;

		static Window()
		{
			m_dpiScale = 1f;
		}

        #region GameWindow
        private static readonly Stopwatch _watchUpdate = new Stopwatch();
		private const double MaxFrequency = 500.0;

		private static double _updateEpsilon; // quantization error for UpdateFrame events
		private static double _updateFrequency = 60; // 60 frames per sec
		public static double UpdateFrequency
		{
			get => _updateFrequency;

			set
			{
				if (value < 1.0)
				{
					_updateFrequency = 0.0;
				}
				else if (value <= MaxFrequency)
				{
					_updateFrequency = value;
				}
				else
				{
					Debug.Print("Target render frequency clamped to {0}Hz.", MaxFrequency);
					_updateFrequency = MaxFrequency;
				}
			}
		}
		public static bool IsRunningSlowly { get; private set; }
		private static void DispatchUpdateFrame()
		{
			var isRunningSlowlyRetries = 4;
			var elapsed = _watchUpdate.Elapsed.TotalSeconds;

			var updatePeriod = UpdateFrequency == 0 ? 0 : 1 / UpdateFrequency;

			while (elapsed > 0 && elapsed + _updateEpsilon >= updatePeriod)
			{
				_watchUpdate.Restart();
				//OnUpdateFrame(new FrameEventArgs(elapsed));
				RenderFrameHandler(null, null);

				// Calculate difference (positive or negative) between
				// actual elapsed time and target elapsed time. We must
				// compensate for this difference.
				_updateEpsilon += elapsed - updatePeriod;

				if (UpdateFrequency <= double.Epsilon)
				{
					// An UpdateFrequency of zero means we will raise
					// UpdateFrame events as fast as possible (one event
					// per ProcessEvents() call)
					break;
				}

				IsRunningSlowly = _updateEpsilon >= updatePeriod;

				if (IsRunningSlowly && --isRunningSlowlyRetries == 0)
				{
					// If UpdateFrame consistently takes longer than TargetUpdateFrame
					// stop raising events to avoid hanging inside the UpdateFrame loop.
					break;
				}

				elapsed = _watchUpdate.Elapsed.TotalSeconds;
			}
		}
        #endregion

        public static void Run(int width = 0, int height = 0, WindowMode windowMode = WindowMode.Fixed, string title = "")
		{
			if ((width != 0 || height != 0) && (width <= 0 || height <= 0))
			{
				throw new ArgumentOutOfRangeException("size");
			}
			AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs args)
			{
				Exception ex = args.ExceptionObject as Exception;
				if (ex == null)
				{
					ex = new Exception($"Unknown exception. Additional information: {args.ExceptionObject}");
				}
				UnhandledExceptionInfo unhandledExceptionInfo = new UnhandledExceptionInfo(ex);
				if (Window.UnhandledException != null)
				{
					Window.UnhandledException(unhandledExceptionInfo);
				}
				if (!unhandledExceptionInfo.IsHandled)
				{
					Log.Error("Application terminating due to unhandled exception {0}", unhandledExceptionInfo.Exception);
					Environment.Exit(1);
				}
			};
			//m_gameWindow = new GameWindow(400, 300, mode, title, GameWindowFlags.Default, DisplayDevice.Default, 2, 0, GraphicsContextFlags.Default);
			m_dpiScale = Size.X / 400f;
			width = ((width == 0) ? (ScreenSize.X * 3 / 4) : width);
			height = ((height == 0) ? (ScreenSize.Y * 3 / 4) : height);
			WindowMode = windowMode;
			//GL.GetInteger(GetPName.RedBits, out int data);
			//GL.GetInteger(GetPName.RedBits, out data);
			//GL.GetInteger(GetPName.GreenBits, out int data2);
			//GL.GetInteger(GetPName.BlueBits, out int data3);
			//GL.GetInteger(GetPName.AlphaBits, out int data4);
			//GL.GetInteger(GetPName.DepthBits, out int data5);
			//GL.GetInteger(GetPName.StencilBits, out int data6);
			//Log.Information("OpenGL framebuffer created, R={0} G={1} B={2} A={3}, D={4} S={5}", data, data2, data3, data4, data5, data6);
			_watchUpdate.Start();
			LoadHandler(null, null);
			Console.WriteLine("Initialized");
			while (true)
            {
				_watchUpdate.Restart();
				RenderFrameHandler(null, null);
				if (m_closing)
                {
					ClosedHandler(null, null);
					break;
				}
				var elapsed = _watchUpdate.Elapsed.TotalSeconds;
				var updatePeriod = UpdateFrequency == 0 ? 0 : 1 / UpdateFrequency;
				if (elapsed < updatePeriod)
                {
					System.Threading.Thread.Sleep((int)((updatePeriod - elapsed) * 1000));
                }
			}
		}

		public static void Close()
		{
			VerifyWindowOpened();
			m_closing = true;
		}

		private static void LoadHandler(object sender, EventArgs args)
		{
			InitializeAll();
			SubscribeToEvents();
			m_state = State.Inactive;
			if (Window.Created != null)
			{
				Window.Created();
			}
			if (m_state == State.Inactive)
			{
				m_state = State.Active;
				if (Window.Activated != null)
				{
					Window.Activated();
				}
			}
		}

		private static void FocusedChangedHandler(object sender, EventArgs args)
		{
			/*
			if (m_gameWindow.Focused)
			{
				if (m_state == State.Inactive)
				{
					m_state = State.Active;
                    Window.Activated?.Invoke();
                }
				return;
			}
			if (m_state == State.Active)
			{
				m_state = State.Inactive;
                Window.Deactivated?.Invoke();
            }
			*/
			Keyboard.Clear();
			Mouse.Clear();
			Touch.Clear();
		}

		private static void ClosedHandler(object sender, EventArgs args)
		{
			if (m_state == State.Active)
			{
				m_state = State.Inactive;
				if (Window.Deactivated != null)
				{
					Window.Deactivated();
				}
			}
			if (m_state == State.Inactive)
			{
				m_state = State.Uncreated;
				if (Window.Closed != null)
				{
					Window.Closed();
				}
			}
			UnsubscribeFromEvents();
			DisposeAll();
		}

		private static void ResizeHandler(object sender, EventArgs args)
		{
			Display.Resize();
			if (Window.Resized != null)
			{
				Window.Resized();
			}
		}

		private static void RenderFrameHandler(object sender, EventArgs args)
		{
			BeforeFrameAll();
			if (Window.Frame != null)
			{
				Window.Frame();
			}
			AfterFrameAll();
		}

		private static void VerifyWindowOpened()
		{
		}

		private static void SubscribeToEvents()
		{
		}

		private static void UnsubscribeFromEvents()
		{
		}

		private static void InitializeAll()
		{
			Dispatcher.Initialize();
			Display.Initialize();
			Keyboard.Initialize();
			Mouse.Initialize();
			Touch.Initialize();
			GamePad.Initialize();
			Mixer.Initialize();
		}

		private static void DisposeAll()
		{
			Dispatcher.Dispose();
			Display.Dispose();
			Keyboard.Dispose();
			Mouse.Dispose();
			Touch.Dispose();
			GamePad.Dispose();
			Mixer.Dispose();
		}

		private static void BeforeFrameAll()
		{
			Time.BeforeFrame();
			Dispatcher.BeforeFrame();
			Display.BeforeFrame();
			Keyboard.BeforeFrame();
			Mouse.BeforeFrame();
			Touch.BeforeFrame();
			GamePad.BeforeFrame();
			Mixer.BeforeFrame();
		}

		private static void AfterFrameAll()
		{
			Time.AfterFrame();
			Dispatcher.AfterFrame();
			Display.AfterFrame();
			Keyboard.AfterFrame();
			Mouse.AfterFrame();
			Touch.AfterFrame();
			GamePad.AfterFrame();
			Mixer.AfterFrame();
		}
	}
}
