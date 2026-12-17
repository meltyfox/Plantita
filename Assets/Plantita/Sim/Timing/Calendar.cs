using System;

namespace Plantita.Sim.Timing
{
    public enum Weekday
    {
        Monday,
        Tuesday,
        Wednesday,
        Thursday,
        Friday,
        Saturday,
        Sunday,
    }

    public enum Season
    {
        Spring,
        Summer,
        Autumn,
        Winter,
    }

    /// <summary>
    /// Weeks, seasons and years on top of the day count. Every season is 13 weeks and every year 52, with no months:
    /// contracts, bills and events all run on weeks, and equal seasons keep climate curves and tests simple.
    /// A new game starts on Monday of week 1, in spring of year 1.
    /// </summary>
    public sealed class Calendar
    {
        public const int DaysPerWeek = 7;
        public const int WeeksPerSeason = 13;
        public const int SeasonsPerYear = 4;
        public const int WeeksPerYear = WeeksPerSeason * SeasonsPerYear;
        public const int DaysPerSeason = DaysPerWeek * WeeksPerSeason;
        public const int DaysPerYear = DaysPerWeek * WeeksPerYear;

        private readonly DayCycle dayCycle;

        public Calendar(DayCycle dayCycle)
        {
            this.dayCycle = dayCycle ?? throw new ArgumentNullException(nameof(dayCycle));
            dayCycle.DayEnded += OnDayEnded;
        }

        /// <summary>Days since the game began: 0 on the first day.</summary>
        public int DaysElapsed => dayCycle.Day - 1;

        public Weekday Weekday => (Weekday)(DaysElapsed % DaysPerWeek);

        /// <summary>0 on the first day of the year, up to DaysPerYear - 1.</summary>
        public int DayOfYear => DaysElapsed % DaysPerYear;

        /// <summary>1 to 52.</summary>
        public int WeekOfYear => DayOfYear / DaysPerWeek + 1;

        /// <summary>Weeks since the game began, counting from 1. Never wraps, so it can key weekly records.</summary>
        public int WeekNumber => DaysElapsed / DaysPerWeek + 1;

        public Season Season => (Season)(DayOfYear / DaysPerSeason);

        /// <summary>1 in the first year.</summary>
        public int Year => DaysElapsed / DaysPerYear + 1;

        /// <summary>0 at the first dawn of the year to just under 1 at the end of it, including progress through today.</summary>
        public double YearFraction => (DayOfYear + dayCycle.DayProgress) / DaysPerYear;

        /// <summary>Raised at dawn of each new day, after DayEnded, with the calendar already showing the new day.</summary>
        public event Action DayStarted;

        /// <summary>Raised when a Sunday ends, with the WeekNumber of the week that just ended.</summary>
        public event Action<int> WeekEnded;

        /// <summary>Raised at dawn on the first day of a season, with the new season.</summary>
        public event Action<Season> SeasonChanged;

        private void OnDayEnded(int endedDay)
        {
            var endedDaysElapsed = endedDay - 1;
            if (endedDaysElapsed % DaysPerWeek == DaysPerWeek - 1)
                WeekEnded?.Invoke(endedDaysElapsed / DaysPerWeek + 1);

            if (DayOfYear % DaysPerSeason == 0)
                SeasonChanged?.Invoke(Season);

            DayStarted?.Invoke();
        }
    }
}
