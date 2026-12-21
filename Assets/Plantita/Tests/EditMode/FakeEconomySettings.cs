using Plantita.Sim.Economy;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;

namespace Plantita.Tests.EditMode
{
    /// <summary>Round numbers so test expectations can be worked out by hand.</summary>
    internal sealed class FakeEconomySettings : IEconomySettings
    {
        public int Money = 10_000;
        public double DayLength = 1;
        public ISpeciesDefinition Starter;
        public double HeatTarget = 20;
        public readonly double[] QualityMultipliers = { 1, 1.5, 2 };
        public readonly double[] ChannelMultipliers = { 1, 2, 3 };

        public int SupermarketOrders = 2;
        public int LocalShopOrders = 1;
        public int BasePlants = 10;
        public double PlantsPerReputation = 1;
        public int LocalShopPlants = 5;
        public int SupermarketGain = 2;
        public int LocalShopGain = 1;
        public int MarketGain = 1;
        public int SupplierPerPurchase;
        public int SupplierPerWeek;
        public int SupplierLostPerWeek;
        public int MarketPlants = 6;

        // No bills and a flat, steady energy price unless a test sets them, so other tests' money adds up by hand.
        public int Overheads;
        public int WaterCost;
        public double HeatLoss;
        public double Interest;
        public System.Func<double, double> EnergyPrice = _ => 10;
        public double EnergyVolatility;
        public double EnergyMaxSwing;
        public double ShockMultiplier = 2;

        // No events unless a test turns them on.
        public double EventChance;
        public int Struggling;
        public double StrugglingWeight = 1;
        public int Comfortable = int.MaxValue;
        public double ComfortableWeight = 1;

        public double TimeScale = 1;
        public double HoldDays = 10;
        public double LeggyPerDay = 1;

        // Stress, ageing and Fresh Start, off or harmless unless a test sets them.
        public double StressBelow = 0.4;
        public double StressDays = 3;
        public double RecoveryDays = 7;
        public double Prime = 10_000;
        public double DaysPerStar;
        public double FreshStartLoss = 0.25;
        public int StockSlots = 2;
        public int ShelfSlots = 4;
        public double CustomersPerDay = 3;
        public double WeekendFootfall = 1;
        public double PeakSeasonFootfall = 1;
        public int BuildUpWeeks;
        public int ShopRent = 6000;
        public int ShopReputation = 1;

        public double EventChancePerWeek => EventChance;
        public int StrugglingBalance => Struggling;
        public double FreePlantWeightWhenStruggling => StrugglingWeight;
        public int ComfortableBalance => Comfortable;
        public double HardTimesWeightWhenComfortable => ComfortableWeight;

        public int StartingMoney => Money;
        public double DayLengthSeconds => DayLength;
        public ISpeciesDefinition StarterSpecies => Starter;
        public double StartingHeatTarget => HeatTarget;

        // The whole bench is owned unless a test says otherwise, so slot ownership only shows where it's tested.
        public int BenchWidth = 99;
        public int BenchDepth = 99;
        public int FirstSlotPrice = 5000;
        public double SlotPriceGrowth = 1.3;
        public int StartingBenchWidth => BenchWidth;
        public int StartingBenchDepth => BenchDepth;
        public int FirstExtraBenchSlotPrice => FirstSlotPrice;
        public double ExtraBenchSlotPriceGrowth => SlotPriceGrowth;
        public double GetQualityPriceMultiplier(int stars) => QualityMultipliers[stars - 1];
        public double GetChannelPriceMultiplier(SalesChannel channel) => ChannelMultipliers[(int)channel];
        public int MaxSupermarketOrders => SupermarketOrders;
        public int MaxLocalShopOrders => LocalShopOrders;
        public int BaseSupermarketOrderPlants => BasePlants;
        public double SupermarketOrderPlantsPerReputation => PlantsPerReputation;
        public int MaxLocalShopOrderPlants => LocalShopPlants;
        public int ReputationGainPerSupermarketOrder => SupermarketGain;
        public int ReputationGainPerLocalShopOrder => LocalShopGain;
        public int ReputationGainPerMarketPlant => MarketGain;
        public int SupplierReputationPerPurchase => SupplierPerPurchase;
        public int SupplierReputationPerWeekPaid => SupplierPerWeek;
        public int SupplierReputationLostPerWeekOverdrawn => SupplierLostPerWeek;
        public int MarketPlantsPerWeek => MarketPlants;
        public int WeeklyOverheads => Overheads;
        public int WaterCostPerWatering => WaterCost;
        public double HeatLossPerDegreePerSlot => HeatLoss;
        public double OverdraftWeeklyInterest => Interest;
        public double GetBaseEnergyPrice(double yearFraction) => EnergyPrice(yearFraction);
        public double EnergyPriceDailyVolatility => EnergyVolatility;
        public double EnergyPriceMaxSwing => EnergyMaxSwing;
        public double EnergyShockMultiplier => ShockMultiplier;
        public double GrowthTimeScale => TimeScale;
        public double CuttingHoldDays => HoldDays;
        public double LeggyCuttingsLostPerDay => LeggyPerDay;
        public double MotherStressSatisfaction => StressBelow;
        public double MotherStressDays => StressDays;
        public double MotherRecoveryDays => RecoveryDays;
        public double PrimeDays => Prime;
        public double OvergrownDaysPerStarLost => DaysPerStar;
        public double FreshStartReputationLoss => FreshStartLoss;
        public int StockRoomSlots => StockSlots;
        public int ShopShelfSlots => ShelfSlots;
        public double ShopCustomersPerDay => CustomersPerDay;
        public double ShopWeekendFootfall => WeekendFootfall;
        public double ShopPeakSeasonFootfall => PeakSeasonFootfall;
        public int ShopFootfallBuildUpWeeks => BuildUpWeeks;
        public int ShopWeeklyRent => ShopRent;
        public int ReputationGainPerShopPlant => ShopReputation;
    }
}
