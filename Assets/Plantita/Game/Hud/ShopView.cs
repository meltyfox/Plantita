using System.Collections.Generic;
using Plantita.Game.Plants;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>The supplier overlay: every species with its stock prices, and a button to place a mother plant.</summary>
    public sealed class ShopView
    {
        private const string HiddenClass = "hidden";

        private readonly VisualElement overlay;
        private readonly List<(SpeciesDefinition species, Button buyMother)> items = new List<(SpeciesDefinition, Button)>();

        public ShopView(VisualElement overlay, VisualTreeAsset itemTemplate, IEnumerable<SpeciesDefinition> catalogue,
            System.Action<SpeciesDefinition, StockKind> onStockChosen)
        {
            this.overlay = overlay;
            var list = overlay.Q("shop-list");
            list.Clear();

            foreach (var species in catalogue)
            {
                var item = itemTemplate.Instantiate().Q("shop-item");
                item.name = $"shop-{species.name}";
                item.Q<Label>("name").text = species.DisplayName;
                item.Q<Label>("detail").text = Describe(species);
                if (species.Icon != null)
                    item.Q("icon").style.backgroundImage = new StyleBackground(species.Icon);

                var buyMother = item.Q<Button>("buy-mother");
                buyMother.Q<Label>("price").text = HudText.Money(species.MotherPlantPrice);
                buyMother.SetEnabled(species.CanPropagateFrom(PropagationSource.Cutting));
                var captured = species;
                buyMother.clicked += () =>
                {
                    onStockChosen(captured, StockKind.MotherPlant);
                    Close();
                };

                list.Add(item);
                items.Add((species, buyMother));
            }

            overlay.Q<Button>("shop-close").clicked += Close;
            // A tap on the dimmed backdrop closes the shop, as players expect from mobile sheets.
            overlay.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target == overlay)
                    Close();
            });
        }

        public bool IsOpen => !overlay.ClassListContains(HiddenClass);

        public Button BuyMotherButtonFor(SpeciesDefinition species) => items.Find(i => i.species == species).buyMother;

        public void Open() => overlay.RemoveFromClassList(HiddenClass);

        public void Close() => overlay.AddToClassList(HiddenClass);

        public void Refresh(int money)
        {
            foreach (var (species, buyMother) in items)
                buyMother.SetEnabled(species.CanPropagateFrom(PropagationSource.Cutting) && money >= species.MotherPlantPrice);
        }

        private static string Describe(SpeciesDefinition species)
        {
            var parts = new List<string>();
            if (species.CanPropagateFrom(PropagationSource.Plug))
                parts.Add($"Plugs {HudText.Money(species.PlugPrice)} each");
            if (species.CanPropagateFrom(PropagationSource.Seed))
                parts.Add($"Seed {HudText.Money(species.SeedTrayPrice)} a tray");
            parts.Add($"Sells from {HudText.Money(species.BasePrice)}");
            return string.Join("  ·  ", parts);
        }
    }
}
