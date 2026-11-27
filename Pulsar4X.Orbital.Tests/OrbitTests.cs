using System;
using System.Diagnostics;
using NUnit.Framework;
using Pulsar4X.Orbital;

namespace Pulsar4X.Tests
{
    /// <summary>
    /// Pure orbit maths tests. Split from Pulsar4X.Tests/OrbitTests.cs when OrbitalMath moved to its
    /// own repository; the tests that need entities and datablobs (OrbitDB, intercepts, Newton
    /// trajectories) stay in the Pulsar4X repository.
    /// </summary>
    [TestFixture, Description("Tests kepler form velocity")]
    public class OrbitTests
    {
        [Test]
        public void TestOrbitalMath()
        {
            var epsilon = 1.0e-15;

            var parentMass = 1.989e30;
            var objMass = 2.2e+15;
            var position = new Vector3() { X = Distance.AuToMt(0.57) }; //Halley's Comet at periapse aprox
            var velocity = new Vector3() { Y = Distance.KmToM(54) };
            var sgp = GeneralMath.StandardGravitationalParameter(parentMass + objMass);


            Vector3 eccentVector = OrbitalMath.EccentricityVector(sgp, position, velocity);
            double e = eccentVector.Length();
            double energy = OrbitalMath.GetSpecificOrbitalEnergy(sgp, position, velocity);
            double a = -sgp / (2 * energy);



            var trueAnomaly = OrbitalMath.TrueAnomaly(sgp, position, velocity);
            var pos = EllipseMath.PositionFromTrueAnomaly(a, e, trueAnomaly);


            Assert.AreEqual(pos.X, position.X, epsilon);
            Assert.AreEqual(pos.Y, position.Y, epsilon);
        }

        [Test]
        public void TestHyperbolicFunctions()
        {
            var a = -1267000000;

            double e = 1.07;
            double p = EllipseMath.SemiLatusRectum(a, e);
            double sgp = 1.26686534E17;
            //Assert.AreEqual(1.8359E5, p, 1.0e-1);
            KeplerElements ke = new KeplerElements()
            {
                StandardGravParameter = sgp,
                Eccentricity = e,
                SemiMajorAxis = a,
                Periapsis = EllipseMath.Periapsis(e, a),
                Epoch = new DateTime(2023, 1, 1, 0, 0, 0)
            };

            //var linierEccent = e * a;
            //var peri = linierEccent - a;
            var h0 = OrbitalMath.GetHyperbolicAnomalyFromTrueAnomaly(e, 0);
            var h1 = OrbitalMath.GetHyperbolicAnomalyFromTrueAnomaly(e, Math.PI / 4);
            var h2 = OrbitalMath.GetHyperbolicAnomalyFromTrueAnomaly(e, Math.PI / 2);
            var h3 = OrbitalMath.GetHyperbolicAnomalyFromTrueAnomaly(e, -Math.PI / 2);
            var h4 = OrbitalMath.GetHyperbolicAnomalyFromTrueAnomaly(e, -Math.PI / 4);
            //var h0 = OrbitalMath.GetHyperbolicAnomalyFromTrueAnomaly(e, );

            var ta1 = EllipseMath.TrueAnomalyAtRadus(100000000, p, e);
            var ta1Deg = Angle.ToDegrees(ta1);
            var ha1 = OrbitalMath.GetHyperbolicAnomalyFromTrueAnomaly(e, ta1);
            var hma1 = OrbitalMath.GetHyperbolicMeanAnomaly(e, ha1);
            var time = TimeSpan.FromSeconds(OrbitalMath.TimeFromHyperbolicMeanAnomaly(ke, hma1));
            var timex2 = time * 2;
            //Assert.AreEqual(timex2.TotalMinutes, 79, 0.1); I think this is incorrect.

            var ta2 = EllipseMath.AngleAtRadus2(100000000, p, e);
            var ta2Deg = Angle.ToDegrees(ta2);
            var ha2 = OrbitalMath.GetHyperbolicAnomalyFromTrueAnomaly(e, ta2);
            var hma2 = OrbitalMath.GetHyperbolicMeanAnomaly(e, ha2);
            var time2 = TimeSpan.FromSeconds(OrbitalMath.TimeFromHyperbolicMeanAnomaly(ke, hma2));
            var time2x2 = time2 * 2;



            var taAtP = EllipseMath.TrueAnomalyAtRadus(p, p, e);
            var tadeg = Angle.ToDegrees(taAtP);
            Assert.AreEqual(taAtP, Math.PI / 2);
            var sec = OrbitalMath.TimeHyperbolicToTrueAnomalyFromPeriaps(ke, taAtP);
            var timespan = TimeSpan.FromSeconds(sec);



        }

        [Test]
        public void TestOrbitalSpeed()
        {
            // https://en.wikipedia.org/wiki/Earth
            var earthMass = 5.972168E24; //kg

            // https://en.wikipedia.org/wiki/Moon
            var moonMass = 7.346E22; //kg

            // https://en.wikipedia.org/wiki/Orbit_of_the_Moon
            var moonSemiMajorAxis = 384748E3; //m
            var moonDistance = 385000E3; //m
            var moonSpeedWikipedia = 1.022E3; //m/s

            var sgp = GeneralMath.StandardGravitationalParameter(earthMass + moonMass);
            var speed = OrbitalMath.InstantaneousOrbitalSpeed(sgp, moonDistance, moonSemiMajorAxis);

            Assert.AreEqual(moonSpeedWikipedia, speed, 3); //3 m/s error
        }

        [Test]
        public void TestAngles()
        {
            var e = 0.5;
            var a = 100;
            var p = EllipseMath.SemiLatusRectum(a, e);
            double angleDelta = 0.00001;
            var i = 0;
            for (double angle = 0; angle < Math.PI; angle += 0.0174533)
            {
                var r = EllipseMath.RadiusAtTrueAnomaly(angle, p, e);
                var r2 = EllipseMath.RadiusAtTrueAnomaly(a, e, 0, angle);
                var theta = EllipseMath.TrueAnomalyAtRadus(r, p, e);
                var theta2 = EllipseMath.AngleAtRadus2(r, p, e);
                var theta3 = EllipseMath.AngleAtRadus3(r, p, e);

                Assert.AreEqual(r, r2, angleDelta, "two simular functions shouldbe the same");

                Assert.AreEqual(angle, theta, angleDelta,  "inc: " + i + " r: " + r);
                if (angle != theta3)
                {
                    var foo = Angle.DifferenceBetweenRadians(angle, theta3);
                    var foodeg = Angle.ToDegrees(foo);
                }
                //Assert.AreEqual(angle, theta3, angleDelta);
                i++;
            }
        }

        [Test]
        public void TestKeplerElementsFromVectors()
        {
            Vector3 position = new Vector3() { X = Distance.KmToAU(405400) }; //moon at apoapsis
            Vector3 velocity = new Vector3() { Y = Distance.KmToAU(0.97) }; //approx velocity of moon at apoapsis
            double parentMass = 5.97237e24;
            double objMass = 7.342e22;
            // There's definitely a unit mistake below...
            double sgp = GeneralMath.StandardGravitationalParameter(parentMass + objMass) / Math.Pow(UniversalConstants.Units.KmPerAu, 3);
            KeplerElements elements = OrbitalMath.KeplerFromPositionAndVelocity(sgp, position, velocity, new DateTime());

            Vector3 postionKm = new Vector3() { X = 405400 };
            Vector3 velocityKm = new Vector3() { Y = 0.97 };
            double sgpKm = GeneralMath.StandardGravitationalParameter(parentMass + objMass);

            KeplerElements elementsKm = OrbitalMath.KeplerFromPositionAndVelocity(sgpKm, postionKm, velocityKm, new DateTime());

            //check that the function is unit agnostic.
            Assert.AreEqual(Distance.AuToKm(elements.SemiMajorAxis), elementsKm.SemiMajorAxis, 0.001);
            Assert.AreEqual(elements.Eccentricity, elementsKm.Eccentricity, 1.0e-9); //this is where inacuarcy from units stars creaping in, not much can do about that.
            Assert.AreEqual(Distance.AuToKm(elements.Apoapsis), elementsKm.Apoapsis, 0.001);
            Assert.AreEqual(Distance.AuToKm(elements.Periapsis), elementsKm.Periapsis, 0.001);

            //var ta = OrbitalMath.TrueAnomalyFromEccentricAnomaly(elements.Eccentricity, elements.)
            var speedAU = OrbitalMath.InstantaneousOrbitalSpeed(sgp, position.Length(), elements.SemiMajorAxis);
            //var speedVectorAU = OrbitalMath.PreciseOrbitalVelocityVector(sgp, position, elements.SemiMajorAxis, elements.Eccentricity, elements.LoAN + elements.AoP);
            //Assert.AreEqual(speedAU, speedVectorAU.Length());

            Assert.AreEqual(elementsKm.Apoapsis + elementsKm.Periapsis, elementsKm.SemiMajorAxis * 2, 0.001);


            var speedKm = velocityKm.Length();
            var speedKm2 = OrbitalMath.InstantaneousOrbitalSpeed(sgpKm, postionKm.Length(), elementsKm.SemiMajorAxis);
            Assert.AreEqual(speedKm, speedKm2, 0.001);


            Assert.GreaterOrEqual(elements.Apoapsis, elements.Periapsis);
            Assert.GreaterOrEqual(elementsKm.Apoapsis, elementsKm.Periapsis);

            //below was some experimentation with different ways of calculating things, and an attempt to use decimal for Eccentricity.
            //not sure it's worth the minor slowdown or complication, didn't seem to fix the problem I was seeing in anycase.
            #region experimentation

            var H = Vector3.Cross(postionKm, velocityKm).Length();
            var p = H * H / sgpKm;
            var sma = 1 / (2 / postionKm.Length() - velocityKm.Length() * velocityKm.Length() / sgpKm); //  semi-major axis


            decimal E;
            double Periapsis;
            double Apoapsis;

            if (sma < (double)decimal.MaxValue)
            {
                decimal smad = (decimal)sma;
                E = GeneralMath.Sqrt(1 - (decimal)p / smad);

                decimal PlusMinus = smad * E;
                Periapsis = (double)(smad - PlusMinus);
                Apoapsis = (double)(smad + PlusMinus);
            }
            else
            {
                E = (decimal)Math.Sqrt(1 - p / sma);  // eccentricity

                double PlusMinus = sma * (double)E;
                Periapsis = sma - PlusMinus;
                Apoapsis = sma + PlusMinus;

            }
            Assert.AreEqual(Periapsis + Apoapsis, sma * 2, 0.0001);
            var peStr = Periapsis.ToString("R");
            var apStr = Apoapsis.ToString("R");
            //Assert.AreEqual(elementsKm.SemiMajorAxis, sma);
            var difference1 = (Periapsis + Apoapsis) - sma * 2;
            var difference2 = (elementsKm.Apoapsis + elementsKm.Periapsis) - elementsKm.SemiMajorAxis * 2;

            #endregion

            if (velocity.Z == 0)
                Assert.IsTrue(elements.Inclination == 0);


        }

        [Test]
        public void Distance_AuToMt_When_Given1_Should_Give149597870700()
        {
            Assert.AreEqual(149597870700d, Distance.AuToMt(1.0d));
        }

        [Test]
        public void OrbitMath_CalculateAngularMomentum_When_ZeroXPositiveYVelocity_Should_GiveCorrectResults()
        {
            // To determine what the Kepler Elements should be, use : http://orbitsimulator.com/formulas/OrbitalElements.html
            Vector3 position = new Vector3() { X = Distance.AuToMt(0.25), Y = Distance.AuToMt(0.25) };
            Vector3 velocity = new Vector3() { X = 0, Y = Distance.KmToM(2) };
            var expectedResult = new Vector3(
                0,
                0,
                74798935350000.0
            );
            var calculatedResult = OrbitalMath.AngularMomentum(position, velocity);
            Assert.IsTrue(TestVectorsAreEqual(expectedResult, calculatedResult, 1.0d));
        }

        [Test]
        public void OrbitMath_CalculateAngularMomentum_When_ZeroXNegativeYVelocity_Should_GiveCorrectResults()
        {
            // To determine what the Kepler Elements should be, use : http://orbitsimulator.com/formulas/OrbitalElements.html
            Vector3 position = new Vector3() { X = Distance.AuToMt(0.25), Y = Distance.AuToMt(0.25) };
            Vector3 velocity = new Vector3() { X = 0, Y = Distance.KmToM(-1) };
            var expectedResult = new Vector3(
                0,
                0,
                -37399467675000.0d
            );
            var calculatedResult = OrbitalMath.AngularMomentum(position, velocity);
            Assert.IsTrue(TestVectorsAreEqual(expectedResult, calculatedResult, 1.0d));
        }

        [Test]
        public void OrbitMath_LongitudeOfAscendingNode()
        {
            var n1 = new Vector3(0, 0, 0);
            var l1 = OrbitalMath.LongitudeOfAscendingNode(n1);
            Assert.AreEqual(0, l1); // possibly change this to NaN?

            var n2 = new Vector3(1, 0, 0);
            var l2 = OrbitalMath.LongitudeOfAscendingNode(n2);
            Assert.AreEqual(0, l2);

            var n3 = new Vector3(-1, 0, 0);
            var l3 = OrbitalMath.LongitudeOfAscendingNode(n3);
            Assert.AreEqual(Math.PI, l3);

            var n4 = new Vector3(0, 1, 0);
            var l4 = OrbitalMath.LongitudeOfAscendingNode(n4);
            Assert.AreEqual(Math.PI / 2, l4);

            var n5 = new Vector3(0, -1, 0);
            var l5 = OrbitalMath.LongitudeOfAscendingNode(n5);
            Assert.AreEqual(2 * Math.PI - (Math.PI / 2), l5);
        }

        [Test]
        public void OrbitMath_KeplerFromPositionAndVelocity_When_ZeroXPositiveYVelocity_Should_GiveCorrectResults()
        {
            // double parentMass = 1.989e30;
            // double objMass = 10000;
        }

        [Test]
        public void EccentricityVectorTimeStudy()
        {
            Stopwatch sw1 = new Stopwatch();
            Stopwatch sw2 = new Stopwatch();

            for (int i = 0; i < 1e6; i++)
            {
                Random r = new Random();

                double sgp = r.NextDouble();
                Vector3 position = Vector3.Random(r);
                Vector3 velocity = Vector3.Random(r);

                sw1.Start();
                OrbitalMath.EccentricityVector(sgp, position, velocity);
                sw1.Stop();

				sw2.Start();
				OrbitalMath.EccentricityVector2(sgp, position, velocity);
				sw2.Stop();
			}

            Console.WriteLine("EccentricityVector:\t\t" + sw1.Elapsed.ToString());
            Console.WriteLine("EccentricityVector2:\t" + sw2.Elapsed.ToString());
        }

        [Test]
        public void HyperbolaForPeriapsis_RoundTripsThroughKepler()
        {
            const double mu = 4.905e12;
            const double vInf = 825.6;
            const double rp = 1.1 * 1_737_000;
            var (e, a, b, turn) = OrbitalMath.HyperbolaForPeriapsis(mu, vInf, rp);

            Assert.That(e, Is.GreaterThan(1));
            Assert.That(a, Is.LessThan(0));
            Assert.That(b, Is.GreaterThan(0));
            Assert.That(turn, Is.GreaterThan(0).And.LessThan(Math.PI));

            double vPeri = Math.Sqrt(vInf * vInf + 2.0 * mu / rp);
            var ke = OrbitalMath.KeplerFromPositionAndVelocity(
                mu, new Vector3(rp, 0, 0), new Vector3(0, vPeri, 0), DateTime.UnixEpoch);

            Assert.That(ke.Eccentricity, Is.EqualTo(e).Within(1e-9));
            Assert.That(ke.SemiMajorAxis, Is.EqualTo(a).Within(Math.Abs(a) * 1e-9));
            Assert.That(ke.Periapsis, Is.EqualTo(rp).Within(rp * 1e-9));
            Assert.That(Math.Abs(a) * Math.Sqrt(e * e - 1.0), Is.EqualTo(b).Within(b * 1e-9));
        }

        [Test]
        public void EarthToLuna_CaptureAndEscape_MatchTheHandNumbers()
        {
            const double muEarth = 3.986e14;
            const double muLuna = 4.905e12;
            const double rPark = 1.1 * 6_371_000;
            const double rMoon = 384_400_000;
            const double rpLuna = 1.1 * 1_737_000;

            double aTransfer = (rPark + rMoon) / 2.0;
            double speedAtApoapsis = Math.Sqrt(muEarth * (2.0 / rMoon - 1.0 / aTransfer));
            double moonSpeed = Math.Sqrt(muEarth / rMoon);
            double vInf = Math.Abs(moonSpeed - speedAtApoapsis);

            // Hand figures were 0.83 km/s and 0.8 km/s. These are the values the formula returns.
            Assert.That(vInf, Is.EqualTo(825.6).Within(0.1));
            double capture = OrbitalMath.CaptureBurn(muLuna, vInf, rpLuna);
            Assert.That(capture, Is.EqualTo(809.4).Within(0.1));

            double escape = OrbitalMath.EscapeBurn(muEarth, rPark, vInf);
            Assert.That(escape, Is.EqualTo(3155.8).Within(0.1));

            // An ellipse that reaches the sphere and stops is a smaller burn than this hyperbola.
            double earthSma = 149_597_870_700;
            double earthSoi = OrbitalMath.GetSOI(earthSma, 5.972e24, 1.9885e30);
            double vCirc = Math.Sqrt(muEarth / rPark);
            double ellipticalToSphere = vCirc * (Math.Sqrt(2.0 * earthSoi / (rPark + earthSoi)) - 1.0);
            Assert.That(escape, Is.GreaterThan(ellipticalToSphere));
        }

        public bool TestVectorsAreEqual(Vector3 expected, Vector3 actual, double requiredAccuracy = 0.01)
        {
            Assert.AreEqual(expected.X, actual.X, requiredAccuracy);
            Assert.AreEqual(expected.Y, actual.Y, requiredAccuracy);
            Assert.AreEqual(expected.Z, actual.Z, requiredAccuracy);

            return true;
        }
    }
}
