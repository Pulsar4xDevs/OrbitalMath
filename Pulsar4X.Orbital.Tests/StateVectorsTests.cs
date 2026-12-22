using System;
using NUnit.Framework;
using Pulsar4X.Orbital;

namespace Pulsar4X.Tests;

/// <summary>
/// GetStateVectors / GetStateVectors3D velocity (2026-12-22). The flat velocity used to be rotated
/// by LoAN only, so a retrograde orbit (inclination π) came back with its velocity mirrored and an
/// inclined orbit lost its out-of-plane part. Each case builds an orbit from a known r, v, reads the
/// state back at the epoch, and checks the velocity against a central difference of the position.
/// </summary>
[TestFixture]
public class StateVectorsTests
{
    const double EarthSgp = 3.986004418e14;
    static readonly DateTime Epoch = new DateTime(2050, 1, 1);

    static void AssertState(Vector3 r0, Vector3 v0, string name)
    {
        var ke = OrbitalMath.KeplerFromPositionAndVelocity(EarthSgp, r0, v0, Epoch);
        var (r, v) = OrbitalMath.GetStateVectors3D(ke, Epoch);

        Assert.That((r - r0).Length(), Is.LessThan(1e-6 * r0.Length()), $"{name}: position at epoch");
        Assert.That((v - v0).Length(), Is.LessThan(1e-6 * v0.Length()), $"{name}: velocity at epoch");

        // Velocity is the derivative of the position GetStateVectors3D itself returns.
        foreach (double s in new[] { 0.0, 600, 3000 })
        {
            var at = Epoch + TimeSpan.FromSeconds(s);
            const double h = 0.5;
            var before = OrbitalMath.GetStateVectors3D(ke, at - TimeSpan.FromSeconds(h)).position;
            var after = OrbitalMath.GetStateVectors3D(ke, at + TimeSpan.FromSeconds(h)).position;
            var numeric = (after - before) / (2 * h);
            var vAt = OrbitalMath.GetStateVectors3D(ke, at).velocity;
            Assert.That((vAt - numeric).Length(), Is.LessThan(1e-4 * vAt.Length()), $"{name}: velocity vs dr/dt at +{s}s");

            // The flat API is the same velocity without its Z.
            var flat = OrbitalMath.GetStateVectors(ke, at).velocity;
            Assert.That(flat.X, Is.EqualTo(vAt.X).Within(1e-9 * vAt.Length()), $"{name}: flat X at +{s}s");
            Assert.That(flat.Y, Is.EqualTo(vAt.Y).Within(1e-9 * vAt.Length()), $"{name}: flat Y at +{s}s");
        }
    }

    [Test]
    public void ProgradeCoplanar_MatchesTheBuildingState()
    {
        double r = 7e6;
        double vc = Math.Sqrt(EarthSgp / r);
        AssertState(new Vector3(r, 0, 0), new Vector3(0, vc, 0), "circular prograde");
        AssertState(new Vector3(0.6 * r, 0.8 * r, 0), new Vector3(-0.8 * vc * 1.1, 0.6 * vc * 1.1, 0), "eccentric prograde");
    }

    [Test]
    public void Retrograde_VelocityIsNotMirrored()
    {
        // The case from the Pulsar4X agent note: at (0.6r, 0.8r) moving clockwise.
        double r = 2e6;
        var r0 = new Vector3(0.6 * r, 0.8 * r, 0);
        var v0 = new Vector3(1541, -1156, 0);
        var ke = OrbitalMath.KeplerFromPositionAndVelocity(EarthSgp, r0, v0, Epoch);
        Assert.That(ke.Inclination, Is.EqualTo(Math.PI).Within(1e-9), "a clockwise orbit has inclination π");

        var flat = OrbitalMath.GetStateVectors(ke, Epoch).velocity;
        Assert.That(flat.Y, Is.LessThan(0), "Y keeps its sign on a clockwise orbit");
        AssertState(r0, v0, "retrograde");

        double rc = 7e6;
        double vc = Math.Sqrt(EarthSgp / rc);
        AssertState(new Vector3(rc, 0, 0), new Vector3(0, -vc, 0), "circular retrograde");
    }

    [Test]
    public void Inclined_HasTheOutOfPlaneVelocity()
    {
        double r = 7e6;
        double vc = Math.Sqrt(EarthSgp / r);
        double tilt = 0.5;
        var v0 = new Vector3(-0.3 * vc, vc * Math.Cos(tilt), vc * Math.Sin(tilt));
        AssertState(new Vector3(r, 0.2 * r, 0.1 * r), v0, "inclined");

        var ke = OrbitalMath.KeplerFromPositionAndVelocity(EarthSgp, new Vector3(r, 0.2 * r, 0.1 * r), v0, Epoch);
        Assert.That(OrbitalMath.GetStateVectors3D(ke, Epoch).velocity.Z, Is.EqualTo(v0.Z).Within(1e-6 * vc));

        AssertState(new Vector3(r, 0, 0), new Vector3(0, -vc * Math.Cos(0.3), vc * Math.Sin(0.3)), "retrograde inclined");
    }

    [Test]
    public void Hyperbolic_ProgradeRetrogradeAndInclined()
    {
        double r = 1e7;
        double vesc = Math.Sqrt(2 * EarthSgp / r);
        AssertState(new Vector3(r, 0, 0), new Vector3(-0.2 * vesc, 1.3 * vesc, 0), "hyperbolic prograde");
        AssertState(new Vector3(0.6 * r, 0.8 * r, 0), new Vector3(-0.4 * vesc, -1.2 * vesc, 0), "hyperbolic retrograde");
        AssertState(new Vector3(r, 0, 0), new Vector3(0.3 * vesc, 1.1 * vesc, 0.6 * vesc), "hyperbolic inclined");
    }
}
