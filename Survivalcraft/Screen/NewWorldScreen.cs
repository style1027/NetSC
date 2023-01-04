using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Game.NetWork;

namespace Game
{
	public class NewWorldScreen : Screen
	{
		public TextBoxWidget m_nameTextBox;

		public TextBoxWidget m_seedTextBox;

		public TextBoxWidget m_daySpeedTextBox;

		public ButtonWidget m_gameModeButton;

		public ButtonWidget m_startingPositionButton;

		public ButtonWidget m_worldOptionsButton;

		public LabelWidget m_blankSeedLabel;

		public LabelWidget m_descriptionLabel;

		public LabelWidget m_errorLabel;

		public static string fName = "NewWorldScreen";

		public ButtonWidget m_playButton;

		public Random m_random = new Random();

		public WorldSettings m_worldSettings;

		public CheckboxWidget RunServer, NeedLogin;

		public UniformSpacingPanelWidget ServerConfigPanelWidget, MaxPlayerConfigPanelWidget, LoginConfigPanelWidget,TimeOfDaySpeedConfig, DisableBlocksPanel;

		public TextBoxWidget Password;

		public TextBoxWidget MaxPlayer;

        public TextBoxWidget DisableBlocks;

        public NewWorldScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/NewWorldScreen");
			LoadContents(this, node);
			m_nameTextBox = Children.Find<TextBoxWidget>("Name");
			m_seedTextBox = Children.Find<TextBoxWidget>("Seed");
			m_daySpeedTextBox = Children.Find<TextBoxWidget>("DaySpeed");
			m_gameModeButton = Children.Find<ButtonWidget>("GameMode");
			m_startingPositionButton = Children.Find<ButtonWidget>("StartingPosition");
			m_worldOptionsButton = Children.Find<ButtonWidget>("WorldOptions");
			m_blankSeedLabel = Children.Find<LabelWidget>("BlankSeed");
			m_descriptionLabel = Children.Find<LabelWidget>("Description");
			m_errorLabel = Children.Find<LabelWidget>("Error");
			m_playButton = Children.Find<ButtonWidget>("Play");
			ServerConfigPanelWidget = Children.Find<UniformSpacingPanelWidget>("ServerConfig");
			MaxPlayerConfigPanelWidget = Children.Find<UniformSpacingPanelWidget>("MaxPlayerConfig");
			LoginConfigPanelWidget = Children.Find<UniformSpacingPanelWidget>("LoginConfig");
			TimeOfDaySpeedConfig = Children.Find<UniformSpacingPanelWidget>("TimeOfDaySpeedConfig");
            DisableBlocksPanel = Children.Find<UniformSpacingPanelWidget>("DisableBlocksPanel");
            RunServer = Children.Find<CheckboxWidget>("RunServer");
			NeedLogin = Children.Find<CheckboxWidget>("NeedLogin");
			Password = Children.Find<TextBoxWidget>("Password");
			MaxPlayer = Children.Find<TextBoxWidget>("MaxPlayers");
			DisableBlocks = Children.Find<TextBoxWidget>("DisableBlocks");

            m_nameTextBox.TextChanged += delegate
			{
				m_worldSettings.Name = m_nameTextBox.Text;
			};
			m_seedTextBox.TextChanged += delegate
			{
				m_worldSettings.Seed = m_seedTextBox.Text;
			};
			m_daySpeedTextBox.Text = "1.0";
		}

		public override void Enter(object[] parameters)
		{
			if (ScreensManager.PreviousScreen.GetType() != typeof(WorldOptionsScreen))
			{
				m_worldSettings = new WorldSettings
				{
					Name = WorldsManager.NewWorldNames[m_random.Int(0, WorldsManager.NewWorldNames.Count - 1)],
					OriginalSerializationVersion = VersionsManager.SerializationVersion
				};
			}
#if NOGUI
			RunServer.IsChecked = true;
			NeedLogin.IsChecked = true;
#else
			RunServer.IsChecked = false;
#endif
		}

		public override void Update()
		{
			ServerConfigPanelWidget.IsVisible = RunServer.IsChecked;
			MaxPlayerConfigPanelWidget.IsVisible = RunServer.IsChecked;
			LoginConfigPanelWidget.IsVisible = RunServer.IsChecked;
			TimeOfDaySpeedConfig.IsVisible = RunServer.IsChecked;
			DisableBlocksPanel.IsVisible = RunServer.IsChecked;
            int.TryParse(MaxPlayer.Text, out int reslut);
            m_worldSettings.MaxOnlinePlayerCount = (ushort)Engine.MathUtils.Max(reslut, 1);
			m_worldSettings.DisableBlocks = DisableBlocks.Text;
            if (m_gameModeButton.IsClicked)
			{
				IList<int> enumValues = EnumUtils.GetEnumValues(typeof(GameMode));
				m_worldSettings.GameMode = (GameMode)((enumValues.IndexOf((int)m_worldSettings.GameMode) + 1) % enumValues.Count);
				while (m_worldSettings.GameMode == GameMode.Adventure)
				{
					m_worldSettings.GameMode = (GameMode)((enumValues.IndexOf((int)m_worldSettings.GameMode) + 1) % enumValues.Count);
				}
			}
			if (m_startingPositionButton.IsClicked)
			{
				IList<int> enumValues2 = EnumUtils.GetEnumValues(typeof(StartingPositionMode));
				m_worldSettings.StartingPositionMode = (StartingPositionMode)((enumValues2.IndexOf((int)m_worldSettings.StartingPositionMode) + 1) % enumValues2.Count);
			}
			bool flag = WorldsManager.ValidateWorldName(m_worldSettings.Name);
			m_nameTextBox.Text = m_worldSettings.Name;
			m_seedTextBox.Text = m_worldSettings.Seed;
			m_gameModeButton.Text =LanguageControl.Get("GameMode", m_worldSettings.GameMode.ToString());
			m_startingPositionButton.Text =LanguageControl.Get("StartingPositionMode", m_worldSettings.StartingPositionMode.ToString());
			m_playButton.IsVisible = flag;
			m_errorLabel.IsVisible = !flag;
			m_blankSeedLabel.IsVisible = m_worldSettings.Seed.Length == 0 && !m_seedTextBox.HasFocus;
			m_descriptionLabel.Text = StringsManager.GetString("GameMode." + m_worldSettings.GameMode.ToString() + ".Description");
			if (m_worldOptionsButton.IsClicked)
			{
				ScreensManager.SwitchScreen("WorldOptions", m_worldSettings, false);
			}

			if (m_playButton.IsClicked && WorldsManager.ValidateWorldName(m_nameTextBox.Text))
			{
				m_worldSettings.RunServer = RunServer.IsChecked;
				m_worldSettings.IsNeedCommunityLogin = NeedLogin.IsChecked;
				m_worldSettings.Password = Password.Text;
				float.TryParse(m_daySpeedTextBox.Text,out float daySpeed);
				if (daySpeed <= 0) daySpeed = 1f;
				m_worldSettings.DaySpeed = daySpeed;
				WorldInfo worldInfo = WorldsManager.CreateWorld(m_worldSettings);
				if (m_worldSettings.GameMode != GameMode.Creative)
				{
					m_worldSettings.ResetOptionsForNonCreativeMode();
				}

                if (RunServer.IsChecked)
				{
					try
                    {
						CommonLib.StartServer();
						if (CommonLib.GetCurrentWorkType() == WorkType.Server)
						{
							ScreensManager.SwitchScreen("GameLoading", worldInfo, null);
						}

					}
					catch (Exception e) {
						DialogsManager.ShowDialog(this, new MessageDialog("提示", "创建服务器失败，端口已被占用", "确定", null, (txt) => {
							CommonLib.Net.StopImmediate(); DialogsManager.HideAllDialogs();
						}));
					}
				}
				else
				{
					ScreensManager.SwitchScreen("GameLoading", worldInfo, null);
				}
			}
			if (Input.Back || Input.Cancel || Children.Find<ButtonWidget>("TopBar.Back").IsClicked)
			{
				ScreensManager.SwitchScreen("Play");
			}
		}
	}
}
