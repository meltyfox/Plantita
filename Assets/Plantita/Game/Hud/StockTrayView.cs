using System;
using System.Collections.Generic;
using Plantita.Game.Plants;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>The row of species buttons. Each picks a tray of plugs of that species, priced for a full tray.</summary>
    public sealed class StockTrayView
    {
        private const string SelectedClass = "stock-button--selected";
        private const string CantAffordClass = "stock-button--cant-afford";

        private readonly List<(SpeciesDefinition species, Button button)> buttons = new List<(SpeciesDefinition, Button)>();

        public StockTrayView(VisualElement tray, VisualTreeAsset buttonTemplate, IEnumerable<SpeciesDefinition> catalogue,
            Action<SpeciesDefinition> onSpeciesChosen)
        {
            tray.Clear();
            foreach (var species in catalogue)
            {
                var element = buttonTemplate.Instantiate().Q<Button>("stock-button");
                element.name = $"stock-{species.name}";
                element.Q<Label>("name").text = species.DisplayName;
                element.Q<Label>("cost").text = HudText.Money(PlugTrayCost(species));
                if (species.Icon != null)
                    element.Q("icon").style.backgroundImage = new StyleBackground(species.Icon);

                var captured = species;
                element.clicked += () => onSpeciesChosen(captured);

                tray.Add(element);
                buttons.Add((species, element));
            }
        }

        public Button ButtonFor(SpeciesDefinition species) => buttons.Find(b => b.species == species).button;

        public static int PlugTrayCost(SpeciesDefinition species) =>
            Pricing.TrayStockCost(species, PropagationSource.Plug, species.GetPlantsPerSlot(GrowthStage.Liner));

        public void Refresh(StockChoice selected, int money)
        {
            foreach (var (species, button) in buttons)
            {
                button.EnableInClassList(SelectedClass, species == selected.Species);
                button.EnableInClassList(CantAffordClass, money < PlugTrayCost(species));
            }
        }
    }
}
