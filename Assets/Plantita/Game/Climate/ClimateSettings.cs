using Plantita.Sim.Climate;
using UnityEngine;

namespace Plantita.Game.Climate
{
    /// <summary>
    /// Yearly weather curves, tunable in the Inspector during Play. X on every curve is the point in the year:
    /// 0 is the first dawn of spring, 0.25 summer, 0.5 autumn, 0.75 winter, 1 the end of winter.
    /// </summary>
    [CreateAssetMenu(fileName = "ClimateSettings", menuName = "Plantita/Climate Settings")]
    public sealed class ClimateSettings : ScriptableObject, IClimateSettings
    {
        [Tooltip("Y: outside temperature in °C. Defaults follow a mild temperate year.")]
        [SerializeField] private AnimationCurve outsideTemperature = new AnimationCurve(
            new Keyframe(0, 8), new Keyframe(0.375f, 19), new Keyframe(0.625f, 12), new Keyframe(0.875f, 3), new Keyframe(1, 8));

        [Tooltip("Y: daylight on an unshaded bench, 0 dark to 1 full summer sun.")]
        [SerializeField] private AnimationCurve daylight = new AnimationCurve(
            new Keyframe(0, 0.65f), new Keyframe(0.375f, 1), new Keyframe(0.625f, 0.6f), new Keyframe(0.875f, 0.35f), new Keyframe(1, 0.65f));

        [Tooltip("Y: how fast compost dries compared with each species' watering interval. 1 = as authored.")]
        [SerializeField] private AnimationCurve dryingRate = new AnimationCurve(
            new Keyframe(0, 1), new Keyframe(0.375f, 1.4f), new Keyframe(0.625f, 0.9f), new Keyframe(0.875f, 0.7f), new Keyframe(1, 1));

        [Tooltip("Each day's temperature varies from the curve by up to this many °C either way.")]
        [SerializeField, Min(0)] private float dailyTemperatureVariation = 3;

        [Tooltip("°C the glass adds over the outside temperature at full daylight, before heating.")]
        [SerializeField, Min(0)] private float solarGainAtFullSun = 8;

        public double GetOutsideTemperature(double yearFraction) => outsideTemperature.Evaluate((float)yearFraction);
        public double GetDaylight(double yearFraction) => daylight.Evaluate((float)yearFraction);
        public double GetDryingRate(double yearFraction) => dryingRate.Evaluate((float)yearFraction);
        public double DailyTemperatureVariation => dailyTemperatureVariation;
        public double SolarGainAtFullSun => solarGainAtFullSun;
    }
}
