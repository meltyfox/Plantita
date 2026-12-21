namespace Plantita.Sim.Rooms
{
    /// <summary>The outcome of moving a ready tray between the benches, the stock room and the shop.</summary>
    public enum RoomMove
    {
        Moved,

        /// <summary>No tray there, or it has already gone.</summary>
        NothingToMove,

        /// <summary>Only trays ready to sell can leave the benches.</summary>
        NotReady,

        /// <summary>Every place in the room is taken.</summary>
        NoRoom,

        /// <summary>The shop hasn't been bought, or is mothballed.</summary>
        ShopClosed,
    }
}
