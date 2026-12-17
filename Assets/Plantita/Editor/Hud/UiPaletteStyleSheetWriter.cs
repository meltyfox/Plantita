using System.IO;
using Plantita.Game.Hud;
using UnityEditor;
using UnityEngine;

namespace Plantita.Editor.Hud
{
    /// <summary>
    /// Keeps each UiPalette's generated stylesheet in step with its colours, so a colour edited in the Inspector
    /// reaches every USS rule that uses the matching --palette-* variable, including in Play mode.
    /// </summary>
    [InitializeOnLoad]
    public static class UiPaletteStyleSheetWriter
    {
        static UiPaletteStyleSheetWriter()
        {
            UiPalette.Edited += palette =>
            {
                // OnValidate runs mid-serialization, where importing assets isn't allowed.
                EditorApplication.delayCall += () =>
                {
                    if (palette != null)
                        Write(palette);
                };
            };
        }

        /// <summary>Rewrites the palette's stylesheet if it's out of date. Returns true when the file changed.</summary>
        public static bool Write(UiPalette palette)
        {
            if (palette.GeneratedStyleSheet == null)
            {
                Debug.LogWarning($"{palette.name} has no generated stylesheet to write to.", palette);
                return false;
            }

            var path = AssetDatabase.GetAssetPath(palette.GeneratedStyleSheet);
            var uss = palette.ToUss();
            // Line endings are ignored: git may check the file out with CRLF.
            if (File.Exists(path) && File.ReadAllText(path).Replace("\r\n", "\n") == uss)
                return false;

            File.WriteAllText(path, uss);
            AssetDatabase.ImportAsset(path);
            return true;
        }
    }
}
