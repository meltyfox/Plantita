using NUnit.Framework;
using Plantita.Game.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Tests.EditMode
{
    public class ResponsiveLayoutTests
    {
        [TestCase(1280, 720, false)]
        [TestCase(405, 720, true)]
        [TestCase(720, 720, false)]
        public void Orientation_IsPortraitOnlyWhenTallerThanWide(float width, float height, bool portrait)
        {
            var root = new VisualElement();

            ResponsiveLayout.ApplyOrientation(root, new Vector2(width, height));

            Assert.That(root.ClassListContains(ResponsiveLayout.PortraitClass), Is.EqualTo(portrait));
            Assert.That(root.ClassListContains(ResponsiveLayout.LandscapeClass), Is.EqualTo(!portrait));
        }

        [Test]
        public void SafeArea_BecomesPaddingInPanelUnits_WithTheTopMeasuredFromTheTop()
        {
            // A 1080x2400 phone with a 100 px notch at the top and a 60 px gesture bar at the bottom,
            // shown on a panel half the pixel size.
            var safeArea = new Rect(0, 60, 1080, 2400 - 100 - 60);

            var padding = ResponsiveLayout.SafeAreaPadding(safeArea, new Vector2(1080, 2400), new Vector2(540, 1200));

            Assert.That(padding.Top, Is.EqualTo(50).Within(1e-3));
            Assert.That(padding.Bottom, Is.EqualTo(30).Within(1e-3));
            Assert.That(padding.Left, Is.EqualTo(0));
            Assert.That(padding.Right, Is.EqualTo(0));
        }

        [Test]
        public void FullScreenSafeArea_NeedsNoPadding()
        {
            var padding = ResponsiveLayout.SafeAreaPadding(new Rect(0, 0, 1920, 1080), new Vector2(1920, 1080), new Vector2(1280, 720));

            Assert.That(padding.Left + padding.Right + padding.Top + padding.Bottom, Is.EqualTo(0));
        }
    }
}
