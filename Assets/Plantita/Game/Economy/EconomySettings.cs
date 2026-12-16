using Plantita.Sim.Economy;
using Plantita.Sim.Plants;
using UnityEngine;

namespace Plantita.Game.Economy
{
    /// <summary>Balance numbers for money, orders and days, tunable in the Inspector during Play.</summary>
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Plantita/Economy Settings")]
    public sealed class EconomySettings : ScriptableObject, IEconomySettings
    {
        [SerializeField, Min(0)] private int startingMoney = 50;

        [Tooltip("Sim seconds in one nursery day. At 1x speed one sim second is one real second.")]
        [SerializeField, Min(1)] private float dayLengthSeconds = 240;

        [Tooltip("Price multiplier for a 1, 2 and 3 star harvest. Applies to loose sales and order rewards.")]
        [SerializeField] private float[] qualityPriceMultipliers = { 1f, 1.25f, 1.6f };

        [Header("Orders")]
        [SerializeField, Min(0)] private int maxOpenOrders = 4;

        [Tooltip("Sim seconds between new orders while the board has room.")]
        [SerializeField, Min(1)] private float secondsBetweenNewOrders = 40;

        [Tooltip("Order reward over what the same plants would sell for loose.")]
        [SerializeField, Min(1)] private float orderRewardMultiplier = 1.5f;

        [Tooltip("Deadline = the species' fastest grow time x this + padding.")]
        [SerializeField, Min(1)] private float orderDeadlineGrowTimeMultiplier = 1.5f;

        [SerializeField, Min(0)] private float orderDeadlinePaddingSeconds = 60;

        [Tooltip("Most plants one order asks for at zero reputation.")]
        [SerializeField, Min(1)] private int baseMaxOrderQuantity = 2;

        [Tooltip("Reputation needed per extra plant an order may ask for. 0 turns scaling off.")]
        [SerializeField, Min(0)] private int reputationPerExtraOrderQuantity = 3;

        [Header("Reputation")]
        [SerializeField, Min(0)] private int reputationGainPerFilledOrder = 1;
        [SerializeField, Min(0)] private int reputationLossPerMissedOrder = 1;

        public int StartingMoney => startingMoney;
        public double DayLengthSeconds => dayLengthSeconds;

        public double GetQualityPriceMultiplier(int stars) =>
            qualityPriceMultipliers[Mathf.Clamp(stars - 1, 0, qualityPriceMultipliers.Length - 1)];

        public int MaxOpenOrders => maxOpenOrders;
        public double SecondsBetweenNewOrders => secondsBetweenNewOrders;
        public double OrderRewardMultiplier => orderRewardMultiplier;
        public double OrderDeadlineGrowTimeMultiplier => orderDeadlineGrowTimeMultiplier;
        public double OrderDeadlinePaddingSeconds => orderDeadlinePaddingSeconds;
        public int BaseMaxOrderQuantity => baseMaxOrderQuantity;
        public int ReputationPerExtraOrderQuantity => reputationPerExtraOrderQuantity;
        public int ReputationGainPerFilledOrder => reputationGainPerFilledOrder;
        public int ReputationLossPerMissedOrder => reputationLossPerMissedOrder;

        // Indexed by stars, so keep exactly one entry per star level even if resized in the Inspector.
        private void OnValidate()
        {
            if (qualityPriceMultipliers == null || qualityPriceMultipliers.Length != HarvestQuality.MaxStars)
                System.Array.Resize(ref qualityPriceMultipliers, HarvestQuality.MaxStars);
        }
    }
}
