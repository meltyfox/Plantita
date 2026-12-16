using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class DayCycleTests
    {
        [Test]
        public void NewCycle_StartsOnDayOneAtDawn()
        {
            var cycle = new DayCycle(() => 100);

            Assert.That(cycle.Day, Is.EqualTo(1));
            Assert.That(cycle.DayProgress, Is.EqualTo(0));
        }

        [Test]
        public void ReachingTheDayLength_EndsTheDay_AndCarriesTheOvershoot()
        {
            var cycle = new DayCycle(() => 100);
            var ended = new List<int>();
            cycle.DayEnded += ended.Add;

            cycle.Advance(60);
            Assert.That(cycle.DayProgress, Is.EqualTo(0.6).Within(1e-9));
            Assert.That(ended, Is.Empty);

            cycle.Advance(50);

            Assert.That(ended, Is.EqualTo(new[] { 1 }));
            Assert.That(cycle.Day, Is.EqualTo(2));
            Assert.That(cycle.SecondsIntoDay, Is.EqualTo(10).Within(1e-9));
        }

        [Test]
        public void OneBigAdvance_ReportsEveryDayItCrosses()
        {
            var cycle = new DayCycle(() => 100);
            var ended = new List<int>();
            cycle.DayEnded += ended.Add;

            cycle.Advance(350);

            Assert.That(ended, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(cycle.Day, Is.EqualTo(4));
        }

        [Test]
        public void DayLength_IsReadLive_SoTuningItDuringPlayAppliesAtOnce()
        {
            var length = 100.0;
            var cycle = new DayCycle(() => length);
            cycle.Advance(60);

            length = 50;
            cycle.Advance(1);

            Assert.That(cycle.Day, Is.EqualTo(2));
        }
    }
}
