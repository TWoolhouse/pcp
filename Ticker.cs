namespace PCP
{
	internal class Ticker
	{
		/// <summary>
		/// Last time waking up, as a multiple of the Interval, assuming it to be constant
		/// </summary>
		internal DateTime LastTick;

		public Ticker()
		{
			LastTick = DateTime.Now;
		}

		public bool Wait(TimeSpan Interval)
		{
			if (Interval.TotalMicroseconds <= 0)
			{
				return false;
			}
			var Now = DateTimeOffset.Now;
			var WakeUp = LastTick + Interval;
			if (Now >= (WakeUp + Interval))
			{
				// We are late, skip to the next interval
				LastTick += Math.Floor((Now - WakeUp) / Interval + 1) * Interval;
				return false;
			}
			else if (Now >= WakeUp)
			{
				// We are on time, just move to the next interval
				LastTick += Interval;
				return false;
			}
			else
			{
				// We are early, wait until the next interval
				Thread.Sleep(WakeUp - Now);
				LastTick += Interval;
				return true;
			}
		}
	}
}
