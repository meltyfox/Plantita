using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim.Economy;

namespace Plantita.Tests.EditMode
{
    public class WalletAndReputationTests
    {
        [Test]
        public void Wallet_EarnAndSpend_ChangeMoney_AndRaiseMoneyChanged()
        {
            var wallet = new Wallet(10);
            var seen = new List<int>();
            wallet.MoneyChanged += seen.Add;

            wallet.Earn(15);
            Assert.That(wallet.TrySpend(20), Is.True);

            Assert.That(wallet.Money, Is.EqualTo(5));
            Assert.That(seen, Is.EqualTo(new[] { 25, 5 }));
        }

        [Test]
        public void Wallet_SpendingMoreThanItHolds_FailsAndLeavesMoneyAlone()
        {
            var wallet = new Wallet(10);
            var raised = false;
            wallet.MoneyChanged += _ => raised = true;

            Assert.That(wallet.TrySpend(11), Is.False);
            Assert.That(wallet.Money, Is.EqualTo(10));
            Assert.That(raised, Is.False);
        }

        [Test]
        public void Wallet_SpendingExactlyEverything_Succeeds()
        {
            var wallet = new Wallet(10);

            Assert.That(wallet.TrySpend(10), Is.True);
            Assert.That(wallet.Money, Is.EqualTo(0));
        }

        [Test]
        public void Reputation_NeverDropsBelowZero_AndOnlyRaisesChangedOnRealChanges()
        {
            var reputation = new Reputation();
            var seen = new List<int>();
            reputation.Changed += seen.Add;

            reputation.Change(2);
            reputation.Change(-5);
            reputation.Change(-1);

            Assert.That(reputation.Value, Is.EqualTo(0));
            Assert.That(seen, Is.EqualTo(new[] { 2, 0 }));
        }
    }
}
