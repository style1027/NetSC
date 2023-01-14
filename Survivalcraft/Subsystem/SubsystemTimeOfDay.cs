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

        public static string GetTimeOfDayText(float timeOfDay)
        {
            if (timeOfDay >= 0f && timeOfDay < 0.25f)
            {
                return LanguageControl.Get(ComponentGui.fName, 18);
            }
            else if (timeOfDay >= 0.25f && timeOfDay < 0.5f)
            {
                return LanguageControl.Get(ComponentGui.fName, 15);

            }
            else if (timeOfDay >= 0.5f && timeOfDay < 0.75f)
            {
                return LanguageControl.Get(ComponentGui.fName, 16);
            }
            else
            {
                return LanguageControl.Get(ComponentGui.fName, 17);
            }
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
