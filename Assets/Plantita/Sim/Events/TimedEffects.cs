using System;
using System.Collections.Generic;

namespace Plantita.Sim.Events
{
    /// <summary>
    /// Effects from events that last a number of days: weather that's colder, hotter or drier than usual, a broken
    /// boiler, cheap plugs. Counted down at the start of each day; effects of one kind stack.
    /// </summary>
    public sealed class TimedEffects
    {
        private sealed class Running
        {
            public EventEffectKind Kind;
            public double Amount;
            public int DaysLeft;
        }

        private readonly List<Running> running = new List<Running>();

        /// <summary>°C added to the outside temperature.</summary>
        public double OutsideTemperatureChange { get; private set; }

        /// <summary>Multiplies how fast trays dry out.</summary>
        public double DryingMultiplier { get; private set; } = 1;

        /// <summary>Multiplies the price of plugs.</summary>
        public double PlugPriceMultiplier { get; private set; } = 1;

        public bool IsHeatingBroken { get; private set; }

        /// <summary>Raised when an effect starts or ends.</summary>
        public event Action Changed;

        /// <summary>Days left of the longest running effect of this kind; zero when none is running.</summary>
        public int DaysLeft(EventEffectKind kind)
        {
            var days = 0;
            foreach (var each in running)
                if (each.Kind == kind)
                    days = Math.Max(days, each.DaysLeft);
            return days;
        }

        public void Start(EventEffectKind kind, double amount, int days)
        {
            if (days <= 0)
                return;
            running.Add(new Running { Kind = kind, Amount = amount, DaysLeft = days });
            Recalculate();
        }

        /// <summary>Called at the start of each day.</summary>
        public void CountDown()
        {
            if (running.Count == 0)
                return;
            foreach (var each in running)
                each.DaysLeft--;
            if (running.RemoveAll(each => each.DaysLeft <= 0) > 0)
                Recalculate();
        }

        private void Recalculate()
        {
            OutsideTemperatureChange = 0;
            DryingMultiplier = 1;
            PlugPriceMultiplier = 1;
            IsHeatingBroken = false;
            foreach (var each in running)
            {
                switch (each.Kind)
                {
                    case EventEffectKind.OutsideTemperature:
                        OutsideTemperatureChange += each.Amount;
                        break;
                    case EventEffectKind.Drying:
                        DryingMultiplier *= Math.Max(0, each.Amount);
                        break;
                    case EventEffectKind.PlugDiscount:
                        PlugPriceMultiplier = Math.Min(PlugPriceMultiplier, Math.Max(0, each.Amount));
                        break;
                    case EventEffectKind.HeatingBreakdown:
                        IsHeatingBroken = true;
                        break;
                }
            }
            Changed?.Invoke();
        }
    }
}
