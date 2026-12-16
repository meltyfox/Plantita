using System.IO;
using Plantita.Game.Plants;
using Plantita.Sim.Plants;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Plantita.Editor.Content
{
    /// <summary>
    /// Renders each species' icon model to a transparent PNG next to its asset and assigns it as the UI icon,
    /// so icons always match the 3D art and a new species gets one with a menu click instead of a trip to a paint tool.
    /// </summary>
    public static class SpeciesIconRenderer
    {
        public const int IconSize = 256;
        private const string SpeciesFolder = "Assets/Plantita/Content/Plants";

        // Three-quarter view from slightly above, the angle shop and inventory icons in most sims use.
        private static readonly Vector3 ViewDirection = new Vector3(-0.55f, -0.45f, 1f).normalized;

        [MenuItem("Plantita/Content/Render Species Icons")]
        public static void RenderAll()
        {
            var count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:SpeciesDefinition", new[] { SpeciesFolder }))
            {
                var species = AssetDatabase.LoadAssetAtPath<SpeciesDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var model = FindIconModel(species);
                if (model == null)
                {
                    Debug.LogWarning($"No icon model for {species.name}: set Icon Model or a Mature stage prefab.");
                    continue;
                }

                var iconPath = Path.Combine(Path.GetDirectoryName(AssetDatabase.GetAssetPath(species)), $"{species.name}_Icon.png").Replace('\\', '/');
                File.WriteAllBytes(iconPath, RenderToPng(model));
                AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceUpdate);
                ConfigureImporter(iconPath);

                species.Icon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
                EditorUtility.SetDirty(species);
                count++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Rendered {count} species icon(s).");
        }

        /// <summary>The species' chosen icon model, else its mature stage, which is what the player sees in the bed.</summary>
        public static GameObject FindIconModel(SpeciesDefinition species) =>
            species.IconModel != null ? species.IconModel : species.GetVisualPrefab(GrowthStages.Final);

        private static byte[] RenderToPng(GameObject model)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(IconSize, IconSize, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = 8,
                sRGB = true,
            });

            // Offscreen captures with the SRP Batcher on came out with every object in one material's colour in M2's
            // batchmode screenshots, so it is switched off just for the capture and restored after.
            var batcherWasOn = GraphicsSettings.useScriptableRenderPipelineBatching;
            GraphicsSettings.useScriptableRenderPipelineBatching = false;
            try
            {
                var instance = (GameObject)Object.Instantiate(model);
                SceneManager.MoveGameObjectToScene(instance, scene);
                AddLight(scene, new Vector3(35, -25, 0), 1.6f, new Color(1f, 0.96f, 0.9f));
                AddLight(scene, new Vector3(15, 120, 0), 0.8f, new Color(0.85f, 0.9f, 1f));
                AddLight(scene, new Vector3(-60, 0, 0), 0.6f, Color.white);

                var camera = CreateCamera(scene, target);
                Frame(camera, instance);
                camera.Render();

                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0);
                texture.Apply();
                RenderTexture.active = previous;

                var png = texture.EncodeToPNG();
                Object.DestroyImmediate(texture);
                return png;
            }
            finally
            {
                GraphicsSettings.useScriptableRenderPipelineBatching = batcherWasOn;
                RenderTexture.ReleaseTemporary(target);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void AddLight(Scene scene, Vector3 euler, float intensity, Color color)
        {
            var lightObject = new GameObject("Icon Light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            lightObject.transform.rotation = Quaternion.Euler(euler);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.None;
        }

        private static Camera CreateCamera(Scene scene, RenderTexture target)
        {
            var cameraObject = new GameObject("Icon Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.AddComponent<Camera>();
            camera.scene = scene;
            camera.targetTexture = target;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0, 0, 0, 0);
            camera.orthographic = true;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100;

            // Post-processing would write opaque alpha over the transparent background.
            var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            return camera;
        }

        private static void Frame(Camera camera, GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            var transform = camera.transform;
            transform.rotation = Quaternion.LookRotation(ViewDirection);
            transform.position = bounds.center - ViewDirection * (bounds.extents.magnitude * 4);

            // Fit the bounds' eight corners as seen by the camera, with a little margin.
            var halfExtent = 0f;
            for (var i = 0; i < 8; i++)
            {
                var corner = bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var local = transform.InverseTransformPoint(corner);
                halfExtent = Mathf.Max(halfExtent, Mathf.Abs(local.x), Mathf.Abs(local.y));
            }

            camera.orthographicSize = halfExtent * 1.06f;
        }

        private static void ConfigureImporter(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = IconSize;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
