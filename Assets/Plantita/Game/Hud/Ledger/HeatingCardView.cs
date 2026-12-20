using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Ledger
{
    /// <summary>
    /// The heating, dropping down from the outside temperature in the ledger strip: the glasshouse's heat target with
    /// a stepper, the energy price, and what heating is costing. Opened by tapping the temperature.
    /// </summary>
    public sealed class HeatingCardView
    {
        /// <summary>Lowest heat target; one step below it turns the heating off.</summary>
        public const int MinHeatTarget = 5;
        public const int MaxHeatTarget = 25;

        private const string HiddenClass = "hidden";
        private const string PriceRiseClass = "ledger-card__value--price-rise";

        private readonly Nursery nursery;
        private readonly Label outside;
        private readonly Label inside;
        private readonly Label target;
        private readonly Label energy;
        private readonly Label perDay;
        private readonly Label thisWeek;
        private readonly Label note;

        public HeatingCardView(VisualElement element, Nursery nursery)
        {
            Element = element;
            this.nursery = nursery;
            outside = element.Q<Label>("heating-outside");
            inside = element.Q<Label>("heating-inside");
            target = element.Q<Label>("heat-target");
            energy = element.Q<Label>("heating-energy");
            perDay = element.Q<Label>("heating-per-day");
            thisWeek = element.Q<Label>("heating-this-week");
            note = element.Q<Label>("heating-note");
            DownButton = element.Q<Button>("heat-down");
            UpButton = element.Q<Button>("heat-up");
            DownButton.clicked += () => Step(-1);
            UpButton.clicked += () => Step(1);
        }

        public VisualElement Element { get; }
        public Button DownButton { get; }
        public Button UpButton { get; }
        public bool IsOpen => !Element.ClassListContains(HiddenClass);
        public string TargetText => target.text;

        private Zone Zone => nursery.Glasshouse.Zones[0];

        public void Open()
        {
            Refresh();
            Element.RemoveFromClassList(HiddenClass);
        }

        public void Close() => Element.AddToClassList(HiddenClass);

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        /// <summary>Called every frame while open: the weather, price and running cost move as the days pass.</summary>
        public void Refresh()
        {
            var weather = nursery.Weather;
            var outsideTemperature = nursery.OutsideTemperature;
            var zone = Zone;
            outside.text = HudText.Temperature(outsideTemperature);
            inside.text = HudText.Temperature(zone.GetTemperature(outsideTemperature, weather.Daylight));
            target.text = HudText.HeatTarget(zone.HeatTarget);
            DownButton.SetEnabled(zone.HeatTarget.HasValue);
            UpButton.SetEnabled(!zone.HeatTarget.HasValue || zone.HeatTarget.Value < MaxHeatTarget);

            var market = nursery.Energy;
            energy.text = HudText.EnergyPrice(market.Price);
            energy.EnableInClassList(PriceRiseClass, market.IsPriceRise);

            perDay.text = HudText.Money(Pence(nursery.Costs.HeatingPerDay(outsideTemperature, weather.Daylight)));
            thisWeek.text = HudText.Money(Pence(nursery.Costs.HeatingThisWeek));

            note.text = !zone.HeatingWorks ? HudText.HeatingBroken(nursery.Effects.DaysLeft(Sim.Events.EventEffectKind.HeatingBreakdown))
                : market.IsPriceRise ? HudText.PriceRise(market.PriceRiseWeeksLeft)
                : !zone.HeatTarget.HasValue ? HudText.HeatingOffNote
                : zone.HeatingDegrees(outsideTemperature, weather.Daylight) <= 0 ? HudText.HeatingIdleNote
                : "";
            note.EnableInClassList(HiddenClass, string.IsNullOrEmpty(note.text));
        }

        /// <summary>Raises or lowers the heat target by a degree; below the lowest target the heating goes off.</summary>
        public void Step(int degrees)
        {
            var zone = Zone;
            if (!zone.HeatTarget.HasValue)
            {
                if (degrees > 0)
                    zone.HeatTarget = MinHeatTarget;
            }
            else
            {
                var next = (int)System.Math.Round(zone.HeatTarget.Value) + degrees;
                zone.HeatTarget = next < MinHeatTarget ? (double?)null : System.Math.Min(MaxHeatTarget, next);
            }
            Refresh();
        }

        // Running costs build up in fractions of a penny; the card shows them to the nearest penny.
        private static int Pence(double pence) => Sim.Economy.Pricing.RoundMoney(pence);
    }
}
