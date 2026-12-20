using System;
using System.Collections.Generic;

namespace Plantita.Sim.Economy
{
    /// <summary>One week's accounts: money in and out by reason, and the balance it ended on.</summary>
    public sealed class WeekReport
    {
        private readonly Dictionary<MoneyReason, int> totals;

        internal WeekReport(int weekNumber, Dictionary<MoneyReason, int> totals, int closingBalance)
        {
            WeekNumber = weekNumber;
            this.totals = totals;
            ClosingBalance = closingBalance;

            foreach (var amount in totals.Values)
            {
                if (amount > 0)
                    MoneyIn += amount;
                else
                    MoneyOut -= amount;
            }
        }

        /// <summary>Weeks since the game began, counting from 1.</summary>
        public int WeekNumber { get; }

        /// <summary>Net pence for a reason: positive for money in, negative for money out, zero if none.</summary>
        public int this[MoneyReason reason] => totals.TryGetValue(reason, out var amount) ? amount : 0;

        /// <summary>Every reason with money against it this week, in the enum's order.</summary>
        public IEnumerable<MoneyReason> Reasons
        {
            get
            {
                foreach (MoneyReason reason in Enum.GetValues(typeof(MoneyReason)))
                    if (this[reason] != 0)
                        yield return reason;
            }
        }

        public int MoneyIn { get; }
        public int MoneyOut { get; }
        public int Net => MoneyIn - MoneyOut;
        public int ClosingBalance { get; }
    }

    /// <summary>Adds up every payment through the wallet for the current week, and closes it into a WeekReport.</summary>
    public sealed class WeeklyLedger
    {
        private readonly Wallet wallet;
        private Dictionary<MoneyReason, int> totals = new Dictionary<MoneyReason, int>();

        public WeeklyLedger(Wallet wallet)
        {
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            wallet.Transacted += Record;
        }

        /// <summary>Net pence for a reason so far this week.</summary>
        public int ThisWeek(MoneyReason reason) => totals.TryGetValue(reason, out var amount) ? amount : 0;

        /// <summary>The report for the week just ended; the next week starts from nothing.</summary>
        public WeekReport Close(int weekNumber)
        {
            var report = new WeekReport(weekNumber, totals, wallet.Balance);
            totals = new Dictionary<MoneyReason, int>();
            return report;
        }

        private void Record(MoneyReason reason, int signedAmount)
        {
            totals.TryGetValue(reason, out var total);
            totals[reason] = total + signedAmount;
        }
    }
}
