using Engine;
using Engine.Graphics;
using Game.NetWork;
using System.Collections.Generic;
using System.Xml.Linq;

namespace Game
{
	public class GameScreen : Screen
	{
		public double m_lastAutosaveTime;
		public int m_initial_MType;

		public GameScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/GameScreen");
			LoadContents(this, node);
			base.IsDrawRequired = true;
			Window.Deactivated += delegate
			{
				GameManager.SaveProject(waitForCompletion: true, showErrorDialog: false);
			};
		}

		public override void Enter(object[] parameters)
		{
			if (parameters.Length > 0)
            {
				m_initial_MType = (int)parameters[0];
            }
			else
            {
				m_initial_MType = CommonLib.MType;
            }
			if (GameManager.Project != null)
			{
				GameManager.Project.FindSubsystem<SubsystemAudio>(throwOnError: true).Unmute();

				if (CommonLib.WorkType == WorkType.Client)
					CommonLib.Net.SendPackage(CommonLib.Net.MakePackage(PackageFlag.ClientState, w => w.Put((byte)Client.State.Playing)));
			}
			MusicManager.CurrentMix = MusicManager.Mix.None;
		}

		public override void Leave()
		{
			if (GameManager.Project != null)
			{
				GameManager.Project.FindSubsystem<SubsystemAudio>(throwOnError: true).Mute();
				GameManager.SaveProject(waitForCompletion: true, showErrorDialog: true);
			}
			ShowHideCursors(show: true);
			MusicManager.CurrentMix = MusicManager.Mix.Menu;
		}

		public override void Update()
		{
			if (m_initial_MType == 2 && CommonLib.MType != 2 && ScreensManager.CurrentScreen == this)
            {
				DialogsManager.HideAllDialogs();
				ScreensManager.SwitchScreen("MainMenu");
				DialogsManager.ShowDialog(null, new AlertDialog("出错了", "与服务器断开连接", "确定", null, DialogsManager.HideAllDialogs));
            }
			if (GameManager.Project != null)
			{
				double realTime = Time.RealTime;
				if (realTime - m_lastAutosaveTime > 120.0)
				{
					m_lastAutosaveTime = realTime;
					GameManager.SaveProject(waitForCompletion: false, showErrorDialog: true);
				}
				if (MarketplaceManager.IsTrialMode && GameManager.Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true).TotalElapsedGameTime > 1140.0)
				{
					GameManager.SaveProject(waitForCompletion: true, showErrorDialog: false);
					GameManager.DisposeProject();
					ScreensManager.SwitchScreen("TrialEnded");
				}
				GameManager.UpdateProject();
			}
			ShowHideCursors(GameManager.Project == null || DialogsManager.HasDialogs(this) || DialogsManager.HasDialogs(base.RootWidget) || ScreensManager.CurrentScreen != this);
		}

		public override void Draw(DrawContext dc)
		{
			if (!ScreensManager.IsAnimating && SettingsManager.ResolutionMode == ResolutionMode.High)
			{
				Display.Clear(Color.Black, 1f, 0);
			}
		}

		public void ShowHideCursors(bool show)
		{
			base.Input.IsMouseCursorVisible = show;
			base.Input.IsPadCursorVisible = show;
			base.Input.IsVrCursorVisible = show;
		}
	}
}
