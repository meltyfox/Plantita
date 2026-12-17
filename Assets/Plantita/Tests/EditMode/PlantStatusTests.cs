using NUnit.Framework;
using Plantita.Game.Hud;
using Plantita.Game.Hud.PlantStatus;
using Plantita.Game.Plants;
using Plantita.Sim.Plants;
using UnityEditor;
using UnityEngine;

namespace Plantita.Tests.EditMode
{
    public class PlantStatusTests
    {
        private static void GrowDays(Tray tray, double days)
        {
            for (var grown = 0.0; grown < days - 1e-9; grown += 0.25)
                tray.Grow(0.25);
        }

        [Test]
        public void Easings_StartAtZero_EndAtOne_AndOvershootOnTheWay()
        {
            foreach (var ease in new System.Func<float, float>[] { Easing.OutBack, Easing.OutElastic })
            {
                Assert.That(ease(0), Is.EqualTo(0));
                Assert.That(ease(1), Is.EqualTo(1));

                var peak = 0f;
                for (var t = 0f; t <= 1; t += 0.01f)
                    peak = Mathf.Max(peak, ease(t));
                Assert.That(peak, Is.GreaterThan(1.01f), "Both curves spring past full size before settling.");
            }
        }

        [Test]
        public void WaterReserve_IsFullWhenWatered_HalfWayToThirst_AndEmptyOnceThirsty()
        {
            // Fully satisfied down to half full, and dries from full to empty in 10 days.
            var species = new FakeSpecies { AlwaysHappyWithWater = false, WaterLevelForFullSatisfaction = 0.5, WaterInterval = 10 };
            var needs = new PlantNeeds(species) { Conditions = new GrowingConditions(1, 20, 1) };

            Assert.That(PlantNeeds.ThirstLevel(species), Is.EqualTo(0.5).Within(0.011));
            Assert.That(needs.WaterReserve, Is.EqualTo(1));

            needs.Dry(2.5);
            Assert.That(needs.WaterReserve, Is.EqualTo(0.5).Within(0.02));

            needs.Dry(3);
            Assert.That(needs.IsDry, Is.True);
            Assert.That(needs.WaterReserve, Is.EqualTo(0));
        }

        [Test]
        public void WaterReserve_ScalesToEachSpecies_SoTheDropReadsTheSameForThirstyAndHardyPlants()
        {
            // Two species, equally far from thirst, read the same even though their water levels differ.
            var thirsty = new FakeSpecies { AlwaysHappyWithWater = false, WaterLevelForFullSatisfaction = 0.8, WaterInterval = 10 };
            var hardy = new FakeSpecies { AlwaysHappyWithWater = false, WaterLevelForFullSatisfaction = 0.2, WaterInterval = 10 };
            var thirstyNeeds = new PlantNeeds(thirsty) { Conditions = new GrowingConditions(1, 20, 1) };
            var hardyNeeds = new PlantNeeds(hardy) { Conditions = new GrowingConditions(1, 20, 1) };

            thirstyNeeds.Dry(1);  // 1.0 -> 0.9, half way to 0.8.
            hardyNeeds.Dry(4);    // 1.0 -> 0.6, half way to 0.2.

            Assert.That(thirstyNeeds.WaterReserve, Is.EqualTo(0.5).Within(0.06));
            Assert.That(hardyNeeds.WaterReserve, Is.EqualTo(0.5).Within(0.02));
        }

        [Test]
        public void AgeLeaf_FillsThroughTheThreeGrowingStages_AndIsFullWhenOvergrown()
        {
            var tray = new Tray(new FakeSpecies(), PropagationSource.Cutting, 24, new FakeEconomySettings());
            Assert.That(PlantStatusView.AgeFill(tray), Is.EqualTo(0));

            GrowDays(tray, 5); // Half of 10 rooting days.
            Assert.That(PlantStatusView.AgeFill(tray), Is.EqualTo(0.5f / 3).Within(0.01));

            GrowDays(tray, 15); // Into young plants, half of 20 days.
            Assert.That(tray.Stage, Is.EqualTo(GrowthStage.Liner));
            Assert.That(PlantStatusView.AgeFill(tray), Is.EqualTo(1.5f / 3).Within(0.01));
        }

        [Test]
        public void StageColours_AreShootGreenWhileYoung_EucalyptusWhenFinished_OchreWhenOvergrown()
        {
            var palette = ScriptableObject.CreateInstance<UiPalette>();
            try
            {
                Assert.That(PlantStatusView.StageColor(palette, GrowthStage.Propagating), Is.EqualTo(palette.TenderSpringShoot));
                Assert.That(PlantStatusView.StageColor(palette, GrowthStage.Liner), Is.EqualTo(palette.TenderSpringShoot));
                Assert.That(PlantStatusView.StageColor(palette, GrowthStage.Finished), Is.EqualTo(palette.EucalyptusGreen));
                Assert.That(PlantStatusView.StageColor(palette, GrowthStage.Overgrown), Is.EqualTo(palette.DriedOliveOchre));
            }
            finally
            {
                Object.DestroyImmediate(palette);
            }
        }

        [TestCase(0.0, 0)]
        [TestCase(0.24, 0)]
        [TestCase(0.25, 1)]
        [TestCase(0.6, 2)]
        [TestCase(0.75, 3)]
        [TestCase(1.0, 3)]
        public void LightBands_SplitLightIntoFourEqualBands(double light, int band)
        {
            Assert.That(LightBands.BandOf(light), Is.EqualTo(band));
            Assert.That(LightBands.FilledFor(light), Is.EqualTo(band + 1));
        }

        [Test]
        public void LightBands_PutTheHeartOnTheLowestFullySatisfyingBand_AndJudgeEitherSide()
        {
            // Full from 0.5, and dropping again above 0.9, like the plants that scorch in full sun.
            var species = new FakeSpecies
            {
                AlwaysHappyWithLight = false,
                LightCurve = light => light < 0.5 ? light * 2 : light > 0.9 ? 0.9 : 1,
            };

            Assert.That(LightBands.PreferredBand(species), Is.EqualTo(2));
            Assert.That(LightBands.Judge(species, 0.3), Is.EqualTo(LightFit.TooLittle));
            Assert.That(LightBands.Judge(species, 0.7), Is.EqualTo(LightFit.JustRight));
            Assert.That(LightBands.Judge(species, 1.0), Is.EqualTo(LightFit.TooMuch));
        }

        [Test]
        public void EverySpecies_ReachesFullLightSomewhere_SoItsHeartHasABand()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:SpeciesDefinition"))
            {
                var species = AssetDatabase.LoadAssetAtPath<SpeciesDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var lowest = LightBands.LowestFullLight(species);
                Assert.That(species.GetLightSatisfaction(lowest), Is.GreaterThanOrEqualTo(1), $"{species.name} never reaches full light satisfaction.");
                Assert.That(PlantNeeds.ThirstLevel(species), Is.LessThan(1), $"{species.name} is never fully watered.");
            }
        }

        [Test]
        public void TemperatureTrack_MapsTenToThirtyOntoTheTrack_AndClampsOutside()
        {
            Assert.That(TemperatureTrack.TrackFraction(10), Is.EqualTo(0));
            Assert.That(TemperatureTrack.TrackFraction(20), Is.EqualTo(0.5f));
            Assert.That(TemperatureTrack.TrackFraction(30), Is.EqualTo(1));
            Assert.That(TemperatureTrack.TrackFraction(2), Is.EqualTo(0));
            Assert.That(TemperatureTrack.TrackFraction(38), Is.EqualTo(1));
        }

        [Test]
        public void ActionDrops_OnlyGoWhereTheActionWorks()
        {
            var species = new FakeSpecies();
            var glasshouse = new Plantita.Sim.Greenhouse.Glasshouse(3, 1,
                new Plantita.Sim.Greenhouse.Zone("Main", heatTarget: null, solarGainAtFullSun: 0), new FakeEconomySettings());
            var growing = new Plantita.Sim.Greenhouse.SlotCoord(0, 0);
            var empty = new Plantita.Sim.Greenhouse.SlotCoord(2, 0);
            glasshouse.TryPlaceFreeTray(growing, species, PropagationSource.Cutting, 24);
            var source = glasshouse.GetSlot(growing);

            Assert.That(ActionDragController.CanDrop(TrayAction.Water, source, glasshouse.GetSlot(growing)), Is.True);
            Assert.That(ActionDragController.CanDrop(TrayAction.Water, source, glasshouse.GetSlot(empty)), Is.False);
            Assert.That(ActionDragController.CanDrop(TrayAction.PotOn, source, glasshouse.GetSlot(growing)), Is.False, "Not ready for potting.");
            Assert.That(ActionDragController.CanDrop(TrayAction.TakeCuttings, source, glasshouse.GetSlot(empty)), Is.False, "A tray has no cuttings to give.");
        }

        [TestCase(GrowthStage.Propagating, "Rooting")]
        [TestCase(GrowthStage.Liner, "Young plants")]
        [TestCase(GrowthStage.Finished, "Growing to maturity")]
        [TestCase(GrowthStage.Overgrown, "Overgrown")]
        public void StageWording_UsesPlainGardeningWords(GrowthStage stage, string words)
        {
            Assert.That(HudText.Stage(stage), Is.EqualTo(words));
        }

        [Test]
        public void MoneyAmount_DropsThePoundSign_WhichTheIconShows()
        {
            Assert.That(HudText.MoneyAmount(1250), Is.EqualTo("12.50"));
            Assert.That(HudText.MoneyAmount(-50), Is.EqualTo("-0.50"));
        }
    }
}
