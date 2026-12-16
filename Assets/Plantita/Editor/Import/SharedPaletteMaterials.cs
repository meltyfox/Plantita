using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Plantita.Editor.Import
{
    /// <summary>
    /// Points every imported third-party model at one shared material per colour name, instead of the
    /// copy of each material that every FBX embeds. Quaternius names its materials by colour ("Green",
    /// "LightOrange"), so this collapses a pack to a small palette that can be retuned in one place.
    /// </summary>
    public static class SharedPaletteMaterials
    {
        public const string ModelsFolder = "Assets/ThirdParty/Quaternius";
        public const string PaletteFolder = "Assets/ThirdParty/Quaternius/Palette";

        // The pack was authored for a matte look; URP Lit's default smoothness of 0.5 makes it look plastic.
        private const float PaletteSmoothness = 0.1f;

        [MenuItem("Plantita/Import/Use Shared Palette Materials For Quaternius Models")]
        public static void RemapAllModels()
        {
            var palette = LoadPaletteByName();
            var changedCount = 0;

            foreach (var modelPath in FindModelPaths())
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
                if (RemapToPalette(importer, palette))
                    changedCount++;
            }

            Debug.Log($"Shared palette: {changedCount} model(s) remapped, {palette.Count} palette material(s).");
        }

        public static IEnumerable<string> FindModelPaths()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder }))
                yield return AssetDatabase.GUIDToAssetPath(guid);
        }

        public static string PalettePathFor(string materialName) => $"{PaletteFolder}/{materialName}.mat";

        /// <returns>True if the importer's material remaps changed.</returns>
        private static bool RemapToPalette(ModelImporter importer, Dictionary<string, Material> palette)
        {
            var changed = false;
            foreach (var embedded in AssetDatabase.LoadAllAssetsAtPath(importer.assetPath))
            {
                if (!(embedded is Material material))
                    continue;

                if (!palette.TryGetValue(material.name, out var shared))
                {
                    shared = CreatePaletteMaterial(material);
                    palette.Add(material.name, shared);
                }

                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name);
                importer.AddRemap(id, shared);
                changed = true;
            }

            if (changed)
                importer.SaveAndReimport();

            return changed;
        }

        private static Dictionary<string, Material> LoadPaletteByName()
        {
            var palette = new Dictionary<string, Material>();
            if (!AssetDatabase.IsValidFolder(PaletteFolder))
                return palette;

            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { PaletteFolder }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                palette[material.name] = material;
            }

            return palette;
        }

        private static Material CreatePaletteMaterial(Material embedded)
        {
            if (!AssetDatabase.IsValidFolder(PaletteFolder))
            {
                var parent = Path.GetDirectoryName(PaletteFolder)?.Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(PaletteFolder));
            }

            // Built fresh on URP Lit, copying only the colour, so no legacy
            // properties from the FBX's material description come along.
            var shared = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = embedded.name };
            shared.SetColor("_BaseColor", embedded.HasProperty("_BaseColor") ? embedded.GetColor("_BaseColor") : embedded.color);
            shared.SetFloat("_Smoothness", PaletteSmoothness);

            AssetDatabase.CreateAsset(shared, PalettePathFor(embedded.name));
            return shared;
        }
    }
}
