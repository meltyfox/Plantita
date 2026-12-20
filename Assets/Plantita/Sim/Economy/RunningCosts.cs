using System;
using Plantita.Sim.Greenhouse;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// The weekly bills. Heating and water run up through the week as they're used; at the end of the week they're
    /// billed with the overheads and any overdraft interest, each as a whole-pound charge.
    /// Heating holds each owned bench slot at its zone's heat target: the gap between that and the unheated
    /// temperature, times the slots, the heat loss and the energy price.
    /// </summary>
    public sealed class RunningCosts
    {
        private readonly IRunningCostSettings settings;
        private readonly Wallet wallet;
        private readonly Glasshouse glasshouse;
        private readonly EnergyMarket energy;

        public RunningCosts(IRunningCostSettings settings, Wallet wallet, Glasshouse glasshouse, EnergyMarket energy)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.glasshouse = glasshouse ?? throw new ArgumentNullException(nameof(glasshouse));
            this.energy = energy ?? throw new ArgumentNullException(nameof(energy));

            glasshouse.Watered += _ => WaterThisWeek += Math.Max(0, settings.WaterCostPerWatering);
        }

        /// <summary>Pence of heating used so far this week, not yet billed.</summary>
        public double HeatingThisWeek { get; private set; }

        /// <summary>Pence of water used so far this week, not yet billed.</summary>
        public double WaterThisWeek { get; private set; }

        /// <summary>The nursery's equipment, which changes how much energy it uses. Null for none.</summary>
        public IEnergyUse EnergyUse { get; set; }

        /// <summary>
        /// Pence a day of energy would cost at these conditions and today's price: heating the zones, less what
        /// insulation saves, plus fitted equipment such as heat mats and grow lights.
        /// </summary>
        public double HeatingPerDay(double outsideTemperature, double daylight)
        {
            var degreeSlots = 0.0;
            foreach (var zone in glasshouse.Zones)
                degreeSlots += zone.HeatingDegrees(outsideTemperature, daylight) * CountOwnedSlots(zone);

            var kWh = degreeSlots * Math.Max(0, settings.HeatLossPerDegreePerSlot);
            if (EnergyUse != null)
                kWh = kWh * Math.Max(0, EnergyUse.HeatLossMultiplier) + EnergyUse.EquipmentEnergyPerDay(glasshouse.Slots, daylight);
            return kWh * energy.Price;
        }

        /// <summary>Runs up the heating for part of a day.</summary>
        public void Accrue(double days, double outsideTemperature, double daylight)
        {
            if (days > 0)
                HeatingThisWeek += HeatingPerDay(outsideTemperature, daylight) * days;
        }

        /// <summary>
        /// Called at the end of each week: charges interest, heating, water, overheads and the running costs of
        /// upgrades, then starts a new week.
        /// </summary>
        public void BillWeek(int upgradeRunningCosts = 0)
        {
            // Interest is on what was owed through the week, before this week's bills add to it.
            wallet.Charge(Pricing.RoundToPounds(wallet.Overdraft * Math.Max(0, settings.OverdraftWeeklyInterest)), MoneyReason.Interest);
            wallet.Charge(Pricing.RoundToPounds(HeatingThisWeek), MoneyReason.Heating);
            wallet.Charge(Pricing.RoundToPounds(WaterThisWeek), MoneyReason.Water);
            wallet.Charge(Pricing.RoundToPounds(settings.WeeklyOverheads), MoneyReason.Overheads);
            wallet.Charge(Pricing.RoundToPounds(upgradeRunningCosts), MoneyReason.UpgradeRunning);
            HeatingThisWeek = 0;
            WaterThisWeek = 0;
        }

        private int CountOwnedSlots(Zone zone)
        {
            var count = 0;
            foreach (var slot in glasshouse.Slots)
                if (slot.IsOwned && slot.Zone == zone)
                    count++;
            return count;
        }
    }
}
