namespace Plantita.Sim.Rooms
{
    /// <summary>Balance numbers for the stock room and the plant shop. Money in pence; times in days.</summary>
    public interface IRoomSettings
    {
        /// <summary>Trays the stock room holds before any shelving is bought.</summary>
        int StockRoomSlots { get; }

        /// <summary>Trays the plant shop's shelves hold.</summary>
        int ShopShelfSlots { get; }

        /// <summary>Walk-in customers a day on a weekday outside the busy seasons, once footfall has built up.</summary>
        double ShopCustomersPerDay { get; }

        /// <summary>Multiplies footfall on Saturdays and Sundays.</summary>
        double ShopWeekendFootfall { get; }

        /// <summary>Multiplies footfall in spring and in the run-up to Christmas.</summary>
        double ShopPeakSeasonFootfall { get; }

        /// <summary>Weeks of trading for footfall to build up from a quarter to full. Mothballing starts it again.</summary>
        int ShopFootfallBuildUpWeeks { get; }

        /// <summary>Pence charged each week the shop is open: rates and utilities.</summary>
        int ShopWeeklyRent { get; }

        /// <summary>Customer reputation for each plant sold in the shop.</summary>
        int ReputationGainPerShopPlant { get; }
    }
}
