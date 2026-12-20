using System.Collections.Generic;
using Plantita.Sim.Upgrades;
using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Shows bench upgrades on the benches they're fitted to, built from simple shapes so any upgrade with these effects
    /// gets a look without its own art: a warm mat under each tray for warmth, a lamp bar above for a light floor, and a
    /// drip line along the front for automatic watering.
    /// </summary>
    public sealed class BenchEquipmentView : MonoBehaviour
    {
        [SerializeField] private Color heatMatColor = new Color(0.84f, 0.41f, 0.33f);
        [SerializeField] private Color lampColor = new Color(0.14f, 0.25f, 0.2f);
        [SerializeField] private Color lampGlowColor = new Color(1f, 0.86f, 0.6f);
        [SerializeField] private Color dripLineColor = new Color(0.16f, 0.2f, 0.18f);

        [Tooltip("Height of the lamp bars above the compost.")]
        [SerializeField, Min(0.2f)] private float lampHeight = 1.6f;

        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        /// <summary>How many equipment pieces each slot shows, for tests.</summary>
        public int CountOn(BenchSlotView slot) => slot.transform.Find(EquipmentName) is Transform root ? root.childCount : 0;

        private const string EquipmentName = "Equipment";

        public void Fit(IUpgradeDefinition upgrade, IEnumerable<BenchSlotView> benchSlots)
        {
            foreach (var slot in benchSlots)
                foreach (var modifier in upgrade.Modifiers)
                    Build(slot, modifier.Effect);
        }

        private void Build(BenchSlotView slot, UpgradeEffect effect)
        {
            var bounds = slot.TrayBounds;
            switch (effect)
            {
                case UpgradeEffect.Warmth:
                    Piece(slot, "Heat mat", heatMatColor, false,
                        new Vector3(bounds.center.x, bounds.min.y - 0.02f, bounds.center.z),
                        new Vector3(bounds.size.x * 1.25f, 0.03f, bounds.size.z * 1.25f));
                    break;

                case UpgradeEffect.LightFloor:
                    var top = bounds.max.y + lampHeight;
                    Piece(slot, "Grow light", lampColor, false,
                        new Vector3(bounds.center.x, top, bounds.center.z), new Vector3(bounds.size.x * 0.9f, 0.06f, 0.16f));
                    Piece(slot, "Grow light glow", lampGlowColor, true,
                        new Vector3(bounds.center.x, top - 0.04f, bounds.center.z), new Vector3(bounds.size.x * 0.84f, 0.02f, 0.1f));
                    break;

                case UpgradeEffect.AutoWater:
                    Piece(slot, "Drip line", dripLineColor, false,
                        new Vector3(bounds.center.x, bounds.max.y + 0.03f, bounds.min.z + 0.04f),
                        new Vector3(bounds.size.x * 1.1f, 0.035f, 0.035f));
                    break;
            }
        }

        private void Piece(BenchSlotView slot, string pieceName, Color color, bool glows, Vector3 position, Vector3 size)
        {
            var root = slot.transform.Find(EquipmentName);
            if (root == null)
            {
                root = new GameObject(EquipmentName).transform;
                root.SetParent(slot.transform, false);
            }

            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = pieceName;
            // Equipment is scenery: the slot's own collider takes the taps and drops.
            Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(root, true);
            piece.transform.position = position;
            piece.transform.rotation = Quaternion.identity;
            var parentScale = root.lossyScale;
            piece.transform.localScale = new Vector3(size.x / parentScale.x, size.y / parentScale.y, size.z / parentScale.z);
            piece.GetComponent<Renderer>().sharedMaterial = MaterialFor(color, glows);
        }

        private Material MaterialFor(Color color, bool glows)
        {
            var key = glows ? new Color(color.r, color.g, color.b, 0.5f) : color;
            if (materials.TryGetValue(key, out var material))
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            if (glows)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.5f);
            }
            materials.Add(key, material);
            return material;
        }

        private void OnDestroy()
        {
            foreach (var material in materials.Values)
                Destroy(material);
        }
    }
}
