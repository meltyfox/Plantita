using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Editor.Import;
using Plantita.Game.Economy;
using Plantita.Game.Plants;
using Plantita.Sim.Economy;
using Plantita.Sim.Plants;
using UnityEditor;
using UnityEngine;

namespace Plantita.Tests.EditMode
{
    /// <summary>
    /// Checks the content on disk rather than code: a species with a missing stage model or a model
    /// imported with the wrong settings fails here instead of showing up as an empty bed in play.
    /// </summary>
    public class ContentValidationTests
    {
        private static IEnumerable<SpeciesDefinition> AllSpecies() =>
            AssetDatabase.FindAssets("t:SpeciesDefinition", new[] { "Assets/Plantita/Content" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<SpeciesDefinition>(AssetDatabase.GUIDToAssetPath(guid)));

        private static IEnumerable<string> ThirdPartyModelPaths() => SharedPaletteMaterials.FindModelPaths();

        [Test]
        public void EverySpecies_HasAVisualForEveryStage()
        {
            var species = AllSpecies().ToList();
            Assert.That(species, Is.Not.Empty);

            foreach (var definition in species)
            for (var stage = 0; stage < GrowthStages.Count; stage++)
                Assert.That(definition.GetVisualPrefab((GrowthStage)stage), Is.Not.Null,
                    $"{definition.name} has no visual for {(GrowthStage)stage}.");
        }

        [Test]
        public void EverySpecies_HasNeedsThatCanBeFullyMet()
        {
            // A species whose curves never reach 1 could never earn three stars, which is almost certainly a data mistake.
            // Water is checked at full because watering always fills to 1. Light is checked across the range, because
            // a shade lover like Mushroom peaks in the dark rather than in full sun.
            foreach (var definition in AllSpecies())
            {
                Assert.That(definition.GetWaterSatisfaction(1), Is.EqualTo(1).Within(1e-3), $"{definition.name} water at full.");
                Assert.That(BestLightSatisfaction(definition), Is.EqualTo(1).Within(1e-3), $"{definition.name} light never fully satisfied.");
            }
        }

        [Test]
        public void EverySpecies_HasAnIcon()
        {
            foreach (var definition in AllSpecies())
                Assert.That(definition.Icon, Is.Not.Null, $"{definition.name} has no icon. Run Plantita > Content > Render Species Icons.");
        }

        [Test]
        public void EverySpecies_EvenAtOneStar_SellsForMoreThanItsSeedCost()
        {
            // Otherwise a careless harvest loses money with no order to rescue it, which reads as a bug to players.
            var settings = LoadEconomySettings();
            foreach (var definition in AllSpecies())
                Assert.That(Pricing.SellPrice(definition, 1, settings), Is.GreaterThan(definition.SeedCost), definition.name);
        }

        [Test]
        public void StartingMoney_BuysEveryStartingSeed_AndSomeSpeciesStartUnlocked()
        {
            var settings = LoadEconomySettings();
            var starters = AllSpecies().Where(s => s.UnlockedAtStart).ToList();

            Assert.That(starters, Is.Not.Empty);
            foreach (var definition in starters)
                Assert.That(definition.SeedCost, Is.LessThanOrEqualTo(settings.StartingMoney), definition.name);
        }

        private static EconomySettings LoadEconomySettings()
        {
            var guids = AssetDatabase.FindAssets("t:EconomySettings", new[] { "Assets/Plantita/Content" });
            Assert.That(guids, Has.Length.EqualTo(1), "Expected exactly one EconomySettings asset.");
            return AssetDatabase.LoadAssetAtPath<EconomySettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static double BestLightSatisfaction(SpeciesDefinition definition) =>
            Enumerable.Range(0, 21).Max(step => definition.GetLightSatisfaction(step / 20.0));

        [Test]
        public void ThirdPartyModels_UseTheImportPresetSettings()
        {
            var paths = ThirdPartyModelPaths().ToList();
            Assert.That(paths, Is.Not.Empty);

            foreach (var path in paths)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.importAnimation, Is.False, $"{path} imports animation.");
                Assert.That(importer.importCameras || importer.importLights, Is.False, $"{path} imports cameras or lights.");
                Assert.That(importer.isReadable, Is.False, $"{path} keeps a CPU copy of its mesh.");
            }
        }

        [Test]
        public void ThirdPartyModels_UseOnlySharedPaletteMaterials()
        {
            foreach (var path in ThirdPartyModelPaths())
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var material in model.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials))
                    Assert.That(AssetDatabase.GetAssetPath(material), Does.StartWith(SharedPaletteMaterials.PaletteFolder),
                        $"{path} uses {material.name}, which is not a shared palette material. " +
                        "Run Plantita > Import > Use Shared Palette Materials For Quaternius Models.");
            }
        }
    }
}
