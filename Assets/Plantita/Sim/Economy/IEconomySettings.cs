namespace Plantita.Sim.Economy
{
    /// <summary>
    /// Balance numbers for money, orders and days. Implemented by a ScriptableObject on the Unity side,
    /// read live like ISpeciesDefinition, so prices can be tuned during Play.
    /// </summary>
    public interface IEconomySettings
    {
        int StartingMoney { get; }

        /// <summary>Sim seconds in one nursery day.</summary>
        double DayLengthSeconds { get; }

        /// <summary>Price multiplier for a harvest of 1, 2 or 3 stars, applied to sales and order rewards alike.</summary>
        double GetQualityPriceMultiplier(int stars);

        int MaxOpenOrders { get; }

        /// <summary>Sim seconds between new orders while the board has room. The first order arrives straight away.</summary>
        double SecondsBetweenNewOrders { get; }

        /// <summary>An order's reward over what selling the same plants loose would earn, so filling orders is always worth it.</summary>
        double OrderRewardMultiplier { get; }

        /// <summary>Deadline = the species' fastest grow time times this, plus OrderDeadlinePaddingSeconds.</summary>
        double OrderDeadlineGrowTimeMultiplier { get; }

        double OrderDeadlinePaddingSeconds { get; }

        /// <summary>Most plants one order asks for at zero reputation.</summary>
        int BaseMaxOrderQuantity { get; }

        /// <summary>Reputation needed for each extra plant an order may ask for. 0 turns reputation scaling off.</summary>
        int ReputationPerExtraOrderQuantity { get; }

        int ReputationGainPerFilledOrder { get; }

        int ReputationLossPerMissedOrder { get; }
    }
}
