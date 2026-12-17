using System.Collections.Generic;
using NUnit.Framework;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    public class MotherPlantTests
    {
        private FakeSpecies species;
        private FakeEconomySettings settings;
        private MotherPlant mother;

        [SetUp]
        public void CreateMother()
        {
            species = new FakeSpecies { CuttingsPerSet = 30, CuttingDays = 14 };
            settings = new FakeEconomySettings { HoldDays = 10, LeggyPerDay = 2 };
            mother = new MotherPlant(species, settings);
        }

        private void GrowDays(double days)
        {
            for (var i = 0; i < days; i++)
                mother.Grow(1);
        }

        [Test]
        public void HealthyMother_GrowsASetOfCuttings_InTheAuthoredDays()
        {
            GrowDays(13);
            Assert.That(mother.CuttingsReady, Is.EqualTo(0));

            GrowDays(1);
            Assert.That(mother.CuttingsReady, Is.EqualTo(30));
            Assert.That(mother.CuttingsProgress, Is.EqualTo(1));
        }

        [Test]
        public void ReadyCuttings_AreHeld_ThenGetLeggyAndAreLostAFewADay()
        {
            GrowDays(14);

            GrowDays(10);
            Assert.That(mother.CuttingsReady, Is.EqualTo(30));

            GrowDays(3);
            Assert.That(mother.CuttingsReady, Is.EqualTo(24));
        }

        [Test]
        public void TakingCuttings_IsCappedAtWhatsReady_AndTheNextSetStartsWhenNoneAreLeft()
        {
            GrowDays(14);
            var changes = new List<int>();
            mother.CuttingsChanged += m => changes.Add(m.CuttingsReady);

            Assert.That(mother.TakeCuttings(24), Is.EqualTo(24));
            Assert.That(mother.TakeCuttings(24), Is.EqualTo(6));
            Assert.That(changes, Is.EqualTo(new[] { 6, 0 }));

            GrowDays(14);
            Assert.That(mother.CuttingsReady, Is.EqualTo(30));
        }

        [Test]
        public void UnhappyMother_GrowsCuttingsMoreSlowly()
        {
            species.AlwaysHappyWithLight = false;
            mother.Needs.Conditions = new GrowingConditions(0.5, 20, 1);

            GrowDays(27);
            Assert.That(mother.CuttingsReady, Is.EqualTo(0));

            GrowDays(1);
            Assert.That(mother.CuttingsReady, Is.EqualTo(30));
        }
    }
}
