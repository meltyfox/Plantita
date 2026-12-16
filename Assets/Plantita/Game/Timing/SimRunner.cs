using Plantita.Sim;
using UnityEngine;

namespace Plantita.Game.Timing
{
    /// <summary>
    /// The one place real frame time enters the sim. Everything else reads sim state or listens to sim events.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class SimRunner : MonoBehaviour
    {
        public Simulation Simulation { get; private set; }

        private void Awake()
        {
            Simulation = new Simulation();
        }

        private void Update()
        {
            // Unscaled time: pause and speed live in the sim clock, not in Unity's global Time.timeScale,
            // so UI and effects keep animating while the sim is paused.
            Simulation.Clock.Advance(Time.unscaledDeltaTime);
        }
    }
}
