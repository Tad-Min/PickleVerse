using NUnit.Framework;
using UnityEngine;
using PickleVerse.LocalMatch;
using PickleVerse.Rules;
using PickleVerse.Settings;

namespace PickleVerse.Tests
{
    /// <summary>Mouse controls: press/hold/release, reticle, shot classification, flight solver, planner, settings and drills.</summary>
    public sealed class MouseAimTests
    {
        // ---- Press, hold and release ----

        /// <summary>Verify that a tap releases a zero-charge hard shot.</summary>
        [Test] public void TapReleasesAZeroChargeHardShot()
        {
            var input = new MouseShotInput();
            Assert.IsFalse(input.Tick(true, false, false, 10, out _));
            Assert.IsTrue(input.Tick(false, false, false, 10.05, out var release));
            Assert.AreEqual(ShotFamily.Hard, release.family);
            Assert.AreEqual(0f, release.charge, 1e-5f);
            Assert.IsFalse(input.Tick(false, false, false, 10.1, out _));
        }
        /// <summary>Verify that holding the right button charges a soft shot to full.</summary>
        [Test] public void HoldingTheRightButtonChargesASoftShot()
        {
            var input = new MouseShotInput();
            input.Tick(false, true, false, 0, out _);
            Assert.AreEqual(.5f, input.Charge(.34), 1e-3f);
            input.Tick(false, true, false, .7, out _);
            Assert.IsTrue(input.Tick(false, false, false, .7, out var release));
            Assert.AreEqual(ShotFamily.Soft, release.family);
            Assert.AreEqual(1f, release.charge, 1e-5f);
            Assert.AreEqual(0f, release.overhold, 1e-5f);
        }
        /// <summary>Verify that holding past full charge adds an accuracy penalty after the grace period.</summary>
        [Test] public void HoldingPastFullChargeAddsOverhold()
        {
            Assert.AreEqual(0f, MouseShotInput.OverholdFor(.9f), 1e-5f);
            Assert.AreEqual(.5f, MouseShotInput.OverholdFor(1.4f), 1e-5f);
            Assert.AreEqual(1f, MouseShotInput.OverholdFor(5f), 1e-5f);
        }
        /// <summary>Verify that pressing the other button cancels and nothing fires until both are released.</summary>
        [Test] public void OtherButtonCancelsUntilBothAreReleased()
        {
            var input = new MouseShotInput();
            input.Tick(true, false, false, 0, out _);
            Assert.IsFalse(input.Tick(true, true, false, .2, out _));
            Assert.AreEqual(ShotFamily.None, input.Charging);
            Assert.IsFalse(input.Tick(false, true, false, .3, out _));
            Assert.IsFalse(input.Tick(false, false, false, .4, out _));
            input.Tick(true, false, false, .5, out _);
            Assert.IsTrue(input.Tick(false, false, false, .6, out var release));
            Assert.AreEqual(ShotFamily.Hard, release.family);
        }
        /// <summary>Verify that the cancel key or a blocked state never fires on release.</summary>
        [Test] public void CancelKeyOrBlockNeverFiresOnRelease()
        {
            var input = new MouseShotInput();
            input.Tick(true, false, false, 0, out _);
            input.Tick(true, false, true, .1, out _);
            Assert.IsFalse(input.Tick(false, false, false, .2, out _));
            input.Tick(false, true, false, .3, out _);
            input.Tick(false, true, false, .4, out _, blocked: true);
            Assert.IsFalse(input.Tick(false, false, false, .5, out _));
        }
        /// <summary>Verify that a press already held when input is cancelled stays ignored.</summary>
        [Test] public void PressHeldThroughACancelIsIgnored()
        {
            var input = new MouseShotInput();
            input.Tick(true, false, false, 0, out _);
            input.Cancel();
            Assert.IsFalse(input.Tick(true, false, false, .2, out _));
            Assert.AreEqual(ShotFamily.None, input.Charging);
            Assert.IsFalse(input.Tick(false, false, false, .3, out _));
        }
        /// <summary>Verify that both buttons pressed together do not start a shot.</summary>
        [Test] public void BothButtonsTogetherDoNotStartAShot()
        {
            var input = new MouseShotInput();
            Assert.IsFalse(input.Tick(true, true, false, 0, out _));
            Assert.AreEqual(ShotFamily.None, input.Charging);
            Assert.IsFalse(input.Tick(false, false, false, .3, out _));
        }

        // ---- Reticle ----

        /// <summary>Verify that the reticle follows the screen for either court end.</summary>
        [Test] public void ReticleFollowsTheScreenForEitherEnd()
        {
            var reticle = new AimReticle();
            reticle.Reset(false, 1);
            reticle.Move(new Vector2(100, 100), -1, false, 1);
            Assert.AreEqual(100 * reticle.sensitivityX, reticle.X, 1e-4f);
            Assert.AreEqual(AimReticle.DefaultDepth + 100 * reticle.sensitivityDepth, reticle.Depth, 1e-4f);
            Assert.Greater(reticle.World(-1).z, 0);
            reticle.Reset(false, 1);
            reticle.Move(new Vector2(100, 0), 1, false, 1);
            Assert.Less(reticle.X, 0);
            Assert.Less(reticle.World(1).z, 0);
        }
        /// <summary>Verify that the rally reticle stays in the far half plus its margin.</summary>
        [Test] public void ReticleStaysInTheFarHalfWithAMargin()
        {
            var reticle = new AimReticle();
            reticle.Move(new Vector2(1e6f, 1e6f), -1, false, 1);
            Assert.AreEqual(Court.HalfWidth + AimReticle.Margin, reticle.X, 1e-4f);
            Assert.AreEqual(Court.HalfLength + AimReticle.Margin, reticle.Depth, 1e-4f);
            reticle.Move(new Vector2(-1e7f, -1e7f), -1, false, 1);
            Assert.AreEqual(-(Court.HalfWidth + AimReticle.Margin), reticle.X, 1e-4f);
            Assert.AreEqual(AimReticle.MinDepth, reticle.Depth, 1e-4f);
        }
        /// <summary>Verify that the serve reticle stays in the diagonal service court.</summary>
        [TestCase(1f)][TestCase(-1f)]
        public void ServeReticleStaysInTheDiagonalCourt(float serverLane)
        {
            var reticle = new AimReticle();
            reticle.Reset(true, serverLane);
            float side = -Mathf.Sign(serverLane);
            Assert.AreEqual(side, Mathf.Sign(reticle.X));
            reticle.Move(new Vector2(serverLane * 1e6f, -1e6f), -1, true, serverLane);
            Assert.AreEqual(-AimReticle.ServeSlack, reticle.X * side, 1e-4f);
            Assert.AreEqual(Court.Kitchen - AimReticle.ServeSlack, reticle.Depth, 1e-4f);
        }

        // ---- Classification ----

        /// <summary>Verify that the classifier maps family, contact and zones to a shot kind.</summary>
        [TestCase(ShotFamily.Hard, false, .9f, 6f, 5f, ShotKind.Drive)]
        [TestCase(ShotFamily.Hard, true, 1f, 2.5f, 5f, ShotKind.Volley)]
        [TestCase(ShotFamily.Hard, true, 1.9f, 2.5f, 5f, ShotKind.Smash)]
        [TestCase(ShotFamily.Hard, false, 1.8f, 6f, 5f, ShotKind.Smash)]
        [TestCase(ShotFamily.Soft, false, .6f, 2.4f, 1.5f, ShotKind.Dink)]
        [TestCase(ShotFamily.Soft, false, .7f, 6.5f, 1.5f, ShotKind.Drop)]
        [TestCase(ShotFamily.Soft, false, .7f, 4f, 3.5f, ShotKind.Drop)]
        [TestCase(ShotFamily.Soft, false, .8f, 6.5f, 6f, ShotKind.Lob)]
        [TestCase(ShotFamily.Soft, true, 1f, 4f, 1.5f, ShotKind.Reset)]
        [TestCase(ShotFamily.Soft, true, 1.9f, 2.5f, 6f, ShotKind.Reset)]
        public void ClassifierMapsContextToKind(ShotFamily family, bool volley, float height, float playerDepth, float targetDepth, ShotKind expected)
        {
            var context = new ShotContext { family = family, charge = .4f, volley = volley, contactHeight = height, playerDepth = playerDepth, targetDepth = targetDepth };
            Assert.AreEqual(expected, ShotClassifier.Kind(context));
        }
        /// <summary>Verify that either button serves while serving.</summary>
        [TestCase(ShotFamily.Hard)][TestCase(ShotFamily.Soft)]
        public void EitherButtonServes(ShotFamily family)
        {
            Assert.AreEqual(ShotKind.Serve, ShotClassifier.Kind(new ShotContext { family = family, serving = true, targetDepth = 5 }));
        }
        /// <summary>Verify that an aimed intent carries the target, charge, family and power flag.</summary>
        [Test] public void AimedIntentCarriesTargetChargeAndPower()
        {
            var target = new Vector3(1, Court.BallRadius, 5);
            var hard = ShotClassifier.Intent(new ShotContext { family = ShotFamily.Hard, charge = .8f, playerDepth = 6, targetDepth = 5 }, target, .25f);
            Assert.IsTrue(hard.aimed);
            Assert.AreEqual(target, hard.target);
            Assert.AreEqual(.8f, hard.charge, 1e-5f);
            Assert.AreEqual(.25f, hard.overhold, 1e-5f);
            Assert.IsTrue(hard.power);
            Assert.AreEqual(ShotKind.Drive, hard.kind);
            var soft = ShotClassifier.Intent(new ShotContext { family = ShotFamily.Soft, charge = 1f, playerDepth = 2.4f, targetDepth = 1 }, target, 0);
            Assert.IsFalse(soft.power);
            Assert.AreEqual(ShotKind.Dink, soft.kind);
            Assert.IsTrue(new ShotIntent(ShotKind.Lob).AfterBounce);
            Assert.AreEqual("Lốp bóng", ShotIntent.Name(ShotKind.Lob));
        }

        // ---- Flight solver and landing error ----

        /// <summary>Return the shot.</summary>
        static ShotIntent Aimed(ShotKind kind, ShotFamily family, float charge, Vector3 target) =>
            new ShotIntent(kind) { aimed = true, family = family, charge = charge, target = target };
        /// <summary>Return the analytic landing point of a launched ball (BallFlight integrates the exact parabola).</summary>
        static Vector3 Landing(Vector3 ball, Vector3 velocity)
        {
            float g = BallFlight.Gravity, time = (velocity.y + Mathf.Sqrt(velocity.y * velocity.y + 2 * g * (ball.y - Court.BallRadius))) / g;
            return new Vector3(ball.x + velocity.x * time, Court.BallRadius, ball.z + velocity.z * time);
        }
        /// <summary>Return the apex of a launched ball.</summary>
        static float Apex(Vector3 ball, Vector3 velocity) => velocity.y > 0 ? ball.y + velocity.y * velocity.y / (2 * BallFlight.Gravity) : ball.y;

        /// <summary>Verify that solved shots land on the target, clear the net and respect the apex cap.</summary>
        [Test] public void SolvedShotsLandOnTheTargetClearTheNetAndRespectTheApexCap(
            [Values(ShotFamily.Hard, ShotFamily.Soft)] ShotFamily family,
            [Values(0f, .5f, 1f)] float charge,
            [Values(1.2f, 3.5f, 6.2f)] float depth,
            [Values(-2.6f, 0f, 2.6f)] float x)
        {
            var ball = new Vector3(.4f, .85f, -6.4f);
            var target = new Vector3(x, Court.BallRadius, depth);
            var shot = Aimed(family == ShotFamily.Hard ? ShotKind.Drive : depth < 2.2f ? ShotKind.Drop : ShotKind.Lob, family, charge, target);
            var velocity = ShotTrajectory.Solve(shot, ball, target, ShotTrajectory.NetMargin(shot, HitGrade.Perfect), out _);
            var landing = Landing(ball, velocity);
            Assert.AreEqual(target.x, landing.x, .01f);
            Assert.AreEqual(target.z, landing.z, .01f);
            Assert.IsTrue(ShotTrajectory.ClearsNet(ball, velocity, 0));
            Assert.LessOrEqual(Apex(ball, velocity), ShotTrajectory.MaxApex + .01f);
        }
        /// <summary>Verify that a tapped dink stays low and a tapped soft shot to the baseline becomes a lob.</summary>
        [Test] public void TappedDinkStaysLowAndSoftDeepShotLobs()
        {
            var dinkBall = new Vector3(.3f, .6f, -2.4f);
            var dinkTarget = new Vector3(-.5f, Court.BallRadius, 1.2f);
            var dink = ShotTrajectory.Solve(Aimed(ShotKind.Dink, ShotFamily.Soft, 0, dinkTarget), dinkBall, dinkTarget, .10f, out _);
            Assert.Less(Apex(dinkBall, dink), 1.9f);
            var lobBall = new Vector3(0, .9f, -6f);
            var lobTarget = new Vector3(1, Court.BallRadius, 6f);
            var lob = ShotTrajectory.Solve(Aimed(ShotKind.Lob, ShotFamily.Soft, 0, lobTarget), lobBall, lobTarget, .10f, out bool capped);
            Assert.Greater(Apex(lobBall, lob), 3.5f);
            Assert.IsTrue(capped);
        }
        /// <summary>Verify that full charge is faster than a tap and a hard shot is faster than a soft one.</summary>
        [Test] public void ChargeAndFamilySetThePace()
        {
            var ball = new Vector3(0, .9f, -6.5f);
            var target = new Vector3(0, Court.BallRadius, 5.5f);
            float Speed(ShotFamily family, float charge)
            {
                var shot = Aimed(family == ShotFamily.Hard ? ShotKind.Drive : ShotKind.Lob, family, charge, target);
                var v = ShotTrajectory.Solve(shot, ball, target, ShotTrajectory.NetMargin(shot, HitGrade.Perfect), out _);
                return new Vector2(v.x, v.z).magnitude;
            }
            Assert.Greater(Speed(ShotFamily.Hard, 1), Speed(ShotFamily.Hard, 0));
            Assert.Greater(Speed(ShotFamily.Soft, 1), Speed(ShotFamily.Soft, 0));
            Assert.Greater(Speed(ShotFamily.Hard, 0), Speed(ShotFamily.Soft, 0));
            Assert.Greater(Speed(ShotFamily.Hard, 1), 15f);
        }
        /// <summary>Verify that a hard shot from a low ball is slowed until it clears the net.</summary>
        [Test] public void HardShotFromALowBallIsLimitedButClearsTheNet()
        {
            var ball = new Vector3(0, .5f, -2.2f);
            var target = new Vector3(0, Court.BallRadius, 5.8f);
            var shot = Aimed(ShotKind.Drive, ShotFamily.Hard, 1, target);
            var velocity = ShotTrajectory.Solve(shot, ball, target, ShotTrajectory.NetMargin(shot, HitGrade.Perfect), out bool limited);
            Assert.IsTrue(limited);
            Assert.IsTrue(ShotTrajectory.ClearsNet(ball, velocity, 0));
            Assert.Less(new Vector2(velocity.x, velocity.z).magnitude, ShotTrajectory.Pace(shot));
        }
        /// <summary>Verify that the landing error is deterministic and inside its radius.</summary>
        [Test] public void ScatterIsDeterministicAndInsideTheRadius()
        {
            var target = new Vector3(1, Court.BallRadius, 4);
            for (int seed = 0; seed < 200; seed++)
            {
                var landing = ShotTrajectory.Scatter(target, .5f, seed);
                Assert.AreEqual(landing, ShotTrajectory.Scatter(target, .5f, seed));
                Assert.LessOrEqual(Vector2.Distance(new Vector2(landing.x, landing.z), new Vector2(target.x, target.z)), .5f + 1e-4f);
                Assert.AreEqual(target.y, landing.y);
            }
        }
        /// <summary>Verify that the landing error grows with charge, a poorer contact and overhold.</summary>
        [Test] public void ScatterGrowsWithChargePoorerContactAndOverhold()
        {
            float soft = ShotTrajectory.ScatterRadius(ShotFamily.Soft, 0, 0, HitGrade.Perfect, false);
            Assert.Less(soft, ShotTrajectory.ScatterRadius(ShotFamily.Soft, 1, 0, HitGrade.Perfect, false));
            Assert.Less(soft, ShotTrajectory.ScatterRadius(ShotFamily.Hard, 0, 0, HitGrade.Perfect, false));
            Assert.Less(ShotTrajectory.ScatterRadius(ShotFamily.Hard, 1, 0, HitGrade.Perfect, false), ShotTrajectory.ScatterRadius(ShotFamily.Hard, 1, 0, HitGrade.Good, false));
            Assert.Less(ShotTrajectory.ScatterRadius(ShotFamily.Hard, .5f, 0, HitGrade.Good, false), ShotTrajectory.ScatterRadius(ShotFamily.Hard, .5f, 1, HitGrade.Good, false));
            Assert.Less(ShotTrajectory.ScatterRadius(ShotFamily.Hard, .5f, 0, HitGrade.Good, false), ShotTrajectory.ScatterRadius(ShotFamily.Hard, .5f, 0, HitGrade.Good, true));
        }
        /// <summary>Verify that a Good hard contact may take less net margin than a Perfect one.</summary>
        [Test] public void GoodHardContactTakesLessNetMargin()
        {
            var shot = Aimed(ShotKind.Drive, ShotFamily.Hard, 1, Vector3.zero);
            Assert.Less(ShotTrajectory.NetMargin(shot, HitGrade.Good), ShotTrajectory.NetMargin(shot, HitGrade.Perfect));
            Assert.AreEqual(.10f, ShotTrajectory.NetMargin(Aimed(ShotKind.Dink, ShotFamily.Soft, 1, Vector3.zero), HitGrade.Good), 1e-5f);
        }

        // ---- Planner ----

        /// <summary>Return a still player at the near end whose paddle contact sits at the supplied offsets.</summary>
        static PlannerBody Body(Vector3 position, Vector3 forehand, Vector3 overhead, bool inKitchen = false) => new PlannerBody
        {
            position = position,
            localToWorld = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one),
            end = -1,
            walkSpeed = 3.3f,
            runSpeed = 5.8f,
            inKitchen = inKitchen,
            contactOffset = (shot, backhand) => shot.kind == ShotKind.Smash ? overhead : new Vector3(backhand ? -forehand.x : forehand.x, forehand.y, forehand.z)
        };
        static readonly Vector3 Forehand = new Vector3(.4f, .9f, .55f), Overhead = new Vector3(.12f, 2f, .35f);

        /// <summary>Verify that a ball bouncing in front of a baseline player is planned after the bounce.</summary>
        [TestCase(ShotFamily.Hard, ShotKind.Drive)][TestCase(ShotFamily.Soft, ShotKind.Drop)]
        public void BallBouncingInFrontIsPlayedAfterTheBounce(ShotFamily family, ShotKind expected)
        {
            var body = Body(new Vector3(0, 0, -6), Forehand, Overhead);
            var ball = new Vector3(.4f, .7953f, -2.45f);
            var velocity = new Vector3(0, -4.318f, -7f);
            Assert.IsTrue(MouseShotPlanner.Plan(body, family, .4f, 0, new Vector3(0, Court.BallRadius, 1.5f), ball, velocity, false, false, out var plan));
            Assert.AreEqual(expected, plan.intent.kind);
            Assert.IsTrue(plan.afterBounce);
            Assert.IsTrue(plan.StartNow);
            Assert.AreEqual(.48f, plan.contactTime, .05f);
        }
        /// <summary>Verify that a ball in the air at the kitchen line is volleyed, and reset with the soft button.</summary>
        [TestCase(ShotFamily.Hard, ShotKind.Volley)][TestCase(ShotFamily.Soft, ShotKind.Reset)]
        public void BallInTheAirIsVolleyed(ShotFamily family, ShotKind expected)
        {
            var body = Body(new Vector3(0, 0, -2.6f), Forehand, Overhead);
            Assert.IsTrue(MouseShotPlanner.Plan(body, family, .4f, 0, new Vector3(0, Court.BallRadius, 5), new Vector3(.4f, 1.2f, -.5f),
                new Vector3(0, 0, -8), false, false, out var plan));
            Assert.AreEqual(expected, plan.intent.kind);
            Assert.IsTrue(plan.Volley);
            Assert.IsTrue(plan.StartNow);
        }
        /// <summary>Verify that the first two strokes never plan a volley.</summary>
        [Test] public void TwoBounceRuleNeverPlansAVolley()
        {
            var body = Body(new Vector3(0, 0, -2.6f), Forehand, Overhead);
            bool found = MouseShotPlanner.Plan(body, ShotFamily.Hard, .4f, 0, new Vector3(0, Court.BallRadius, 5), new Vector3(.4f, 1.2f, -.5f),
                new Vector3(0, 0, -8), false, true, out var plan);
            Assert.IsTrue(!found || plan.afterBounce);
        }
        /// <summary>Verify that a player in the kitchen waits for the bounce when the bounced ball is reachable.</summary>
        [Test] public void KitchenPlayerWaitsForTheBounce()
        {
            var forehand = new Vector3(.4f, .7f, .4f);
            var ball = new Vector3(.4f, 1.05f, -.85f);
            var velocity = new Vector3(0, -.5f, -1.5f);
            var target = new Vector3(0, Court.BallRadius, 5);
            Assert.IsTrue(MouseShotPlanner.Plan(Body(new Vector3(0, 0, -1.6f), forehand, Overhead), ShotFamily.Hard, .4f, 0, target, ball, velocity, false, false, out var outside));
            Assert.IsTrue(outside.Volley);
            Assert.IsTrue(MouseShotPlanner.Plan(Body(new Vector3(0, 0, -1.6f), forehand, Overhead, true), ShotFamily.Hard, .4f, 0, target, ball, velocity, false, false, out var inside));
            Assert.IsTrue(inside.afterBounce);
            Assert.AreEqual(ShotKind.Drive, inside.intent.kind);
        }
        /// <summary>Verify that a high ball is smashed with the hard button and is out of reach for the soft one.</summary>
        [Test] public void HighBallIsSmashed()
        {
            var body = Body(new Vector3(0, 0, -4), Forehand, Overhead);
            var ball = new Vector3(.12f, 2.6f, -1.5f);
            var velocity = new Vector3(0, 0, -6);
            var target = new Vector3(0, Court.BallRadius, 4);
            Assert.IsTrue(MouseShotPlanner.Plan(body, ShotFamily.Hard, .8f, 0, target, ball, velocity, false, false, out var plan));
            Assert.AreEqual(ShotKind.Smash, plan.intent.kind);
            Assert.IsTrue(plan.intent.power);
            Assert.IsFalse(MouseShotPlanner.Plan(body, ShotFamily.Soft, .8f, 0, target, ball, velocity, false, false, out _));
        }
        /// <summary>Verify that a loose overhead gives way to a reachable groundstroke but stays the last resort.</summary>
        [Test] public void LooseOverheadDefersToAReachableGroundstroke()
        {
            // A high, steep ball that bounces in front of a player at the kitchen line, then rises to the forehand.
            var ball = new Vector3(.4f, 2.881f, -.567f);
            var velocity = new Vector3(0, -6.408f, -2.381f);
            var target = new Vector3(0, Court.BallRadius, 6);
            var looseOverhead = new Vector3(.4f, 2f, .95f);
            Assert.IsTrue(MouseShotPlanner.Plan(Body(new Vector3(0, 0, -2.45f), Forehand, looseOverhead), ShotFamily.Hard, 1, 0, target, ball, velocity, false, false, out var plan));
            Assert.AreEqual(ShotKind.Drive, plan.intent.kind);
            Assert.IsTrue(plan.afterBounce);
            var unreachableForehand = new Vector3(3f, .9f, .55f);
            Assert.IsTrue(MouseShotPlanner.Plan(Body(new Vector3(0, 0, -2.45f), unreachableForehand, looseOverhead), ShotFamily.Hard, 1, 0, target, ball, velocity, false, false, out var fallback));
            Assert.AreEqual(ShotKind.Smash, fallback.intent.kind);
        }
        /// <summary>Verify that a ball far away is not planned and an early release is held.</summary>
        [Test] public void DistantBallIsNotPlannedAndEarlyReleaseWaits()
        {
            var body = Body(new Vector3(0, 0, -6), Forehand, Overhead);
            Assert.IsFalse(MouseShotPlanner.Plan(body, ShotFamily.Hard, .4f, 0, new Vector3(0, Court.BallRadius, 4), new Vector3(0, 1.5f, 3),
                new Vector3(0, 1, -5), false, false, out _));
            // The bouncing ball of the first test, released .1 s earlier: reachable but not yet startable.
            var ball = new Vector3(.4f, 1.706f, 0);
            var velocity = new Vector3(0, -.885f, -7f);
            for (int i = 0; i < 15; i++)
                BallFlight.Integrate(ref ball, ref velocity, 1f / 60);
            Assert.IsTrue(MouseShotPlanner.Plan(body, ShotFamily.Hard, .4f, 0, new Vector3(0, Court.BallRadius, 4), ball, velocity, false, false, out var plan));
            Assert.IsFalse(plan.StartNow);
            Assert.AreEqual(ShotKind.Drive, plan.intent.kind);
        }

        // ---- Settings: the control scheme ----

        /// <summary>Verify that the keys stay the default scheme and that saved values are validated.</summary>
        [Test] public void ControlSchemeDefaultsToKeyboardAndIsValidated()
        {
            var settings = SettingsData.Defaults();
            Assert.AreEqual(ControlScheme.Keyboard, settings.Scheme);
            Assert.IsFalse(GameControls.MouseAimFor(settings, false));
            settings.controlScheme = (int)ControlScheme.Mouse;
            settings.Validate();
            Assert.AreEqual(ControlScheme.Mouse, settings.Scheme);
            Assert.IsTrue(GameControls.MouseAimFor(settings, false));
            Assert.IsFalse(GameControls.MouseAimFor(settings, true), "Touch devices keep the touch controls.");
            Assert.AreEqual(ControlScheme.Mouse, settings.Copy().Scheme);
            settings.controlScheme = 7;
            settings.Validate();
            Assert.AreEqual(ControlScheme.Keyboard, settings.Scheme);
        }
        /// <summary>Verify that settings saved before the scheme existed load with the keys.</summary>
        [Test] public void SettingsSavedBeforeTheSchemeLoadWithTheKeys()
        {
            var old = SettingsData.Defaults();
            old.version = 4;
            string json = JsonUtility.ToJson(old).Replace(",\"controlScheme\":0", "");
            StringAssert.DoesNotContain("controlScheme", json);
            var loaded = JsonUtility.FromJson<SettingsData>(json);
            loaded.Validate();
            Assert.AreEqual(ControlScheme.Keyboard, loaded.Scheme);
            Assert.AreEqual(5, loaded.version);
        }

        // ---- Online: the authority keeps a client's target inside the aim area ----

        /// <summary>Verify that a requested target is clamped to the far half, or to the diagonal box on a serve.</summary>
        [Test] public void ContainKeepsARequestedTargetInsideTheAimArea()
        {
            var far = AimReticle.Contain(new Vector3(30, 5, 40), -1, false, 1);
            Assert.AreEqual(Court.HalfWidth + AimReticle.Margin, far.x, 1e-4f);
            Assert.AreEqual(Court.HalfLength + AimReticle.Margin, far.z, 1e-4f);
            Assert.AreEqual(Court.BallRadius, far.y, 1e-4f);
            var ownHalf = AimReticle.Contain(new Vector3(0, 0, -3), -1, false, 1);
            Assert.AreEqual(AimReticle.MinDepth, ownHalf.z, 1e-4f, "A target on the hitter's own half moves over the net.");
            var mirrored = AimReticle.Contain(new Vector3(-1, 0, -4), 1, false, 1);
            Assert.AreEqual(-4f, mirrored.z, 1e-4f, "The far end aims at negative z.");
            var serve = AimReticle.Contain(new Vector3(2, 0, 1), -1, true, 1);
            Assert.LessOrEqual(serve.x, AimReticle.ServeSlack + 1e-4f, "A serve from the right goes to the left box.");
            Assert.AreEqual(Court.Kitchen - AimReticle.ServeSlack, serve.z, 1e-4f);
        }

        // ---- Training and tutorial drills ----

        /// <summary>Verify that a drill takes only its technique's button, and the power charge when it asks for power.</summary>
        [TestCase(ShotKind.Dink, 2, ShotFamily.Soft, .2f, true)]
        [TestCase(ShotKind.Dink, 2, ShotFamily.Hard, .2f, false)]
        [TestCase(ShotKind.Drop, 3, ShotFamily.Soft, .9f, true)]
        [TestCase(ShotKind.Reset, 6, ShotFamily.Hard, .3f, false)]
        [TestCase(ShotKind.Drive, 1, ShotFamily.Hard, 0f, true)]
        [TestCase(ShotKind.Drive, 9, ShotFamily.Hard, .5f, false)]
        [TestCase(ShotKind.Drive, 9, ShotFamily.Hard, .7f, true)]
        [TestCase(ShotKind.Volley, 12, ShotFamily.Soft, 1f, false)]
        [TestCase(ShotKind.Smash, 5, ShotFamily.Hard, .3f, true)]
        [TestCase(ShotKind.Serve, 1, ShotFamily.Soft, .3f, true)]
        [TestCase(ShotKind.Serve, 1, ShotFamily.Hard, .3f, true)]
        public void DrillChecksTheButtonAndThePowerCharge(ShotKind kind, int mask, ShotFamily family, float charge, bool accepted)
        {
            var release = new MouseShotRelease { family = family, charge = charge };
            string problem = MouseDrill.Check(new ShotIntent(kind, (mask & 8) != 0), mask, release);
            Assert.AreEqual(accepted, problem == null, problem);
        }
        /// <summary>Verify that a drill shot keeps the drill's technique and carries the aim of the release.</summary>
        [Test] public void DrillShotKeepsTheTechniqueAndCarriesTheAim()
        {
            var target = new Vector3(-1.2f, Court.BallRadius, 1.4f);
            var shot = MouseDrill.Shot(new ShotIntent(ShotKind.Dink, false, true), new MouseShotRelease { family = ShotFamily.Soft, charge = 1.4f, overhold = .3f }, target);
            Assert.AreEqual(ShotKind.Dink, shot.kind);
            Assert.IsTrue(shot.aimed && shot.cross);
            Assert.AreEqual(target, shot.target);
            Assert.AreEqual(1f, shot.charge, 1e-5f);
            Assert.AreEqual(.3f, shot.overhold, 1e-5f);
            Assert.AreEqual(ShotFamily.Soft, shot.family);
            StringAssert.Contains("CHUỘT PHẢI", MouseDrill.Hint(new ShotIntent(ShotKind.Dink), 18));
            StringAssert.Contains("chéo", MouseDrill.Hint(new ShotIntent(ShotKind.Dink), 18));
            StringAssert.Contains("60%", MouseDrill.Hint(new ShotIntent(ShotKind.Drive, true), 9));
        }
        /// <summary>Verify that the tutorial's cross lessons need a target across the court and its other lessons do not.</summary>
        [Test] public void TutorialCrossLessonsNeedACrossCourtTarget()
        {
            var hard = new MouseShotRelease { family = ShotFamily.Hard, charge = .3f };
            var soft = new MouseShotRelease { family = ShotFamily.Soft, charge = .3f };
            var straight = new Vector3(1, Court.BallRadius, 4);
            var across = new Vector3(-1, Court.BallRadius, 4);
            Assert.IsNull(TutorialCurriculum.MouseProblem(1, hard, straight, 1.1f));
            Assert.IsNull(TutorialCurriculum.MouseProblem(1, hard, across, 1.1f));
            Assert.IsNotNull(TutorialCurriculum.MouseProblem(17, hard, straight, 1.1f));
            Assert.IsNull(TutorialCurriculum.MouseProblem(17, hard, across, 1.1f));
            Assert.IsNull(TutorialCurriculum.MouseProblem(18, soft, across, 1.1f));
            Assert.IsNotNull(TutorialCurriculum.MouseProblem(18, hard, across, 1.1f), "The cross dink still needs the soft button.");
            Assert.IsNotNull(TutorialCurriculum.MouseProblem(20, hard, new Vector3(-.2f, Court.BallRadius, 4), 1.1f), "A target near the centre line is not cross-court.");
        }
        /// <summary>Verify that every tutorial shot lesson has its own mouse text and the other lessons keep theirs.</summary>
        [Test] public void TutorialShotLessonsDescribeTheMouse()
        {
            foreach (var lesson in TutorialCurriculum.Lessons)
            {
                string mouse = TutorialCurriculum.Body(lesson, true);
                Assert.AreEqual(lesson.body, TutorialCurriculum.Body(lesson, false));
                if (lesson.kind == TutorialKind.Shot)
                {
                    Assert.AreNotEqual(lesson.body, mouse, lesson.title);
                    StringAssert.Contains("chuột", mouse.ToLowerInvariant(), lesson.title);
                }
                else Assert.AreEqual(lesson.body, mouse, lesson.title);
            }
        }

        // ---- Launch shared by every mode ----

        /// <summary>Verify that an aimed launch lands inside the scatter radius of its target, the same way for a seed.</summary>
        [Test] public void AimedLaunchLandsInsideTheScatterRadius(
            [Values(ShotFamily.Hard, ShotFamily.Soft)] ShotFamily family,
            [Values(0f, 1f)] float charge,
            [Values(HitGrade.Good, HitGrade.Perfect)] HitGrade grade)
        {
            var ball = new Vector3(.4f, .85f, -6.4f);
            var target = new Vector3(-1.5f, Court.BallRadius, 4.5f);
            var shot = Aimed(family == ShotFamily.Hard ? ShotKind.Drive : ShotKind.Drop, family, charge, target);
            float radius = ShotTrajectory.ScatterRadius(family, charge, 0, grade, false);
            for (int seed = 0; seed < 20; seed++)
            {
                var velocity = ShotTrajectory.LaunchAimed(shot, ball, grade, seed, out _);
                Assert.AreEqual(velocity, ShotTrajectory.LaunchAimed(shot, ball, grade, seed, out _));
                var landing = Landing(ball, velocity);
                Assert.LessOrEqual(Vector2.Distance(new Vector2(landing.x, landing.z), new Vector2(target.x, target.z)), radius + .02f);
                Assert.IsTrue(ShotTrajectory.ClearsNet(ball, velocity, ShotTrajectory.NetMargin(shot, grade) - .001f));
            }
        }
    }
}
