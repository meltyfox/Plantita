using UnityEngine;

namespace Plantita.Game.Greenhouse
{
    /// <summary>
    /// Places a shadow-only shade cloth so its shadow lands on the bed below, whatever the sun's angle.
    /// The cloth itself is invisible (its renderers are set to cast shadows only), so a shaded bed reads
    /// as a shaded bed without anything blocking the camera's view of the plants.
    /// </summary>
    public sealed class SunShadeCaster : MonoBehaviour
    {
        [Tooltip("Height of the cloth above the bed. Higher spreads the shadow edge but needs a larger offset.")]
        [Min(0.1f)]
        [SerializeField] private float height = 1.6f;

        // Plots are spawned at runtime, so aligning on Start covers every bed without touching the prefab asset.
        private void Start() => AlignToSun();

        public void AlignToSun()
        {
            var sun = RenderSettings.sun;
            var parent = transform.parent;
            if (sun == null || parent == null)
                return;

            // Walk back up the light ray from the bed's centre to the cloth's height.
            var towardSun = -sun.transform.forward;
            if (towardSun.y <= 0.05f)
                return;

            var bedCentre = parent.position;
            transform.position = bedCentre + towardSun * (height / towardSun.y);
        }
    }
}
