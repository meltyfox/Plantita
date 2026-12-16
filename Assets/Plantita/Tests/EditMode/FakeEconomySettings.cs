using Plantita.Sim.Economy;

namespace Plantita.Tests.EditMode
{
    /// <summary>Round numbers so test expectations can be worked out by hand.</summary>
    internal sealed class FakeEconomySettings : IEconomySettings
    {
        public int Money = 100;
        public double DayLength = 100;
        public readonly double[] QualityMultipliers = { 1, 1.5, 2 };
        public int MaxOrders = 3;
        public double OrderInterval = 10;
        public double RewardMultiplier = 2;
        public double DeadlineMultiplier = 1;
        public double DeadlinePadding = 20;
        public int BaseQuantity = 2;
        public int ReputationPerQuantity = 5;
        public int Gain = 1;
        public int Loss = 1;

        public int StartingMoney => Money;
        public double DayLengthSeconds => DayLength;
        public double GetQualityPriceMultiplier(int stars) => QualityMultipliers[stars - 1];
        public int MaxOpenOrders => MaxOrders;
        public double SecondsBetweenNewOrders => OrderInterval;
        public double OrderRewardMultiplier => RewardMultiplier;
        public double OrderDeadlineGrowTimeMultiplier => DeadlineMultiplier;
        public double OrderDeadlinePaddingSeconds => DeadlinePadding;
        public int BaseMaxOrderQuantity => BaseQuantity;
        public int ReputationPerExtraOrderQuantity => ReputationPerQuantity;
        public int ReputationGainPerFilledOrder => Gain;
        public int ReputationLossPerMissedOrder => Loss;
    }
}
