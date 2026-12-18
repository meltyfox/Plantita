using System;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Sales
{
    /// <summary>
    /// A one-off order on the board: a number of plants of one species at a minimum quality, for a fixed price. It waits
    /// until the player fills it in one go or bins it.
    /// </summary>
    public sealed class Order
    {
        public Order(int id, SalesChannel channel, ISpeciesDefinition species, int quantity, int minStars, int price)
        {
            if (quantity < 1)
                throw new ArgumentOutOfRangeException(nameof(quantity));
            Id = id;
            Channel = channel;
            Species = species ?? throw new ArgumentNullException(nameof(species));
            Quantity = quantity;
            MinStars = minStars;
            Price = price;
        }

        public int Id { get; }
        public SalesChannel Channel { get; }
        public ISpeciesDefinition Species { get; }
        public int Quantity { get; }
        public int MinStars { get; }

        /// <summary>Pence paid for the whole order, always whole pounds.</summary>
        public int Price { get; }

        public bool Takes(ISpeciesDefinition species, int stars) => species == Species && stars >= MinStars;
    }
}
