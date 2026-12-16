using Plantita.Sim.Timing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Plantita.Game.Timing
{
    /// <summary>Keyboard time controls: Space toggles pause, 1 and 3 set speed. Desktop shortcuts for the HUD's speed buttons.</summary>
    public sealed class TimeControlsInput : MonoBehaviour
    {
        [SerializeField] private SimRunner runner;

        // Actions live on the component rather than in the project-wide actions asset because these are
        // debug-style controls for the sandbox; the shared asset is reserved for M2's player interaction.
        [SerializeField] private InputAction togglePause = new InputAction("TogglePause", binding: "<Keyboard>/space");
        [SerializeField] private InputAction setNormalSpeed = new InputAction("SetNormalSpeed", binding: "<Keyboard>/1");
        [SerializeField] private InputAction setFastSpeed = new InputAction("SetFastSpeed", binding: "<Keyboard>/3");

        private SimSpeed speedBeforePause = SimSpeed.Normal;

        private void OnEnable()
        {
            togglePause.performed += OnTogglePause;
            setNormalSpeed.performed += OnSetNormalSpeed;
            setFastSpeed.performed += OnSetFastSpeed;
            togglePause.Enable();
            setNormalSpeed.Enable();
            setFastSpeed.Enable();
        }

        private void OnDisable()
        {
            togglePause.performed -= OnTogglePause;
            setNormalSpeed.performed -= OnSetNormalSpeed;
            setFastSpeed.performed -= OnSetFastSpeed;
            togglePause.Disable();
            setNormalSpeed.Disable();
            setFastSpeed.Disable();
        }

        private void OnTogglePause(InputAction.CallbackContext _)
        {
            var clock = runner.Simulation.Clock;
            if (clock.Speed == SimSpeed.Paused)
            {
                clock.Speed = speedBeforePause;
            }
            else
            {
                speedBeforePause = clock.Speed;
                clock.Speed = SimSpeed.Paused;
            }
        }

        private void OnSetNormalSpeed(InputAction.CallbackContext _) => runner.Simulation.Clock.Speed = SimSpeed.Normal;

        private void OnSetFastSpeed(InputAction.CallbackContext _) => runner.Simulation.Clock.Speed = SimSpeed.Fast;
    }
}
