using System;

namespace Plantita.Sim.Economy
{
    /// <summary>
    /// The player's money in pence. Purchases can't take cash below zero, but bills can: what cash can't cover goes on
    /// an overdraft, which every later payment in clears first.
    /// </summary>
    public sealed class Wallet
    {
        public Wallet(int startingMoney)
        {
            if (startingMoney < 0)
                throw new ArgumentOutOfRangeException(nameof(startingMoney));

            Money = startingMoney;
        }

        /// <summary>Cash in hand. Zero while overdrawn.</summary>
        public int Money { get; private set; }

        /// <summary>Pence owed on the overdraft. Zero while there's cash in hand.</summary>
        public int Overdraft { get; private set; }

        public bool IsOverdrawn => Overdraft > 0;

        /// <summary>Cash less the overdraft: what the HUD shows, negative while overdrawn.</summary>
        public int Balance => Money - Overdraft;

        /// <summary>Raised after Balance changes, with the new balance.</summary>
        public event Action<int> MoneyChanged;

        /// <summary>Raised for every payment in or out: positive for money in, negative for money out.</summary>
        public event Action<MoneyReason, int> Transacted;

        public bool CanAfford(int amount) => amount <= Money;

        /// <summary>Pays money in. Any overdraft is cleared first.</summary>
        public void Earn(int amount, MoneyReason reason = MoneyReason.Other)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Use TrySpend or Charge to take money away.");
            if (amount == 0)
                return;

            var repaid = Math.Min(amount, Overdraft);
            Overdraft -= repaid;
            Money += amount - repaid;
            Changed(reason, amount);
        }

        /// <summary>A purchase: only from cash in hand, and fails without taking anything if there isn't enough.</summary>
        public bool TrySpend(int amount, MoneyReason reason = MoneyReason.Other)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Use Earn to add money.");
            if (!CanAfford(amount))
                return false;
            if (amount == 0)
                return true;

            Money -= amount;
            Changed(reason, -amount);
            return true;
        }

        /// <summary>A bill: always paid, from cash first and then the overdraft.</summary>
        public void Charge(int amount, MoneyReason reason)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Use Earn to add money.");
            if (amount == 0)
                return;

            var fromCash = Math.Min(amount, Money);
            Money -= fromCash;
            Overdraft += amount - fromCash;
            Changed(reason, -amount);
        }

        /// <summary>Clears the overdraft without paying it, for a Fresh Start.</summary>
        public void WriteOffOverdraft()
        {
            if (Overdraft == 0)
                return;
            Overdraft = 0;
            MoneyChanged?.Invoke(Balance);
        }

        private void Changed(MoneyReason reason, int signedAmount)
        {
            Transacted?.Invoke(reason, signedAmount);
            MoneyChanged?.Invoke(Balance);
        }
    }
}
