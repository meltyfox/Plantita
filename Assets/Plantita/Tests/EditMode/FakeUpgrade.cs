using System.Collections.Generic;
using Plantita.Sim.Upgrades;

namespace Plantita.Tests.EditMode
{
    internal sealed class FakeUpgrade : IUpgradeDefinition
    {
        public FakeUpgrade(string id, UpgradeScope scope = UpgradeScope.Nursery, int price = 1000, params UpgradeModifier[] modifiers)
        {
            Id = id;
            Scope = scope;
            Price = price;
            Modifiers = modifiers;
        }

        public string Id { get; }
        public string DisplayName => Id;
        public string Description => Id;
        public int Price { get; }
        public int WeeklyCost { get; set; }
        public double EnergyPerSlotPerDay { get; set; }
        public int Tier { get; set; } = 1;
        public UpgradeScope Scope { get; }
        public IReadOnlyList<UpgradeModifier> Modifiers { get; }

        public static UpgradeModifier Mod(UpgradeEffect effect, double value = 0) => new UpgradeModifier(effect, value);
    }
}
