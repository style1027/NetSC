using Engine;
using GameEntitySystem;
using System.Xml.Linq;
using TemplatesDatabase;

namespace Game
{
	public class SubsystemTimeOfDay : Subsystem
	{
		public SubsystemGameInfo m_subsystemGameInfo;

		public bool TimeOfDayEnabled = true;

		private float DayDuration = 1200;

		private double OffsetFix = 0.30000001192092896;

        public float SunriseOffset = 0.25f;

        public float DayOffset = 0.5f;

        public float SunsetOffset = 0.75f;

        public float NightOffset = 1f;

        public float TimeOfDay
		{
			get
			{
				if (TimeOfDayEnabled)
				{
                    switch (m_subsystemGameInfo.WorldSettings.TimeOfDayMode)
                    {
                        case TimeOfDayMode.Changing: return CalculateTimeOfDay();
                        case TimeOfDayMode.Day: return DayOffset;
                        case TimeOfDayMode.Night: return NightOffset;
                        case TimeOfDayMode.Sunrise: return SunriseOffset;
                        case TimeOfDayMode.Sunset: return SunsetOffset;
                        default: return SunsetOffset;
                    }
                }
				return SunsetOffset;
			}
		}

		public double Day => CalculateDay(m_subsystemGameInfo.TotalElapsedGameTime);

		public double TimeOfDayOffset
		{
			get;
			set;
		}

        public string GetTimeOfDayText(float timeOfDay)
        {
            float num6 = MathUtils.Remainder(SunriseOffset - timeOfDay, 1f);
            float num7 = MathUtils.Remainder(DayOffset - timeOfDay, 1f);
            float num8 = MathUtils.Remainder(SunsetOffset - timeOfDay, 1f);
            float num9 = MathUtils.Remainder(NightOffset - timeOfDay, 1f);
            float num10 = MathUtils.Min(num6, num7, num8, num9);
            if (num6 == num10)
            {
                return LanguageControl.Get(ComponentGui.fName, 15);
            }
            else if (num7 == num10)
            {
                return LanguageControl.Get(ComponentGui.fName, 16);
            }
            else if (num8 == num10)
            {
                return LanguageControl.Get(ComponentGui.fName, 17);
            }
            else if (num9 == num10)
            {
                return LanguageControl.Get(ComponentGui.fName, 18);
            }
            return string.Empty;
        }

        public double CalculateDay(double totalElapsedGameTime)
		{
			return (totalElapsedGameTime + (TimeOfDayOffset + OffsetFix) * DayDuration) / DayDuration;
		}

		public float CalculateTimeOfDay()
		{
            return (float)MathUtils.Remainder(m_subsystemGameInfo.TotalElapsedGameTime + (TimeOfDayOffset + OffsetFix) * DayDuration, DayDuration) / DayDuration;
        }

        public override void Load(ValuesDictionary valuesDictionary)
		{
			m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
			TimeOfDayOffset = valuesDictionary.GetValue<double>("TimeOfDayOffset");
            DayDuration *= m_subsystemGameInfo.WorldSettings.DaySpeed;
        }

        public override void Save(ValuesDictionary valuesDictionary)
		{
			valuesDictionary.SetValue("TimeOfDayOffset", TimeOfDayOffset);
		}
	}
}
