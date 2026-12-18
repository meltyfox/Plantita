using UnityEngine;

namespace Plantita.Game.Hud
{
    /// <summary>Easing curves from easings.net, mapping 0..1 time to 0..1 progress (overshooting in between).</summary>
    public static class Easing
    {
        /// <summary>Springs past the target and wobbles back: https://easings.net/#easeOutElastic</summary>
        public static float OutElastic(float t)
        {
            if (t <= 0)
                return 0;
            if (t >= 1)
                return 1;

            const float c4 = 2 * Mathf.PI / 3;
            return Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * c4) + 1;
        }

        /// <summary>Overshoots once and settles: https://easings.net/#easeOutBack</summary>
        public static float OutBack(float t)
        {
            if (t <= 0)
                return 0;
            if (t >= 1)
                return 1;

            const float c1 = 1.70158f;
            const float c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
        }
    }
}
