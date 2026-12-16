using System;
using Plantita.Game.Plants;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Which seed an empty-plot tap plants. The HUD's seed tray writes it and PlotInteraction reads it,
    /// so neither needs to know about the other.
    /// </summary>
    public sealed class SeedPicker : MonoBehaviour
    {
        [SerializeField] private SpeciesDefinition selected;

        public SpeciesDefinition Selected => selected;

        /// <summary>Raised after the selection changes, with the new seed.</summary>
        public event Action<SpeciesDefinition> SelectionChanged;

        public void Select(SpeciesDefinition species)
        {
            if (selected == species)
                return;

            selected = species;
            SelectionChanged?.Invoke(selected);
        }
    }
}
