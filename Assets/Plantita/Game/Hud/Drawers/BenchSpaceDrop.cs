using Plantita.Game.Hud.Drag;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>The Equipment tab's bench space card, dragged onto an empty space on the bench to buy that slot.</summary>
    public sealed class BenchSpaceDrop : ITrayDrop, IHintedDrop
    {
        private readonly Nursery nursery;

        public BenchSpaceDrop(Nursery nursery) => this.nursery = nursery;

        public Glyph Glyph => Glyph.BenchSpace;
        public string ColorClass => "glyph--leaf";

        public bool Hints(BenchSlot slot) => !slot.IsOwned;

        public bool CanDropOn(BenchSlot target) => !target.IsOwned && nursery.Wallet.Money >= nursery.NextBenchSlotPrice;

        public SlotActionResult DropOn(BenchSlot target) => nursery.TryBuyBenchSlot(target.Coord);
    }
}
