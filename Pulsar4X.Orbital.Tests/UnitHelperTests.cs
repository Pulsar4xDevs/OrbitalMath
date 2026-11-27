using Pulsar4X.Orbital;
using System;

namespace Pulsar4X.Tests
{
    using NUnit.Framework;

    /// <summary>
    /// Angle and distance conversion tests. Split from Pulsar4X.Tests/UnitHelperTests.cs; the
    /// temperature conversions (Pulsar4X.Engine.Temperature) stay in the Pulsar4X repository.
    /// </summary>
    [TestFixture, Description("Tests for the unit conversion helpers in GameMath.cs")]
    class UnitHelperTests
    {
        [TestCase(90, Math.PI / 2.0, true)]
        [TestCase(180, Math.PI, true)]
        [TestCase(270, Math.PI + Math.PI / 2.0, true)]
        [TestCase(Math.PI / 2.0, 90, false)]
        [TestCase(Math.PI, 180, false)]
        [TestCase(Math.PI + Math.PI / 2.0, 270, false)]
        public void AngleConversionTest(double from, double to, bool toRadians)
        {
            if (toRadians)
            {
                Assert.That(Angle.ToRadians(from), Is.EqualTo(to).Within(0.0000000001));
            }
            else
            {
                Assert.That(Angle.ToDegrees(from), Is.EqualTo(to).Within(0.0000000001));
            }
        }

        [TestCase(1000, 6.6845871222684454959959533702106e-6, true)]
        [TestCase(1000000000000, 6684.5871222684454959959533702106, true)]
        [TestCase(1232539865, 8.2390201092614883053947104074657, true)]
        [TestCase(6.6845871222684454959959533702106e-6, 1000, false)]
        [TestCase(6684.5871222684454959959533702106, 1000000000000, false)]
        [TestCase(8.2390201092614883053947104074657, 1232539865, false)]
        public void DistanceConversionTest(double from, double to, bool toAU)
        {
            if (toAU)
            {
                Assert.That(Distance.KmToAU(from), Is.EqualTo(to).Within(1).Ulps);  // ulps mean units in the last place.
            }
            else
            {
                Assert.That(Distance.AuToKm(from), Is.EqualTo(to).Within(1).Ulps);
            }
        }
    }
}
