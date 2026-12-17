using NUnit.Framework;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;

namespace Plantita.Tests.EditMode
{
    public class SlotAlertTests
    {
        private static readonly SlotCoord Origin = new SlotCoord(0, 0);

        private FakeSpecies species;
        private Glasshouse glasshouse;

        [SetUp]
        public void CreateGlasshouse()
        {
            // Satisfied down to half full; dries from full to empty in 10 days at a drying rate of 1.
            species = new FakeSpecies { AlwaysHappyWithWater = false, WaterLevelForFullSatisfaction = 0.5, WaterInterval = 10 };
            glasshouse = new Glasshouse(2, 1, new Zone("Main", heatTarget: null, solarGainAtFullSun: 0), new FakeEconomySettings());
        }

        private BenchSlot Slot => glasshouse.GetSlot(Origin);

        private void Grow(double days, double temperature = 20, double dryingRate = 1)
        {
            for (var i = 0; i < days * 4; i++)
                glasshouse.Grow(0.25, temperature, daylight: 1, dryingRate);
        }

        [Test]
        public void EmptySlot_HasNoAlert()
        {
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.None));
            Assert.That(SlotAlerts.MostUrgent(null), Is.EqualTo(SlotAlert.None));
        }

        [Test]
        public void JustWateredTray_InComfort_HasNoAlert()
        {
            glasshouse.TryPlaceFreeTray(Origin, species, PropagationSource.Seed, 10);

            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.None));
        }

        [Test]
        public void Tray_WarnsThirstyADayBeforeItDries_ThenShowsDry()
        {
            glasshouse.TryPlaceFreeTray(Origin, species, PropagationSource.Seed, 10);

            // Level 1 -> 0.5 takes 5 days at 0.1 a day. At 3.75 days it is 1.25 days from dry: no warning yet.
            Grow(3.75);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.None));

            Grow(0.5);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.Thirsty));

            Grow(1);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.Dry));

            glasshouse.TryWater(Origin);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.None));
        }

        [Test]
        public void ColdAndHot_ShowWhenOutsideTheComfortRange()
        {
            glasshouse.TryPlaceFreeTray(Origin, species, PropagationSource.Seed, 10);

            Grow(0.25, temperature: 5, dryingRate: 0);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.TooCold));

            Grow(0.25, temperature: 35, dryingRate: 0);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.TooHot));
        }

        [Test]
        public void Dry_OutranksCold()
        {
            glasshouse.TryPlaceFreeTray(Origin, species, PropagationSource.Seed, 10);

            // Cold (5 °C) still grows a little, so it dries at the same rate meanwhile.
            Grow(6, temperature: 5);

            Assert.That(Slot.Needs.IsTooCold && Slot.Needs.IsDry, Is.True);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.Dry));
        }

        [Test]
        public void TrayReadyToPotOn_ShowsThat_EvenWhenDry()
        {
            // A waiting tray isn't growing, so its thirst costs nothing; the job it's waiting for is what matters.
            glasshouse.TryPlaceFreeTray(Origin, species, PropagationSource.Plug, 10);
            Grow(species.DaysPerStage[(int)GrowthStage.Liner] * 2, dryingRate: 0.2);

            Assert.That(Slot.Tray.IsReadyToPotOn, Is.True);
            Assert.That(Slot.Needs.IsDry, Is.True);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.ReadyToPotOn));
        }

        [Test]
        public void MotherWithCuttingsReady_ShowsCuttingsReady()
        {
            glasshouse.TryPlaceFreeMotherPlant(Origin, species);
            Grow(species.CuttingDays + 0.5, dryingRate: 0);

            Assert.That(Slot.Mother.HasCuttingsReady, Is.True);
            Assert.That(SlotAlerts.MostUrgent(Slot), Is.EqualTo(SlotAlert.CuttingsReady));
        }

        [Test]
        public void WillBeDryWithin_IsFalse_OnceAlreadyDry()
        {
            var needs = new PlantNeeds(species) { Conditions = new GrowingConditions(1, 20, 1) };
            needs.Dry(6);

            Assert.That(needs.IsDry, Is.True);
            Assert.That(needs.WillBeDryWithin(1), Is.False);
        }
    }
}
