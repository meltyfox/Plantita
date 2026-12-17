using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Places a shadow-only shade cloth so its shadow lands on the bench slot below, whatever the sun's angle.
    /// The cloth itself is invisible (its renderers are set to cast shadows only), so a shaded slot reads
    /// as shaded without anything blocking the camera's view of the plants.
    /// </summary>
    public sealed class SunShadeCaster : MonoBehaviour
    {
        [Tooltip("Height of the cloth above the slot. Higher spreads the shadow edge but needs a larger offset.")]
        [Min(0.1f)]
        [SerializeField] private float height = 1.6f;

        // Slots are spawned at runtime, so aligning on Start covers every slot without touching the prefab asset.
        private void Start() => AlignToSun();

        public void AlignToSun()
        {
            var sun = RenderSettings.sun;
            var parent = transform.parent;
            if (sun == null || parent == null)
                return;

            // Walk back up the light ray from the slot's centre to the cloth's height.
            var towardSun = -sun.transform.forward;
            if (towardSun.y <= 0.05f)
                return;

            var slotCentre = parent.position;
            transform.position = slotCentre + towardSun * (height / towardSun.y);
        }
    }
}
