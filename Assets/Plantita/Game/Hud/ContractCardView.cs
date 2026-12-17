using Plantita.Game.Plants;
using Plantita.Sim.Sales;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// One supermarket contract on the board. An offer shows its total value and how long it stays open, and tapping it
    /// accepts it; an accepted contract shows this delivery's progress and the days until it's due.
    /// Text is rewritten only when the numbers behind it change.
    /// </summary>
    public sealed class ContractCardView
    {
        private const string UrgentClass = "contract-card--urgent";
        private const string OfferClass = "contract-card--offer";
        private const float UrgentFraction = 0.25f;

        private readonly Label progressLabel;
        private readonly Label rewardLabel;
        private readonly VisualElement deadlineFill;
        private readonly Label deadlineLabel;
        private int shownDelivered = -1;
        private int shownDays = -1;
        private bool shownAccepted;

        public ContractCardView(VisualElement element, Contract contract, System.Action<Contract> onOfferTapped)
        {
            Element = element;
            Contract = contract;

            var icon = element.Q("icon");
            var species = contract.Species as SpeciesDefinition;
            if (species != null && species.Icon != null)
                icon.style.backgroundImage = new StyleBackground(species.Icon);

            element.Q<Label>("title").text = $"{contract.Species.DisplayName} ×{contract.PlantsPerDelivery}";
            StarRow.Show(element.Q("stars"), contract.MinStars);

            progressLabel = element.Q<Label>("progress");
            rewardLabel = element.Q<Label>("reward");
            deadlineFill = element.Q("deadline-fill");
            deadlineLabel = element.Q<Label>("deadline");
            element.RegisterCallback<ClickEvent>(_ =>
            {
                if (!Contract.IsAccepted)
                    onOfferTapped(Contract);
            });
            Refresh();
        }

        public VisualElement Element { get; }
        public Contract Contract { get; }

        public void Refresh()
        {
            var accepted = Contract.IsAccepted;
            if (shownAccepted != accepted || shownDelivered < 0)
            {
                shownAccepted = accepted;
                Element.EnableInClassList(OfferClass, !accepted);
                rewardLabel.text = accepted
                    ? $"{HudText.Money(Contract.PricePerPlant)} each"
                    : HudText.Money(Contract.TotalValue);
                shownDelivered = -1;
                shownDays = -1;
            }

            if (shownDelivered != Contract.DeliveredThisPeriod)
            {
                shownDelivered = Contract.DeliveredThisPeriod;
                progressLabel.text = accepted
                    ? $"{Contract.DeliveredThisPeriod}/{Contract.PlantsPerDelivery} · {Contract.DeliveriesDue + 1} of {Contract.TotalDeliveries}"
                    : $"{Contract.TotalDeliveries} deliveries";
            }

            var days = accepted ? Contract.DaysUntilDue : Contract.OfferDaysRemaining;
            if (shownDays != days)
            {
                shownDays = days;
                deadlineLabel.text = accepted ? HudText.Days(days) : $"tap to accept · {HudText.Days(days)}";
            }

            var fraction = accepted ? Mathf.Clamp01((float)days / Contract.DeliveryIntervalDays) : 1f;
            deadlineFill.style.width = Length.Percent(fraction * 100);
            Element.EnableInClassList(UrgentClass, accepted && fraction < UrgentFraction && Contract.StillWantedThisPeriod > 0);
        }
    }

    /// <summary>Lights the first N of a row of star glyphs.</summary>
    public static class StarRow
    {
        public const string LitClass = "star--lit";

        public static void Show(VisualElement row, int stars)
        {
            var index = 0;
            foreach (var star in row.Children())
                star.EnableInClassList(LitClass, index++ < stars);
        }
    }
}
