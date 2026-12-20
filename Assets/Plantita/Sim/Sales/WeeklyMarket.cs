using System;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Sim.Sales
{
    /// <summary>
    /// The local market: sells a few ready plants a week straight from the benches at local shop prices, with no upgrade
    /// needed, so a struggling nursery always has some income. The allowance comes back every Saturday. Each plant sold
    /// earns customer reputation.
    /// </summary>
    public sealed class WeeklyMarket
    {
        private readonly IEconomySettings settings;
        private readonly Wallet wallet;
        private readonly Glasshouse glasshouse;
        private readonly Reputation reputation;

        public WeeklyMarket(IEconomySettings settings, Wallet wallet, Glasshouse glasshouse, Reputation reputation, Calendar calendar)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.glasshouse = glasshouse ?? throw new ArgumentNullException(nameof(glasshouse));
            this.reputation = reputation ?? throw new ArgumentNullException(nameof(reputation));
            if (calendar == null)
                throw new ArgumentNullException(nameof(calendar));

            PlantsLeft = settings.MarketPlantsPerWeek;
            calendar.DayStarted += () =>
            {
                if (calendar.Weekday == Weekday.Saturday)
                    PlantsLeft = settings.MarketPlantsPerWeek;
            };
        }

        /// <summary>Plants the market will still take before next Saturday.</summary>
        public int PlantsLeft { get; private set; }

        /// <summary>Raised after a sale, with the species, how many and what they fetched.</summary>
        public event Action<ISpeciesDefinition, int, int> Sold;

        /// <summary>What count plants from this tray would fetch at the market, in whole pounds.</summary>
        public int PriceFor(Tray tray, int count) =>
            Pricing.RoundToPounds(count * tray.Species.BasePrice * settings.GetQualityPriceMultiplier(tray.QualityStars) *
                                  settings.GetChannelPriceMultiplier(SalesChannel.IndependentBuyer));

        /// <summary>How many of this slot's plants the market would take now.</summary>
        public int SellableFrom(BenchSlot slot) =>
            slot?.Tray != null && slot.Tray.IsReadyToSell ? Math.Min(slot.Tray.Count, PlantsLeft) : 0;

        /// <summary>Sells as many ready plants from this slot as the market will take, up to count. Returns how many sold.</summary>
        public int TrySell(SlotCoord coord, int count)
        {
            var slot = glasshouse.GetSlot(coord);
            var selling = Math.Min(count, SellableFrom(slot));
            if (selling <= 0)
                return 0;

            var tray = slot.Tray;
            var species = tray.Species;
            var price = PriceFor(tray, selling);
            glasshouse.RemovePlants(slot, selling);
            PlantsLeft -= selling;
            wallet.Earn(price, MoneyReason.Sales);
            reputation.Change(ReputationTrack.Customer, selling * Math.Max(0, settings.ReputationGainPerMarketPlant));
            Sold?.Invoke(species, selling, price);
            return selling;
        }
    }
}
