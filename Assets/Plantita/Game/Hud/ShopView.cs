using System.Collections.Generic;
using Plantita.Game.Plants;
using Plantita.Sim.Economy;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>The shop overlay: every species with its prices, and an unlock button for the locked ones.</summary>
    public sealed class ShopView
    {
        private const string HiddenClass = "hidden";
        private const string OwnedClass = "shop-item--owned";

        private readonly VisualElement overlay;
        private readonly List<(SpeciesDefinition species, VisualElement item, Button unlock)> items =
            new List<(SpeciesDefinition, VisualElement, Button)>();

        public ShopView(VisualElement overlay, VisualTreeAsset itemTemplate, IEnumerable<SpeciesDefinition> catalogue,
            SeedShop shop, System.Action<UnlockResult, SpeciesDefinition> onUnlockAttempted)
        {
            this.overlay = overlay;
            var list = overlay.Q("shop-list");
            list.Clear();

            foreach (var species in catalogue)
            {
                var item = itemTemplate.Instantiate().Q("shop-item");
                item.name = $"shop-{species.name}";
                item.Q<Label>("name").text = species.DisplayName;
                item.Q<Label>("detail").text = $"Seed {species.SeedCost}  ·  sells from {species.SellPrice}";
                if (species.Icon != null)
                    item.Q("icon").style.backgroundImage = new StyleBackground(species.Icon);

                var unlock = item.Q<Button>("unlock");
                unlock.Q<Label>("price").text = species.UnlockCost.ToString();
                var captured = species;
                unlock.clicked += () => onUnlockAttempted(shop.TryUnlock(captured), captured);

                list.Add(item);
                items.Add((species, item, unlock));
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

        public Button UnlockButtonFor(SpeciesDefinition species) => items.Find(i => i.species == species).unlock;

        public void Open() => overlay.RemoveFromClassList(HiddenClass);

        public void Close() => overlay.AddToClassList(HiddenClass);

        public void Refresh(SeedShop shop, int money)
        {
            foreach (var (species, item, unlock) in items)
            {
                var owned = shop.IsUnlocked(species);
                item.EnableInClassList(OwnedClass, owned);
                unlock.SetEnabled(!owned && money >= species.UnlockCost);
            }
        }
    }
}
