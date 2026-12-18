using Plantita.Game.Plants;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;
using UnityEngine;

namespace Plantita.Game.Economy
{
    /// <summary>Balance numbers for money, days, sales and growth, tunable in the Inspector during Play. Money is pence.</summary>
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Plantita/Economy Settings")]
    public sealed class EconomySettings : ScriptableObject, IEconomySettings
    {
        [Tooltip("Pence.")]
        [SerializeField, Min(0)] private int startingMoney = 50000;

        [Tooltip("Sim seconds in one game day. At 1x speed one sim second is one real second.")]
        [SerializeField, Min(0.25f)] private float dayLengthSeconds = 3;

        [Tooltip("Every new nursery starts with a free mother plant of this species and a tray of its cuttings.")]
        [SerializeField] private SpeciesDefinition starterSpecies;

        [Tooltip("°C the glasshouse heating starts set to.")]
        [SerializeField] private float startingHeatTarget = 16;

        [Header("Bench")]
        [Tooltip("Width and depth of the block of slots, from the front-left corner, a new nursery owns.")]
        [SerializeField, Min(1)] private int startingBenchWidth = 2;
        [SerializeField, Min(1)] private int startingBenchDepth = 2;

        [Tooltip("Pence for the first bench slot bought beyond the starting block.")]
        [SerializeField, Min(0)] private int firstExtraBenchSlotPrice = 5000;

        [Tooltip("Each further bench slot costs this many times the one before.")]
        [SerializeField, Min(1)] private float extraBenchSlotPriceGrowth = 1.3f;

        [Header("Growth")]
        [Tooltip("Multiplies every species' grow times. Below 1 speeds the whole game up.")]
        [SerializeField, Min(0.05f)] private float growthTimeScale = 1;

        [Tooltip("Days a mother plant holds ready cuttings before they get leggy.")]
        [SerializeField, Min(0)] private float cuttingHoldDays = 14;

        [Tooltip("Cuttings lost per day once they're leggy.")]
        [SerializeField, Min(0)] private float leggyCuttingsLostPerDay = 1;

        [Header("Prices")]
        [Tooltip("Price multiplier for a 1, 2 and 3 star plant, in every channel.")]
        [SerializeField] private float[] qualityPriceMultipliers = { 1f, 1.25f, 1.6f };

        [Tooltip("Price multiplier on the base price for Supermarket, Independent buyer and Direct sales.")]
        [SerializeField] private float[] channelPriceMultipliers = { 1f, 1.6f, 2.5f };

        [Header("Supermarket contracts")]
        [SerializeField, Min(0)] private int maxContractOffers = 2;
        [SerializeField, Min(0)] private int maxActiveContracts = 2;

        [Tooltip("Days between new offers while the board has room.")]
        [SerializeField, Min(1)] private int daysBetweenContractOffers = 14;

        [Tooltip("Days an offer waits to be accepted.")]
        [SerializeField, Min(1)] private int contractOfferLifetimeDays = 21;

        [SerializeField, Min(1)] private int contractDeliveryIntervalDays = 14;
        [SerializeField, Min(1)] private int minContractDeliveries = 2;
        [SerializeField, Min(1)] private int maxContractDeliveries = 4;

        [Tooltip("Most plants per delivery at zero reputation.")]
        [SerializeField, Min(1)] private int baseContractPlantsPerDelivery = 16;

        [Tooltip("Extra plants per delivery per point of reputation.")]
        [SerializeField, Min(0)] private float contractPlantsPerReputation = 1;

        [Tooltip("Fine for a short delivery, as a fraction of what the missing plants would have paid.")]
        [SerializeField, Range(0, 2)] private float shortDeliveryFineFraction = 0.5f;

        [SerializeField, Min(0)] private int reputationGainPerFullDelivery = 2;
        [SerializeField, Min(0)] private int reputationLossPerShortDelivery = 3;

        [Header("Independent buyer")]
        [SerializeField, Min(0)] private int buyerWishListLines = 2;
        [SerializeField, Min(1)] private int buyerMaxPlantsPerLine = 8;
        [SerializeField, Min(0)] private int reputationGainPerWishListLineFilled = 1;

        public int StartingMoney => startingMoney;
        public double DayLengthSeconds => dayLengthSeconds;
        public ISpeciesDefinition StarterSpecies => starterSpecies;
        public double StartingHeatTarget => startingHeatTarget;
        public int StartingBenchWidth => startingBenchWidth;
        public int StartingBenchDepth => startingBenchDepth;
        public int FirstExtraBenchSlotPrice => firstExtraBenchSlotPrice;
        public double ExtraBenchSlotPriceGrowth => extraBenchSlotPriceGrowth;

        public double GrowthTimeScale => growthTimeScale;
        public double CuttingHoldDays => cuttingHoldDays;
        public double LeggyCuttingsLostPerDay => leggyCuttingsLostPerDay;

        public double GetQualityPriceMultiplier(int stars) =>
            qualityPriceMultipliers[Mathf.Clamp(stars - 1, 0, qualityPriceMultipliers.Length - 1)];

        public double GetChannelPriceMultiplier(SalesChannel channel) =>
            channelPriceMultipliers[Mathf.Clamp((int)channel, 0, channelPriceMultipliers.Length - 1)];

        public int MaxContractOffers => maxContractOffers;
        public int MaxActiveContracts => maxActiveContracts;
        public int DaysBetweenContractOffers => daysBetweenContractOffers;
        public int ContractOfferLifetimeDays => contractOfferLifetimeDays;
        public int ContractDeliveryIntervalDays => contractDeliveryIntervalDays;
        public int MinContractDeliveries => minContractDeliveries;
        public int MaxContractDeliveries => Mathf.Max(minContractDeliveries, maxContractDeliveries);
        public int BaseContractPlantsPerDelivery => baseContractPlantsPerDelivery;
        public double ContractPlantsPerReputation => contractPlantsPerReputation;
        public double ShortDeliveryFineFraction => shortDeliveryFineFraction;
        public int ReputationGainPerFullDelivery => reputationGainPerFullDelivery;
        public int ReputationLossPerShortDelivery => reputationLossPerShortDelivery;
        public int BuyerWishListLines => buyerWishListLines;
        public int BuyerMaxPlantsPerLine => buyerMaxPlantsPerLine;
        public int ReputationGainPerWishListLineFilled => reputationGainPerWishListLineFilled;

        // Both arrays are indexed by an enum or star count, so keep exactly one entry each even if resized in the Inspector.
        private void OnValidate()
        {
            if (qualityPriceMultipliers == null || qualityPriceMultipliers.Length != HarvestQuality.MaxStars)
                System.Array.Resize(ref qualityPriceMultipliers, HarvestQuality.MaxStars);

            var channelCount = System.Enum.GetValues(typeof(SalesChannel)).Length;
            if (channelPriceMultipliers == null || channelPriceMultipliers.Length != channelCount)
                System.Array.Resize(ref channelPriceMultipliers, channelCount);
        }
    }
}
