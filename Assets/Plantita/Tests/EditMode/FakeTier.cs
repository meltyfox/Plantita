using System.Collections.Generic;
using Plantita.Sim.Progression;

namespace Plantita.Tests.EditMode
{
    internal sealed class FakeTier : ITierDefinition
    {
        public FakeTier(int number, bool opensSupermarkets = false, params IRequirement[] requirements)
        {
            Number = number;
            OpensSupermarkets = opensSupermarkets;
            Requirements = requirements;
        }

        public int Number { get; }
        public string DisplayName => $"Tier {Number}";
        public IReadOnlyList<IRequirement> Requirements { get; }
        public bool OpensSupermarkets { get; }
    }
}
