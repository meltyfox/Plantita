using System.Collections;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Plantita.Tests.PlayMode
{
    public class InputSetupTests
    {
        // Project-wide actions are what M2's mouse and touch interaction will bind to,
        // so a broken or unassigned actions asset should fail here, not at first click.
        [UnityTest]
        public IEnumerator ProjectWideActions_AreAssignedAndEnabledInPlayMode()
        {
            yield return null;

            Assert.That(InputSystem.actions, Is.Not.Null, "No project-wide input actions asset is assigned.");
            Assert.That(InputSystem.actions.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator ProjectWideActions_ContainPlayerAndUIMaps()
        {
            yield return null;

            Assert.That(InputSystem.actions.FindActionMap("Player"), Is.Not.Null);
            Assert.That(InputSystem.actions.FindActionMap("UI"), Is.Not.Null);
        }
    }
}
