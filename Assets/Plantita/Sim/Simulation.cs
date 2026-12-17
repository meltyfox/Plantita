using Plantita.Sim.Timing;

namespace Plantita.Sim
{
    /// <summary>Root of the sim: owns the clock everything else ticks on. Knows nothing about rendering or input.</summary>
    public sealed class Simulation
    {
        public Simulation(SimClock clock = null)
        {
            Clock = clock ?? new SimClock();
        }

        public SimClock Clock { get; }
    }
}
