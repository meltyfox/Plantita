namespace Plantita.Sim.Greenhouse
{
    /// <summary>
    /// What happened when the player acted on a bench slot. Failures are results rather than exceptions
    /// because they are ordinary play (tapping a tray that isn't ready yet), not bugs.
    /// </summary>
    public enum SlotActionResult
    {
        TrayStarted,
        MotherPlaced,
        Watered,
        PottedOn,
        CuttingsTaken,
        Sold,
        SlotBought,

        OutOfBounds,
        SlotOccupied,
        SlotEmpty,
        NothingSelected,
        NotEnoughMoney,

        /// <summary>The species isn't sold yet, or can't be started from the chosen source.</summary>
        NotAvailable,

        NotReady,

        /// <summary>Potting on needs free slots for the plants that no longer fit, or cuttings need a free slot to go in.</summary>
        NoFreeSlot,

        NoCuttingsReady,
        NoBuyerWantsIt,

        /// <summary>The supplier sells this only after the player has grown the species to that stage.</summary>
        NotUnlocked,

        /// <summary>The nursery hasn't bought this bench slot yet.</summary>
        SlotNotOwned,
    }

    public static class SlotActionResults
    {
        public static bool Succeeded(this SlotActionResult result) => result <= SlotActionResult.SlotBought;
    }
}
