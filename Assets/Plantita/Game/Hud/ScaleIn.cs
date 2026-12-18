using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// Grows an element from nothing to full size along an easing curve. Scripted rather than a USS transition because
    /// USS timing functions have no elastic or back curves. Runs on real time so it looks the same at every game speed.
    /// </summary>
    public static class ScaleIn
    {
        public static IVisualElementScheduledItem Play(VisualElement element, float seconds, Func<float, float> ease)
        {
            var start = Time.realtimeSinceStartup;
            SetScale(element, ease(0));

            IVisualElementScheduledItem animation = null;
            animation = element.schedule.Execute(() =>
            {
                var t = seconds <= 0 ? 1 : Mathf.Clamp01((Time.realtimeSinceStartup - start) / seconds);
                SetScale(element, ease(t));
                if (t >= 1)
                    animation.Pause();
            }).Every(0);
            return animation;
        }

        private static void SetScale(VisualElement element, float scale) =>
            element.style.scale = new Scale(new Vector3(scale, scale, 1));
    }
}
