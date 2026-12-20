using System.Collections.Generic;
using Plantita.Sim.Greenhouse;

namespace Plantita.Sim.Economy
{
    /// <summary>What the nursery's equipment does to its energy bill. An interface so the bills needn't know about upgrades.</summary>
    public interface IEnergyUse
    {
        /// <summary>Multiplies the kWh the heating uses. 1 with no insulation.</summary>
        double HeatLossMultiplier { get; }

        /// <summary>Whether energy is bought at the season's base price, with no market swings or price rises.</summary>
        bool HasFixedEnergyPrice { get; }

        /// <summary>kWh a day the fitted equipment, such as heat mats and grow lights, uses across these slots.</summary>
        double EquipmentEnergyPerDay(IReadOnlyList<BenchSlot> slots, double daylight);
    }
}
