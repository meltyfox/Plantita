using System;
using System.Collections.Generic;
using Plantita.Game.Plants;
using Plantita.Sim.Economy;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>The row of seed buttons. A locked species shows its lock and opens the shop instead of selecting.</summary>
    public sealed class SeedTrayView
    {
        private const string SelectedClass = "seed-button--selected";
        private const string LockedClass = "seed-button--locked";
        private const string CantAffordClass = "seed-button--cant-afford";

        private readonly List<(SpeciesDefinition species, Button button)> buttons = new List<(SpeciesDefinition, Button)>();

        public SeedTrayView(VisualElement tray, VisualTreeAsset buttonTemplate, IEnumerable<SpeciesDefinition> catalogue,
            Action<SpeciesDefinition> onSeedChosen, Action onLockedChosen, Func<SpeciesDefinition, bool> isUnlocked)
        {
            tray.Clear();
            foreach (var species in catalogue)
            {
                var element = buttonTemplate.Instantiate().Q<Button>("seed-button");
                element.name = $"seed-{species.name}";
                element.Q<Label>("name").text = species.DisplayName;
                element.Q<Label>("cost").text = species.SeedCost.ToString();
                if (species.Icon != null)
                    element.Q("icon").style.backgroundImage = new StyleBackground(species.Icon);

                var captured = species;
                element.clicked += () =>
                {
                    if (isUnlocked(captured))
                        onSeedChosen(captured);
                    else
                        onLockedChosen();
                };

                tray.Add(element);
                buttons.Add((species, element));
            }
        }

        public Button ButtonFor(SpeciesDefinition species) => buttons.Find(b => b.species == species).button;

        public void Refresh(SpeciesDefinition selected, SeedShop shop, int money)
        {
            foreach (var (species, button) in buttons)
            {
                var unlocked = shop.IsUnlocked(species);
                button.EnableInClassList(SelectedClass, unlocked && species == selected);
                button.EnableInClassList(LockedClass, !unlocked);
                button.EnableInClassList(CantAffordClass, unlocked && money < species.SeedCost);
            }
        }
    }
}
