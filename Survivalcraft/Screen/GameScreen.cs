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

        private class NetPollUpdate : IUpdateable
        {
			public UpdateOrder UpdateOrder => UpdateOrder.Input;

            public void Update(float dt)
            {
				CommonLib.Net.Update();
            }
        }

		private IUpdateable netPollEvent = new NetPollUpdate();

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
				CommonLib.WorkType = (WorkType)parameters[0];
            }
			else
            {
				CommonLib.WorkType = CommonLib.GetCurrentWorkType();
            }
			if (GameManager.Project != null)
			{
				GameManager.Project.FindSubsystem<SubsystemAudio>(throwOnError: true).Unmute();

				if (CommonLib.WorkType == WorkType.Client)
				{
					CommonLib.Net.SendPackage(CommonLib.Net.MakePackage(PackageFlag.ClientState, w => w.Put((byte)Client.State.Playing)));
					var sUpdate = GameManager.Project.FindSubsystem<SubsystemUpdate>();
					sUpdate.AddUpdateable(GameManager.Project.FindSubsystem<SubsystemPlayers>().SendPlayerInputUpdatable);
					Window.Frame -= CommonLib.Net.Update;
					sUpdate.AddUpdateable(netPollEvent);
				}
				else if (CommonLib.WorkType == WorkType.Server)
				{
					var sUpdate = GameManager.Project.FindSubsystem<SubsystemUpdate>();
					sUpdate.AddUpdateable(GameManager.Project.FindSubsystem<SubsystemBodies>().SendBodyUpdatable);
					Window.Frame -= CommonLib.Net.Update;
					sUpdate.AddUpdateable(netPollEvent);
				}
			}
			MusicManager.CurrentMix = MusicManager.Mix.None;
		}

		public override void Leave()
		{
			if (GameManager.Project != null)
			{
				if (CommonLib.WorkType == WorkType.Server)
				{
					var sUpdate = GameManager.Project.FindSubsystem<SubsystemUpdate>();
					sUpdate.RemoveUpdateable(GameManager.Project.FindSubsystem<SubsystemBodies>().SendBodyUpdatable);
					sUpdate.RemoveUpdateable(netPollEvent);
				}
				else if (CommonLib.WorkType == WorkType.Client)
				{
					var sUpdate = GameManager.Project.FindSubsystem<SubsystemUpdate>();
					sUpdate.RemoveUpdateable(GameManager.Project.FindSubsystem<SubsystemPlayers>().SendPlayerInputUpdatable);
					sUpdate.RemoveUpdateable(netPollEvent);
				}
				GameManager.Project.FindSubsystem<SubsystemAudio>(throwOnError: true).Mute();
				GameManager.SaveProject(waitForCompletion: true, showErrorDialog: true);
			}
			ShowHideCursors(show: true);
			MusicManager.CurrentMix = MusicManager.Mix.Menu;
		}

		public override void Update()
		{
			if (!CommonLib.IsWorkTypeValid() && ScreensManager.CurrentScreen == this)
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
