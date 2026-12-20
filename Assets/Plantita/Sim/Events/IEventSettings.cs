namespace Plantita.Sim.Events
{
    /// <summary>How often the director offers events and how it leans them. Read live, like the other settings.</summary>
    public interface IEventSettings
    {
        /// <summary>0 to 1: the chance each Monday of a new event.</summary>
        double EventChancePerWeek { get; }

        /// <summary>Pence: below this balance, with at most one tray growing, the nursery counts as struggling.</summary>
        int StrugglingBalance { get; }

        /// <summary>Multiplies the weight of events that give plants while the nursery is struggling.</summary>
        double FreePlantWeightWhenStruggling { get; }

        /// <summary>Pence: above this balance the nursery counts as comfortable.</summary>
        int ComfortableBalance { get; }

        /// <summary>Multiplies the weight of bad events and opportunities while the nursery is comfortable.</summary>
        double HardTimesWeightWhenComfortable { get; }
    }
}
