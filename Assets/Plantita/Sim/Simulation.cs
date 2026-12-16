using System;
using System.Collections.Generic;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Sim
{
    /// <summary>Root of the sim: owns the clock and everything it ticks. Knows nothing about rendering or input.</summary>
    public sealed class Simulation
    {
        private readonly List<Plant> plants = new List<Plant>();

        public Simulation(SimClock clock = null)
        {
            Clock = clock ?? new SimClock();
            Clock.Ticked += OnTicked;
        }

        public SimClock Clock { get; }
        public IReadOnlyList<Plant> Plants => plants;

        public Plant SpawnPlant(ISpeciesDefinition species)
        {
            var plant = new Plant(species);
            plants.Add(plant);
            return plant;
        }

        public bool RemovePlant(Plant plant)
        {
            if (plant == null)
                throw new ArgumentNullException(nameof(plant));

            return plants.Remove(plant);
        }

        private void OnTicked(long tick)
        {
            for (var i = 0; i < plants.Count; i++)
                plants[i].Grow(SimClock.SecondsPerTick);
        }
    }
}
