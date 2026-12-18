using Plantita.Game.Hud.Drag;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Sales;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>A supermarket contract card dragged onto a ready tray: delivers what the contract still wants.</summary>
    public sealed class ContractSaleDrop : ITrayDrop
    {
        private readonly Nursery nursery;

        public ContractSaleDrop(Contract contract, Nursery nursery)
        {
            Contract = contract;
            this.nursery = nursery;
        }

        public Contract Contract { get; }
        public Glyph Glyph => Glyph.Cart;
        public string ColorClass => "glyph--sell";

        public bool CanDropOn(BenchSlot target) =>
            target.Tray != null && target.Tray.IsReadyToSell && Contract.Accepts(target.Tray.Species, target.Tray.QualityStars);

        public SlotActionResult DropOn(BenchSlot target) => nursery.TrySellToContract(target.Coord, Contract);
    }

    /// <summary>A local shop's wish line dragged onto a ready tray: sells what the shop still wants.</summary>
    public sealed class BuyerSaleDrop : ITrayDrop
    {
        private readonly Nursery nursery;

        public BuyerSaleDrop(WishListLine line, Nursery nursery)
        {
            Line = line;
            this.nursery = nursery;
        }

        public WishListLine Line { get; }
        public Glyph Glyph => Glyph.Storefront;
        public string ColorClass => "glyph--sell";

        public bool CanDropOn(BenchSlot target) =>
            target.Tray != null && target.Tray.IsReadyToSell && Line.Accepts(target.Tray.Species, target.Tray.QualityStars);

        public SlotActionResult DropOn(BenchSlot target) => nursery.TrySellToBuyer(target.Coord);
    }
}
