using Plantita.Sim.Greenhouse;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>A drag that lights up every slot it could go on as soon as it starts, such as bench space or bench upgrades.</summary>
    public interface IHintedDrop
    {
        bool Hints(BenchSlot slot);
    }
}
