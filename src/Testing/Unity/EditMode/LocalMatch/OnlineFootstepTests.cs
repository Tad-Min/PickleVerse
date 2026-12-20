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

        [TestCase(60f)] [TestCase(68f)] [TestCase(75f)] [TestCase(114f)] [TestCase(120f)] [TestCase(144f)] [TestCase(240f)]
        public void WalkingOnlineSoundsOncePerStride(float fps)
        {
            float x = 0;
            Draw(fps, 3.3f, false, Seconds, ref x);
            // The first step, then one for each 1.4 m.
            Assert.That(heard.Count, Is.EqualTo(1 + Mathf.FloorToInt(3.3f * Seconds / 1.4f)).Within(1));
            Assert.That(heard, Is.All.EqualTo(GameSfx.Footstep));
        }

        [TestCase(60f)] [TestCase(68f)] [TestCase(75f)] [TestCase(114f)] [TestCase(120f)] [TestCase(144f)] [TestCase(240f)]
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

        [TestCase(60f, false)] [TestCase(68f, false)] [TestCase(114f, false)] [TestCase(144f, false)] [TestCase(240f, false)]
        [TestCase(60f, true)] [TestCase(68f, true)] [TestCase(114f, true)] [TestCase(144f, true)] [TestCase(240f, true)]
        public void SpeedingUpFromRestSoundsOncePerStride(float fps, bool run)
        {
            float covered = Hold(new Vector3(-4, 0, -6), Vector2.right, run, fps, 1);
            Assert.That(covered, Is.GreaterThan(2.5f), "the player really moves");
            Assert.That(heard.Count, Is.EqualTo(1 + Mathf.FloorToInt(covered / (run ? 1.65f : 1.4f))).Within(1));
        }

        /// <summary>
        /// A busy graphics card never draws at an even pace: the frame rate swings between two rates and a frame hangs now
        /// and then. Several ticks then land in one frame and several frames fall between two ticks.
        /// </summary>
        [TestCase(114f, 68f, false)] [TestCase(114f, 68f, true)]
        [TestCase(68f, 30f, false)] [TestCase(68f, 30f, true)]
        [TestCase(240f, 45f, false)] [TestCase(240f, 45f, true)]
        public void AnUnevenFrameRateSoundsOncePerStride(float fast, float slow, bool run)
        {
            float speed = run ? 5.8f : 3.3f, now = 0;
            var random = new System.Random(5);
            while (now < Seconds)
            {
                float dt = random.Next(40) == 0 ? .08f : 1 / Mathf.Lerp(slow, fast, (float)random.NextDouble());
                now += dt;
                actor.transform.position = Vector3.right * (speed * Mathf.Floor(now * TickRate) / TickRate);
                actor.RenderNetworkPose(Vector3.right * speed, run, dt);
            }
            Assert.That(heard.Count, Is.EqualTo(1 + Mathf.FloorToInt(speed * now / (run ? 1.65f : 1.4f))).Within(1));
            Assert.That(heard, Is.All.EqualTo(run ? GameSfx.ShoeSkid : GameSfx.Footstep));
        }

        /// <summary>
        /// A player who turns round, stops, and presses and lets go of Run at any moment: no two steps in quick
        /// succession, and the steps do not go missing either.
        /// </summary>
        [TestCase(60f)] [TestCase(68f)] [TestCase(114f)] [TestCase(144f)] [TestCase(240f)]
        public void ChangingPaceOrDirectionNeverDoublesAStep(float fps)
        {
            const float seconds = 60, shortest = .2f;
            var random = new System.Random(9);
            var position = new Vector3(0, 0, -5);
            Vector3 velocity = Vector3.zero, shown = position;
            var axes = Vector2.right;
            bool run = false;
            int ticks = 0;
            float covered = 0, change = 0;
            var times = new List<float>();
            for (int frame = 1; frame <= fps * seconds; frame++)
            {
                float now = frame / fps;
                if (now >= change)
                {
                    change = now + .05f + (float)random.NextDouble() * .7f;
                    if (random.Next(2) == 0)
                        run = !run;
                    else
                        axes = random.Next(6) == 0 ? Vector2.zero : new Vector2(position.x > 2 ? -1 : position.x < -2 ? 1 : random.Next(2) * 2 - 1, 0);
                }
                for (; (ticks + 1) / TickRate <= now + .00001f; ticks++)
                    for (float left = 1 / TickRate; left > .000001f; left -= 1f / 120)
                        MatchMovement.Step(ref position, ref velocity, axes, run, false, -1, Mathf.Min(1f / 120, left), actor.walkSpeed, actor.runSpeed);
                covered += Vector3.Distance(shown, position);
                shown = actor.transform.position = position;
                int before = heard.Count;
                actor.RenderNetworkPose(velocity, run, 1 / fps);
                if (heard.Count > before)
                    times.Add(now);
            }
            Assert.AreEqual(heard.Count, times.Count, "one sound in a frame");
            for (int i = 1; i < times.Count; i++)
                Assert.That(times[i] - times[i - 1], Is.GreaterThan(shortest - .001f), "steps " + (i - 1) + " and " + i);
            Assert.That(heard.Count, Is.GreaterThan(covered / 1.65f * .8f), "steps over " + covered + " m");
        }

        [Test]
        public void ANewPointWithADirectionHeldSoundsOneStep()
        {
            // The client may walk again a few frames before the server's starting position resets the actor.
            float x = 0;
            Draw(114, 0, false, .5f, ref x);
            Draw(114, 5.8f, true, 3 / 114f, ref x);
            Assert.AreEqual(1, heard.Count, "walking off");
            actor.ResetAt(Vector3.zero, -1);
            x = 0;
            Draw(114, 5.8f, true, .15f, ref x);
            Assert.AreEqual(1, heard.Count, "the same step after the reset");
        }

        [TestCase(60f)] [TestCase(68f)] [TestCase(114f)] [TestCase(144f)] [TestCase(240f)]
        public void RunningAgainstTheEdgeOfTheCourtIsSilent(float fps)
        {
            Assert.That(Hold(new Vector3(4.65f, 0, -4), Vector2.right, true, fps, 2), Is.LessThan(.01f));
            Assert.IsEmpty(heard, "no running on the spot");
        }

        [TestCase(60f)] [TestCase(68f)] [TestCase(114f)] [TestCase(144f)] [TestCase(240f)]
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
