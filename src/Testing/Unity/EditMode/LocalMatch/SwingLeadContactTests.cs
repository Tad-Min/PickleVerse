using NUnit.Framework;
using UnityEngine;
using PickleVerse.LocalMatch;
using PickleVerse.Rules;

namespace PickleVerse.Tests
{
    /// <summary>
    /// The online authority may start a player's swing already in progress (network lead). These checks cover the two
    /// pieces in the shared match code: planning a contact sooner than a full swing, and starting a swing part way.
    /// </summary>
    public sealed class SwingLeadContactTests
    {
        static readonly Vector3 Forehand = new Vector3(.4f, .9f, .55f), Overhead = new Vector3(.12f, 2f, .35f);
        static PlannerBody Body(Vector3 position) => new PlannerBody
        {
            position = position,
            localToWorld = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one),
            end = -1,
            walkSpeed = 3.3f,
            runSpeed = 5.8f,
            contactOffset = (shot, backhand) => shot.kind == ShotKind.Smash ? Overhead : new Vector3(backhand ? -Forehand.x : Forehand.x, Forehand.y, Forehand.z)
        };

        /// <summary>
        /// Verify that a volley arriving in about 0.07 s is planned at its real contact once the minimum is lowered, while
        /// the offline minimum of 0.10 s still plans it no sooner than that.
        /// </summary>
        [Test]
        public void LowerMinimumPlansTheSoonContact()
        {
            var body = Body(new Vector3(0, 0, -2.6f));
            var target = new Vector3(0, Court.BallRadius, 5);
            var ball = new Vector3(.4f, .92f, -1.5f);
            var velocity = new Vector3(0, 0, -8);
            Assert.IsTrue(MouseShotPlanner.Plan(body, ShotFamily.Hard, .4f, 0, target, ball, velocity, false, false, out var offline));
            Assert.GreaterOrEqual(offline.contactTime, MouseShotPlanner.MinimumContact - 1e-4f);
            Assert.IsTrue(MouseShotPlanner.Plan(body, ShotFamily.Hard, .4f, 0, target, ball, velocity, false, false, out var online, 2f / 120));
            Assert.AreEqual(.069f, online.contactTime, .02f, "0.55 m at 8 m/s.");
            Assert.Less(online.contactTime, offline.contactTime);
        }

        /// <summary>Verify that a swing started part way keeps its contact delay and reaches the contact sooner.</summary>
        [Test]
        public void SwingStartedPartWayKeepsItsContactDelay()
        {
            var root = new GameObject("Lead swing");
            var clip = new AnimationClip { legacy = true };
            try
            {
                var actor = root.AddComponent<MatchActor>();
                actor.visual = new GameObject("Rig").transform;
                actor.visual.SetParent(actor.transform, false);
                actor.paddleFace = new GameObject("PaddleFace").transform;
                actor.paddleFace.SetParent(actor.visual, false);
                clip.SetCurve("PaddleFace", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0, 0, 1.5f, 1));
                actor.clips = new[]
                {
                    new ClipEntry { name = "PKV_Idle_Ready", clip = clip },
                    new ClipEntry { name = "PKV_Groundstroke_FH", clip = clip, contactPhase = .55f },
                    new ClipEntry { name = "PKV_Groundstroke_BH", clip = clip, contactPhase = .55f },
                    new ClipEntry { name = "PKV_Serve_FH_Underhand", clip = clip, contactPhase = .55f }
                };
                actor.Initialize();

                Assert.IsTrue(actor.Swing(new ShotIntent(ShotKind.Drive), Vector3.forward, .30f, .20f));
                Assert.AreEqual(.30f, actor.ContactDelay, 1e-5f);
                Assert.AreEqual(.20f, actor.SwingTime, 1e-5f);
                Assert.IsFalse(actor.ContactActive, "The contact is still ahead.");
                actor.RenderNetworkPose(Vector3.zero, false, .10f);
                Assert.IsTrue(actor.ContactActive, "0.10 s later the paddle is at the contact.");

                actor.ResetAt(Vector3.zero, -1);
                Assert.IsTrue(actor.Swing(new ShotIntent(ShotKind.Drive), Vector3.forward, .30f, 5f));
                Assert.Less(actor.SwingTime, actor.ContactDelay, "A swing never starts past its contact.");

                actor.ResetAt(Vector3.zero, -1);
                Assert.IsTrue(actor.Swing(new ShotIntent(ShotKind.Serve), Vector3.forward, -1, .30f));
                Assert.AreEqual(0f, actor.SwingTime, 1e-5f, "A serve always starts from the toss.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(clip);
            }
        }
    }
}
