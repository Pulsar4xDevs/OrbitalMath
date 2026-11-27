using System;
using NUnit.Framework;
using Pulsar4X.Orbital;

namespace Pulsar4X.Tests;

/// <summary>
/// Hohmann transfer window maths (HohmannWindow). Moved from Pulsar4X.Tests/TransferWindowQueryTests.cs;
/// the per-system query and API tests stay in the Pulsar4X repository.
/// </summary>
[TestFixture]
public class HohmannWindowTests
{
    const double Au = 149597870700;
    const double MuSun = 1.32712440018e20;
    const double Day = 86400;

    [Test]
    public void EarthToMars_CircularHohmann_MatchesTextbook()
    {
        double r1 = 1.0 * Au, r2 = 1.524 * Au;
        Assert.That(HohmannWindow.TransferSeconds(MuSun, r1, r2) / Day, Is.EqualTo(259).Within(2));
        Assert.That(HohmannWindow.RequiredPhase(MuSun, r1, r2) * 180 / Math.PI, Is.EqualTo(44.3).Within(0.5));
        Assert.That(HohmannWindow.DeltaV(MuSun, r1, r2), Is.EqualTo(5590).Within(100), "v-infinity sum, no parking orbits");

        double required = HohmannWindow.RequiredPhase(MuSun, r1, r2);
        Assert.That(HohmannWindow.TryWait(MuSun, r1, r2, required + 0.1, out double soon, out double synodic), Is.True);
        Assert.That(synodic / Day, Is.EqualTo(780).Within(3));
        // Mars is outside, so the phase shrinks: 0.1 rad ahead of the window is a short wait,
        // 0.1 rad behind is almost a whole synodic period.
        Assert.That(soon, Is.EqualTo(0.1 / (2 * Math.PI) * synodic).Within(Day));
        Assert.That(HohmannWindow.TryWait(MuSun, r1, r2, required - 0.1, out double late, out _), Is.True);
        Assert.That(late, Is.EqualTo(synodic - soon).Within(Day));

        Assert.That(HohmannWindow.TryWait(MuSun, r1, r1, 0.3, out _, out _), Is.False, "co-orbital");
    }
}
