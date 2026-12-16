using System.Linq;
using NUnit.Framework;
using Plantita.Sim;

namespace Plantita.Tests.EditMode
{
    public class SimCoreAssemblyTests
    {
        [Test]
        public void SimCore_HasExpectedAssemblyName()
        {
            var assembly = typeof(SimCoreAssembly).Assembly;

            Assert.That(assembly.GetName().Name, Is.EqualTo(SimCoreAssembly.Name));
        }

        // The asmdef's noEngineReferences flag already blocks UnityEngine at compile time;
        // this test catches someone switching that flag off, which would quietly let
        // Unity types leak into the sim and break running it outside the engine.
        [Test]
        public void SimCore_DoesNotReferenceUnityAssemblies()
        {
            var unityReferences = typeof(SimCoreAssembly).Assembly
                .GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name.StartsWith("UnityEngine") || name.StartsWith("UnityEditor"))
                .ToArray();

            Assert.That(unityReferences, Is.Empty);
        }
    }
}
