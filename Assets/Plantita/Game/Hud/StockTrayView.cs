using System;
using System.Collections.Generic;
using Plantita.Game.Plants;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The source tabs (plugs, seed, mother plant) above a row of species buttons. Each button shows what a tap on an
    /// empty slot would cost with the current source, and is greyed out for species that can't be started that way.
    /// </summary>
    public sealed class StockTrayView
    {
        private const string SelectedClass = "stock-button--selected";
        private const string CantAffordClass = "stock-button--cant-afford";
        private const string UnavailableClass = "stock-button--unavailable";
        private const string TabSelectedClass = "source-tab--selected";

        private static readonly StockKind[] Sources = { StockKind.Plug, StockKind.Seed, StockKind.MotherPlant };

        private readonly List<(SpeciesDefinition species, Button button, Label cost)> buttons = new List<(SpeciesDefinition, Button, Label)>();
        private readonly Dictionary<StockKind, Button> tabs = new Dictionary<StockKind, Button>();
        private StockKind shownKind = (StockKind)(-1);

        public StockTrayView(VisualElement panel, VisualTreeAsset buttonTemplate, IEnumerable<SpeciesDefinition> catalogue,
            Action<SpeciesDefinition> onSpeciesChosen, Action<StockKind> onSourceChosen)
        {
            tabs[StockKind.Plug] = panel.Q<Button>("source-plug");
            tabs[StockKind.Seed] = panel.Q<Button>("source-seed");
            tabs[StockKind.MotherPlant] = panel.Q<Button>("source-mother");
            foreach (var kind in Sources)
            {
                var captured = kind;
                tabs[kind].clicked += () => onSourceChosen(captured);
            }

            var tray = panel.Q("stock-tray");
            tray.Clear();
            foreach (var species in catalogue)
            {
                var element = buttonTemplate.Instantiate().Q<Button>("stock-button");
                element.name = $"stock-{species.name}";
                element.Q<Label>("name").text = species.DisplayName;
                if (species.Icon != null)
                    element.Q("icon").style.backgroundImage = new StyleBackground(species.Icon);

                var captured = species;
                element.clicked += () => onSpeciesChosen(captured);

                tray.Add(element);
                buttons.Add((species, element, element.Q<Label>("cost")));
            }
        }

        public Button ButtonFor(SpeciesDefinition species) => buttons.Find(b => b.species == species).button;
        public Button TabFor(StockKind kind) => tabs[kind];

        /// <summary>What starting a slot of this species from this source costs, or -1 if it can't be started that way.</summary>
        public static int CostFor(SpeciesDefinition species, StockKind kind)
        {
            switch (kind)
            {
                case StockKind.MotherPlant:
                    return species.CanPropagateFrom(PropagationSource.Cutting) ? species.MotherPlantPrice : -1;
                case StockKind.Seed:
                    return species.CanPropagateFrom(PropagationSource.Seed)
                        ? Pricing.TrayStockCost(species, PropagationSource.Seed, species.GetPlantsPerSlot(GrowthStage.Propagating))
                        : -1;
                default:
                    // Plugs skip propagation and arrive as liners.
                    return species.CanPropagateFrom(PropagationSource.Plug)
                        ? Pricing.TrayStockCost(species, PropagationSource.Plug, species.GetPlantsPerSlot(GrowthStage.Liner))
                        : -1;
            }
        }

        public void Refresh(StockChoice selected, int money)
        {
            if (shownKind != selected.Kind)
            {
                shownKind = selected.Kind;
                foreach (var pair in tabs)
                    pair.Value.EnableInClassList(TabSelectedClass, pair.Key == selected.Kind);
                foreach (var (species, _, cost) in buttons)
                {
                    var price = CostFor(species, selected.Kind);
                    cost.text = price >= 0 ? HudText.Money(price) : "—";
                }
            }

            foreach (var (species, button, _) in buttons)
            {
                var price = CostFor(species, selected.Kind);
                button.EnableInClassList(SelectedClass, species == selected.Species);
                button.EnableInClassList(UnavailableClass, price < 0);
                button.EnableInClassList(CantAffordClass, price >= 0 && money < price);
            }
        }
    }
}
