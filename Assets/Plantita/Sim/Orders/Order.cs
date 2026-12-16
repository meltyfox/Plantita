using System;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Orders
{
    /// <summary>A customer asking for some plants of one species at a minimum quality, by a deadline. Paid in full on completion.</summary>
    public sealed class Order
    {
        public Order(int id, ISpeciesDefinition species, int quantity, int minStars, int reward, double deadlineSeconds)
        {
            if (quantity < 1)
                throw new ArgumentOutOfRangeException(nameof(quantity));
            if (deadlineSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(deadlineSeconds));

            Id = id;
            Species = species ?? throw new ArgumentNullException(nameof(species));
            Quantity = quantity;
            MinStars = minStars;
            Reward = reward;
            DeadlineSeconds = deadlineSeconds;
            SecondsRemaining = deadlineSeconds;
        }

        public int Id { get; }
        public ISpeciesDefinition Species { get; }
        public int Quantity { get; }
        public int MinStars { get; }
        public int Reward { get; }
        public double DeadlineSeconds { get; }
        public double SecondsRemaining { get; internal set; }
        public int Delivered { get; internal set; }

        public int Remaining => Quantity - Delivered;
        public bool IsComplete => Delivered >= Quantity;

        /// <summary>1 when just placed, 0 at the deadline.</summary>
        public double TimeLeftFraction => SecondsRemaining / DeadlineSeconds;

        public bool Accepts(ISpeciesDefinition species, int stars) =>
            !IsComplete && SecondsRemaining > 0 && species == Species && stars >= MinStars;
    }
}
