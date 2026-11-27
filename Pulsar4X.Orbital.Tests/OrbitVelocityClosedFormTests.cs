using System;
using System.Collections.Generic;
using NUnit.Framework;
using Pulsar4X.Orbital;

namespace Pulsar4X.Tests;

/// <summary>
/// Orbit perf pass (2026-11-28): orbit velocity from the cached trig values instead of per-call
/// rotation matrices. Compared against the old Matrix3d path. The every-Sol-orbit allocation test
/// needs a game and stays in the Pulsar4X repository.
/// </summary>
[TestFixture]
public class OrbitVelocityClosedFormTests
{
    static IEnumerable<(string name, double a, double e, double i, double loAN, double aoP)> Orbits()
    {
        const double au = 149597870700;
        yield return ("circular equatorial", au, 0, 0, 0, 0);
        yield return ("eccentric", 2.7 * au, 0.6, 0.1, 1.2, 4.0);
        yield return ("near-parabolic ellipse", 30 * au, 0.97, 0.3, 5.9, 2.2);
        yield return ("inclined", 1.5 * au, 0.1, 1.1, 2.5, 0.7);
        yield return ("polar", 7e6, 0.01, Math.PI / 2, 3.3, 1.9);
        yield return ("retrograde", 4.2e8, 0.2, 2.9, 0.4, 5.1);
        yield return ("retrograde inclined negative loAN", 9e9, 0.4, Math.PI - 0.2, -1.3, -2.0);
        yield return ("hyperbolic", -5e8, 1.8, 0.5, 1.0, 0.3);
        yield return ("hyperbolic retrograde", -2e9, 3.5, 2.6, 4.4, 6.0);
    }

    [Test]
    public void ClosedFormVelocity_MatchesTheMatrixPath_AcrossVariedOrbits()
    {
        const double sgp = 1.32712440018e20;
        int compared = 0;
        foreach (var o in Orbits())
        {
            // Stay inside a hyperbola's asymptotes.
            double taMax = o.e < 1 ? Math.PI : Math.Acos(-1 / o.e) - 0.05;
            for (int k = 0; k <= 24; k++)
            {
                double ta = -taMax + 2 * taMax * k / 24.0;
                if (o.e < 1)
                    ta = 2 * Math.PI * k / 24.0;
                var pos = OrbitalMath.GetPosition(o.a, o.e, o.loAN, o.aoP, o.i, ta);
                var reference = OrbitalMath.ParentLocalVeclocityVectorMatrix(sgp, pos, o.a, o.e, ta, o.aoP, o.i, o.loAN);
                var viaAngles = OrbitalMath.ParentLocalVeclocityVector(sgp, pos, o.a, o.e, ta, o.aoP, o.i, o.loAN);
                var viaTrig = OrbitalMath.ParentLocalVeclocityVector(sgp, pos, o.a, o.e, ta, o.aoP,
                    Math.Cos(o.loAN), Math.Sin(o.loAN), Math.Cos(o.i), Math.Sin(o.i));

                Assert.That(double.IsFinite(reference.Length()), $"{o.name} ta={ta}: reference not finite");
                double tol = 1e-12 * reference.Length();
                Assert.That((viaAngles - reference).Length(), Is.LessThanOrEqualTo(tol), $"{o.name} ta={ta}");
                Assert.That((viaTrig - reference).Length(), Is.LessThanOrEqualTo(tol), $"{o.name} ta={ta}");
                compared++;
            }
        }
        Assert.That(compared, Is.EqualTo(9 * 25));
    }
}
