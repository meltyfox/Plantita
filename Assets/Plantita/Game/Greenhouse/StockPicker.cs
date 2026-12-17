using System;
using Plantita.Game.Plants;
using Plantita.Sim.Greenhouse;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// What a tap on an empty slot puts there: a species and where its plants come from. The HUD's stock tray writes it
    /// and SlotInteraction reads it, so neither needs to know about the other.
    /// </summary>
    public sealed class StockPicker : MonoBehaviour
    {
        [SerializeField] private SpeciesDefinition selected;
        [SerializeField] private StockKind kind = StockKind.Plug;

        public SpeciesDefinition Selected => selected;
        public StockKind Kind => kind;
        public StockChoice Choice => selected != null ? new StockChoice(selected, kind) : StockChoice.None;

        /// <summary>Raised after the species or kind changes.</summary>
        public event Action<StockChoice> SelectionChanged;

        public void Select(SpeciesDefinition species, StockKind stockKind)
        {
            if (selected == species && kind == stockKind)
                return;

            selected = species;
            kind = stockKind;
            SelectionChanged?.Invoke(Choice);
        }
    }
}
