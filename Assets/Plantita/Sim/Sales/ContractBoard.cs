using System;
using System.Collections.Generic;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Sales
{
    /// <summary>The outcome of a contract delivery falling due.</summary>
    public readonly struct DeliveryDue
    {
        public DeliveryDue(Contract contract, int delivered, int shortfall)
        {
            Contract = contract;
            Delivered = delivered;
            Shortfall = shortfall;
        }

        public Contract Contract { get; }
        public int Delivered { get; }

        /// <summary>Plants missing from this delivery. 0 for a full delivery.</summary>
        public int Shortfall { get; }
    }

    /// <summary>
    /// Supermarket contracts: offers waiting to be accepted, and accepted contracts counting down to each delivery.
    /// Runs on whole days.
    /// </summary>
    public sealed class ContractBoard
    {
        private readonly List<Contract> offers = new List<Contract>();
        private readonly List<Contract> active = new List<Contract>();
        private readonly IEconomySettings settings;
        private readonly ContractGenerator generator;
        private readonly Func<IReadOnlyList<ISpeciesDefinition>> getAvailableSpecies;
        private readonly Func<int> getReputation;
        private int daysUntilNextOffer;

        public ContractBoard(IEconomySettings settings, ContractGenerator generator,
            Func<IReadOnlyList<ISpeciesDefinition>> getAvailableSpecies, Func<int> getReputation)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.generator = generator ?? throw new ArgumentNullException(nameof(generator));
            this.getAvailableSpecies = getAvailableSpecies ?? throw new ArgumentNullException(nameof(getAvailableSpecies));
            this.getReputation = getReputation ?? throw new ArgumentNullException(nameof(getReputation));
        }

        public IReadOnlyList<Contract> Offers => offers;
        public IReadOnlyList<Contract> Active => active;

        public event Action<Contract> OfferPosted;
        public event Action<Contract> OfferWithdrawn;
        public event Action<Contract> Accepted;

        /// <summary>Raised after plants are delivered to a contract, with how many.</summary>
        public event Action<Contract, int> Delivered;

        public event Action<DeliveryDue> DeliveryFellDue;

        /// <summary>Raised after the last delivery falls due; the contract has left the board.</summary>
        public event Action<Contract> Finished;

        /// <summary>Called at each dawn: ages offers, posts a new one when due, and counts accepted contracts down.</summary>
        public void StartDay()
        {
            for (var i = offers.Count - 1; i >= 0; i--)
            {
                var offer = offers[i];
                offer.OfferDaysRemaining--;
                if (offer.OfferDaysRemaining > 0)
                    continue;

                offers.RemoveAt(i);
                OfferWithdrawn?.Invoke(offer);
            }

            for (var i = active.Count - 1; i >= 0; i--)
                CountDownToDelivery(active[i], i);

            // The timer only runs while there is room, so a freed place waits a full interval rather than refilling at once.
            if (offers.Count >= settings.MaxContractOffers)
                return;

            daysUntilNextOffer--;
            if (daysUntilNextOffer > 0)
                return;

            PostOffer();
            daysUntilNextOffer = Math.Max(1, settings.DaysBetweenContractOffers);
        }

        public bool TryAccept(Contract offer)
        {
            if (offer == null || !offers.Contains(offer) || active.Count >= settings.MaxActiveContracts)
                return false;

            offers.Remove(offer);
            offer.Accept();
            active.Add(offer);
            Accepted?.Invoke(offer);
            return true;
        }

        /// <summary>The accepted contract that best takes these plants: highest price, then the delivery due soonest.</summary>
        public Contract FindBestContractFor(ISpeciesDefinition species, int stars)
        {
            Contract best = null;
            foreach (var contract in active)
            {
                if (!contract.Accepts(species, stars))
                    continue;
                if (best == null || contract.PricePerPlant > best.PricePerPlant ||
                    (contract.PricePerPlant == best.PricePerPlant && contract.DaysUntilDue < best.DaysUntilDue))
                    best = contract;
            }

            return best;
        }

        /// <summary>Delivers up to count plants to a contract.</summary>
        /// <returns>How many it took.</returns>
        public int Deliver(Contract contract, ISpeciesDefinition species, int stars, int count)
        {
            if (contract == null || !contract.Accepts(species, stars) || count <= 0)
                return 0;

            var taken = Math.Min(count, contract.StillWantedThisPeriod);
            contract.DeliveredThisPeriod += taken;
            Delivered?.Invoke(contract, taken);
            return taken;
        }

        private void CountDownToDelivery(Contract contract, int index)
        {
            contract.DaysUntilDue--;
            if (contract.DaysUntilDue > 0)
                return;

            var delivered = contract.DeliveredThisPeriod;
            contract.DeliveriesDue++;
            contract.DeliveredThisPeriod = 0;
            contract.DaysUntilDue = contract.DeliveryIntervalDays;
            DeliveryFellDue?.Invoke(new DeliveryDue(contract, delivered, contract.PlantsPerDelivery - delivered));

            if (!contract.IsFinished)
                return;

            active.RemoveAt(index);
            Finished?.Invoke(contract);
        }

        private void PostOffer()
        {
            var species = getAvailableSpecies();
            if (species == null || species.Count == 0)
                return;

            var offer = generator.Create(species, getReputation());
            offers.Add(offer);
            OfferPosted?.Invoke(offer);
        }
    }
}
