namespace Net.System
{
    public class PlayerLoopRunner
    {
        internal void Run()
        {
            TimerManager.Run(TimerManager.Interval);
        }
    }
}