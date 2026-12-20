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

        /// <summary>0 to 1: a mother plant whose water or temperature satisfaction is below this is unhealthy.</summary>
        double MotherStressSatisfaction { get; }

        /// <summary>Unhealthy days, net of healthy ones, before a mother plant becomes stressed.</summary>
        double MotherStressDays { get; }

        /// <summary>Healthy days in a row a stressed mother plant needs to recover.</summary>
        double MotherRecoveryDays { get; }

        /// <summary>Days a finished tray stays prime once ready to sell, before it becomes overgrown.</summary>
        double PrimeDays { get; }

        /// <summary>Days per star an overgrown tray loses, down to one star. Zero turns the loss off.</summary>
        double OvergrownDaysPerStarLost { get; }
    }
}
