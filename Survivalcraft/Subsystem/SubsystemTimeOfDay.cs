using Engine;
using GameEntitySystem;
using System;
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
        //new
        public float DawnStart { get; private set; }

        public float DayStart { get; private set; }

        public float DuskStart { get; private set; }

        public float NightStart { get; private set; }

        public float DayInterval => IntervalUtils.Interval(DayStart, DuskStart);

        public float DuskInterval => IntervalUtils.Interval(DuskStart, NightStart);

        public float NightInterval => IntervalUtils.Interval(NightStart, DawnStart);

        public float DawnInterval => IntervalUtils.Interval(DawnStart, DayStart);

        public float Midday => IntervalUtils.Midpoint(DayStart, DuskStart);

        public float Middusk => IntervalUtils.Midpoint(DuskStart, NightStart);

        public float Midnight => IntervalUtils.Midpoint(NightStart, DawnStart);

        public float Middawn => IntervalUtils.Midpoint(DawnStart, DayStart);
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

		public float CalculateTimeOfDay(double totalElapsedGameTime)
		{
            double num = CalculateDay(totalElapsedGameTime);
            return (float)(num - MathUtils.Floor(num));
            // return (float)MathUtils.Remainder(m_subsystemGameInfo.TotalElapsedGameTime + (TimeOfDayOffset + OffsetFix) * DayDuration, DayDuration) / DayDuration;
        }
        public float CalculateTimeOfDay()
        {
            return (float)MathUtils.Remainder(m_subsystemGameInfo.TotalElapsedGameTime + (TimeOfDayOffset + OffsetFix) * (double)DayDuration, DayDuration) / DayDuration;
        }
        public SubsystemSeasons m_subsystemSeasons;
        public override void Load(ValuesDictionary valuesDictionary)
		{
			m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
			TimeOfDayOffset = valuesDictionary.GetValue<double>("TimeOfDayOffset");
            DayDuration *= m_subsystemGameInfo.WorldSettings.DaySpeed;
            m_subsystemSeasons = base.Project.FindSubsystem<SubsystemSeasons>(throwOnError: true);
            UpdateStarts();
        }

        public override void Save(ValuesDictionary valuesDictionary)
		{
			valuesDictionary.SetValue("TimeOfDayOffset", TimeOfDayOffset);
		}
        public virtual void UpdateStarts()
        {
            float num = IntervalUtils.Midpoint(SubsystemSeasons.SummerStart, SubsystemSeasons.AutumnStart);
            float num2 = MathUtils.Remainder(m_subsystemGameInfo.WorldSettings.TimeOfYear - num, 1f);
            float num3 = MathUtils.Lerp(0.2f, 0.4f, 0.5f + 0.5f * MathUtils.Cos((float)Math.PI * 2f * num2));
            float num4 = 0.4f;
            float num5 = (1f - (num3 + num4)) / 2f;
            DayStart = 0.3f;
            DawnStart = IntervalUtils.Add(DayStart, 0f - num5);
            DuskStart = IntervalUtils.Add(DayStart, num3);
            NightStart = IntervalUtils.Add(DuskStart, num5);
        }
    }
}
