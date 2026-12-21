namespace Plantita.Sim.Greenhouse
{
    /// <summary>The one thing a slot's bubble shows. Each slot shows only its most urgent alert.</summary>
    public enum SlotAlert
    {
        None,
        ReadyToSell,
        ReadyToPotOn,
        CuttingsReady,
        Dry,
        TooCold,
        TooHot,
        Thirsty,

        /// <summary>A mother plant recovering from neglect: it grows no cuttings until it does.</summary>
        Stressed,
    }

    public static class SlotAlerts
    {
        /// <summary>
        /// The slot warns it's about to dry out once less than this share of its water reserve is left. A share of each
        /// species' own cycle rather than a fixed number of days, so a thirsty species isn't flagged straight after watering.
        /// </summary>
        public const double ThirstyBelowReserve = 0.25;

        public static SlotAlert MostUrgent(BenchSlot slot)
        {
            if (slot == null || slot.IsEmpty)
                return SlotAlert.None;

            // A tray waiting to be sold or potted on has stopped growing, so its needs can't cost it anything:
            // the waiting job is all that matters. A mother's ready cuttings go leggy, so they come first too.
            if (slot.Tray != null && slot.Tray.IsReadyToSell)
                return SlotAlert.ReadyToSell;
            if (slot.Tray != null && slot.Tray.IsReadyToPotOn)
                return SlotAlert.ReadyToPotOn;
            if (slot.Mother != null && slot.Mother.HasCuttingsReady)
                return SlotAlert.CuttingsReady;

            // Needs that are slowing growth right now, then the warning before one does.
            var needs = slot.Needs;
            if (needs.IsDry)
                return SlotAlert.Dry;
            if (needs.IsTooCold)
                return SlotAlert.TooCold;
            if (needs.IsTooHot)
                return SlotAlert.TooHot;
            if (slot.Mother != null && slot.Mother.IsStressed)
                return SlotAlert.Stressed;
            if (needs.WaterReserve < ThirstyBelowReserve)
                return SlotAlert.Thirsty;

            return SlotAlert.None;
        }
    }
}
