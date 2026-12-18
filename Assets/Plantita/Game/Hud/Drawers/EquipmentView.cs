using Plantita.Game.Hud.Drag;
using Plantita.Sim;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>
    /// The Buy drawer's Equipment tab. Holds the bench space card: hold it and drag it onto an empty space on the bench to buy that
    /// slot, each one dearer than the last. Shows "Nothing to buy yet" once the whole bench is owned.
    /// </summary>
    public sealed class EquipmentView
    {
        private const string CantAffordClass = "buy-card--cant-afford";

        private readonly Nursery nursery;
        private readonly Label price;
        private readonly VisualElement empty;
        private int shownPrice = -1;

        public EquipmentView(VisualElement page, Nursery nursery, TrayDrag drag)
        {
            this.nursery = nursery;
            empty = page.Q("equipment-empty");

            BenchSpaceCard = new VisualElement { name = "buy-bench-space", tooltip = "Hold and drag onto an empty space on the bench to buy it" };
            BenchSpaceCard.AddToClassList(BuyDrawerView.CardClass);
            BenchSpaceCard.AddToClassList("buy-card--equipment");
            var icon = new GlyphIcon { Glyph = Glyph.BenchSpace };
            icon.AddToClassList("buy-card__icon");
            BenchSpaceCard.Add(icon);
            var label = new Label("Bench space") { pickingMode = PickingMode.Ignore };
            label.AddToClassList("buy-card__kind");
            BenchSpaceCard.Add(label);
            price = new Label { pickingMode = PickingMode.Ignore };
            price.AddToClassList("buy-card__price");
            BenchSpaceCard.Add(price);
            page.Insert(0, BenchSpaceCard);

            drag.RegisterSource(BenchSpaceCard, () => nursery.HasBenchSlotsToBuy ? new BenchSpaceDrop(nursery) : null);
            Refresh();
        }

        public VisualElement BenchSpaceCard { get; }
        public string PriceText => price.text;

        public void Refresh()
        {
            var anyLeft = nursery.HasBenchSlotsToBuy;
            BenchSpaceCard.EnableInClassList("hidden", !anyLeft);
            empty.EnableInClassList("hidden", anyLeft);
            if (!anyLeft)
                return;

            var next = nursery.NextBenchSlotPrice;
            if (next != shownPrice)
            {
                shownPrice = next;
                price.text = HudText.Money(next);
            }
            BenchSpaceCard.EnableInClassList(CantAffordClass, nursery.Wallet.Money < next);
        }
    }
}
