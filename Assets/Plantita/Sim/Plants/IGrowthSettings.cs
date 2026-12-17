namespace Plantita.Sim.Plants
{
    /// <summary>Global growth tuning shared by every species, read live.</summary>
    public interface IGrowthSettings
    {
        /// <summary>Multiplies every species' grow times. 1 = as authored; below 1 speeds the whole game up.</summary>
        double GrowthTimeScale { get; }

        /// <summary>Days a mother plant holds ready cuttings before they start getting leggy.</summary>
        double CuttingHoldDays { get; }

        /// <summary>Cuttings lost per day once a mother has held them longer than CuttingHoldDays.</summary>
        double LeggyCuttingsLostPerDay { get; }
    }
}
