// Mục đích tệp: kiểm thử tiếng bước chân khi chơi online, lúc vị trí nhân vật chỉ đổi theo nhịp mạng còn hình vẽ theo từng khung hình.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PickleVerse.Audio;
using PickleVerse.LocalMatch;
using UnityEngine;

namespace PickleVerse.Tests
{
    /// <summary>
    /// Online, the player's own position changes on the 64 Hz network tick while the pose is drawn every frame. A frame
    /// between two ticks must not count as a stop, or the first step sound starts again on every tick.
    /// </summary>
    public sealed class OnlineFootstepTests
    {
        const float TickRate = 64, Seconds = 4;
        readonly List<GameSfx> heard = new List<GameSfx>();
        GameObject sound, root;
        MatchActor actor;
        AnimationClip clip;

        [SetUp]
        public void SetUp()
        {
            sound = new GameObject("SFX under test");
            // Unity does not run Awake outside Play Mode.
            typeof(SfxPlayer).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sound.AddComponent<SfxPlayer>(), null);
            Assert.IsTrue(SfxPlayer.Ready);
            SfxPlayer.Emitted += Hear;
            root = new GameObject("Online actor");
            actor = root.AddComponent<MatchActor>();
            actor.visual = new GameObject("Rig").transform;
            actor.visual.SetParent(root.transform, false);
            actor.paddleFace = new GameObject("PaddleFace").transform;
            actor.paddleFace.SetParent(actor.visual, false);
            clip = new AnimationClip { legacy = true };
            clip.SetCurve("PaddleFace", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0, 0, 1, 1));
            actor.clips = new[] { new ClipEntry { name = "PKV_Idle_Ready", clip = clip } };
            actor.Initialize();
            actor.ResetAt(Vector3.zero, -1);
        }

        [TearDown]
        public void TearDown()
        {
            SfxPlayer.Emitted -= Hear;
            typeof(SfxPlayer).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sound.GetComponent<SfxPlayer>(), null);
            Object.DestroyImmediate(sound);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(clip);
            heard.Clear();
        }

        void Hear(GameSfx kind, Vector3 _) => heard.Add(kind);

        /// <summary>Draw an online player whose position only changes on a network tick.</summary>
        void Draw(float fps, float speed, bool run, float seconds, ref float x)
        {
            float from = x;
            for (int frame = 1; frame <= Mathf.RoundToInt(fps * seconds); frame++)
            {
                x = from + speed * Mathf.Floor(frame / fps * TickRate + .0001f) / TickRate;
                actor.transform.position = new Vector3(x, 0, 0);
                actor.RenderNetworkPose(Vector3.right * speed, run, 1 / fps);
            }
        }

        [TestCase(60f)] [TestCase(75f)] [TestCase(120f)] [TestCase(144f)] [TestCase(240f)]
        public void WalkingOnlineSoundsOncePerStride(float fps)
        {
            float x = 0;
            Draw(fps, 3.3f, false, Seconds, ref x);
            // The first step, then one for each 1.4 m.
            Assert.That(heard.Count, Is.EqualTo(1 + Mathf.FloorToInt(3.3f * Seconds / 1.4f)).Within(1));
            Assert.That(heard, Is.All.EqualTo(GameSfx.Footstep));
        }

        [TestCase(60f)] [TestCase(75f)] [TestCase(120f)] [TestCase(144f)] [TestCase(240f)]
        public void RunningOnlineSoundsOncePerStride(float fps)
        {
            float x = 0;
            Draw(fps, 5.8f, true, Seconds, ref x);
            Assert.That(heard.Count, Is.EqualTo(1 + Mathf.FloorToInt(5.8f * Seconds / 1.65f)).Within(1));
            Assert.That(heard, Is.All.EqualTo(GameSfx.ShoeSkid));
        }

        [Test]
        public void OnlineAndOfflineSoundTheSame()
        {
            float x = 0;
            Draw(144, 3.3f, false, Seconds, ref x);
            int online = heard.Count;
            heard.Clear();
            // A match against the bot moves the actor once for each 120 Hz simulation step.
            var foley = new MovementFoley();
            for (int step = 0; step <= 120 * Seconds; step++)
                foley.Step(Vector3.right * (3.3f * step / 120), false, 1f / 120);
            Assert.That(online, Is.EqualTo(heard.Count).Within(1));
        }

        [Test]
        public void StoppingOnlineIsSilentAndTheNextStepSoundsAgain()
        {
            float x = 0;
            Draw(144, 3.3f, false, .25f, ref x);
            Assert.AreEqual(1, heard.Count, "the first step");
            Draw(144, 0, false, 1, ref x);
            Assert.AreEqual(1, heard.Count, "standing still");
            Draw(144, 3.3f, false, .25f, ref x);
            Assert.AreEqual(2, heard.Count, "walking off again");
        }

        [Test]
        public void AVisualCorrectionWhileStandingIsSilent()
        {
            // Reconciliation slides the drawn actor a few centimetres although the player stands still.
            for (float offset = .12f; offset > .001f; offset *= Mathf.Exp(-1 / 144f / .1f))
            {
                actor.transform.position = new Vector3(offset, 0, 0);
                actor.RenderNetworkPose(Vector3.zero, false, 1 / 144f);
            }
            Assert.IsEmpty(heard);
        }

        /// <summary>
        /// Hold a direction: moved on each tick in 120 Hz steps, as the prediction of the client does, and drawn on each
        /// frame. Returns the distance covered.
        /// </summary>
        float Hold(Vector3 position, Vector2 axes, bool run, float fps, float seconds)
        {
            var start = position;
            var velocity = Vector3.zero;
            int ticks = 0;
            actor.ResetAt(position, -1);
            for (int frame = 1; frame <= Mathf.RoundToInt(fps * seconds); frame++)
            {
                for (; (ticks + 1) / TickRate <= frame / fps + .00001f; ticks++)
                    for (float left = 1 / TickRate; left > .000001f; left -= 1f / 120)
                        MatchMovement.Step(ref position, ref velocity, axes, run, false, -1, Mathf.Min(1f / 120, left), actor.walkSpeed, actor.runSpeed);
                actor.transform.position = position;
                actor.RenderNetworkPose(velocity, run, 1 / fps);
            }
            return Vector3.Distance(start, position);
        }

        [TestCase(60f, false)] [TestCase(144f, false)] [TestCase(240f, false)]
        [TestCase(60f, true)] [TestCase(144f, true)] [TestCase(240f, true)]
        public void SpeedingUpFromRestSoundsOncePerStride(float fps, bool run)
        {
            float covered = Hold(new Vector3(-4, 0, -6), Vector2.right, run, fps, 1);
            Assert.That(covered, Is.GreaterThan(2.5f), "the player really moves");
            Assert.That(heard.Count, Is.EqualTo(1 + Mathf.FloorToInt(covered / (run ? 1.65f : 1.4f))).Within(1));
        }

        [TestCase(60f)] [TestCase(144f)] [TestCase(240f)]
        public void RunningAgainstTheEdgeOfTheCourtIsSilent(float fps)
        {
            Assert.That(Hold(new Vector3(4.65f, 0, -4), Vector2.right, true, fps, 2), Is.LessThan(.01f));
            Assert.IsEmpty(heard, "no running on the spot");
        }

        [TestCase(60f)] [TestCase(144f)] [TestCase(240f)]
        public void TheOnlineEntranceWalkSoundsOncePerStride(float fps)
        {
            // The entrance follows the simulation time of the match, which also changes on a network tick only.
            const float speed = 1.6f, walk = 3.8f;
            for (int frame = 1; frame <= Mathf.RoundToInt(fps * walk); frame++)
            {
                actor.transform.position = Vector3.right * (speed * Mathf.Floor(frame / fps * TickRate + .0001f) / TickRate);
                actor.EntranceFootsteps(1 / fps, speed);
            }
            Assert.That(heard.Count(kind => kind == GameSfx.Footstep), Is.EqualTo(1 + Mathf.FloorToInt(speed * walk / 1.4f)).Within(1));
        }
    }
}
