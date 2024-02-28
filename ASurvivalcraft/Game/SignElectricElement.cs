using Engine;

namespace Game
{
	public class SignElectricElement : ElectricElement
	{
		public bool m_isMessageAllowed = true;

		public double? m_lastMessageTime;

		public SignElectricElement(SubsystemElectricity subsystemElectricity, CellFace cellFace)
			: base(subsystemElectricity, cellFace)
		{
		}

		public override bool Simulate()
		{
			bool flag = CalculateHighInputsCount() > 0;
			if (flag && m_isMessageAllowed && (!m_lastMessageTime.HasValue || base.SubsystemElectricity.SubsystemTime.GameTime - m_lastMessageTime.Value > 0.5))
			{
				m_isMessageAllowed = false;
				m_lastMessageTime = base.SubsystemElectricity.SubsystemTime.GameTime;
				SignData signData = base.SubsystemElectricity.Project.FindSubsystem<SubsystemSignBlockBehavior>(throwOnError: true).GetSignData(new Point3(base.CellFaces[0].X, base.CellFaces[0].Y, base.CellFaces[0].Z));
				if (signData != null)
				{
					string text = string.Join("\n", signData.Lines);
					text = text.Trim('\n');
					text = text.Replace("\\\n", "");
					Color color = (signData.Colors[0] == Color.Black) ? Color.White : signData.Colors[0];
					color *= 255f / (float)MathUtils.Max(color.R, color.G, color.B);
					foreach (ComponentPlayer componentPlayer in base.SubsystemElectricity.Project.FindSubsystem<SubsystemPlayers>(throwOnError: true).ComponentPlayers)
					{
                        bool flagx = true;
                        //如果不是提示所有玩家，则只有在玩家视距内的告示牌才提示
                        if (!SettingsManager.GlobalSignBlockAlert)
                        {
                            Vector3 p = new Vector3(CellFaces[0].Point);
                            float d = Vector3.DistanceSquared(componentPlayer.ComponentBody.Position, p);
                            if (d > MathUtils.Sqr(SettingsManager.VisibilityRange)) flagx = false;
                        }
                        if (flagx) componentPlayer.ComponentGui.DisplaySmallMessage(text, color, blinking: true, playNotificationSound: true);
					}
				}
			}
			if (!flag)
			{
				m_isMessageAllowed = true;
			}
			return false;
		}
	}
}
