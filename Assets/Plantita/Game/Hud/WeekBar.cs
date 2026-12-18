using Plantita.Sim.Timing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>The week as seven segments, one per day: days gone are full and today fills as the day passes.</summary>
    public sealed class WeekBar
    {
        public const string SegmentClass = "week-bar__segment";
        public const string FillClass = "week-bar__fill";

        private readonly VisualElement[] fills = new VisualElement[Calendar.DaysPerWeek];

        public WeekBar(VisualElement container)
        {
            container.Clear();
            for (var i = 0; i < fills.Length; i++)
            {
                var segment = new VisualElement { pickingMode = PickingMode.Ignore };
                segment.AddToClassList(SegmentClass);
                var fill = new VisualElement { pickingMode = PickingMode.Ignore };
                fill.AddToClassList(FillClass);
                segment.Add(fill);
                container.Add(segment);
                fills[i] = fill;
            }
        }

        public int SegmentCount => fills.Length;

        /// <summary>0 to 1: how full a day's segment is.</summary>
        public float FillOf(int day) => fills[day].style.width.value.value / 100f;

        public void Show(int dayOfWeek, double dayProgress)
        {
            for (var i = 0; i < fills.Length; i++)
            {
                var amount = i < dayOfWeek ? 1f : i == dayOfWeek ? Mathf.Clamp01((float)dayProgress) : 0f;
                fills[i].style.width = Length.Percent(amount * 100);
            }
        }
    }
}
