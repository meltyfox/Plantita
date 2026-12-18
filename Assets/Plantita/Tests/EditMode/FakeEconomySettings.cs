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

        public double TimeScale = 1;
        public double HoldDays = 10;
        public double LeggyPerDay = 1;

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
        public double GrowthTimeScale => TimeScale;
        public double CuttingHoldDays => HoldDays;
        public double LeggyCuttingsLostPerDay => LeggyPerDay;
    }
}
