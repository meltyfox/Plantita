using Plantita.Sim.Greenhouse;

namespace Plantita.Game.Hud.Drag
{
    /// <summary>Something the player can drag from the HUD and let go of over a bench slot: an action, stock or a sale.</summary>
    public interface ITrayDrop
    {
        /// <summary>The icon that follows the pointer.</summary>
        Glyph Glyph { get; }

        /// <summary>USS class that colours that icon.</summary>
        string ColorClass { get; }

        /// <summary>Whether letting go over this slot would work: decides the outline's green or terracotta.</summary>
        bool CanDropOn(BenchSlot target);

        /// <summary>Does it. Only called when CanDropOn said yes; the sim can still refuse, which the result says.</summary>
        SlotActionResult DropOn(BenchSlot target);
    }
}
