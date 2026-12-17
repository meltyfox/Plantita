using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class CalendarTests
    {
        private DayCycle days;
        private Calendar calendar;

        [SetUp]
        public void CreateCalendar()
        {
            days = new DayCycle(() => 1);
            calendar = new Calendar(days);
        }

        private void AdvanceDays(int count) => days.Advance(count);

        [Test]
        public void NewGame_StartsOnMondayOfWeekOne_InSpringOfYearOne()
        {
            Assert.That(calendar.Weekday, Is.EqualTo(Weekday.Monday));
            Assert.That(calendar.WeekOfYear, Is.EqualTo(1));
            Assert.That(calendar.Season, Is.EqualTo(Season.Spring));
            Assert.That(calendar.Year, Is.EqualTo(1));
        }

        [Test]
        public void AYear_Is52WeeksOf7Days_In4SeasonsOf13Weeks()
        {
            Assert.That(Calendar.DaysPerYear, Is.EqualTo(364));
            Assert.That(Calendar.DaysPerSeason, Is.EqualTo(91));
        }

        [TestCase(1, Weekday.Tuesday, 1, Season.Spring, 1)]
        [TestCase(7, Weekday.Monday, 2, Season.Spring, 1)]
        [TestCase(91, Weekday.Monday, 14, Season.Summer, 1)]
        [TestCase(273, Weekday.Monday, 40, Season.Winter, 1)]
        [TestCase(364, Weekday.Monday, 1, Season.Spring, 2)]
        public void DaysElapsed_GiveWeekdayWeekSeasonAndYear(int daysElapsed, Weekday weekday, int week, Season season, int year)
        {
            AdvanceDays(daysElapsed);

            Assert.That(calendar.Weekday, Is.EqualTo(weekday));
            Assert.That(calendar.WeekOfYear, Is.EqualTo(week));
            Assert.That(calendar.Season, Is.EqualTo(season));
            Assert.That(calendar.Year, Is.EqualTo(year));
        }

        [Test]
        public void WeekEnded_FiresWhenSundayEnds_WithTheRunningWeekNumber()
        {
            var ended = new List<int>();
            calendar.WeekEnded += ended.Add;

            AdvanceDays(6);
            Assert.That(ended, Is.Empty);

            AdvanceDays(1);
            AdvanceDays(Calendar.DaysPerYear);

            Assert.That(ended[0], Is.EqualTo(1));
            Assert.That(ended[ended.Count - 1], Is.EqualTo(53), "Week numbers keep counting across years.");
        }

        [Test]
        public void SeasonChanged_FiresAtDawnOfEachNewSeason()
        {
            var seasons = new List<Season>();
            calendar.SeasonChanged += seasons.Add;

            AdvanceDays(Calendar.DaysPerYear);

            Assert.That(seasons, Is.EqualTo(new[] { Season.Summer, Season.Autumn, Season.Winter, Season.Spring }));
        }

        [Test]
        public void DayStarted_FiresAfterTheCalendarHasMovedOn()
        {
            var weekdays = new List<Weekday>();
            calendar.DayStarted += () => weekdays.Add(calendar.Weekday);

            AdvanceDays(2);

            Assert.That(weekdays, Is.EqualTo(new[] { Weekday.Tuesday, Weekday.Wednesday }));
        }

        [Test]
        public void YearFraction_IncludesProgressThroughToday()
        {
            var halfDays = new DayCycle(() => 2);
            var halfCalendar = new Calendar(halfDays);

            halfDays.Advance(2 * 91 + 1);

            Assert.That(halfCalendar.YearFraction, Is.EqualTo(91.5 / 364).Within(1e-9));
        }
    }
}
