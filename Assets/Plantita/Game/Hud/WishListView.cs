using Plantita.Game.Plants;
using Plantita.Sim.Sales;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The shop buyer's wish list on the contract board: what they want this week, the minimum quality, what they pay
    /// per plant and how many are still wanted. Rebuilt whenever the list or a line changes, which is a few times a week.
    /// </summary>
    public sealed class WishListView
    {
        private readonly VisualElement list;
        private readonly VisualElement empty;
        private readonly VisualTreeAsset lineTemplate;
        private readonly IndependentBuyer buyer;

        public WishListView(VisualElement board, VisualTreeAsset lineTemplate, IndependentBuyer buyer)
        {
            list = board.Q("wish-list");
            empty = board.Q("wish-empty");
            this.lineTemplate = lineTemplate;
            this.buyer = buyer;
            Rebuild();
        }

        public VisualElement List => list;

        public void Rebuild()
        {
            list.Clear();
            foreach (var line in buyer.WishList)
            {
                if (line.IsFilled)
                    continue;

                var element = lineTemplate.Instantiate().Q("wish-line");
                var species = line.Species as SpeciesDefinition;
                if (species != null && species.Icon != null)
                    element.Q("icon").style.backgroundImage = new StyleBackground(species.Icon);
                element.Q<Label>("title").text = line.Species.DisplayName;
                element.Q<Label>("progress").text = $"{line.StillWanted} wanted";
                element.Q<Label>("price").text = $"{HudText.Money(buyer.PricePerPlant(line.Species, line.MinStars))}+";
                StarRow.Show(element.Q("stars"), line.MinStars);
                list.Add(element);
            }

            empty.style.display = list.childCount == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
