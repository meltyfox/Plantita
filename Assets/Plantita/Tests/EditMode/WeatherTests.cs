using NUnit.Framework;
using Plantita.Sim.Climate;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class WeatherTests
    {
        [Test]
        public void Weather_FollowsTheYearlyCurves()
        {
            var settings = new FakeClimateSettings
            {
                Temperature = year => year < 0.5 ? 15 : 5,
                Daylight = year => year < 0.5 ? 0.9 : 0.3,
                Drying = year => year < 0.5 ? 1.5 : 0.5,
            };
            var days = new DayCycle(() => 1);
            var weather = new Weather(settings, new Calendar(days), seed: 1);

            Assert.That(weather.OutsideTemperature, Is.EqualTo(15));
            Assert.That(weather.Daylight, Is.EqualTo(0.9));
            Assert.That(weather.DryingRate, Is.EqualTo(1.5));

            days.Advance(Calendar.DaysPerYear * 3 / 4);

            Assert.That(weather.OutsideTemperature, Is.EqualTo(5));
            Assert.That(weather.Daylight, Is.EqualTo(0.3));
            Assert.That(weather.DryingRate, Is.EqualTo(0.5));
        }

        [Test]
        public void DailyVariation_StaysWithinRange_ChangesBetweenDays_AndRepeatsForTheSameSeed()
        {
            double[] RunTenDays(int seed)
            {
                var settings = new FakeClimateSettings { Variation = 3 };
                var days = new DayCycle(() => 1);
                var weather = new Weather(settings, new Calendar(days), seed);
                var temps = new double[10];
                for (var i = 0; i < temps.Length; i++)
                {
                    temps[i] = weather.OutsideTemperature;
                    days.Advance(1);
                }
                return temps;
            }

            var first = RunTenDays(7);

            Assert.That(first, Has.All.InRange(17.0, 23.0));
            Assert.That(first, Is.Not.All.EqualTo(first[0]));
            Assert.That(RunTenDays(7), Is.EqualTo(first));
        }

        [Test]
        public void Daylight_IsClampedToZeroToOne()
        {
            var settings = new FakeClimateSettings { Daylight = _ => 1.4 };
            var weather = new Weather(settings, new Calendar(new DayCycle(() => 1)), 0);

            Assert.That(weather.Daylight, Is.EqualTo(1));
        }
    }
}
