using System;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The plant status popup's actions for the slot it shows. Water, pot on and cuttings are icons the player drags
    /// onto a tray (see ActionDragController); icons that can't apply are hidden, and cuttings are disabled until ready.
    /// The two sell buttons send a ready tray to a supermarket contract or to the shop buyer.
    /// </summary>
    public sealed class SlotActionsView
    {
        private const string HiddenClass = "hidden";
        private const string DisabledClass = "action-icon--disabled";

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

            Water = root.Q("action-water");
            PotOn = root.Q("action-pot-on");
            Cuttings = root.Q("action-cuttings");
            SellToContract = BindSell("action-sell-contract", nursery.TrySellToContract);
            SellToBuyer = BindSell("action-sell-buyer", nursery.TrySellToBuyer);
            contractLabel = SellToContract.Q<Label>("label");
            buyerLabel = SellToBuyer.Q<Label>("label");
        }

        public VisualElement Element { get; }
        public VisualElement Water { get; }
        public VisualElement PotOn { get; }
        public VisualElement Cuttings { get; }
        public Button SellToContract { get; }
        public Button SellToBuyer { get; }

        /// <summary>True for an icon that is shown and not greyed out, so dragging it can do something.</summary>
        public static bool IsUsable(VisualElement icon) =>
            !icon.ClassListContains(HiddenClass) && !icon.ClassListContains(DisabledClass);

        /// <summary>Called every frame with the slot the popup shows, or null.</summary>
        public void Show(BenchSlot shown)
        {
            slot = shown;
            if (slot == null || slot.IsEmpty)
                return;

            var tray = slot.Tray;
            var mother = slot.Mother;
            var readyToSell = tray != null && tray.IsReadyToSell;
            SetVisible(Water, mother != null || (tray != null && tray.IsGrowing));
            SetVisible(PotOn, tray != null && tray.IsReadyToPotOn);
            SetVisible(Cuttings, mother != null);
            Cuttings.EnableInClassList(DisabledClass, mother == null || !mother.HasCuttingsReady);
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

        private Button BindSell(string name, Func<SlotCoord, SlotActionResult> sell)
        {
            var button = Element.Q<Button>(name);
            button.clicked += () =>
            {
                if (slot != null)
                    onResult(sell(slot.Coord));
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
