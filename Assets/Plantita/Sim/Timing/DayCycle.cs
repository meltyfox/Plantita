using System;

namespace Plantita.Sim.Timing
{
    /// <summary>Counts nursery days on top of the sim clock. The Calendar builds weeks and seasons on DayEnded.</summary>
    public sealed class DayCycle
    {
        private readonly Func<double> getDayLengthSeconds;

        /// <param name="getDayLengthSeconds">Read every tick so a live edit to the day length applies at once.</param>
        public DayCycle(Func<double> getDayLengthSeconds)
        {
            this.getDayLengthSeconds = getDayLengthSeconds ?? throw new ArgumentNullException(nameof(getDayLengthSeconds));
        }

        /// <summary>1 on the first day.</summary>
        public int Day { get; private set; } = 1;

        public double SecondsIntoDay { get; private set; }

        /// <summary>0 at dawn to 1 at day end.</summary>
        public double DayProgress
        {
            get
            {
                var length = getDayLengthSeconds();
                return length <= 0 ? 0 : Math.Min(1, SecondsIntoDay / length);
            }
        }

        /// <summary>Raised when a day finishes, with the number of the day that just ended.</summary>
        public event Action<int> DayEnded;

        public void Advance(double simSeconds)
        {
            if (simSeconds <= 0)
                return;

            var length = getDayLengthSeconds();
            if (length <= 0)
                return;

            SecondsIntoDay += simSeconds;
            // A loop rather than a single check, so a debug fast-forward spanning several days still reports each one.
            while (SecondsIntoDay >= length)
            {
                SecondsIntoDay -= length;
                var endedDay = Day;
                Day++;
                DayEnded?.Invoke(endedDay);
            }
        }
    }
}
