using System.IO;
using System.Linq;
using NUnit.Framework;
using Plantita.Game.Hud;
using UnityEditor;
using UnityEngine;

namespace Plantita.Tests.EditMode
{
    public class UiPaletteTests
    {
        private static UiPalette ProjectPalette()
        {
            var guids = AssetDatabase.FindAssets("t:UiPalette", new[] { "Assets/Plantita/Content" });
            Assert.That(guids, Has.Length.EqualTo(1), "Expected exactly one UiPalette asset.");
            return AssetDatabase.LoadAssetAtPath<UiPalette>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        [Test]
        public void NewPalette_PublishesTheBotanicalColours_AsUssVariables()
        {
            var palette = ScriptableObject.CreateInstance<UiPalette>();
            try
            {
                var uss = palette.ToUss();
                Assert.That(uss, Does.Contain("--palette-muted-lavender-grey: #8D99AE;"));
                Assert.That(uss, Does.Contain("--palette-eucalyptus-green: #52B788;"));
                Assert.That(uss, Does.Contain("--palette-terracotta: #D66853;"));
                Assert.That(uss, Does.Contain("--palette-tender-spring-shoot: #B7D68A;"));
                Assert.That(uss, Does.Contain("--palette-dried-olive-ochre: #A68A4C;"));
                Assert.That(uss, Does.Contain("--palette-soft-slate-blue: #5B8FB9;"));
            }
            finally
            {
                Object.DestroyImmediate(palette);
            }
        }

        [Test]
        public void NewPalette_PublishesTheHeritageColours_AsUssVariables()
        {
            var palette = ScriptableObject.CreateInstance<UiPalette>();
            try
            {
                var uss = palette.ToUss();
                Assert.That(uss, Does.Contain("--palette-paper: #F4EBDD;"));
                Assert.That(uss, Does.Contain("--palette-ink: #233F34;"));
                Assert.That(uss, Does.Contain("--palette-primary: #38634D;"));
                Assert.That(uss, Does.Contain("--palette-secondary: #A6B69B;"));
                Assert.That(uss, Does.Contain("--palette-attention: #B86F52;"));
                Assert.That(uss, Does.Contain("--palette-cool-accent: #68899A;"));
                Assert.That(uss, Does.Contain("--palette-reward: #BF9855;"));
                Assert.That(uss, Does.Contain("--palette-urgent: #BA493D;"));
            }
            finally
            {
                Object.DestroyImmediate(palette);
            }
        }

        [Test]
        public void ProjectPalette_GeneratedStyleSheet_MatchesItsColours()
        {
            // Fails if a colour was edited without the stylesheet being rewritten, e.g. by hand-editing the asset file.
            var palette = ProjectPalette();
            Assert.That(palette.GeneratedStyleSheet, Is.Not.Null, "The palette has no generated stylesheet.");

            var path = AssetDatabase.GetAssetPath(palette.GeneratedStyleSheet);
            Assert.That(File.ReadAllText(path).Replace("\r\n", "\n"), Is.EqualTo(palette.ToUss()));
        }

        [Test]
        public void HudDocument_LoadsThePaletteStyleSheet()
        {
            var palette = ProjectPalette();
            var ussPath = AssetDatabase.GetAssetPath(palette.GeneratedStyleSheet);
            var hud = AssetDatabase.FindAssets("Hud t:VisualTreeAsset", new[] { "Assets/Plantita/Game/Hud" })
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => Path.GetFileName(p) == "Hud.uxml");

            Assert.That(File.ReadAllText(hud), Does.Contain(ussPath));
        }
    }
}
