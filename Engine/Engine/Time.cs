using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Engine
{
	public static class Time
	{
		private struct DelayedExecutionRequest
		{
			public double Time;

			public int FramesCount;

			public Action Action;
		}

        private static long? m_startTicks;

        private static List<DelayedExecutionRequest> m_delayedExecutionsRequests = new List<DelayedExecutionRequest>();

        private static int m_fpsStartFrameIndex;

        private static double m_fpsStartTime;

        private static float m_fpsCpuTime;

        private static float m_remainingDuration;

        public static int FrameIndex
		{
			get;
			private set;
		}

        public static long Ticks
        {
            get
            {
                long timestamp = Stopwatch.GetTimestamp();
                if (!m_startTicks.HasValue)
                {
                    m_startTicks = timestamp;
                }
                return timestamp - m_startTicks.Value;
            }
        }

        public static long TicksPerSecond => Stopwatch.Frequency;

        public static double RealTime => (double)Ticks / (double)TicksPerSecond;

        public static double PreviousFrameStartTime
		{
			get;
			private set;
		}

		public static double FrameStartTime
		{
			get;
			private set;
		}

		public static float PreviousFrameDuration
		{
			get;
			private set;
		}

		public static float FrameDuration
		{
			get;
			private set;
		}

		public static bool PeriodicEvent(double period, double offset)
		{
			double num = FrameStartTime - offset;
			double num2 = MathUtils.Floor(num / period) * period;
			if (num >= num2)
			{
				return num - (double)FrameDuration < num2;
			}
			return false;
		}

        public static float CpuFrameDuration { get; private set; }

        public static float AverageFrameDuration { get; private set; }

        public static float AverageCpuFrameDuration { get; private set; }

        public static float FrameDurationLimit { get; set; }

        public static bool SingleEvent(double time)
        {
            if (FrameStartTime >= time)
            {
                return PreviousFrameStartTime < time;
            }
            return false;
        }

        public static void QueueTimeDelayedExecution(double time, Action action)
		{
			m_delayedExecutionsRequests.Add(new DelayedExecutionRequest
			{
				Time = time,
				FramesCount = -1,
				Action = action
			});
		}

		public static void QueueFrameCountDelayedExecution(int framesCount, Action action)
		{
			m_delayedExecutionsRequests.Add(new DelayedExecutionRequest
			{
				Time = -1.0,
				FramesCount = framesCount,
				Action = action
			});
		}

		internal static void BeforeFrame()
		{
			double realTime = RealTime;
			PreviousFrameDuration = FrameDuration;
			FrameDuration = (float)(realTime - FrameStartTime);
			PreviousFrameStartTime = FrameStartTime;
			FrameStartTime = realTime;
            if (FrameStartTime >= m_fpsStartTime + 1.0)
            {
                int num1 = FrameIndex - m_fpsStartFrameIndex;
                AverageFrameDuration = (float)(FrameStartTime - m_fpsStartTime) / (float)num1;
                AverageCpuFrameDuration = m_fpsCpuTime / (float)num1;
                m_fpsStartTime = FrameStartTime;
                m_fpsCpuTime = 0f;
                m_fpsStartFrameIndex = FrameIndex;
            }
            int num = 0;
			while (num < m_delayedExecutionsRequests.Count)
			{
				DelayedExecutionRequest delayedExecutionRequest = m_delayedExecutionsRequests[num];
				if ((delayedExecutionRequest.Time >= 0.0 && FrameStartTime >= delayedExecutionRequest.Time) || (delayedExecutionRequest.FramesCount >= 0 && FrameIndex >= delayedExecutionRequest.FramesCount))
				{
					m_delayedExecutionsRequests.RemoveAt(num);
					delayedExecutionRequest.Action();
				}
				else
				{
					num++;
				}
			}
		}

        internal static void AfterFrame()
        {
            CpuFrameDuration = (float)(RealTime - FrameStartTime);
            m_fpsCpuTime += CpuFrameDuration;
            FrameIndex++;
            if (FrameDurationLimit > 0f)
            {
                float num = MathUtils.Clamp(FrameDurationLimit, 0f, 1f);
                m_remainingDuration = MathUtils.Clamp(m_remainingDuration + num - FrameDuration, 0f, 2f * num);
                float num2 = (float)(RealTime - FrameStartTime);
                Sleep(m_remainingDuration - num2);
            }
        }

        private static void Sleep(double duration)
        {
            Task.Delay((int)MathUtils.Clamp(Math.Round(duration * 1000.0), 0.0, 2147483647.0)).Wait();
        }
    }
}
