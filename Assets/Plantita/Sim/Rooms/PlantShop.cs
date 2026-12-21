using System;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;
using Plantita.Sim.Sales;
using Plantita.Sim.Timing;

namespace Plantita.Sim.Rooms
{
    /// <summary>
    /// The nursery's own shop. Once bought, ready trays go on its shelves and walk-in customers buy one plant each at
    /// direct prices. Footfall is higher at weekends, in spring and before Christmas, and with advertising, and it
    /// builds up over the first weeks of trading. The shop pays rent every week it's open; mothballing it stops the
    /// rent and the sales, and footfall has to build up again afterwards. Seeded, so a given seed always sells the same.
    /// </summary>
    public sealed class PlantShop
    {
        private const double StartingFootfallShare = 0.25;

        private readonly IRoomSettings settings;
        private readonly IEconomySettings economy;
        private readonly Calendar calendar;
        private readonly Random random;

        internal PlantShop(IRoomSettings settings, IEconomySettings economy, Calendar calendar, int seed)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.economy = economy ?? throw new ArgumentNullException(nameof(economy));
            this.calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
            random = new Random(seed);
            Shelves = new Shelves(() => settings.ShopShelfSlots);
        }

        public Shelves Shelves { get; }

        /// <summary>Whether the shop has been bought. Set by the nursery from its upgrades.</summary>
        public Func<bool> IsOwned { get; set; } = () => false;

        /// <summary>Multiplies footfall, such as from web advertising.</summary>
        public Func<double> FootfallMultiplier { get; set; } = () => 1;

        /// <summary>Closed for now by the player: no rent and no customers.</summary>
        public bool IsMothballed { get; private set; }

        /// <summary>Bought and not mothballed: customers come and rent is due.</summary>
        public bool IsTrading => IsOwned() && !IsMothballed;

        /// <summary>Whole weeks traded since the shop opened or last came out of mothballs.</summary>
        public int WeeksTrading { get; private set; }

        /// <summary>0.25 to 1: how far footfall has built up.</summary>
        public double FootfallBuildUp =>
            settings.ShopFootfallBuildUpWeeks <= 0
                ? 1
                : Math.Min(1, StartingFootfallShare + (1 - StartingFootfallShare) * WeeksTrading / settings.ShopFootfallBuildUpWeeks);

        /// <summary>Customers expected today, before chance.</summary>
        public double ExpectedCustomersToday
        {
            get
            {
                if (!IsTrading)
                    return 0;
                var footfall = Math.Max(0, settings.ShopCustomersPerDay) * FootfallBuildUp * Math.Max(0, FootfallMultiplier());
                if (calendar.Weekday == Weekday.Saturday || calendar.Weekday == Weekday.Sunday)
                    footfall *= Math.Max(0, settings.ShopWeekendFootfall);
                if (IsPeakSeason)
                    footfall *= Math.Max(0, settings.ShopPeakSeasonFootfall);
                return footfall;
            }
        }

        /// <summary>Spring, or the last five weeks of the year before Christmas.</summary>
        public bool IsPeakSeason => calendar.Season == Season.Spring || calendar.WeekOfYear > Calendar.WeeksPerYear - 5;

        /// <summary>Plants sold and customers turned away since the week began.</summary>
        public int SoldThisWeek { get; private set; }
        public int MissedThisWeek { get; private set; }

        /// <summary>Raised after each sale, with the species, its stars and what it fetched.</summary>
        public event Action<ISpeciesDefinition, int, int> Sold;

        /// <summary>Raised after the shop is mothballed or reopened.</summary>
        public event Action MothballChanged;

        /// <summary>What one plant from this tray fetches in the shop, in whole pounds.</summary>
        public int PriceFor(Tray tray) =>
            Pricing.RoundToPounds(Pricing.PricePerPlant(tray.Species, tray.QualityStars, SalesChannel.Direct, economy));

        public void Mothball()
        {
            if (!IsOwned() || IsMothballed)
                return;
            IsMothballed = true;
            WeeksTrading = 0;
            MothballChanged?.Invoke();
        }

        public void Reopen()
        {
            if (!IsMothballed)
                return;
            IsMothballed = false;
            MothballChanged?.Invoke();
        }

        /// <summary>Serves the day's customers. Each buys one plant, chosen at random from the shelves.</summary>
        internal void ServeDay(Wallet wallet, Reputation reputation)
        {
            if (!IsTrading)
                return;

            var expected = ExpectedCustomersToday;
            var customers = (int)Math.Floor(expected);
            if (random.NextDouble() < expected - customers)
                customers++;

            for (var i = 0; i < customers; i++)
            {
                var tray = PickTray();
                if (tray == null)
                {
                    MissedThisWeek++;
                    continue;
                }

                var species = tray.Species;
                var stars = tray.QualityStars;
                var price = PriceFor(tray);
                Shelves.RemovePlants(tray, 1);
                SoldThisWeek++;
                wallet.Earn(price, MoneyReason.Sales);
                reputation.Change(ReputationTrack.Customer, Math.Max(0, settings.ReputationGainPerShopPlant));
                Sold?.Invoke(species, stars, price);
            }
        }

        /// <summary>Charges the week's rent if trading, counts the week towards footfall and starts the weekly tallies again.</summary>
        internal void CloseWeek(Wallet wallet)
        {
            if (IsTrading)
            {
                wallet.Charge(Math.Max(0, settings.ShopWeeklyRent), MoneyReason.ShopRent);
                WeeksTrading++;
            }
            SoldThisWeek = 0;
            MissedThisWeek = 0;
        }

        // Weighted by plants, so a full tray is as likely to sell as several small ones.
        private Tray PickTray()
        {
            var plants = Shelves.PlantCount;
            if (plants == 0)
                return null;
            var pick = random.Next(plants);
            foreach (var tray in Shelves.Trays)
            {
                if (pick < tray.Count)
                    return tray;
                pick -= tray.Count;
            }
            return null;
        }
    }
}
