// Mục đích tệp: kiểm thử màn trình diễn K18 khi mở xem vợt (dòng thời gian, cảnh quay, lăng đá, tượng, cóc, âm thanh, chạy trọn 25 giây).
// Nhóm chức năng: kiểm thử tự động EditMode. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Linq;
using NUnit.Framework;
using PickleVerse.Audio;
using PickleVerse.Settings;
using PickleVerse.Shop;
using PickleVerse.VFX;
using UnityEngine;

namespace PickleVerse.Tests.VFX
{
    /// <summary>The K18 reveal: complete, in story order, its camera ends on the shop view, its tomb and toad light enough to ship, it plays through.</summary>
    public sealed class K18RevealTests
    {
        const string Id = "paddle.k18";
        SkinRevealData data;
        K18Stage stage;

        [SetUp]
        public void Load()
        {
            data = SkinReveal.Load(Id);
            Assert.That(data, Is.Not.Null, "Resources/VFX/Reveals/" + Id + " is missing (PickleVerse/VFX/Build K18 reveal).");
            stage = data.k18;
        }

        [TearDown]
        public void Desktop() => MobileRenderPolicy.Preview = false;

        float At(string channel, float time) => data.Curve(channel).Evaluate(time);

        Vector3 Eye(float time) => new Vector3(At("eye_x", time), At("eye_y", time), At("eye_z", time));

        Vector3 Look(float time) => new Vector3(At("look_x", time), At("look_y", time), At("look_z", time));

        [Test]
        public void PlaysTheK18Reveal()
        {
            Assert.That(data.kind, Is.EqualTo(RevealKind.K18));
            Assert.That(SkinReveal.PlayerFor(RevealKind.K18), Is.EqualTo(typeof(K18Reveal)));
            Assert.That(SkinReveal.ChannelsOf(RevealKind.K18), Has.Length.EqualTo(50));
            foreach (var name in SkinReveal.ChannelsOf(RevealKind.K18))
                Assert.That(data.Curve(name), Is.Not.Null.And.Property("length").GreaterThan(1), name);
        }

        /// <summary>Dark at 0 s, eighteen torches lit in pairs, the eyes, the circuits, the core, the break, the forge, the close-up, F P T, the cover, the room.</summary>
        [Test]
        public void TheStoryRunsInOrder()
        {
            Assert.That(data.length, Is.EqualTo(25).Within(.01f));
            Assert.That(stage.torchTimes, Has.Length.EqualTo(9), "nine pairs");
            var times = new[] { 0f }.Concat(stage.torchTimes).Concat(new[] { stage.flyTime, stage.eyesTime, stage.backTime, stage.circuitTime, stage.streamTime,
                stage.coreInTime, stage.mediumTime, stage.breakTime, stage.forgeTime, stage.feedTime, stage.closeTime, stage.gripTime, stage.fTime, stage.pTime, stage.tTime,
                stage.coverTime, stage.swapTime, data.length }).ToArray();
            for (int i = 1; i < times.Length; i++)
                Assert.That(times[i], Is.GreaterThan(times[i - 1]), "moment " + i);
            Assert.That(stage.torchTimes[0], Is.GreaterThan(.2f), "pitch dark first");
            Assert.That(At("key", 0) + At("warm", 0) + At("ambient", 0), Is.EqualTo(0).Within(1e-3f), "no light at 0 s");
            Assert.That(At("eyeglow", stage.backTime - .3f), Is.GreaterThan(.9f), "the eyes glow in the close shot");
            Assert.That(At("prog", stage.circuitTime - .1f), Is.EqualTo(0).Within(1e-3f), "no circuits before they light up");
            Assert.That(At("prog", stage.coreInTime), Is.GreaterThan(1), "the circuits have run round the statue when the core sinks in");
            Assert.That(At("p_scale", stage.forgeTime - .05f), Is.EqualTo(0).Within(1e-3f), "no paddle before the forge");
            Assert.That(At("p_scale", stage.feedTime), Is.EqualTo(1).Within(.05f));
            Assert.That(At("rev_black", stage.closeTime), Is.EqualTo(1).Within(1e-3f), "a jet-black paddle without pattern");
            Assert.That(At("rev_k18", 18.2f), Is.LessThan(0), "K18 not yet written");
            Assert.That(At("rev_k18", 19.9f), Is.GreaterThan(1), "K18 written as the camera passes");
            Assert.That(At("rev_wrap", stage.gripTime - .1f), Is.LessThan(0));
            Assert.That(At("rev_wrap", stage.fTime), Is.GreaterThan(1), "the grip wound by the energies");
            Assert.That(At("rev_F", stage.fTime - .05f), Is.LessThan(0));
            Assert.That(At("rev_F", stage.pTime), Is.GreaterThan(1), "F stamped first");
            Assert.That(At("rev_T", stage.tTime + .3f), Is.GreaterThan(1), "then P, then T");
            Assert.That(At("rev_black", data.length), Is.EqualTo(0).Within(1e-3f), "the finished paddle at the end");
        }

        [Test]
        public void TheCameraFliesToTheEyesAndEndsOnTheShopView()
        {
            var eyes = (stage.eyeLeft + stage.eyeRight) / 2;
            Assert.That(Vector3.Distance(Eye(stage.eyesTime + .6f), eyes), Is.LessThan(.6f), "close to the toad's eyes");
            Assert.That(Vector3.Distance(Eye(stage.backTime + .8f), Eye(.2f)), Is.LessThan(.25f * Vector3.Distance(Eye(stage.eyesTime + .6f), Eye(.2f))),
                "back to the first shot");
            Assert.That(Vector3.Distance(Look(stage.closeTime + .3f), new Vector3(0, data.paddleCentre, 0)), Is.LessThan(.3f), "the close-up on the paddle");
            Assert.That(Look(19).y, Is.GreaterThan(Look(stage.gripTime + .8f).y), "from the head down to the grip");
            var view = (Eye(data.length) - Look(data.length)).normalized;
            Assert.That(Vector3.Angle(view, PaddlePreviewRoom.ViewDirection), Is.LessThan(1), "the shop's own view");
            Assert.That(Look(data.length).y, Is.EqualTo(data.paddleCentre).Within(.06f));
            float h = PaddlePreviewRoom.HalfSize;
            var end = Eye(data.length);
            Assert.That(Mathf.Abs(end.x) < h && Mathf.Abs(end.z) < h, "the final camera is inside the room");
            // hard cuts: the frame after the cut is the new shot, not a slide between the two
            foreach (var cut in new[] { stage.mediumTime, stage.closeTime, stage.swapTime })
                Assert.That(Vector3.Distance(Eye(cut - .002f), Eye(cut - .03f)), Is.LessThan(.05f), "the camera holds until the cut at " + cut);
        }

        [Test]
        public void TheHallHasNinePairsOfTorchesBeforeTheThrone()
        {
            Assert.That(stage.torches, Has.Length.EqualTo(18));
            Assert.That(stage.torchLights, Has.Length.EqualTo(18));
            Assert.That(stage.torchSide.Count(s => s < 0), Is.EqualTo(9), "nine on the left");
            Assert.That(stage.torchSide.Count(s => s > 0), Is.EqualTo(9), "nine on the right");
            for (int k = 0; k < 9; k++)
                Assert.That(stage.torchPair.Count(p => p == k), Is.EqualTo(2), "pair " + k + " burns on both sides");
            for (int i = 0; i < 18; i++)
                Assert.That(Mathf.Sign(stage.torches[i].x), Is.EqualTo(Mathf.Sign(stage.torchSide[i])), "torch " + i + " on its side of the way");
            // the nearest pair lights first, the way leads to the throne at its end
            var first = stage.torches.Where((p, i) => stage.torchPair[i] == 0).Average(p => p.z);
            var last = stage.torches.Where((p, i) => stage.torchPair[i] == 8).Average(p => p.z);
            Assert.That(last, Is.GreaterThan(first));
            Assert.That(stage.seat.z, Is.GreaterThan(stage.torches.Max(p => p.z) - .2f), "the toad on its throne at the end of the way");
            Assert.That(stage.seat.x, Is.EqualTo(0).Within(.01f), "in the middle");
            Assert.That(stage.eyeLeft.x, Is.LessThan(0));
            Assert.That(stage.eyeRight.x, Is.GreaterThan(0));
            Assert.That(stage.padLights, Has.Length.EqualTo(stage.padColors.Length).And.Length.EqualTo(stage.padPower.Length));
        }

        [Test]
        public void TheTombAndTheStatueAreCompleteAndInBudget()
        {
            var meshes = new[] { stage.floorMesh, stage.masonryMesh, stage.rockMesh, stage.mossMesh, stage.leafMesh, stage.ironMesh, stage.circuitMesh, stage.statueMesh };
            Assert.That(meshes, Has.All.Not.Null);
            long tris = meshes.Sum(m => (long)m.GetIndexCount(0) / 3);
            Assert.That(tris, Is.InRange(80000, 130000), "tomb and statue triangles");
            Assert.That(stage.statueMesh.GetIndexCount(0) / 3, Is.LessThanOrEqualTo(60000), "the shell of the statue");
            Assert.That(stage.rockMesh.GetIndexCount(0) / 3, Is.LessThanOrEqualTo(26000), "throne and blocks");
            Assert.IsTrue(stage.statueMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), "shard id and occlusion per vertex");
            Assert.IsTrue(stage.circuitMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0), "the order the light runs along the traces");
            foreach (var m in meshes)
                Assert.IsFalse(m.isReadable, m.name + " stays on the GPU only");
            Assert.That(stage.shardCentre, Has.Length.EqualTo(64));
            Assert.IsTrue(stage.shardAxis.Count(a => a.w < 0) >= 2, "the eyeballs turn to light");
            var materials = new[] { stage.floorMaterial, stage.masonryMaterial, stage.rockMaterial, stage.mossMaterial, stage.leafMaterial, stage.ironMaterial,
                stage.statueMaterial, stage.circuitMaterial, stage.spriteMaterial, stage.flameMaterial, stage.energyMaterial, stage.coverMaterial };
            Assert.That(materials, Has.All.Not.Null);
            foreach (var m in materials.Concat(stage.toadMaterials))
            {
                Assert.That(m.shader.name, Does.StartWith("PickleVerse/VFX/K18"), m.name);
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(m.shader), m.name + ": " + m.shader.name + " compiles");
            }
            Assert.IsTrue(stage.statueMaterial.IsKeywordEnabled("_K18_STATUE"), "shards fly on the GPU");
            Assert.IsTrue(stage.ironMaterial.IsKeywordEnabled("_K18_FLAT"));
            Assert.IsTrue(stage.circuitMaterial.IsKeywordEnabled("_K18_CIRCUIT"));
            Assert.IsNotNull(stage.rockMaterial.GetTexture("_BaseMap"));
            Assert.IsNotNull(stage.rockMaterial.GetTexture("_MossMap"), "moss on the stone");
            Assert.IsNotNull(stage.flameMaterial.GetTexture("_BaseMap"), "the flame flipbook");
        }

        [Test]
        public void TheLivingToadIsRiggedAndAnimated()
        {
            var toad = stage.toadMesh;
            Assert.IsNotNull(toad);
            Assert.That(toad.GetIndexCount(0) / 3 + toad.GetIndexCount(1) / 3 + toad.GetIndexCount(2) / 3 + toad.GetIndexCount(3) / 3, Is.InRange(15000, 30000));
            Assert.That(toad.subMeshCount, Is.EqualTo(4), "body, eyes, headband lettering, shirt logo");
            Assert.That(stage.toadMaterials, Has.Length.EqualTo(4));
            Assert.That(stage.boneNames, Has.Length.EqualTo(11));
            Assert.That(toad.bindposes, Has.Length.EqualTo(stage.boneNames.Length));
            Assert.That(stage.boneParents.Count(p => p < 0), Is.EqualTo(1), "one root");
            Assert.IsTrue(toad.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight), "skinned");
            Assert.IsTrue(toad.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2), "rest position for the eyes and the dissolve");
            Assert.IsFalse(toad.isReadable);
            Assert.IsNotNull(stage.toadClip);
            Assert.IsFalse(stage.toadClip.legacy, "played by an Animator");
            Assert.That(stage.toadClipStart, Is.EqualTo(stage.breakTime - .1f).Within(.02f), "from the break");
            Assert.That(stage.toadClipStart + stage.toadClip.length, Is.GreaterThan(stage.closeTime), "to the close-up");
            Assert.That(stage.toadScale, Is.InRange(.1f, .5f));
        }

        [Test]
        public void PlaysTheWholeRevealAndHandsTheRoomBack()
        {
            Play(false, out string report);
            Debug.Log("[K18 reveal] " + report);
        }

        [Test]
        public void PhonesPlayALighterReveal()
        {
            MobileRenderPolicy.Preview = true;
            Play(true, out string report);
            Debug.Log("[K18 reveal, phone] " + report);
        }

        void Play(bool phone, out string report)
        {
            var studio = new GameObject("Studio");
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(studio.transform, false);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetParent(studio.transform, false);
            camera.transform.localPosition = new Vector3(2.5f, .3f, -6.5f);
            camera.nearClipPlane = .3f;
            camera.farClipPlane = 1000;
            var preview = studio.AddComponent<PaddlePreview>();
            preview.pivot = pivot;
            preview.previewCamera = camera;
            var paddle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paddle.transform.SetParent(pivot, false);
            preview.models = new[] { paddle };
            var block = new MaterialPropertyBlock();
            try
            {
                var reveal = studio.AddComponent<K18Reveal>();
                reveal.Play(preview, data);
                Assert.IsTrue(reveal.Running);
                Assert.IsTrue(MusicHold.IsHeld, "the background music pauses for the reveal's own sound");
                Assert.That(reveal.Lite, Is.EqualTo(phone));
                var room = studio.GetComponentInChildren<PaddlePreviewRoom>(true).GetComponent<Renderer>();
                Assert.IsFalse(room.enabled, "the tomb instead of the room");
                var hall = studio.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Hall");
                Assert.That(hall.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.name == "Moss"), Is.EqualTo(!phone), "phones skip the moss cards");
                var paddleRenderer = paddle.GetComponent<Renderer>();
                int most = 0;
                bool paddleHidden = false, paddleBlack = false, paddleDone = false, roomBack = false, toadSeen = false, torchesLit = false;
                float notFinite = -1;
                long allocated = 0;
                var watch = new System.Diagnostics.Stopwatch();
                for (int frame = 0; frame < 60 * 26 && reveal.Running; frame++)
                {
                    long before = System.GC.GetAllocatedBytesForCurrentThread();
                    watch.Start();
                    reveal.Advance(1 / 60f);
                    watch.Stop();
                    if (frame > 5)
                        allocated += System.GC.GetAllocatedBytesForCurrentThread() - before;
                    if (!reveal.Running)
                        break;
                    float t = reveal.Time;
                    most = Mathf.Max(most, reveal.SpriteCount);
                    if (notFinite < 0 && !reveal.LightsAreFinite)
                        notFinite = t;
                    if (t > .1f && t < stage.forgeTime - .1f)
                        paddleHidden |= !paddleRenderer.enabled;
                    paddleRenderer.GetPropertyBlock(block);
                    if (t > stage.feedTime && t < stage.closeTime)
                        paddleBlack |= paddleRenderer.enabled && block.GetVector("_K18RevC").y > .99f;
                    if (t > stage.tTime + .4f && t < stage.swapTime)
                        paddleDone |= block.GetVector("_K18RevA").w > 1 && block.GetVector("_K18RevB").y > 1 && block.GetVector("_K18RevC").x > 1;
                    if (t > stage.breakTime + 1 && t < stage.forgeTime)
                        toadSeen |= studio.GetComponentInChildren<SkinnedMeshRenderer>(false) != null;
                    if (t > stage.torchTimes[8] + .3f && t < stage.flyTime)
                        torchesLit |= reveal.SpriteCount > 18 * 3;
                    roomBack |= reveal.Swapped && room.enabled;
                }
                Assert.IsFalse(reveal.Running, "it ends by itself after 25 s");
                Assert.IsFalse(MusicHold.IsHeld, "the background music resumes when the intro is over");
                Assert.That(notFinite, Is.LessThan(0), "every light of every frame is a finite number (a NaN would bloom over the screen)");
                Assert.IsTrue(paddleHidden, "the paddle is not there before the forge");
                Assert.IsTrue(torchesLit, "eighteen torches burn");
                Assert.IsTrue(toadSeen, "the living toad after the break");
                Assert.IsTrue(paddleBlack, "a jet-black paddle is forged");
                Assert.IsTrue(paddleDone, "circuits, K18, the grip and F P T revealed on the paddle");
                Assert.IsTrue(roomBack, "the grid room is back at the end");
                Assert.That(most, Is.InRange(200, K18Reveal.SpriteCapacity), "plenty of light, within the mesh");
                Assert.That(allocated, Is.LessThan(64 * 1024), "next to nothing allocated while it plays");
                double ms = watch.Elapsed.TotalMilliseconds / (60 * 25);
                Assert.That(ms, Is.LessThan(12), "CPU per frame (ms, editor)");
                Assert.IsTrue(room.enabled && paddleRenderer.enabled);
                Assert.That(camera.nearClipPlane, Is.EqualTo(.3f).Within(1e-4f), "the camera is handed back as it was");
                Assert.That(camera.farClipPlane, Is.EqualTo(1000).Within(1e-3f));
                Assert.That(pivot.localScale, Is.EqualTo(Vector3.one));
                Assert.That(pivot.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(studio.GetComponentInChildren<UnityEngine.Rendering.Volume>(true).weight, Is.EqualTo(0), "bloom and depth of field only during the reveal");
                Assert.IsFalse(Shader.IsKeywordEnabled(K18Reveal.LiteKeyword), "the phones' lighter tomb shading is switched off with the reveal");
                Assert.AreEqual(PickleVerse.Settings.MobileRenderPolicy.Enabled ? Mathf.Min(1, PickleVerse.Settings.GameSettings.Current.renderScale) : PickleVerse.Settings.GameSettings.Current.renderScale, reveal.BudgetScale, 1e-4f,
                    "a PC draws the tomb at the sharpness the player chose; a phone at most at the screen's own resolution");
                report = string.Format("{0:0.00} ms CPU per frame, at most {1} light quads, {2} bytes allocated", ms, most, allocated);
            }
            finally
            {
                Object.DestroyImmediate(studio);
            }
        }

        [Test]
        public void SkippingHandsTheRoomBackAtOnce()
        {
            var studio = new GameObject("Studio");
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(studio.transform, false);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetParent(studio.transform, false);
            camera.nearClipPlane = .3f;
            var preview = studio.AddComponent<PaddlePreview>();
            preview.pivot = pivot;
            preview.previewCamera = camera;
            var paddle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paddle.transform.SetParent(pivot, false);
            preview.models = new[] { paddle };
            try
            {
                var reveal = studio.AddComponent<K18Reveal>();
                reveal.Play(preview, data);
                for (int frame = 0; frame < 60 * 13; frame++)
                    reveal.Advance(1 / 60f);
                Assert.IsTrue(reveal.Running);
                Assert.IsTrue(MusicHold.IsHeld);
                reveal.Skip();
                Assert.IsFalse(reveal.Running);
                Assert.IsFalse(MusicHold.IsHeld, "skipping brings the music back at once");
                Assert.IsTrue(studio.GetComponentInChildren<PaddlePreviewRoom>(true).GetComponent<Renderer>().enabled, "the room is back");
                Assert.IsTrue(paddle.GetComponent<Renderer>().enabled, "the paddle is shown");
                Assert.That(camera.nearClipPlane, Is.EqualTo(.3f).Within(1e-4f));
                Assert.IsNull(studio.GetComponentInChildren<SkinnedMeshRenderer>(false), "the hall and the toad are gone");
            }
            finally
            {
                Object.DestroyImmediate(studio);
            }
        }

        [Test]
        public void TheUsersSoundPlaysTheWholeReveal()
        {
            Assert.That(data.sounds, Has.Length.EqualTo(1));
            var cue = data.sounds[0];
            Assert.That(cue.clip, Is.Not.Null);
            Assert.That(cue.clip.name, Is.EqualTo("SFX_K18_Intro"));
            Assert.That(cue.time, Is.EqualTo(0));
            Assert.That(cue.clip.length, Is.EqualTo(data.length).Within(.6f), "made for the 25 s reveal");
            Assert.That(cue.clip.channels, Is.EqualTo(2), "kept in stereo");
        }

        [Test]
        public void ThePaddleTurnsToTheCameraAndWearsTheK18Shader()
        {
            Assert.That(stage.yaw, Is.EqualTo(15 * Mathf.Deg2Rad).Within(1e-3f));
            Assert.That(data.paddleCentre, Is.EqualTo(PaddlePreviewRoom.FloorBelowCentre).Within(1e-3f), "the paddle floats where the shop shows it");
            var shader = Shader.Find("PickleVerse/Paddle/K18");
            Assert.That(shader, Is.Not.Null);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
        }
    }
}
