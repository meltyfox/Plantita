using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Game.Economy;
using Plantita.Game.Events;
using Plantita.Game.Greenhouse;
using Plantita.Game.Plants;
using Plantita.Game.Progression;
using Plantita.Game.Upgrades;
using Plantita.Sim.Upgrades;
using Plantita.Sim.Economy;
using Plantita.Sim.Events;
using Plantita.Sim.Plants;
using Plantita.Sim.Progression;
using Plantita.Sim.Sales;
using UnityEditor;
using UnityEngine;

namespace Plantita.Tests.EditMode
{
    /// <summary>
    /// Checks the content on disk rather than code: a species with a missing stage model or a model
    /// imported with the wrong settings fails here instead of showing up as an empty slot in play.
    /// </summary>
    public class ContentValidationTests
    {
        private static IEnumerable<SpeciesDefinition> AllSpecies() =>
            AssetDatabase.FindAssets("t:SpeciesDefinition", new[] { "Assets/Plantita/Content" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<SpeciesDefinition>(AssetDatabase.GUIDToAssetPath(guid)));

        private const string ThirdPartyFolder = "Assets/ThirdParty";

        private static IEnumerable<string> ThirdPartyModelPaths() =>
            AssetDatabase.FindAssets("t:Model", new[] { ThirdPartyFolder }).Select(AssetDatabase.GUIDToAssetPath);

        private static List<UpgradeDefinition> AllUpgrades() =>
            AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { "Assets/Plantita/Content" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToList();

        [Test]
        public void EveryUpgrade_HasAUniqueId_ANameAndADescription_AndDoesSomething()
        {
            var upgrades = AllUpgrades();
            Assert.That(upgrades, Is.Not.Empty);
            Assert.That(upgrades.Select(u => u.Id).Distinct().Count(), Is.EqualTo(upgrades.Count), "Upgrade ids must be unique.");

            foreach (var upgrade in upgrades)
            {
                Assert.That(upgrade.Id, Is.Not.Empty, $"{upgrade.name} has no id.");
                Assert.That(upgrade.DisplayName, Is.Not.Empty, $"{upgrade.name} has no name.");
                Assert.That(upgrade.Description, Is.Not.Empty, $"{upgrade.name} has no description.");
                Assert.That(upgrade.Modifiers, Is.Not.Empty, $"{upgrade.name} has no modifiers.");
                Assert.That(upgrade.Price + upgrade.WeeklyCost, Is.GreaterThan(0), $"{upgrade.name} is free.");
            }
        }

        private static List<TierDefinition> AllTiers() =>
            AssetDatabase.FindAssets("t:TierDefinition", new[] { "Assets/Plantita/Content" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<TierDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToList();

        [Test]
        public void Tiers_NumberFromOneWithoutGaps_AndOnlyTheFirstIsFree()
        {
            var tiers = AllTiers().OrderBy(t => t.Number).ToList();
            Assert.That(tiers, Is.Not.Empty);
            Assert.That(tiers.Select(t => t.Number), Is.EqualTo(Enumerable.Range(1, tiers.Count)), "Tiers count up from 1.");
            Assert.That(tiers[0].Requirements, Is.Empty, "Every nursery starts at the first tier.");
            Assert.That(tiers.Count(t => t.OpensSupermarkets), Is.EqualTo(1), "One tier opens supermarkets.");

            var upgradeIds = AllUpgrades().Select(u => u.Id).ToList();
            foreach (var tier in tiers.Skip(1))
            {
                Assert.That(tier.DisplayName, Is.Not.Empty, $"{tier.name} has no name.");
                Assert.That(tier.Requirements, Is.Not.Empty, $"{tier.name} has no requirements.");
                foreach (var requirement in tier.Requirements)
                {
                    Assert.That(requirement.Target, Is.GreaterThan(0), $"{tier.name} has a requirement that is always met.");
                    if (requirement is OwnsUpgrade owns)
                    {
                        Assert.That(owns.AnyOfIds, Is.Not.Empty, $"{tier.name} has an upgrade requirement with no upgrades.");
                        Assert.That(upgradeIds, Is.SupersetOf(owns.AnyOfIds), $"{tier.name} needs an upgrade that isn't on sale.");
                    }
                }
            }
        }

        [Test]
        public void EverySpeciesAndUpgradeTier_IsATierThatExists()
        {
            var numbers = AllTiers().Select(t => t.Number).ToList();
            foreach (var species in AllSpecies())
                Assert.That(numbers, Has.Member(species.Tier), $"{species.name} needs tier {species.Tier}.");
            foreach (var upgrade in AllUpgrades())
                Assert.That(numbers, Has.Member(upgrade.Tier), $"{upgrade.name} needs tier {upgrade.Tier}.");
        }

        private static List<EventDefinition> AllEvents() =>
            AssetDatabase.FindAssets("t:EventDefinition", new[] { "Assets/Plantita/Content" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EventDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToList();

        [Test]
        public void EveryEvent_HasAUniqueId_AStory_AndDoesSomething()
        {
            var events = AllEvents();
            Assert.That(events, Is.Not.Empty);
            Assert.That(events.Select(e => e.Id).Distinct().Count(), Is.EqualTo(events.Count), "Event ids must be unique.");

            foreach (var definition in events)
            {
                Assert.That(definition.Id, Is.Not.Empty, $"{definition.name} has no id.");
                Assert.That(definition.DisplayName, Is.Not.Empty, $"{definition.name} has no name.");
                Assert.That(definition.Story, Is.Not.Empty, $"{definition.name} has no story.");
                Assert.That(definition.Icon, Is.Not.EqualTo(Plantita.Game.Hud.Glyph.None), $"{definition.name} has no icon.");
                Assert.That(definition.Weight, Is.GreaterThan(0), $"{definition.name} can never happen.");
                Assert.That(definition.Choices.Count > 0 || definition.ArrivalEffects.Count > 0, Is.True,
                    $"{definition.name} is a warning about nothing.");
                foreach (var choice in definition.Choices)
                    Assert.That(choice.Label, Is.Not.Empty, $"{definition.name} has a choice with no label.");
            }
        }

        [Test]
        public void EveryEventEffect_HasWhatItsKindNeeds_AndFreePlantsAreOpenAtItsTier()
        {
            foreach (var definition in AllEvents())
            {
                var effects = definition.ArrivalEffects.Concat(definition.MissedEffects)
                    .Concat(definition.Choices.SelectMany(c => c.Effects));
                foreach (var effect in effects)
                {
                    if (effect.PlacesPlants)
                    {
                        Assert.That(effect.Species, Is.Not.Empty, $"{definition.name} gives plants of no species.");
                        foreach (var species in effect.Species)
                            Assert.That(species.Tier, Is.LessThanOrEqualTo(definition.Tier),
                                $"{definition.name} gives {species.DisplayName} before its tier.");
                        if (effect.Kind == EventEffectKind.FreeTrays)
                            Assert.That(effect.Stage, Is.EqualTo(GrowthStage.Liner).Or.EqualTo(GrowthStage.Finished),
                                $"{definition.name} gives trays at a stage they can't arrive at.");
                    }
                    else
                    {
                        Assert.That(effect.Days, Is.GreaterThan(0), $"{definition.name} has a {effect.Kind} that lasts no time.");
                    }
                }
            }
        }

        [Test]
        public void EveryEvent_IsInTheGreenhouseScene()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Plantita/Scenes/Greenhouse.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var runner = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<NurseryRunner>(true)).Single();
                Assert.That(runner.Events, Is.EquivalentTo(AllEvents()));
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void EveryTier_IsInTheGreenhouseScene()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Plantita/Scenes/Greenhouse.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var runner = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<NurseryRunner>(true)).Single();
                Assert.That(runner.Tiers, Is.EquivalentTo(AllTiers()));
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void EveryUpgrade_IsOnSaleInTheGreenhouseScene()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Plantita/Scenes/Greenhouse.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var runner = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<NurseryRunner>(true)).Single();
                Assert.That(runner.Upgrades, Is.EquivalentTo(AllUpgrades()));
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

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
        public void EverySpecies_GrownFromCuttings_HasAMotherPlantVisual()
        {
            foreach (var definition in AllSpecies().Where(d => d.CanPropagateFrom(PropagationSource.Cutting)))
                Assert.That(definition.MotherPlantVisual, Is.Not.Null, $"{definition.name} has no mother plant visual.");
        }

        [Test]
        public void EverySpecies_HasNeedsThatCanBeFullyMet()
        {
            // A species whose curves never reach 1 could never earn three stars, which is almost certainly a data mistake.
            // Both are checked across the range: drought lovers peak below full water, shade lovers below full sun.
            foreach (var definition in AllSpecies())
            {
                Assert.That(Best(definition.GetWaterSatisfaction), Is.EqualTo(1).Within(1e-3), $"{definition.name} water never fully satisfied.");
                Assert.That(Best(definition.GetLightSatisfaction), Is.EqualTo(1).Within(1e-3), $"{definition.name} light never fully satisfied.");
            }
        }

        [Test]
        public void EverySpecies_StaysClearOfTheThirstyWarning_HalfADayAfterWatering_InTheDriestWeather()
        {
            // Half a day is 1.5 real seconds: a fresh watering has to buy the player at least that long before nagging again.
            foreach (var definition in AllSpecies())
            {
                var needs = new PlantNeeds(definition) { Conditions = new GrowingConditions(1, 20, DriestRate()) };
                needs.Water();
                needs.Dry(0.5);
                Assert.That(needs.WaterReserve, Is.GreaterThanOrEqualTo(Sim.Greenhouse.SlotAlerts.ThirstyBelowReserve), definition.name);
            }
        }

        /// <summary>The fastest drying rate the climate reaches through the year.</summary>
        private static double DriestRate()
        {
            var climate = AssetDatabase.LoadAssetAtPath<Plantita.Game.Climate.ClimateSettings>("Assets/Plantita/Content/Climate/ClimateSettings.asset");
            return Enumerable.Range(0, 101).Max(i => climate.GetDryingRate(i / 100.0));
        }

        [Test]
        public void EverySpecies_HasAnIcon()
        {
            foreach (var definition in AllSpecies())
                Assert.That(definition.Icon, Is.Not.Null, $"{definition.name} has no icon. Run Plantita > Content > Render Species Icons.");
        }

        [Test]
        public void EverySpecies_FitsTheSameOrFewerPlantsPerSlot_AsItGrows()
        {
            // Potting on only ever needs extra slots for overflow; a stage that fit more would leave gaps nobody fills.
            foreach (var definition in AllSpecies())
            {
                Assert.That(definition.GetPlantsPerSlot(GrowthStage.Liner),
                    Is.LessThanOrEqualTo(definition.GetPlantsPerSlot(GrowthStage.Propagating)), definition.name);
                Assert.That(definition.GetPlantsPerSlot(GrowthStage.Finished),
                    Is.LessThanOrEqualTo(definition.GetPlantsPerSlot(GrowthStage.Liner)), definition.name);
            }
        }

        [Test]
        public void EverySpecies_YoungTraySize_IsAWholeMultipleOfTheFinishedSize()
        {
            // Potting on splits a young tray into finished trays; a remainder would leave a part-empty tray behind.
            foreach (var definition in AllSpecies())
            {
                var young = definition.GetPlantsPerSlot(GrowthStage.Liner);
                var finished = definition.GetPlantsPerSlot(GrowthStage.Finished);
                Assert.That(young % finished, Is.Zero, $"{definition.name}: {young} young plants don't split into trays of {finished}.");
            }
        }

        [Test]
        public void EveryStageModel_HasOnePlantPerPlantInAFullTray()
        {
            // The slot hides plants a tray has lost, so each model needs exactly one child per plant in a full tray.
            foreach (var definition in AllSpecies())
            for (var stage = 0; stage < GrowthStages.Count; stage++)
            {
                var model = definition.GetVisualPrefab((GrowthStage)stage);
                Assert.That(model.transform.childCount, Is.EqualTo(definition.GetPlantsPerSlot((GrowthStage)stage)),
                    $"{model.name} shows {model.transform.childCount} plants but a {definition.name} tray holds {definition.GetPlantsPerSlot((GrowthStage)stage)}.");
            }
        }

        [Test]
        public void ShowPlantCount_HidesThePlantsATrayHasLost()
        {
            var model = new GameObject("Model");
            try
            {
                for (var i = 0; i < 4; i++)
                    new GameObject($"Plant{i}").transform.SetParent(model.transform);

                BenchSlotView.ShowPlantCount(model.transform, 3);
                Assert.That(Enumerable.Range(0, 4).Select(i => model.transform.GetChild(i).gameObject.activeSelf),
                    Is.EqualTo(new[] { true, true, true, false }));

                BenchSlotView.ShowPlantCount(model.transform, 4);
                Assert.That(model.transform.GetChild(3).gameObject.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        [Test]
        public void EverySpecies_CanBeStarted_AndIsInATier()
        {
            foreach (var definition in AllSpecies())
            {
                Assert.That(definition.CanPropagateFrom(PropagationSource.Plug) || definition.CanPropagateFrom(PropagationSource.Seed) ||
                            definition.CanPropagateFrom(PropagationSource.Cutting), Is.True, $"{definition.name} has no propagation source.");
                Assert.That(definition.Tier, Is.InRange(1, 4), definition.name);
            }
        }

        [Test]
        public void EverySpecies_AtOneStar_PaysBackItsCheapestStockAndPots_AtSupermarketPrices()
        {
            // Otherwise the supermarket channel loses money on every plant, however carefully it's grown.
            var settings = LoadEconomySettings();
            foreach (var definition in AllSpecies())
            {
                var price = Pricing.PricePerPlant(definition, 1, SalesChannel.Supermarket, settings);
                var cost = CheapestStockCostPerPlant(definition) + definition.PottingOnCostPerPlant;
                Assert.That(price, Is.GreaterThan(cost), $"{definition.name}: sells for {price}p, costs {cost}p.");
            }
        }

        [Test]
        public void StarterSpecies_IsSet_GrowsFromCuttings_AndStartingMoneyBuysAPlugTray()
        {
            var settings = LoadEconomySettings();
            var starter = settings.StarterSpecies;

            Assert.That(starter, Is.Not.Null);
            Assert.That(starter.CanPropagateFrom(PropagationSource.Cutting), Is.True);
            Assert.That(Pricing.TrayStockCost(starter, PropagationSource.Plug, starter.GetPlantsPerSlot(GrowthStage.Liner)),
                Is.LessThanOrEqualTo(settings.StartingMoney));
        }

        private static double CheapestStockCostPerPlant(SpeciesDefinition definition)
        {
            if (definition.CanPropagateFrom(PropagationSource.Cutting))
                return 0;

            var costs = new List<double>();
            if (definition.CanPropagateFrom(PropagationSource.Plug))
                costs.Add(definition.PlugPrice);
            if (definition.CanPropagateFrom(PropagationSource.Seed))
                costs.Add((double)definition.SeedTrayPrice / definition.GetPlantsPerSlot(GrowthStage.Propagating));
            return costs.Min();
        }

        private static EconomySettings LoadEconomySettings()
        {
            var guids = AssetDatabase.FindAssets("t:EconomySettings", new[] { "Assets/Plantita/Content" });
            Assert.That(guids, Has.Length.EqualTo(1), "Expected exactly one EconomySettings asset.");
            return AssetDatabase.LoadAssetAtPath<EconomySettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static double Best(System.Func<double, double> satisfaction) =>
            Enumerable.Range(0, 21).Max(step => satisfaction(step / 20.0));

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
        public void ThirdPartyModels_UseSharedMaterialAssets_NotTheirOwnEmbeddedCopies()
        {
            // The import preset remaps each pack's materials to one shared asset, so a pack is retuned in one place.
            foreach (var path in ThirdPartyModelPaths())
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var material in model.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials))
                    Assert.That(AssetDatabase.GetAssetPath(material), Does.EndWith(".mat"),
                        $"{path} uses its embedded {material.name}. Check the pack's import preset in Assets/Plantita/Editor/Import.");
            }
        }
    }
}
