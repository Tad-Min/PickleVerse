using NUnit.Framework;
using PickleVerse.LocalMatch;
using UnityEngine;

namespace PickleVerse.Tests
{
    public sealed class MatchActorAnimationTests
    {
        MatchActor actor;
        AnimationClip clip;
        Transform hips;

        /// <summary>Prepare the scene objects and state for the match actor animation test fixture.</summary>
        [SetUp]
        public void SetUp()
        {
            actor = new GameObject("MatchActor").AddComponent<MatchActor>();
            actor.visual = new GameObject("Rig").transform;
            actor.visual.SetParent(actor.transform, false);
            hips = new GameObject("mixamorig:Hips").transform;
            hips.SetParent(actor.visual, false);
            actor.paddleFace = new GameObject("PaddleFace").transform;
            actor.paddleFace.SetParent(actor.visual, false);
            clip = new AnimationClip { legacy = true };
            clip.SetCurve("PaddleFace", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0, 0, 1, 1));
            clip.SetCurve(hips.name, typeof(Transform), "localRotation.x", AnimationCurve.Constant(0, 1, 0));
            clip.SetCurve(hips.name, typeof(Transform), "localRotation.y", AnimationCurve.Constant(0, 1, 0));
            clip.SetCurve(hips.name, typeof(Transform), "localRotation.z", AnimationCurve.Constant(0, 1, 0));
            clip.SetCurve(hips.name, typeof(Transform), "localRotation.w", AnimationCurve.Constant(0, 1, 1));
            actor.clips = new[]
            {
                new ClipEntry { name = "PKV_Idle_Ready", clip = clip },
                new ClipEntry { name = "PKV_Run_Forward", clip = clip },
                new ClipEntry { name = "PKV_Serve_FH_Underhand", clip = clip, contactPhase = .55f },
                new ClipEntry { name = "PKV_Groundstroke_FH", clip = clip, contactPhase = .55f },
                new ClipEntry { name = "PKV_Groundstroke_BH", clip = clip, contactPhase = .55f }
            };
            actor.Initialize();
        }

        /// <summary>Release the scene objects and state created by the match actor animation test fixture.</summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(actor.gameObject);
            Object.DestroyImmediate(clip);
        }

        /// <summary>Verify behavior for diagonal sprint turns the rig towards actual motion in the match actor animation.</summary>
        [TestCase(-1, -1)]
        [TestCase(-1, 1)]
        [TestCase(1, -1)]
        [TestCase(1, 1)]
        public void DiagonalSprintTurnsTheRigTowardsActualMotion(int end, int side)
        {
            var position = new Vector3(0, 0, end * 5);
            var movement = new Vector2(side, 1).normalized * -end;
            const float dt = 1f / 60f;

            actor.ResetAt(position, end);
            var rootRotation = actor.transform.rotation;
            for (int i = 0; i < 12; i++)
                actor.Step(movement, true, dt);
            Assert.That(actor.LocomotionClip, Is.EqualTo("PKV_Run_Forward"));
            Assert.That(Vector3.SignedAngle(actor.transform.forward, hips.forward, Vector3.up), Is.EqualTo(side * 45f).Within(.1f));
            Assert.That(actor.transform.rotation, Is.EqualTo(rootRotation));

            actor.ResetAt(position, end);
            var velocity = new Vector3(movement.x, 0, movement.y) * actor.runSpeed;
            for (int i = 0; i < 12; i++)
                actor.RenderNetworkPose(velocity, true, dt);
            Assert.That(Vector3.SignedAngle(actor.transform.forward, hips.forward, Vector3.up), Is.EqualTo(side * 45f).Within(.1f));
            Assert.That(actor.transform.position, Is.EqualTo(position));
            Assert.That(actor.transform.rotation, Is.EqualTo(rootRotation));
        }

        /// <summary>Verify that confirmed contact keeps the visible swing moving.</summary>
        [TestCase(ShotKind.Serve)]
        [TestCase(ShotKind.Drive)]
        public void ConfirmedContactKeepsTheVisibleSwingMoving(ShotKind kind)
        {
            var shot = new ShotIntent(kind);
            actor.RenderNetworkSwing(shot, Vector3.forward, shot.ContactDelay, shot.ContactDelay - .035f);
            actor.RenderNetworkPose(Vector3.zero, false, .06f);
            float beforeContact = actor.paddleFace.localPosition.x;

            actor.ConsumeContact(false, successful: false, preserveSwingTiming: true);
            Assert.That(actor.paddleFace.localPosition.x, Is.EqualTo(beforeContact).Within(.0001f));

            actor.RenderNetworkPose(Vector3.zero, false, 1f / 60f);
            Assert.That(actor.paddleFace.localPosition.x, Is.GreaterThan(beforeContact));
        }

        /// <summary>Verify that next confirmed swing starts during the previous follow through.</summary>
        [Test]
        public void NextConfirmedSwingStartsDuringThePreviousFollowThrough()
        {
            var drive = new ShotIntent(ShotKind.Drive);
            var serve = new ShotIntent(ShotKind.Serve);
            actor.RenderNetworkSwing(drive, Vector3.forward, drive.ContactDelay, .75f);
            Assert.That(actor.Swing(serve, Vector3.forward), Is.False);

            actor.RenderNetworkSwing(serve, Vector3.forward, serve.ContactDelay, .01f);

            Assert.That(actor.CurrentClip, Is.EqualTo("PKV_Serve_FH_Underhand"));
            Assert.That(actor.SwingTime, Is.EqualTo(.01f).Within(.0001f));
        }

        /// <summary>Verify that rejected prediction closes contact but finishes recovery.</summary>
        [TestCase(ShotKind.Serve)]
        [TestCase(ShotKind.Drive)]
        public void RejectedPredictionClosesContactButFinishesRecovery(ShotKind kind)
        {
            var shot = new ShotIntent(kind);
            actor.RenderNetworkSwing(shot, Vector3.forward, shot.ContactDelay, .1f);
            actor.MissContact();
            actor.RenderNetworkPose(Vector3.zero, false, shot.ContactDelay - .1f);
            Assert.That(actor.Swinging, Is.True);
            Assert.That(actor.ContactActive, Is.False);
            Assert.That(actor.Swing(new ShotIntent(ShotKind.Drive), Vector3.forward), Is.False);

            actor.RenderNetworkPose(Vector3.zero, false, actor.SwingDuration - actor.SwingTime - .01f);
            Assert.That(actor.Swinging, Is.True, "A rejection must not shorten recovery.");
            actor.RenderNetworkPose(Vector3.zero, false, .02f);
            Assert.That(actor.Swinging, Is.False);
            Assert.That(actor.Swing(new ShotIntent(ShotKind.Drive), Vector3.forward), Is.True);
        }
    }
}
