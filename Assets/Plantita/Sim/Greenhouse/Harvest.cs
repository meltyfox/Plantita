using Plantita.Sim.Plants;

namespace Plantita.Sim.Greenhouse
{
    /// <summary>What a harvested plant yields. Orders and money consume this in M3.</summary>
    public readonly struct Harvest
    {
        public Harvest(ISpeciesDefinition species, int qualityStars)
        {
            Species = species;
            QualityStars = qualityStars;
        }

        public ISpeciesDefinition Species { get; }
        public int QualityStars { get; }
    }
}
