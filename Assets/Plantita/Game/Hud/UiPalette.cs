using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The HUD's colours in one asset, so they can be retuned in the Inspector without touching code or stylesheets.
    /// USS can't read a ScriptableObject, so the editor writes these colours into a generated stylesheet of USS
    /// variables (--palette-*) whenever the asset changes; code that draws its own colours reads the asset directly.
    /// </summary>
    [CreateAssetMenu(menuName = "Plantita/UI Palette", fileName = "UiPalette")]
    public sealed class UiPalette : ScriptableObject
    {
        [Tooltip("Too little light; the cold end of the temperature track.")]
        [SerializeField] private Color mutedLavenderGrey = Hex("#8D99AE");

        [Tooltip("Finished stage, just-right light, valid drops, the Sell button.")]
        [SerializeField] private Color eucalyptusGreen = Hex("#52B788");

        [Tooltip("Alerts, too much light, invalid drops, the hot end of the temperature track.")]
        [SerializeField] private Color terracotta = Hex("#D66853");

        [Tooltip("Rooting and young-plant stages, the Buy button.")]
        [SerializeField] private Color tenderSpringShoot = Hex("#B7D68A");

        [Tooltip("Overgrown stage.")]
        [SerializeField] private Color driedOliveOchre = Hex("#A68A4C");

        [Tooltip("Water.")]
        [SerializeField] private Color softSlateBlue = Hex("#5B8FB9");

        [Tooltip("Written by the editor from the colours above. Add it to any UXML that uses the --palette-* variables.")]
        [SerializeField] private StyleSheet generatedStyleSheet;

#if UNITY_EDITOR
        /// <summary>Raised in the editor when a colour is edited, so the generated stylesheet can be rewritten.</summary>
        public static event Action<UiPalette> Edited;

        private void OnValidate() => Edited?.Invoke(this);
#endif

        public Color MutedLavenderGrey => mutedLavenderGrey;
        public Color EucalyptusGreen => eucalyptusGreen;
        public Color Terracotta => terracotta;
        public Color TenderSpringShoot => tenderSpringShoot;
        public Color DriedOliveOchre => driedOliveOchre;
        public Color SoftSlateBlue => softSlateBlue;
        public StyleSheet GeneratedStyleSheet => generatedStyleSheet;

        /// <summary>Each colour with the USS variable name it is published under.</summary>
        public IEnumerable<(string Variable, Color Colour)> Variables()
        {
            yield return ("--palette-muted-lavender-grey", mutedLavenderGrey);
            yield return ("--palette-eucalyptus-green", eucalyptusGreen);
            yield return ("--palette-terracotta", terracotta);
            yield return ("--palette-tender-spring-shoot", tenderSpringShoot);
            yield return ("--palette-dried-olive-ochre", driedOliveOchre);
            yield return ("--palette-soft-slate-blue", softSlateBlue);
        }

        /// <summary>The stylesheet text for the current colours.</summary>
        public string ToUss()
        {
            // "\n" rather than AppendLine so the text is the same on every OS and the up-to-date check is stable.
            var uss = new StringBuilder();
            uss.Append("/* Generated from UiPalette.asset: edit the colours there, not here. */\n");
            uss.Append(":root {\n");
            foreach (var (variable, colour) in Variables())
                uss.Append($"    {variable}: {ToUssColour(colour)};\n");
            uss.Append("}\n");
            return uss.ToString();
        }

        private static string ToUssColour(Color colour)
        {
            var c = (Color32)colour;
            if (c.a == 255)
                return $"#{c.r:X2}{c.g:X2}{c.b:X2}";

            var alpha = (c.a / 255f).ToString("0.###", CultureInfo.InvariantCulture);
            return $"rgba({c.r}, {c.g}, {c.b}, {alpha})";
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var colour) ? colour : Color.magenta;
    }
}
