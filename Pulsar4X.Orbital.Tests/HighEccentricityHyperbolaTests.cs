using System;
using NUnit.Framework;
using Pulsar4X.Orbital;

namespace Pulsar4X.Tests;

/// <summary>
/// Hyperbolas from e = 1.0001 to e = 1e9, checked against a numerical integration of the
/// two-body equation (RK4, step a small fraction of r/v). The very thin ones are what a ship
/// at a few km/s makes round a small asteroid: Ellie (μ ≈ 15.7 m³/s², sphere 128.2 km)
/// gives a ≈ −1.5 µm and e ≈ 1e6 to 1e9. Propagation used to start Newton's method at
/// H = M (about 1e11 there), sinh overflowed, and the state stayed at the epoch.
/// </summary>
[TestFixture]
public class HighEccentricityHyperbolaTests
{
    const double EarthSgp = 3.986004418e14;
    const double EarthSoi = 9.25e8;
    const double EllieSgp = 15.68;
    const double EllieSoi = 128.2e3;
    static readonly DateTime Epoch = new DateTime(2051, 3, 25);

    public record Case(string Name, double Mu, double Rp, double E, double Soi)
    {
        public override string ToString() => Name;
    }

    static readonly Case[] Cases =
    {
        new("e 1.0001 Earth", EarthSgp, 7e6, 1.0001, EarthSoi),
        new("e 1.1 Earth", EarthSgp, 7e6, 1.1, EarthSoi),
        new("e 10 Earth", EarthSgp, 7e6, 10, EarthSoi),
        new("e 1e3 Earth", EarthSgp, 7e6, 1e3, EarthSoi),
        new("e 1e3 Ellie", EllieSgp, 3000, 1e3, EllieSoi),
        new("e 1e6 Ellie", EllieSgp, 1.4, 1e6, EllieSoi),
        new("e 1e9 Ellie", EllieSgp, 1400, 1e9, EllieSoi),
        new("e 7e8 Ellie 3.3 km/s at 1 km", EllieSgp, 1000, 1000 * 3300.0 * 3300.0 / EllieSgp, EllieSoi),
    };

    // ---- reference: RK4 on r'' = -μ r / |r|³ ----

    static (Vector3 r, Vector3 v) Accel(double mu, Vector3 r, Vector3 v)
    {
        double len = r.Length();
        return (v, r * (-mu / (len * len * len)));
    }

    static (Vector3 r, Vector3 v) Integrate(double mu, Vector3 r, Vector3 v, double seconds)
    {
        double done = 0;
        double sign = Math.Sign(seconds);
        double total = Math.Abs(seconds);
        while (done < total)
        {
            double len = r.Length();
            double speed = v.Length();
            double step = 2e-4 * Math.Min(len / speed, Math.Sqrt(len * len * len / mu));
            step = Math.Min(step, total - done);
            double h = sign * step;
            var k1 = Accel(mu, r, v);
            var k2 = Accel(mu, r + k1.r * (h / 2), v + k1.v * (h / 2));
            var k3 = Accel(mu, r + k2.r * (h / 2), v + k2.v * (h / 2));
            var k4 = Accel(mu, r + k3.r * h, v + k3.v * h);
            r += (k1.r + k2.r * 2 + k3.r * 2 + k4.r) * (h / 6);
            v += (k1.v + k2.v * 2 + k3.v * 2 + k4.v) * (h / 6);
            done += step;
        }
        return (r, v);
    }

    static (Vector3 r, Vector3 v) Periapsis(Case c)
    {
        double vp = Math.Sqrt(c.Mu * (1 + c.E) / c.Rp);
        return (new Vector3(c.Rp, 0, 0), new Vector3(0, vp, 0));
    }

    /// <summary>Seconds from periapsis to the sphere's edge: the analytic hyperbolic Kepler time.</summary>
    static double SecondsToSphere(Case c)
    {
        double a = c.Rp / (1 - c.E);                  // negative
        double coshH = (1 - c.Soi / a) / c.E;
        double h = Math.Acosh(coshH);
        double n = Math.Sqrt(c.Mu / (-a * -a * -a));
        return (c.E * Math.Sinh(h) - h) / n;
    }

    static double Energy(double mu, Vector3 r, Vector3 v) => v.LengthSquared() / 2 - mu / r.Length();

    static TimeSpan Ticks(double seconds) => TimeSpan.FromTicks((long)Math.Round(seconds * TimeSpan.TicksPerSecond));

    static void AssertClose(Case c, string what, (Vector3 r, Vector3 v) got, (Vector3 r, Vector3 v) want)
    {
        double rLen = want.r.Length();
        double vLen = want.v.Length();
        // Relative to r, with a floor of 1e-10 of the sphere: a state built 128 km out carries a
        // few µm of rounding into a 1.4 m periapsis.
        Assert.That(double.IsFinite(got.r.X) && double.IsFinite(got.v.X), Is.True, $"{c}: {what} is finite");
        Assert.That((got.r - want.r).Length(), Is.LessThan(1e-6 * rLen + 1e-10 * c.Soi), $"{c}: {what} position");
        Assert.That((got.v - want.v).Length(), Is.LessThan(1e-6 * vLen), $"{c}: {what} velocity");
    }

    [TestCaseSource(nameof(Cases))]
    public void FromPeriapsis_MatchesIntegration_ForwardAndBack(Case c)
    {
        var (r0, v0) = Periapsis(c);
        var ke = OrbitalMath.KeplerFromPositionAndVelocity(c.Mu, r0, v0, Epoch);
        Assert.That(ke.Eccentricity, Is.EqualTo(c.E).Within(1e-9 * c.E), $"{c}: e");

        double tSoi = SecondsToSphere(c);
        foreach (double f in new[] { -1, -0.6, -0.2, -0.01, 0, 0.01, 0.2, 0.6, 1 })
        {
            var dt = Ticks(f * tSoi);
            var want = Integrate(c.Mu, r0, v0, dt.TotalSeconds);
            var got = OrbitalMath.GetStateVectors3D(ke, Epoch + dt);
            AssertClose(c, $"t = {f} of the pass", got, want);
        }
    }

    /// <summary>
    /// The Ellie case: an orbit built at the inbound sphere edge, carried through periapsis to the
    /// outbound edge. Every step moves; energy and angular momentum stay what they were.
    /// </summary>
    [TestCaseSource(nameof(Cases))]
    public void FromSphereEdge_CrossesTheSphere(Case c)
    {
        var (rp, vp) = Periapsis(c);
        double tSoi = SecondsToSphere(c);
        var inbound = Integrate(c.Mu, rp, vp, -Ticks(tSoi).TotalSeconds);
        Assert.That(inbound.r.Length(), Is.EqualTo(c.Soi).Within(1e-6 * c.Soi), $"{c}: reference reaches the sphere");

        var ke = OrbitalMath.KeplerFromPositionAndVelocity(c.Mu, inbound.r, inbound.v, Epoch);
        double e0 = Energy(c.Mu, inbound.r, inbound.v);
        var h0 = Vector3.Cross(inbound.r, inbound.v);

        double lastR = double.NaN;
        for (int i = 0; i <= 40; i++)
        {
            var dt = Ticks(2 * tSoi * i / 40);
            (Vector3 r, Vector3 v) got = OrbitalMath.GetStateVectors3D(ke, Epoch + dt);
            var want = Integrate(c.Mu, rp, vp, -Ticks(tSoi).TotalSeconds + dt.TotalSeconds);
            AssertClose(c, $"step {i}", got, want);

            Assert.That(Energy(c.Mu, got.r, got.v), Is.EqualTo(e0).Within(1e-8 * Math.Abs(e0)), $"{c}: energy at step {i}");
            var h = Vector3.Cross(got.r, got.v);
            Assert.That((h - h0).Length(), Is.LessThan(1e-7 * h0.Length()), $"{c}: angular momentum at step {i}");

            double rNow = got.r.Length();
            if (i > 0 && i != 20 && i != 21)
                Assert.That(rNow, Is.Not.EqualTo(lastR), $"{c}: the state moves at step {i}");
            lastR = rNow;
        }

        // Out the far side, and backwards past the epoch too.
        var exit = OrbitalMath.GetStateVectors3D(ke, Epoch + Ticks(2 * tSoi));
        Assert.That(exit.position.Length(), Is.EqualTo(c.Soi).Within(1e-5 * c.Soi), $"{c}: leaves at the sphere edge");
        var before = OrbitalMath.GetStateVectors3D(ke, Epoch - Ticks(0.5 * tSoi));
        var wantBefore = Integrate(c.Mu, inbound.r, inbound.v, -Ticks(0.5 * tSoi).TotalSeconds);
        AssertClose(c, "before the epoch", before, wantBefore);
    }

    [TestCaseSource(nameof(Cases))]
    public void TimeToPeriapsis_FromTheSphereEdge(Case c)
    {
        var (rp, vp) = Periapsis(c);
        double tSoi = SecondsToSphere(c);
        var inbound = Integrate(c.Mu, rp, vp, -tSoi);
        var ke = OrbitalMath.KeplerFromPositionAndVelocity(c.Mu, inbound.r, inbound.v, Epoch);

        // Mean anomaly / mean motion is the signed time from periapsis.
        double fromPeri = ke.MeanAnomalyAtEpoch / ke.MeanMotion;
        Assert.That(fromPeri, Is.EqualTo(-tSoi).Within(1e-7 * tSoi), $"{c}: M0 / n");

        double viaTrueAnomaly = OrbitalMath.TimeFromTrueAnomaly(ke, ke.TrueAnomalyAtEpoch);
        Assert.That(viaTrueAnomaly, Is.EqualTo(-tSoi).Within(1e-7 * tSoi), $"{c}: TimeFromTrueAnomaly");

        var atPeri = OrbitalMath.GetStateVectors3D(ke, Epoch + Ticks(tSoi));
        Assert.That(atPeri.position.Length(), Is.EqualTo(c.Rp).Within(1e-6 * c.Soi), $"{c}: periapsis radius at the periapsis time");

        // The legacy true anomaly helper agrees with the state's.
        double nu = OrbitalMath.TrueAnomalyFromTime(c.Mu, ke.SemiMajorAxis, ke.Eccentricity, ke.MeanAnomalyAtEpoch, tSoi);
        Assert.That(Math.Abs(Angle.NormaliseRadians(nu)) * c.Rp, Is.LessThan(1e-6 * c.Soi), $"{c}: true anomaly 0 at periapsis");
    }

    /// <summary>At e = 1e9 the path is a straight line to under a metre: r(t) ≈ r0 + v0 t.</summary>
    [Test]
    public void ExtremeEccentricity_IsTheStraightLine()
    {
        var c = Cases[6];
        var (rp, vp) = Periapsis(c);
        double tSoi = SecondsToSphere(c);
        var ke = OrbitalMath.KeplerFromPositionAndVelocity(c.Mu, rp, vp, Epoch);
        foreach (double f in new[] { -1, -0.5, 0.5, 1 })
        {
            var dt = Ticks(f * tSoi);
            var straight = rp + vp * dt.TotalSeconds;
            var got = OrbitalMath.GetStateVectors3D(ke, Epoch + dt).position;
            Assert.That((got - straight).Length(), Is.LessThan(1.0), $"t = {f}");
        }
    }

    /// <summary>The hyperbolic Kepler solve itself, for mean anomalies far beyond where sinh(M) overflows.</summary>
    [TestCase(1.0001, 1e-6)]
    [TestCase(1.0001, 50)]
    [TestCase(1.1, -3)]
    [TestCase(10, 1e4)]
    [TestCase(1e3, -1e6)]
    [TestCase(1e6, 1e9)]
    [TestCase(1e9, 9e10)]
    [TestCase(1e9, -9e10)]
    [TestCase(1e9, 1e-3)]
    [TestCase(2, 1e300)]
    public void HyperbolicAnomaly_SolvesKeplersEquation(double e, double m)
    {
        Assert.That(OrbitalMath.TryGetHyperbolicAnomaly(e, m, out double h), Is.True);
        Assert.That(double.IsFinite(h), Is.True);
        double back = OrbitalMath.GetHyperbolicMeanAnomaly(e, h);
        Assert.That(back, Is.EqualTo(m).Within(1e-12 * Math.Max(Math.Abs(m), 1)));
    }
}
