using System;
using System.Timers;
using Timer = System.Timers.Timer;

namespace Game.NetWork.ModFileService
{
    public class RepeatedTask
    {
        public Timer timer;
        public event Action performTask;

        public RepeatedTask(int interval)
        {
            timer = new Timer(interval);
            timer.Elapsed += OnTimedEvent;
            timer.AutoReset = true;
            timer.Enabled = true;
        }

        public void SetTask(Action performTask) 
        {
            this.performTask = performTask;
        }

        public void OnTimedEvent(Object source, ElapsedEventArgs e)
        {
            performTask?.Invoke();
        }

        public void StopTask()
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Elapsed -= OnTimedEvent;
                timer.Dispose();
                timer = null;
            }
        }
    }
}