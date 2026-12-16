using NUnit.Framework;
using Plantita.Game.Greenhouse;

namespace Plantita.Tests.EditMode
{
    public class GreenhouseCameraFitTests
    {
        private const float Framed = 16f / 9f;

        [TestCase(16f / 9f)]
        [TestCase(21f / 9f)]
        public void ScreensAtLeastAsWideAsTheFraming_KeepTheAuthoredDistance(float aspect)
        {
            Assert.That(GreenhouseCameraFit.DistanceScaleFor(aspect, Framed), Is.EqualTo(1));
        }

        [Test]
        public void PortraitPhone_PullsBackByTheAspectRatio_SoTheSameWidthStaysInView()
        {
            var portrait = 9f / 16f;

            var scale = GreenhouseCameraFit.DistanceScaleFor(portrait, Framed);

            // Visible width = distance x tan(fov/2) x aspect; equal widths at both aspects.
            Assert.That(scale * portrait, Is.EqualTo(Framed).Within(1e-4));
        }
    }
}
