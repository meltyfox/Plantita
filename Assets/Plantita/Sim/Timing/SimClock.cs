using System;

namespace Plantita.Sim.Timing
{
    /// <summary>
    /// Converts variable real-time frames into fixed-length sim ticks.
    /// Speed changes how many ticks run per real second, never the length of a tick,
    /// so a given number of ticks always produces the same sim state at any speed or frame rate.
    /// </summary>
    public sealed class SimClock
    {
        public const int TicksPerSecond = 4;
        public const double SecondsPerTick = 1.0 / TicksPerSecond;

        // Default allows one real second of work at the fastest speed in a single frame. Anything beyond
        // that (a hitch, a breakpoint) is dropped so a slow frame can't cause an even slower next frame.
        public const int DefaultMaxTicksPerAdvance = TicksPerSecond * (int)SimSpeed.Debug;

        // Absorbs floating-point drift from summing frame deltas such as 1/60,
        // which would otherwise land a tick one frame late.
        private const double AccumulatorTolerance = 1e-9;

        private double accumulatedSeconds;

        public SimClock(int maxTicksPerAdvance = DefaultMaxTicksPerAdvance)
        {
            if (maxTicksPerAdvance < 1)
                throw new ArgumentOutOfRangeException(nameof(maxTicksPerAdvance), "Must allow at least one tick per advance.");

            MaxTicksPerAdvance = maxTicksPerAdvance;
        }

        public int MaxTicksPerAdvance { get; }
        public SimSpeed Speed { get; set; } = SimSpeed.Normal;
        public long TickCount { get; private set; }
        public double ElapsedSimSeconds => TickCount * SecondsPerTick;

        /// <summary>Raised once per tick, after TickCount has been incremented.</summary>
        public event Action<long> Ticked;

        /// <summary>Feeds in real time and runs as many whole ticks as it covers at the current speed.</summary>
        /// <returns>The number of ticks run.</returns>
        public int Advance(double realDeltaSeconds)
        {
            if (realDeltaSeconds <= 0 || Speed == SimSpeed.Paused)
                return 0;

            accumulatedSeconds += realDeltaSeconds * (int)Speed;

            var ticksRun = 0;
            while (accumulatedSeconds + AccumulatorTolerance >= SecondsPerTick && ticksRun < MaxTicksPerAdvance)
            {
                accumulatedSeconds -= SecondsPerTick;
                RunOneTick();
                ticksRun++;
            }

            var hasDroppedBacklog = accumulatedSeconds + AccumulatorTolerance >= SecondsPerTick;
            if (hasDroppedBacklog || accumulatedSeconds < 0)
                accumulatedSeconds = 0;

            return ticksRun;
        }

        /// <summary>Runs ticks immediately, ignoring speed and the per-advance cap. For tests and debug fast-forward.</summary>
        public void RunTicks(int tickCount)
        {
            if (tickCount < 0)
                throw new ArgumentOutOfRangeException(nameof(tickCount));

            for (var i = 0; i < tickCount; i++)
                RunOneTick();
        }

        private void RunOneTick()
        {
            TickCount++;
            Ticked?.Invoke(TickCount);
        }
    }
}
