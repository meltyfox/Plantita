using Plantita.Game.Plants;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;
using UnityEngine;

namespace Plantita.Game.Economy
{
    /// <summary>Balance numbers for money, days, sales, bills and growth, tunable in the Inspector during Play. Money is pence.</summary>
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

        [Tooltip("0 to 1: a mature plant below this water or temperature satisfaction is unhealthy.")]
        [SerializeField, Range(0, 1)] private float motherStressSatisfaction = 0.4f;

        [Tooltip("Unhealthy days, net of healthy ones, before a mature plant becomes stressed.")]
        [SerializeField, Min(0)] private float motherStressDays = 3;

        [Tooltip("Healthy days in a row a stressed mature plant needs to recover.")]
        [SerializeField, Min(0)] private float motherRecoveryDays = 7;

        [Tooltip("Days a finished tray stays prime once ready to sell, before it becomes overgrown.")]
        [SerializeField, Min(0)] private float primeDays = 21;

        [Tooltip("Days per star an overgrown tray loses, down to one star. Zero turns the loss off.")]
        [SerializeField, Min(0)] private float overgrownDaysPerStarLost = 14;

        [Header("Prices")]
        [Tooltip("Price multiplier for a 1, 2 and 3 star plant, in every channel.")]
        [SerializeField] private float[] qualityPriceMultipliers = { 1f, 1.25f, 1.6f };

        [Tooltip("Price multiplier on the base price for Supermarket, Independent buyer and Direct sales.")]
        [SerializeField] private float[] channelPriceMultipliers = { 1f, 1.6f, 2.5f };

        [Header("Orders")]
        [Tooltip("Orders each board holds. Both top up to this at the start of every week.")]
        [SerializeField, Min(0)] private int maxSupermarketOrders = 3;
        [SerializeField, Min(0)] private int maxLocalShopOrders = 3;

        [Tooltip("Most plants a supermarket order asks for at zero reputation. Each asks for at least half this.")]
        [SerializeField, Min(1)] private int baseSupermarketOrderPlants = 16;

        [Tooltip("Extra plants a supermarket order may ask for per point of reputation.")]
        [SerializeField, Min(0)] private float supermarketOrderPlantsPerReputation = 1;

        [Tooltip("Most plants a local shop order asks for.")]
        [SerializeField, Min(1)] private int maxLocalShopOrderPlants = 8;

        [SerializeField, Min(0)] private int reputationGainPerSupermarketOrder = 2;
        [SerializeField, Min(0)] private int reputationGainPerLocalShopOrder = 1;

        [Header("Stock room and plant shop")]
        [Tooltip("Trays the stock room holds before any shelving is bought.")]
        [SerializeField, Min(0)] private int stockRoomSlots = 2;

        [Tooltip("Trays the plant shop's shelves hold.")]
        [SerializeField, Min(0)] private int shopShelfSlots = 4;

        [Tooltip("Walk-in customers a day on a weekday outside the busy seasons, once footfall has built up.")]
        [SerializeField, Min(0)] private float shopCustomersPerDay = 3f;

        [Tooltip("Multiplies shop footfall on Saturdays and Sundays.")]
        [SerializeField, Min(0)] private float shopWeekendFootfall = 1.6f;

        [Tooltip("Multiplies shop footfall in spring and the last five weeks of the year.")]
        [SerializeField, Min(0)] private float shopPeakSeasonFootfall = 1.3f;

        [Tooltip("Weeks of trading for footfall to build up from a quarter to full.")]
        [SerializeField, Min(0)] private int shopFootfallBuildUpWeeks = 4;

        [Tooltip("Pence charged each week the shop is open.")]
        [SerializeField, Min(0)] private int shopWeeklyRent = 6000;

        [Tooltip("Customer reputation for each plant sold in the shop.")]
        [SerializeField, Min(0)] private int reputationGainPerShopPlant = 1;

        [Header("Market and reputation")]
        [Tooltip("Plants the local market takes each week. The allowance comes back every Saturday.")]
        [SerializeField, Min(0)] private int marketPlantsPerWeek = 6;

        [Tooltip("0 to 1: the share of each reputation score a Fresh Start costs.")]
        [SerializeField, Range(0, 1)] private float freshStartReputationLoss = 0.25f;

        [Tooltip("Customer reputation for each plant sold at the market.")]
        [SerializeField, Min(0)] private int reputationGainPerMarketPlant = 1;

        [Tooltip("Supplier reputation for each purchase of plants or seed.")]
        [SerializeField, Min(0)] private int supplierReputationPerPurchase = 1;

        [Tooltip("Supplier reputation for each week that ends without an overdraft.")]
        [SerializeField, Min(0)] private int supplierReputationPerWeekPaid = 1;

        [Tooltip("Supplier reputation lost for each week that ends overdrawn.")]
        [SerializeField, Min(0)] private int supplierReputationLostPerWeekOverdrawn = 2;

        [Header("Events")]
        [Tooltip("Chance each Monday of a new event in the alert stack.")]
        [SerializeField, Range(0, 1)] private float eventChancePerWeek = 0.5f;

        [Tooltip("Pence: below this balance, with at most one tray growing, the nursery is struggling.")]
        [SerializeField, Min(0)] private int strugglingBalance = 5000;

        [Tooltip("Multiplies the chance of free-plant events while the nursery is struggling.")]
        [SerializeField, Min(0)] private float freePlantWeightWhenStruggling = 3;

        [Tooltip("Pence: above this balance the nursery is comfortable.")]
        [SerializeField, Min(0)] private int comfortableBalance = 300000;

        [Tooltip("Multiplies the chance of bad events and opportunities while the nursery is comfortable.")]
        [SerializeField, Min(0)] private float hardTimesWeightWhenComfortable = 2;

        [Header("Weekly bills")]
        [Tooltip("Pence of rent and sundries charged every week.")]
        [SerializeField, Min(0)] private int weeklyOverheads = 300;

        [Tooltip("Pence of water each time a tray or mature plant is watered.")]
        [SerializeField, Min(0)] private int waterCostPerWatering = 10;

        [Tooltip("kWh to hold one owned bench slot one °C above its unheated temperature for a day.")]
        [SerializeField, Min(0)] private float heatLossPerDegreePerSlot = 0.08f;

        [Tooltip("Fraction of the overdraft charged as interest each week.")]
        [SerializeField, Range(0, 0.5f)] private float overdraftWeeklyInterest = 0.02f;

        [Header("Energy market")]
        [Tooltip("X: point in the year (0 spring, 0.25 summer, 0.5 autumn, 0.75 winter). Y: pence per kWh before market swings.")]
        [SerializeField] private AnimationCurve baseEnergyPrice = new AnimationCurve(
            new Keyframe(0, 11), new Keyframe(0.375f, 8), new Keyframe(0.625f, 12), new Keyframe(0.875f, 16), new Keyframe(1, 11));

        [Tooltip("Largest daily step of the market, as a fraction of the base price.")]
        [SerializeField, Range(0, 0.5f)] private float energyPriceDailyVolatility = 0.03f;

        [Tooltip("Furthest the market wanders from the base price either way, as a fraction of it.")]
        [SerializeField, Range(0, 1)] private float energyPriceMaxSwing = 0.25f;

        [Tooltip("Multiplies the energy price during a price rise.")]
        [SerializeField, Min(1)] private float energyShockMultiplier = 1.4f;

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
        public double MotherStressSatisfaction => motherStressSatisfaction;
        public double MotherStressDays => motherStressDays;
        public double MotherRecoveryDays => motherRecoveryDays;
        public double PrimeDays => primeDays;
        public double OvergrownDaysPerStarLost => overgrownDaysPerStarLost;
        public double FreshStartReputationLoss => freshStartReputationLoss;
        public int StockRoomSlots => stockRoomSlots;
        public int ShopShelfSlots => shopShelfSlots;
        public double ShopCustomersPerDay => shopCustomersPerDay;
        public double ShopWeekendFootfall => shopWeekendFootfall;
        public double ShopPeakSeasonFootfall => shopPeakSeasonFootfall;
        public int ShopFootfallBuildUpWeeks => shopFootfallBuildUpWeeks;
        public int ShopWeeklyRent => shopWeeklyRent;
        public int ReputationGainPerShopPlant => reputationGainPerShopPlant;

        public double GetQualityPriceMultiplier(int stars) =>
            qualityPriceMultipliers[Mathf.Clamp(stars - 1, 0, qualityPriceMultipliers.Length - 1)];

        public double GetChannelPriceMultiplier(SalesChannel channel) =>
            channelPriceMultipliers[Mathf.Clamp((int)channel, 0, channelPriceMultipliers.Length - 1)];

        public int MaxSupermarketOrders => maxSupermarketOrders;
        public int MaxLocalShopOrders => maxLocalShopOrders;
        public int BaseSupermarketOrderPlants => baseSupermarketOrderPlants;
        public double SupermarketOrderPlantsPerReputation => supermarketOrderPlantsPerReputation;
        public int MaxLocalShopOrderPlants => maxLocalShopOrderPlants;
        public int ReputationGainPerSupermarketOrder => reputationGainPerSupermarketOrder;
        public int ReputationGainPerLocalShopOrder => reputationGainPerLocalShopOrder;
        public int MarketPlantsPerWeek => marketPlantsPerWeek;
        public double EventChancePerWeek => eventChancePerWeek;
        public int StrugglingBalance => strugglingBalance;
        public double FreePlantWeightWhenStruggling => freePlantWeightWhenStruggling;
        public int ComfortableBalance => comfortableBalance;
        public double HardTimesWeightWhenComfortable => hardTimesWeightWhenComfortable;
        public int ReputationGainPerMarketPlant => reputationGainPerMarketPlant;
        public int SupplierReputationPerPurchase => supplierReputationPerPurchase;
        public int SupplierReputationPerWeekPaid => supplierReputationPerWeekPaid;
        public int SupplierReputationLostPerWeekOverdrawn => supplierReputationLostPerWeekOverdrawn;

        public int WeeklyOverheads => weeklyOverheads;
        public int WaterCostPerWatering => waterCostPerWatering;
        public double HeatLossPerDegreePerSlot => heatLossPerDegreePerSlot;
        public double OverdraftWeeklyInterest => overdraftWeeklyInterest;
        public double GetBaseEnergyPrice(double yearFraction) => baseEnergyPrice.Evaluate((float)yearFraction);
        public double EnergyPriceDailyVolatility => energyPriceDailyVolatility;
        public double EnergyPriceMaxSwing => energyPriceMaxSwing;
        public double EnergyShockMultiplier => energyShockMultiplier;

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
