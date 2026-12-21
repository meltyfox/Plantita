using System.Linq;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    /// <summary>Mother plant stress, stock ageing and the Fresh Start.</summary>
    public class RecoveryTests
    {
        private Simulation sim;
        private FakeEconomySettings settings;
        private FakeClimateSettings climate;
        private FakeSpecies pothos;

        [SetUp]
        public void Create()
        {
            sim = new Simulation();
            pothos = new FakeSpecies { Name = "Pothos" };
            settings = new FakeEconomySettings { Money = 10_000, DayLength = 3, Starter = pothos };
            climate = new FakeClimateSettings();
        }

        private Nursery CreateNursery() =>
            new Nursery(sim, 4, 3, settings, climate, new ISpeciesDefinition[] { pothos }, seed: 1);

        private void RunDays(double days) => sim.Clock.RunTicks((int)(days * settings.DayLength * SimClock.TicksPerSecond));

        private static MotherPlant Mother(Nursery nursery) => nursery.Glasshouse.Slots.First(s => s.Mother != null).Mother;

        private void Freeze(Nursery nursery)
        {
            nursery.Glasshouse.Zones[0].HeatTarget = null;
            climate.Temperature = _ => -20;
        }

        // ---- Mother stress ----

        [Test]
        public void AMotherKeptCold_BecomesStressed_LosesItsCuttings_AndStopsGrowingThem()
        {
            var nursery = CreateNursery();
            var mother = Mother(nursery);
            RunDays(pothos.CuttingDays + 0.5);
            Assume.That(mother.HasCuttingsReady, Is.True);
            var changes = 0;
            mother.StressChanged += _ => changes++;

            Freeze(nursery);
            RunDays(settings.StressDays - 0.5);
            Assert.That(mother.IsStressed, Is.False, "A day or two of neglect isn't enough.");

            RunDays(1);
            Assert.That(mother.IsStressed, Is.True);
            Assert.That(mother.CuttingsReady, Is.Zero, "Its cuttings are lost.");
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(SlotAlerts.MostUrgent(nursery.Glasshouse.GetSlot(new SlotCoord(0, 0))), Is.EqualTo(SlotAlert.TooCold),
                "The cause shows first.");

            climate.Temperature = _ => 20;
            RunDays(pothos.CuttingDays * 0.5);
            Assert.That(mother.DaysGrowingCuttings, Is.Zero, "No cuttings grow while stressed.");
            Assert.That(SlotAlerts.MostUrgent(nursery.Glasshouse.GetSlot(new SlotCoord(0, 0))), Is.EqualTo(SlotAlert.Stressed));
        }

        [Test]
        public void AStressedMother_RecoversAfterARunOfHealthyDays()
        {
            var nursery = CreateNursery();
            var mother = Mother(nursery);
            Freeze(nursery);
            RunDays(settings.StressDays + 0.5);
            Assume.That(mother.IsStressed, Is.True);

            climate.Temperature = _ => 20;
            RunDays(settings.RecoveryDays / 2);
            Assert.That(mother.RecoveryProgress, Is.EqualTo(0.5).Within(0.1));

            climate.Temperature = _ => -20;
            RunDays(0.5);
            Assert.That(mother.RecoveryDays, Is.Zero, "A bad day starts the recovery over.");

            climate.Temperature = _ => 20;
            RunDays(settings.RecoveryDays + 0.5);
            Assert.That(mother.IsStressed, Is.False);
            RunDays(pothos.CuttingDays + 0.5);
            Assert.That(mother.HasCuttingsReady, Is.True, "It grows cuttings again.");
        }

        [Test]
        public void AMotherNeverDies_HoweverLongItsNeglected()
        {
            var nursery = CreateNursery();
            Freeze(nursery);
            RunDays(200);
            Assert.That(nursery.Glasshouse.Slots.Count(s => s.Mother != null), Is.EqualTo(1));
        }

        // ---- Stock ageing ----

        private BenchSlot ReadyTray(Nursery nursery, SlotCoord coord)
        {
            nursery.Glasshouse.TryPlaceFreeTray(coord, pothos, PropagationSource.Plug, 6);
            RunDays(pothos.DaysPerStage[1] + 0.5);
            nursery.Glasshouse.TryPotOn(coord);
            RunDays(pothos.DaysPerStage[2] + 0.5);
            var slot = nursery.Glasshouse.GetSlot(coord);
            Assume.That(slot.Tray.IsReadyToSell, Is.True);
            return slot;
        }

        [Test]
        public void AReadyTray_StaysPrime_ThenGoesOvergrown_AndLosesAStarAtATime()
        {
            settings.Prime = 21;
            settings.DaysPerStar = 14;
            var nursery = CreateNursery();
            var tray = ReadyTray(nursery, new SlotCoord(2, 0)).Tray;
            var stars = tray.QualityStars;
            Assume.That(stars, Is.EqualTo(3));

            RunDays(20);
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Finished));
            Assert.That(tray.PrimeDaysLeft, Is.LessThan(1.5));

            RunDays(2);
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Overgrown));
            Assert.That(tray.IsReadyToSell, Is.True, "Overgrown plants still sell.");
            Assert.That(tray.QualityStars, Is.EqualTo(3));

            RunDays(14);
            Assert.That(tray.QualityStars, Is.EqualTo(2));
            RunDays(100);
            Assert.That(tray.QualityStars, Is.EqualTo(1), "Never below one star.");
        }

        // ---- Fresh Start ----

        [Test]
        public void ANurseryIsBust_WhenOverdrawnWithNothingOnTheBenches()
        {
            var nursery = CreateNursery();
            var bust = 0;
            nursery.BecameBust += () => bust++;

            nursery.Wallet.Charge(20_000, MoneyReason.Other);
            Assert.That(nursery.IsBust, Is.False, "The starter mother is still there.");

            nursery.Glasshouse.ClearAll();
            Assert.That(nursery.IsBust, Is.True);
            RunDays(1);
            RunDays(1);
            Assert.That(bust, Is.EqualTo(1), "Raised once, when it happens.");
        }

        [Test]
        public void AFreshStart_WritesOffTheDebt_CutsReputation_AndPutsBackTheStarterKit()
        {
            var nursery = CreateNursery();
            nursery.Glasshouse.KeepOwnedBlock(4, 3);
            nursery.Glasshouse.TryPlaceFreeTray(new SlotCoord(3, 2), pothos, PropagationSource.Plug, 6);
            nursery.Wallet.Charge(20_000, MoneyReason.Other);
            nursery.Reputation.Change(ReputationTrack.Customer, 40);
            var owned = nursery.Glasshouse.CountOwnedSlots();

            nursery.FreshStart();

            Assert.That(nursery.Wallet.IsOverdrawn, Is.False);
            Assert.That(nursery.Wallet.Balance, Is.Zero);
            Assert.That(nursery.Reputation[ReputationTrack.Customer], Is.EqualTo(30));
            Assert.That(nursery.Glasshouse.GetSlot(new SlotCoord(3, 2)).IsEmpty, Is.True, "The benches are cleared.");
            Assert.That(nursery.Glasshouse.Slots.Count(s => s.Mother != null), Is.EqualTo(1));
            Assert.That(nursery.Glasshouse.Slots.Count(s => s.Tray != null), Is.EqualTo(1));
            Assert.That(nursery.Glasshouse.CountOwnedSlots(), Is.EqualTo(owned), "Bench space is kept.");
            Assert.That(nursery.FreshStarts, Is.EqualTo(1));
        }
    }
}
