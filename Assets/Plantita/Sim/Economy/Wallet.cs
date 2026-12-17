using System;

namespace Plantita.Sim.Economy
{
    /// <summary>The player's money in pence. Never negative: spending more than there is fails rather than going into debt.</summary>
    public sealed class Wallet
    {
        public Wallet(int startingMoney)
        {
            if (startingMoney < 0)
                throw new ArgumentOutOfRangeException(nameof(startingMoney));

            Money = startingMoney;
        }

        public int Money { get; private set; }

        /// <summary>Raised after Money changes, with the new amount.</summary>
        public event Action<int> MoneyChanged;

        public bool CanAfford(int amount) => amount <= Money;

        public void Earn(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Use TrySpend to take money away.");
            if (amount == 0)
                return;

            Money += amount;
            MoneyChanged?.Invoke(Money);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Use Earn to add money.");
            if (!CanAfford(amount))
                return false;
            if (amount == 0)
                return true;

            Money -= amount;
            MoneyChanged?.Invoke(Money);
            return true;
        }
    }
}
