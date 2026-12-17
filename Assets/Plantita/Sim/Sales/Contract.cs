using System;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Sales
{
    /// <summary>
    /// A supermarket contract: a set number of plants of one species at a minimum quality, delivered every few days
    /// for a set number of deliveries. Plants are paid for as they're delivered; a delivery left short when it falls
    /// due is fined.
    /// </summary>
    public sealed class Contract
    {
        public Contract(int id, ISpeciesDefinition species, int plantsPerDelivery, int minStars, int pricePerPlant,
            int deliveryIntervalDays, int totalDeliveries, int offerLifetimeDays)
        {
            if (plantsPerDelivery < 1)
                throw new ArgumentOutOfRangeException(nameof(plantsPerDelivery));
            if (deliveryIntervalDays < 1)
                throw new ArgumentOutOfRangeException(nameof(deliveryIntervalDays));
            if (totalDeliveries < 1)
                throw new ArgumentOutOfRangeException(nameof(totalDeliveries));

            Id = id;
            Species = species ?? throw new ArgumentNullException(nameof(species));
            PlantsPerDelivery = plantsPerDelivery;
            MinStars = minStars;
            PricePerPlant = pricePerPlant;
            DeliveryIntervalDays = deliveryIntervalDays;
            TotalDeliveries = totalDeliveries;
            OfferDaysRemaining = Math.Max(1, offerLifetimeDays);
        }

        public int Id { get; }
        public ISpeciesDefinition Species { get; }
        public int PlantsPerDelivery { get; }
        public int MinStars { get; }

        /// <summary>Pence paid for each plant delivered.</summary>
        public int PricePerPlant { get; }

        public int DeliveryIntervalDays { get; }
        public int TotalDeliveries { get; }

        public bool IsAccepted { get; private set; }

        /// <summary>Days left to accept the offer. Unused once accepted.</summary>
        public int OfferDaysRemaining { get; internal set; }

        /// <summary>Days until the current delivery falls due.</summary>
        public int DaysUntilDue { get; internal set; }

        /// <summary>Deliveries that have fallen due so far, full or short.</summary>
        public int DeliveriesDue { get; internal set; }

        public int DeliveredThisPeriod { get; internal set; }

        public int StillWantedThisPeriod => PlantsPerDelivery - DeliveredThisPeriod;
        public bool IsFinished => DeliveriesDue >= TotalDeliveries;

        /// <summary>What the whole contract pays if every delivery is full.</summary>
        public int TotalValue => PlantsPerDelivery * TotalDeliveries * PricePerPlant;

        public bool Accepts(ISpeciesDefinition species, int stars) =>
            IsAccepted && !IsFinished && species == Species && stars >= MinStars && StillWantedThisPeriod > 0;

        internal void Accept()
        {
            IsAccepted = true;
            DaysUntilDue = DeliveryIntervalDays;
            DeliveredThisPeriod = 0;
        }
    }
}
