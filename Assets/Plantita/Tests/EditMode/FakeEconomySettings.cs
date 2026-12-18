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

        public int MaxOffers = 2;
        public int MaxActive = 2;
        public int OfferInterval = 3;
        public int OfferLifetime = 5;
        public int DeliveryInterval = 7;
        public int MinDeliveries = 2;
        public int MaxDeliveries = 2;
        public int BasePlants = 10;
        public double PlantsPerReputation = 1;
        public double FineFraction = 0.5;
        public int DeliveryGain = 2;
        public int DeliveryLoss = 3;
        public int WishLines = 1;
        public int MaxPerLine = 5;
        public int LineGain = 1;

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
        public int MaxContractOffers => MaxOffers;
        public int MaxActiveContracts => MaxActive;
        public int DaysBetweenContractOffers => OfferInterval;
        public int ContractOfferLifetimeDays => OfferLifetime;
        public int ContractDeliveryIntervalDays => DeliveryInterval;
        public int MinContractDeliveries => MinDeliveries;
        public int MaxContractDeliveries => MaxDeliveries;
        public int BaseContractPlantsPerDelivery => BasePlants;
        public double ContractPlantsPerReputation => PlantsPerReputation;
        public double ShortDeliveryFineFraction => FineFraction;
        public int ReputationGainPerFullDelivery => DeliveryGain;
        public int ReputationLossPerShortDelivery => DeliveryLoss;
        public int BuyerWishListLines => WishLines;
        public int BuyerMaxPlantsPerLine => MaxPerLine;
        public int ReputationGainPerWishListLineFilled => LineGain;
        public double GrowthTimeScale => TimeScale;
        public double CuttingHoldDays => HoldDays;
        public double LeggyCuttingsLostPerDay => LeggyPerDay;
    }
}
