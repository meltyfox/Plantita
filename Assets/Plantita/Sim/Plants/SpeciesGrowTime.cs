namespace Plantita.Sim.Plants
{
    public static class SpeciesGrowTime
    {
        /// <summary>Sim seconds from seed to fully grown with every need met: the fastest a player can possibly grow one.</summary>
        public static double SecondsToFullyGrown(this ISpeciesDefinition species)
        {
            var total = 0.0;
            for (var stage = 0; stage < (int)GrowthStages.Final; stage++)
                total += species.GetSecondsInStage((GrowthStage)stage);
            return total;
        }
    }
}
