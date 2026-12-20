namespace Plantita.Sim.Economy
{
    /// <summary>
    /// Balance numbers for the weekly bills and the energy market. Money is pence; energy is kWh.
    /// Read live, so tuning during Play applies from the next day.
    /// </summary>
    public interface IRunningCostSettings
    {
        /// <summary>Energy price in pence per kWh before market swings, at a point in the year (0 = first dawn of spring).</summary>
        double GetBaseEnergyPrice(double yearFraction);

        /// <summary>Largest daily step of the energy market, as a fraction of the base price.</summary>
        double EnergyPriceDailyVolatility { get; }

        /// <summary>Furthest the market wanders from the base price either way, as a fraction of it.</summary>
        double EnergyPriceMaxSwing { get; }

        /// <summary>0 to 1: the chance each week of a supplier price rise.</summary>
        double EnergyShockChancePerWeek { get; }

        /// <summary>Multiplies the energy price during a price rise.</summary>
        double EnergyShockMultiplier { get; }

        /// <summary>Weeks a price rise lasts.</summary>
        int EnergyShockWeeks { get; }

        /// <summary>kWh to hold one owned bench slot one °C above its unheated temperature for one day.</summary>
        double HeatLossPerDegreePerSlot { get; }

        /// <summary>Pence of water each time a tray or mother plant is watered.</summary>
        int WaterCostPerWatering { get; }

        /// <summary>Pence of rent and sundries charged every week, however busy the nursery is.</summary>
        int WeeklyOverheads { get; }

        /// <summary>Fraction of the overdraft charged as interest each week.</summary>
        double OverdraftWeeklyInterest { get; }
    }
}
