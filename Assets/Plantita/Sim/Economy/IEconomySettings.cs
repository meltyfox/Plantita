using Plantita.Sim.Plants;
using Plantita.Sim.Sales;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// Balance numbers for money, days, sales and growth. Implemented by a ScriptableObject on the Unity side and
    /// read live like ISpeciesDefinition, so balance can be tuned during Play. Money is in pence; times in days.
    /// </summary>
    public interface IEconomySettings : IGrowthSettings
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

        int MaxContractOffers { get; }
        int MaxActiveContracts { get; }

        /// <summary>Days between new offers while the board has room. The first offer arrives on the first morning.</summary>
        int DaysBetweenContractOffers { get; }

        /// <summary>Days an offer waits to be accepted before it's withdrawn.</summary>
        int ContractOfferLifetimeDays { get; }

        int ContractDeliveryIntervalDays { get; }
        int MinContractDeliveries { get; }
        int MaxContractDeliveries { get; }

        /// <summary>Most plants per delivery a contract asks for at zero reputation.</summary>
        int BaseContractPlantsPerDelivery { get; }

        /// <summary>Extra plants per delivery a contract may ask for per point of reputation.</summary>
        double ContractPlantsPerReputation { get; }

        /// <summary>Fine for a short delivery, as a fraction of what the missing plants would have been paid.</summary>
        double ShortDeliveryFineFraction { get; }

        int ReputationGainPerFullDelivery { get; }
        int ReputationLossPerShortDelivery { get; }

        /// <summary>Species lines on the independent buyer's weekly wish list.</summary>
        int BuyerWishListLines { get; }

        /// <summary>Most plants the buyer wants on one line.</summary>
        int BuyerMaxPlantsPerLine { get; }

        int ReputationGainPerWishListLineFilled { get; }

        /// <summary>Width and depth of the block of bench slots, from the front-left corner, a new nursery owns.</summary>
        int StartingBenchWidth { get; }
        int StartingBenchDepth { get; }

        /// <summary>Pence for the first bench slot bought beyond the starting block.</summary>
        int FirstExtraBenchSlotPrice { get; }

        /// <summary>Each further bench slot costs this many times the one before.</summary>
        double ExtraBenchSlotPriceGrowth { get; }
    }
}
