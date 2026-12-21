using Plantita.Sim.Plants;
using Plantita.Sim.Sales;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// Balance numbers for money, days, sales, bills and growth. Implemented by a ScriptableObject on the Unity side and
    /// read live like ISpeciesDefinition, so balance can be tuned during Play. Money is in pence; times in days.
    /// </summary>
    public interface IEconomySettings : IGrowthSettings, IRunningCostSettings, Events.IEventSettings, Rooms.IRoomSettings
    {
        int StartingMoney { get; }

        /// <summary>Sim seconds in one nursery day.</summary>
        double DayLengthSeconds { get; }

        /// <summary>The species of the starter mother plant and tray of cuttings every new nursery gets.</summary>
        ISpeciesDefinition StarterSpecies { get; }

        /// <summary>°C the glasshouse heating starts set to.</summary>
        double StartingHeatTarget { get; }

        /// <summary>Price multiplier for a 1, 2 or 3 star plant, in every channel.</summary>
        double GetQualityPriceMultiplier(int stars);

        /// <summary>Price multiplier on the species' base (supermarket) price for each sales channel.</summary>
        double GetChannelPriceMultiplier(SalesChannel channel);

        /// <summary>Orders each board holds. Both top up to this at the start of every week.</summary>
        int MaxSupermarketOrders { get; }
        int MaxLocalShopOrders { get; }

        /// <summary>Most plants a supermarket order asks for at zero reputation. Each asks for at least half this.</summary>
        int BaseSupermarketOrderPlants { get; }

        /// <summary>Extra plants a supermarket order may ask for per point of reputation.</summary>
        double SupermarketOrderPlantsPerReputation { get; }

        /// <summary>Most plants a local shop order asks for.</summary>
        int MaxLocalShopOrderPlants { get; }

        int ReputationGainPerSupermarketOrder { get; }
        int ReputationGainPerLocalShopOrder { get; }

        /// <summary>Customer reputation for each plant sold at the market.</summary>
        int ReputationGainPerMarketPlant { get; }

        /// <summary>Supplier reputation for each purchase of plants or seed.</summary>
        int SupplierReputationPerPurchase { get; }

        /// <summary>Supplier reputation for each week that ends without an overdraft.</summary>
        int SupplierReputationPerWeekPaid { get; }

        /// <summary>Supplier reputation lost for each week that ends overdrawn.</summary>
        int SupplierReputationLostPerWeekOverdrawn { get; }

        /// <summary>0 to 1: the share of each reputation score a Fresh Start costs.</summary>
        double FreshStartReputationLoss { get; }

        /// <summary>Plants the local market takes each week.</summary>
        int MarketPlantsPerWeek { get; }

        /// <summary>Width and depth of the block of bench slots, from the front-left corner, a new nursery owns.</summary>
        int StartingBenchWidth { get; }
        int StartingBenchDepth { get; }

        /// <summary>Pence for the first bench slot bought beyond the starting block.</summary>
        int FirstExtraBenchSlotPrice { get; }

        /// <summary>Each further bench slot costs this many times the one before.</summary>
        double ExtraBenchSlotPriceGrowth { get; }
    }
}
