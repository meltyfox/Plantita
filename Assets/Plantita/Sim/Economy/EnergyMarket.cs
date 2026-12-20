using System;
using Plantita.Sim.Timing;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// The price of energy: a seeded random walk around a seasonal base price, so winter is dearer, plus occasional
    /// supplier price rises that multiply it for a few weeks. Steps once a day and rolls for a price rise once a week.
    /// </summary>
    public sealed class EnergyMarket
    {
        private readonly IRunningCostSettings settings;
        private readonly Calendar calendar;
        private readonly Random random;

        // Fraction above or below the base price, within the live EnergyPriceMaxSwing.
        private double swing;

        public EnergyMarket(IRunningCostSettings settings, Calendar calendar, int seed)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
            random = new Random(seed);

            calendar.DayStarted += Step;
            calendar.WeekEnded += OnWeekEnded;
        }

        /// <summary>Pence per kWh the nursery pays today: the market price, or the base price on a fixed tariff.</summary>
        public double Price => HasFixedPrice() ? BasePrice : MarketPrice;

        /// <summary>Pence per kWh on the open market today, including any price rise.</summary>
        public double MarketPrice => Math.Max(0, BasePrice * (1 + swing) * (IsPriceRise ? settings.EnergyShockMultiplier : 1));

        /// <summary>Whether the nursery is on a fixed tariff, which pays the base price whatever the market does.</summary>
        public Func<bool> HasFixedPrice { get; set; } = () => false;

        /// <summary>Today's seasonal price before market swings and price rises.</summary>
        public double BasePrice => Math.Max(0, settings.GetBaseEnergyPrice(calendar.YearFraction));

        /// <summary>Weeks left of the current price rise; zero when there isn't one.</summary>
        public int PriceRiseWeeksLeft { get; private set; }

        public bool IsPriceRise => PriceRiseWeeksLeft > 0;

        /// <summary>Raised when a price rise starts, by chance or from StartPriceRise.</summary>
        public event Action PriceRiseStarted;

        /// <summary>Starts a price rise for this many weeks, or extends the current one to that length.</summary>
        public void StartPriceRise(int weeks)
        {
            if (weeks <= PriceRiseWeeksLeft)
                return;

            var wasRising = IsPriceRise;
            PriceRiseWeeksLeft = weeks;
            if (!wasRising)
                PriceRiseStarted?.Invoke();
        }

        private void Step()
        {
            var maxSwing = Math.Max(0, settings.EnergyPriceMaxSwing);
            var step = (random.NextDouble() * 2 - 1) * Math.Max(0, settings.EnergyPriceDailyVolatility);
            swing = Math.Max(-maxSwing, Math.Min(maxSwing, swing + step));
        }

        private void OnWeekEnded(int week)
        {
            // Rolled every week, even during a price rise, so the random sequence doesn't depend on when rises happen.
            var roll = random.NextDouble();
            if (PriceRiseWeeksLeft > 0)
                PriceRiseWeeksLeft--;
            else if (roll < settings.EnergyShockChancePerWeek)
                StartPriceRise(settings.EnergyShockWeeks);
        }
    }
}
