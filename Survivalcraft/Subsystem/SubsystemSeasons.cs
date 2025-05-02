using Engine;
using Engine.Graphics;
using Engine.Media;
using GameEntitySystem;
using TemplatesDatabase;

namespace Game
{
    //测试注释学习
    public class SubsystemSeasons : Subsystem, IUpdateable
    {
        public SubsystemGameInfo m_subsystemGameInfo;

        private static Image m_seasonsGradient;

        public static readonly float SummerStart = 0f;

        public static readonly float AutumnStart = 0.25f;

        public static readonly float WinterStart = 0.5f;

        public static readonly float SpringStart = 0.75f;

        public static readonly float MidSummer = IntervalUtils.Midpoint(SummerStart, AutumnStart);

        public static readonly float MidAutumn = IntervalUtils.Midpoint(AutumnStart, WinterStart);

        public static readonly float MidWinter = IntervalUtils.Midpoint(WinterStart, SpringStart);

        public static readonly float MidSpring = IntervalUtils.Midpoint(SpringStart, SummerStart);

        public Season Season { get;  set; }

        public int seasonIndex;

        public float TimeOfSeason { get;  set; }

        public UpdateOrder UpdateOrder => UpdateOrder.Default;

        public const string fName = "SubsystemSeasons";

        public static string GetTimeOfYearName(float timeOfYear)
        {
            TimeOfYearToSeason(timeOfYear, out var season, out var timeOfSeason);
            int num;
            if (timeOfSeason < 0.25f)
            {
                num = 0;
            }
            else if (timeOfSeason >= 0.75f)
            {
                num = 2;
            }
            else
            {
                num = 1;
            }
            return LanguageControl.Get(fName, (int)season * 3 + num);
        }


        public static Color GetTimeOfYearColor(float timeOfYear)
        {
            if (m_seasonsGradient == null)
            {
                m_seasonsGradient = (Image)ContentManager.Get<Texture2D>("Textures/Gui/SeasonsSlider").Tag;
            }
            int x = (int)MathUtils.Clamp(MathUtils.Round(timeOfYear * (float)m_seasonsGradient.Width), 0f, m_seasonsGradient.Width - 1);
            return m_seasonsGradient.GetPixel(x, 0);
        }

        public override void Load(ValuesDictionary valuesDictionary)
        {
            m_subsystemGameInfo = base.Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
        }

        public void Update(float dt)
        {
            if (NetWork.CommonLib.WorkType == NetWork.WorkType.Client) // 如果是客户端，不执行更新季节
            {
                return;
            }

            TimeOfYearToSeason(m_subsystemGameInfo.WorldSettings.TimeOfYear, out var season, out var timeOfSeason);
            Season = season;
            TimeOfSeason = timeOfSeason;
            seasonIndex = (int)Season;

            Log.Debug($"服务器季节更新 - 季节: {Season}, 季节进度: {TimeOfSeason}");

            if (Time.PeriodicEvent(10, 0.0) && NetWork.CommonLib.WorkType == NetWork.WorkType.Server) // 服务器每十秒更新一次传递给客户端季节信息
            {
                NetWork.CommonLib.Net.QueuePackage(new NetWork.Packages.SubsystemSeasonPackage(seasonIndex, TimeOfSeason));
            }
        }

        private static void TimeOfYearToSeason(float timeOfYear, out Season season, out float timeOfSeason)
        {
            Log.Debug($"服务器计算季节 - TimeOfYear: {timeOfYear}");

            if (IntervalUtils.IsBetween(timeOfYear, SummerStart, AutumnStart))
            {
                season = Season.Summer;
                timeOfSeason = IntervalUtils.Interval(SummerStart, timeOfYear) / IntervalUtils.Interval(SummerStart, AutumnStart);
            }
            else if (IntervalUtils.IsBetween(timeOfYear, AutumnStart, WinterStart))
            {
                season = Season.Autumn;
                timeOfSeason = IntervalUtils.Interval(AutumnStart, timeOfYear) / IntervalUtils.Interval(AutumnStart, WinterStart);
            }
            else if (IntervalUtils.IsBetween(timeOfYear, WinterStart, SpringStart))
            {
                season = Season.Winter;
                timeOfSeason = IntervalUtils.Interval(WinterStart, timeOfYear) / IntervalUtils.Interval(WinterStart, SpringStart);
            }
            else
            {
                season = Season.Spring;
                timeOfSeason = IntervalUtils.Interval(SpringStart, timeOfYear) / IntervalUtils.Interval(SpringStart, SummerStart);
            }

            Log.Debug($"服务器计算季节 - 季节: {season}, 季节进度: {timeOfSeason}");
        }
    }
}
