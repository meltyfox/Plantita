using NUnit.Framework;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class SimClockTests
    {
        private static long TicksAfterFrames(SimClock clock, int frameCount, double frameSeconds)
        {
            for (var i = 0; i < frameCount; i++)
                clock.Advance(frameSeconds);
            return clock.TickCount;
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void TenRealSecondsAtNormalSpeed_RunsFortyTicks_AtAnyFrameRate(int framesPerSecond)
        {
            var clock = new SimClock();

            var ticks = TicksAfterFrames(clock, framesPerSecond * 10, 1.0 / framesPerSecond);

            Assert.That(ticks, Is.EqualTo(10 * SimClock.TicksPerSecond));
        }

        [Test]
        public void FastSpeed_RunsThreeTimesAsManyTicks()
        {
            var clock = new SimClock { Speed = SimSpeed.Fast };

            var ticks = TicksAfterFrames(clock, 600, 1.0 / 60);

            Assert.That(ticks, Is.EqualTo(10 * SimClock.TicksPerSecond * 3));
        }

        [Test]
        public void Paused_RunsNoTicks_AndBanksNoTime()
        {
            var clock = new SimClock { Speed = SimSpeed.Paused };
            TicksAfterFrames(clock, 600, 1.0 / 60);

            clock.Speed = SimSpeed.Normal;
            var ranOnResume = clock.Advance(0.01);

            Assert.That(clock.TickCount, Is.Zero);
            Assert.That(ranOnResume, Is.Zero);
        }

        [Test]
        public void PartialTickTime_CarriesOverToNextAdvance()
        {
            var clock = new SimClock();

            clock.Advance(SimClock.SecondsPerTick * 0.6);
            Assert.That(clock.TickCount, Is.Zero);

            clock.Advance(SimClock.SecondsPerTick * 0.6);
            Assert.That(clock.TickCount, Is.EqualTo(1));
        }

        [Test]
        public void LongHitch_IsCappedAtMaxTicks_AndBacklogIsDropped()
        {
            var clock = new SimClock(maxTicksPerAdvance: 5);

            var ranDuringHitch = clock.Advance(10.0);
            var ranNextFrame = clock.Advance(1.0 / 60);

            Assert.That(ranDuringHitch, Is.EqualTo(5));
            Assert.That(ranNextFrame, Is.Zero, "Time beyond the cap should be dropped, not run on later frames.");
        }

        [Test]
        public void NonPositiveDelta_RunsNoTicks()
        {
            var clock = new SimClock();

            clock.Advance(0);
            clock.Advance(-1);

            Assert.That(clock.TickCount, Is.Zero);
        }

        [Test]
        public void Ticked_FiresOncePerTick_WithRunningTickNumber()
        {
            var clock = new SimClock();
            var lastTick = 0L;
            var fired = 0;
            clock.Ticked += tick => { fired++; lastTick = tick; };

            clock.Advance(1.0);

            Assert.That(fired, Is.EqualTo(SimClock.TicksPerSecond));
            Assert.That(lastTick, Is.EqualTo(SimClock.TicksPerSecond));
        }

        [Test]
        public void RunTicks_IgnoresSpeedAndCap()
        {
            var clock = new SimClock(maxTicksPerAdvance: 1) { Speed = SimSpeed.Paused };

            clock.RunTicks(100);

            Assert.That(clock.TickCount, Is.EqualTo(100));
            Assert.That(clock.ElapsedSimSeconds, Is.EqualTo(25.0));
        }
    }
}
