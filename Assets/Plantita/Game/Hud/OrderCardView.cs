using Plantita.Game.Plants;
using Plantita.Sim.Orders;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>One order on the board. Text is rewritten only when a delivery changes it; the deadline bar moves every frame.</summary>
    public sealed class OrderCardView
    {
        private const string UrgentClass = "order-card--urgent";
        private const float UrgentFraction = 0.25f;

        private readonly Label progressLabel;
        private readonly VisualElement deadlineFill;
        private readonly Label deadlineLabel;
        private int shownDelivered = -1;
        private int shownSeconds = -1;

        public OrderCardView(VisualElement element, Order order)
        {
            Element = element;
            Order = order;

            var icon = element.Q("icon");
            var species = order.Species as SpeciesDefinition;
            if (species != null && species.Icon != null)
                icon.style.backgroundImage = new StyleBackground(species.Icon);

            element.Q<Label>("title").text = $"{order.Species.DisplayName} ×{order.Quantity}";
            element.Q<Label>("reward").text = order.Reward.ToString();
            StarRow.Show(element.Q("stars"), order.MinStars);

            progressLabel = element.Q<Label>("progress");
            deadlineFill = element.Q("deadline-fill");
            deadlineLabel = element.Q<Label>("deadline");
            Refresh();
        }

        public VisualElement Element { get; }
        public Order Order { get; }

        public void Refresh()
        {
            if (shownDelivered != Order.Delivered)
            {
                shownDelivered = Order.Delivered;
                progressLabel.text = $"{Order.Delivered}/{Order.Quantity}";
            }

            var seconds = Mathf.CeilToInt((float)Order.SecondsRemaining);
            if (shownSeconds != seconds)
            {
                shownSeconds = seconds;
                deadlineLabel.text = HudText.Clock(seconds);
            }

            var fraction = Mathf.Clamp01((float)Order.TimeLeftFraction);
            deadlineFill.style.width = Length.Percent(fraction * 100);
            Element.EnableInClassList(UrgentClass, fraction < UrgentFraction);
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
