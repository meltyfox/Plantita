using System;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The inspector's action buttons for the slot it shows. A tap on a slot already does the most likely job; these
    /// cover the rest, such as choosing between a contract and the shop buyer, or watering a tray that could be potted on.
    /// Buttons that can't apply are hidden; ones that apply but have no taker right now are disabled.
    /// </summary>
    public sealed class SlotActionsView
    {
        private const string HiddenClass = "hidden";

        private readonly Nursery nursery;
        private readonly Action<SlotActionResult> onResult;
        private readonly Label contractLabel;
        private readonly Label buyerLabel;
        private BenchSlot slot;
        private int shownContractPrice = -1;
        private int shownBuyerPrice = -1;

        public SlotActionsView(VisualElement root, Nursery nursery, Action<SlotActionResult> onResult)
        {
            this.nursery = nursery;
            this.onResult = onResult;
            Element = root;

            Water = Bind("action-water", coord => nursery.Glasshouse.TryWater(coord));
            PotOn = Bind("action-pot-on", coord => nursery.Glasshouse.TryPotOn(coord));
            Cuttings = Bind("action-cuttings", coord => nursery.Glasshouse.TryTakeCuttingsToNearestFreeSlot(coord));
            SellToContract = Bind("action-sell-contract", nursery.TrySellToContract);
            SellToBuyer = Bind("action-sell-buyer", nursery.TrySellToBuyer);
            contractLabel = SellToContract.Q<Label>("label");
            buyerLabel = SellToBuyer.Q<Label>("label");
        }

        public VisualElement Element { get; }
        public Button Water { get; }
        public Button PotOn { get; }
        public Button Cuttings { get; }
        public Button SellToContract { get; }
        public Button SellToBuyer { get; }

        /// <summary>Called every frame with the slot the inspector shows, or null.</summary>
        public void Show(BenchSlot shown)
        {
            slot = shown;
            var tray = slot?.Tray;
            var mother = slot?.Mother;
            Element.EnableInClassList(HiddenClass, slot == null || slot.IsEmpty);
            if (slot == null || slot.IsEmpty)
                return;

            var readyToSell = tray != null && tray.IsReadyToSell;
            SetVisible(Water, mother != null || (tray != null && tray.IsGrowing));
            SetVisible(PotOn, tray != null && tray.IsReadyToPotOn);
            SetVisible(Cuttings, mother != null);
            Cuttings.SetEnabled(mother != null && mother.HasCuttingsReady);
            SetVisible(SellToContract, readyToSell);
            SetVisible(SellToBuyer, readyToSell);
            if (!readyToSell)
                return;

            var contract = nursery.Contracts.FindBestContractFor(tray.Species, tray.QualityStars);
            SellToContract.SetEnabled(contract != null);
            ShowPrice(contractLabel, "Contract", contract?.PricePerPlant ?? 0, ref shownContractPrice);

            var buyerWants = nursery.Buyer.FindLineFor(tray.Species, tray.QualityStars) != null;
            SellToBuyer.SetEnabled(buyerWants);
            ShowPrice(buyerLabel, "Buyer", buyerWants ? nursery.Buyer.PricePerPlant(tray.Species, tray.QualityStars) : 0, ref shownBuyerPrice);
        }

        private Button Bind(string name, Func<SlotCoord, SlotActionResult> action)
        {
            var button = Element.Q<Button>(name);
            button.clicked += () =>
            {
                if (slot != null)
                    onResult(action(slot.Coord));
            };
            return button;
        }

        private static void SetVisible(VisualElement element, bool visible) => element.EnableInClassList(HiddenClass, !visible);

        private static void ShowPrice(Label label, string channel, int pricePerPlant, ref int shown)
        {
            if (shown == pricePerPlant)
                return;

            shown = pricePerPlant;
            label.text = pricePerPlant > 0 ? $"{channel} {HudText.Money(pricePerPlant)}" : channel;
        }
    }
}
