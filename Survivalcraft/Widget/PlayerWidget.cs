using System.Xml.Linq;
using Game.NetWork;

namespace Game
{
	public class PlayerWidget : CanvasWidget
	{
		public PlayerData m_playerData;

		public PlayerModelWidget m_playerModel;

		public LabelWidget m_nameLabel;

		public LabelWidget m_detailsLabel;

		public ButtonWidget m_editButton;

		public static string fName = "PlayerWidget";
		public PlayerWidget(PlayerData playerData, CharacterSkinsCache characterSkinsCache)
		{
			XElement node = ContentManager.Get<XElement>("Widgets/PlayerWidget");
			LoadContents(this, node);
			m_playerModel = Children.Find<PlayerModelWidget>("PlayerModel");
			m_nameLabel = Children.Find<LabelWidget>("Name");
			m_detailsLabel = Children.Find<LabelWidget>("Details");
			m_editButton = Children.Find<ButtonWidget>("EditButton");
			m_playerModel.CharacterSkinsCache = characterSkinsCache;
			m_playerData = playerData;
			if (CommonLib.WorkType == WorkType.Client) m_editButton.IsEnabled = m_playerData.IsMainPlayer;
		}

		public override void Update()
		{
			SubsystemGameInfo subsystemGameInfo = m_playerData.SubsystemPlayers.Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
			m_playerModel.PlayerClass = m_playerData.PlayerClass;
			m_playerModel.CharacterSkinName = m_playerData.CharacterSkinName;
			m_nameLabel.Text = m_playerData.Name;
			m_detailsLabel.Text = m_playerData.PlayerClass.ToString();
			m_detailsLabel.Text += "\n";
			m_detailsLabel.Text = string.Format(LanguageControl.Get(fName,1), m_detailsLabel.Text, PlayerScreen.GetDeviceDisplayName(m_playerData.InputDevice));
			m_detailsLabel.Text += "\n";
			m_detailsLabel.Text += ((m_playerData.LastSpawnTime >= 0.0) ? string.Format(LanguageControl.Get(fName,2),$"{ (subsystemGameInfo.TotalElapsedGameTime - m_playerData.LastSpawnTime) / 1200.0:N1}") : LanguageControl.Get(fName,3));
			if (m_playerData.IsMainPlayer)
			{
				m_nameLabel.Color = Engine.Color.Green;
				m_detailsLabel.Color = Engine.Color.Green;
			}
			if (m_editButton.IsClicked)
			{
				if (CommonLib.WorkType == WorkType.Local && !m_playerData.IsMainPlayer)
				{
					DialogsManager.ShowDialog(this, new MessageDialog("提示", "只能对自己进行操作", "确定", "取消", (a) =>
					{
						DialogsManager.HideAllDialogs();
					}));
				}
				else
				{
					ScreensManager.SwitchScreen("Player", PlayerScreen.Mode.Edit, m_playerData);
				}
			}
		}
	}
}
