using Plantita.Game.Hud.Drag;
using Plantita.Game.Upgrades;
using Plantita.Sim;
using Plantita.Sim.Greenhouse;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>A bench upgrade card from the Equipment tab, dragged onto any slot of a bench to fit it to that whole bench.</summary>
    public sealed class BenchUpgradeDrop : ITrayDrop, IHintedDrop
    {
        private readonly Nursery nursery;

        public BenchUpgradeDrop(UpgradeDefinition upgrade, Nursery nursery)
        {
            Upgrade = upgrade;
            this.nursery = nursery;
        }

        public UpgradeDefinition Upgrade { get; }

        public Glyph Glyph => Upgrade.Icon;
        public string ColorClass => "glyph--leaf";

        public bool Hints(BenchSlot slot) => !nursery.Upgrades.IsFitted(Upgrade, slot.Coord.Z);

        public bool CanDropOn(BenchSlot target) => Hints(target) && nursery.Wallet.Money >= Upgrade.Price;

        public SlotActionResult DropOn(BenchSlot target) => nursery.TryFitUpgrade(Upgrade, target.Coord);
    }
}
