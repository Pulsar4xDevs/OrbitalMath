using System;
using NUnit.Framework;
using Pulsar4X.Orbital;

namespace Pulsar4X.Tests;

/// <summary>
/// Low-thrust spiral maths (LowThrustSpiral). Split from Pulsar4X.Tests/LowThrustSpiralTests.cs;
/// the sim, planner and save tests stay in the Pulsar4X repository.
/// </summary>
[TestFixture]
public class LowThrustSpiralTests
{
    const double EarthMu = 3.986004418e14;
    const double Ve = 40_000;

    [Test]
    public void Advance_FullSpiral_IsEdelbaumDeltaVAndRocketEquationTime()
    {
        double r0 = 7_000e3, r1 = 42_164e3, m0 = 100_000, thrust = 50, flow = thrust / Ve;
        var step = LowThrustSpiral.Advance(EarthMu, new LowThrustSpiral.State(r0, 0, m0), r1, thrust, flow, 1e9);
        double dv = Edelbaum.DeltaV(EarthMu, r0, r1);
        double t = Edelbaum.TransferSeconds(dv, m0, thrust, Ve, flow);
        Assert.That(step.Reached, Is.True);
        Assert.That(step.DeltaV, Is.EqualTo(dv).Within(1e-6));
        Assert.That(step.Seconds, Is.EqualTo(t).Within(1e-3));
        Assert.That(step.State.Radius, Is.EqualTo(r1));
        Assert.That(step.PropellantKg, Is.EqualTo(m0 * (1 - Math.Exp(-dv / Ve))).Within(1e-6), "rocket equation");
    }


    [Test]
    public void Advance_InHourlyChunks_MatchesOneStep()
    {
        double r0 = 7_000e3, r1 = 20_000e3, m0 = 50_000, thrust = 20, flow = thrust / Ve;
        var whole = LowThrustSpiral.Advance(EarthMu, new LowThrustSpiral.State(r0, 0.3, m0), r1, thrust, flow, 1e9);
        var s = new LowThrustSpiral.State(r0, 0.3, m0);
        double seconds = 0, dv = 0, sweepWhole = 0;
        bool reached = false;
        for (int i = 0; i < 100_000 && !reached; i++)
        {
            var step = LowThrustSpiral.Advance(EarthMu, s, r1, thrust, flow, 3600);
            s = step.State;
            seconds += step.Seconds;
            dv += step.DeltaV;
            reached = step.Reached;
        }
        Assert.That(reached, Is.True);
        Assert.That(seconds, Is.EqualTo(whole.Seconds).Within(1e-3));
        Assert.That(dv, Is.EqualTo(whole.DeltaV).Within(1e-6));
        Assert.That(LowThrustSpiral.WrapPi(s.Angle - whole.State.Angle), Is.EqualTo(0).Within(1e-6), "angle swept agrees");
        Assert.That(s.MassKg, Is.EqualTo(whole.State.MassKg).Within(1e-6));
    }


    [Test]
    public void Advance_Inward_GainsSpeed_AndZeroThrustCoasts()
    {
        var down = LowThrustSpiral.Advance(EarthMu, new LowThrustSpiral.State(20_000e3, 0, 1000), 7_000e3, 1, 1 / Ve, 86400);
        Assert.That(down.Reached, Is.False);
        Assert.That(down.State.Radius, Is.LessThan(20_000e3));
        Assert.That(LowThrustSpiral.CircularSpeed(EarthMu, down.State.Radius) - LowThrustSpiral.CircularSpeed(EarthMu, 20_000e3),
            Is.EqualTo(down.DeltaV).Within(1e-6), "speed gained is the Δv spent");

        var coast = LowThrustSpiral.Advance(EarthMu, new LowThrustSpiral.State(10_000e3, 0, 1000), 20_000e3, 0, 0, 1000);
        double omega = Math.Sqrt(EarthMu / Math.Pow(10_000e3, 3));
        Assert.That(coast.State.Radius, Is.EqualTo(10_000e3));
        Assert.That(coast.State.Angle, Is.EqualTo(omega * 1000).Within(1e-9));
        Assert.That(coast.DeltaV, Is.EqualTo(0));
    }


    [Test]
    public void TrySolveWait_ArrivesAtTheTargetsAngle()
    {
        double rShip = 8_000e3, rTarget = 30_000e3, m0 = 20_000, thrust = 40, flow = thrust / Ve;
        double wShip = Math.Sqrt(EarthMu / Math.Pow(rShip, 3));
        double wTarget = Math.Sqrt(EarthMu / Math.Pow(rTarget, 3));
        (double, double) Ship(double t) => (rShip, 1.0 + wShip * t);
        (double, double) Target(double t) => (rTarget, 0.2 + wTarget * t);
        double offset = -0.01;
        Assert.That(LowThrustSpiral.TrySolveWait(EarthMu, 1, m0, thrust, flow, Ship, Target, offset, 1e6,
            out double wait, out double seconds, out double arriveR), Is.True);
        Assert.That(wait, Is.GreaterThanOrEqualTo(0));
        Assert.That(arriveR, Is.EqualTo(rTarget));
        var step = LowThrustSpiral.Advance(EarthMu, new LowThrustSpiral.State(rShip, Ship(wait).Item2, m0), rTarget, thrust, flow, 1e12);
        Assert.That(step.Seconds, Is.EqualTo(seconds).Within(1e-3));
        double targetAngle = Target(wait + seconds).Item2;
        Assert.That(LowThrustSpiral.WrapPi(step.State.Angle - (targetAngle + offset)), Is.EqualTo(0).Within(1e-6));
    }

}
