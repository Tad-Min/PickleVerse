// Mục đích tệp: kiểm thử màn trình diễn Sakura khi mở xem vợt (dữ liệu, cảnh quay, cảnh vật, cánh hoa, âm thanh).
// Nhóm chức năng: kiểm thử tự động EditMode. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Linq;
using NUnit.Framework;
using PickleVerse.Shop;
using PickleVerse.VFX;
using UnityEngine;

namespace PickleVerse.Tests.VFX
{
    /// <summary>The Sakura reveal: complete, in story order, its shots end on the shop view, its land and petals light enough to ship.</summary>
    public sealed class SakuraRevealTests
    {
        const string Id = "paddle.sakura";
        SkinRevealData data;
        SakuraStage stage;

        [SetUp]
        public void Load()
        {
            data = SkinReveal.Load(Id);
            Assert.That(data, Is.Not.Null, "Resources/VFX/Reveals/" + Id + " is missing (PickleVerse/VFX/Build Sakura reveal).");
            stage = data.sakura;
        }

        [Test]
        public void PlaysTheSakuraReveal()
        {
            Assert.That(data.kind, Is.EqualTo(RevealKind.Sakura));
            Assert.That(SkinReveal.PlayerFor(RevealKind.Sakura), Is.EqualTo(typeof(SakuraReveal)));
            foreach (var name in SkinReveal.ChannelsOf(RevealKind.Sakura))
                Assert.That(data.Curve(name), Is.Not.Null.And.Property("length").GreaterThan(1), name);
        }

        [Test]
        public void TheStoryRunsInOrder()
        {
            Assert.That(data.length, Is.EqualTo(12).Within(.01f));
            var times = new[] { 0, stage.gatherTime, stage.stormTime, stage.eyeTime, stage.burstTime, stage.calmTime, stage.swapTime, data.length };
            for (int i = 1; i < times.Length; i++)
                Assert.That(times[i], Is.GreaterThan(times[i - 1]), "moment " + i);
            // the tree sheds from the first frame; the paddle only appears in the eye of the storm
            Assert.That(data.Curve("release").Evaluate(0), Is.GreaterThan(10), "petals fall from the start");
            Assert.That(data.Curve("grow").Evaluate(stage.eyeTime - .1f), Is.EqualTo(0).Within(1e-3f));
            Assert.That(data.Curve("grow").Evaluate(stage.burstTime), Is.EqualTo(1).Within(1e-3f));
            Assert.That(data.Curve("vortex").Evaluate((stage.stormTime + stage.eyeTime) / 2), Is.EqualTo(1).Within(1e-3f));
            Assert.That(data.Curve("vortex").Evaluate(stage.calmTime), Is.EqualTo(0).Within(1e-3f), "the whirlwind is gone after the burst");
            Assert.That(data.Curve("sweep").Evaluate(stage.swapTime), Is.GreaterThan(1000), "the gust covers the lens when the room comes back");
        }

        [Test]
        public void NineShotsCoverTheRevealAndEndOnTheShopView()
        {
            var shots = stage.shots;
            Assert.That(shots, Has.Length.EqualTo(9));
            Assert.That(shots[0].start, Is.EqualTo(0));
            Assert.That(shots[shots.Length - 1].end, Is.EqualTo(data.length).Within(1e-3f));
            for (int i = 0; i < shots.Length; i++)
            {
                if (i > 0)
                    Assert.That(shots[i].start, Is.EqualTo(shots[i - 1].end).Within(1e-4f), "shot " + i + " follows the last");
                Assert.That(shots[i].lens, Is.InRange(20, 60), "shot " + i);
                Assert.That(shots[i].eyeFrom.y, Is.GreaterThan(.15f), "shot " + i + " above the grass");
            }
            Assert.That(shots.Count(s => s.lens >= 40), Is.GreaterThanOrEqualTo(2), "close-ups");
            Assert.That(shots.Count(s => s.lens <= 26), Is.GreaterThanOrEqualTo(3), "wide shots");
            // the last shot hands back to the 3/4 view of the grid room
            var last = shots[shots.Length - 1];
            var view = (last.eyeTo - last.targetTo).normalized;
            Assert.That(Vector3.Angle(view, PaddlePreviewRoom.ViewDirection), Is.LessThan(1), "the shop's own view");
            Assert.That(last.targetTo.y, Is.EqualTo(data.paddleCentre).Within(.06f));
            Assert.That(stage.swapTime, Is.GreaterThan(last.start), "the room is back during the last shot");
            float h = PaddlePreviewRoom.HalfSize;
            Assert.That(Mathf.Abs(last.eyeTo.x) < h && Mathf.Abs(last.eyeTo.z) < h, "the final camera is inside the room");
        }

        [Test]
        public void TheLandIsCompleteAndInBudget()
        {
            var meshes = new[] { stage.rockMesh, stage.woodMesh, stage.flowerMesh, stage.heroMesh, stage.massMesh }.Concat(stage.mountainMeshes).ToArray();
            Assert.That(meshes, Has.All.Not.Null);
            Assert.That(stage.mountainMeshes, Has.Length.EqualTo(4));
            long tris = meshes.Sum(m => (long)m.GetIndexCount(0) / 3);
            Assert.That(tris, Is.InRange(60000, 160000), "land triangles");
            Assert.That(stage.rockMesh.GetIndexCount(0) / 3, Is.LessThanOrEqualTo(8000), "the outcrop is baked onto a light mesh");
            Assert.IsTrue(stage.rockMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent), "normal-mapped rock");
            Assert.IsTrue(stage.woodMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent), "normal-mapped bark");
            Assert.IsTrue(stage.woodMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), "moss at the foot");
            foreach (var m in meshes)
                Assert.IsFalse(m.isReadable, m.name + " stays on the GPU only");
            var materials = new[] { stage.rockMaterial, stage.woodMaterial, stage.flowerMaterial, stage.blossomMaterial, stage.mountainMaterial, stage.meadowMaterial,
                stage.grassMaterial, stage.skyMaterial, stage.petalMaterial, stage.ribbonMaterial };
            Assert.That(materials, Has.All.Not.Null);
            foreach (var m in materials)
            {
                Assert.That(m.shader.name, Does.StartWith("PickleVerse/VFX/Sakura"), m.name);
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(m.shader), m.name + ": " + m.shader.name + " compiles");
            }
            Assert.IsTrue(stage.rockMaterial.IsKeywordEnabled("_SK_ROCK") && stage.woodMaterial.IsKeywordEnabled("_SK_BARK") && stage.flowerMaterial.IsKeywordEnabled("_SK_CARD"));
            Assert.IsNotNull(stage.rockMaterial.GetTexture("_BaseMap"));
            Assert.IsNotNull(stage.woodMaterial.GetTexture("_BumpMap"));
            Assert.IsNotNull(stage.petalMaterial.GetTexture("_BaseMap"));
            Assert.That(stage.petalSources.Length, Is.InRange(1000, 6000));
            Assert.IsTrue(stage.petalSources.All(p => p.y > .8f && p.y < 7), "the petals leave from the crown");
            Assert.That(stage.sun.z, Is.GreaterThan(100), "the low sun far behind");
        }

        [Test]
        public void GrassIsMadeInCodeAndStaysLight()
        {
            var grass = SakuraLand.Grass(stage.grassAroundRock, stage.grassInFront, stage.rock);
            try
            {
                int blades = stage.grassAroundRock + stage.grassInFront;
                Assert.That(blades, Is.InRange(15000, 40000));
                Assert.That(grass.vertexCount, Is.EqualTo(blades * (SakuraLand.GrassSegments + 1) * 2));
                Assert.That(grass.GetIndexCount(0) / 3, Is.EqualTo(blades * SakuraLand.GrassSegments * 2));
                Assert.That(grass.bounds.Contains(new Vector3(0, .1f, 0)) && grass.bounds.Contains(new Vector3(stage.rock.x, .1f, stage.rock.z)), "round the paddle and the rock");
            }
            finally
            {
                Object.DestroyImmediate(grass);
            }
        }

        [Test]
        public void PetalsSwirlBurstAndStayWithinTheirMesh()
        {
            var petals = new SakuraPetals(500);
            try
            {
                var random = new System.Random(3);
                for (int i = 0; i < 600; i++)
                    petals.Add(random, new Vector3(1.5f, 1, 0), Vector3.zero, 5, .04f, SakuraPetals.Held);
                Assert.That(petals.Count, Is.EqualTo(500), "never more than the mesh holds");
                for (int i = 0; i < 120; i++)
                    petals.Step(1 / 60f, i / 60f, 0, 1, 5, 1, false, random);
                petals.Upload(new Vector3(0, 1, -3));
                Assert.That(petals.Count, Is.EqualTo(500));
                Assert.That(petals.Mesh.GetSubMesh(0).indexCount, Is.EqualTo(500 * 12));
                Assert.That(petals.Mesh.bounds.Contains(new Vector3(0, 1, 0)));
                // still turning round the stage axis close to the funnel's radius
                petals.Step(1 / 60f, 2, 0, 1, 5, 1, true, random);
                for (int i = 0; i < 400; i++)
                    petals.Step(1 / 60f, 2 + i / 60f, 0, 0, 5, 1, false, random);
                Assert.That(petals.Count, Is.LessThan(500), "blown out, they fall and fade on the meadow");
                for (int i = 0; i < 300; i++)
                    petals.Add(random, new Vector3(0, 2, 0), Vector3.zero, 5, .04f, SakuraPetals.Free);
                petals.Upload(new Vector3(0, 1, -3));
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 30; i++)
                {
                    petals.Step(1 / 60f, 10 + i / 60f, .5f, .5f, 5, 1, false, random);
                    petals.Upload(new Vector3(0, 1, -3));
                }
                Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1024), "nothing is allocated per frame");
                Assert.That(petals.Count, Is.EqualTo(300));
            }
            finally
            {
                petals.Dispose();
            }
        }

        [Test]
        public void PlaysTheWholeRevealAndHandsTheRoomBack()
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
            try
            {
                var reveal = studio.AddComponent<SakuraReveal>();
                reveal.Play(preview, data);
                Assert.IsTrue(reveal.Running);
                var room = studio.GetComponentInChildren<PaddlePreviewRoom>(true).GetComponent<Renderer>();
                Assert.IsFalse(room.enabled, "the land instead of the room");
                Assert.That(camera.farClipPlane, Is.GreaterThan(1000), "the far ranges and the sky are in view");
                int most = 0;
                bool paddleHidden = false, roomBack = false;
                long allocated = 0;
                var watch = new System.Diagnostics.Stopwatch();
                for (int frame = 0; frame < 60 * 13 && reveal.Running; frame++)
                {
                    long before = System.GC.GetAllocatedBytesForCurrentThread();
                    watch.Start();
                    reveal.Advance(1 / 60f);
                    watch.Stop();
                    if (frame > 5)
                        allocated += System.GC.GetAllocatedBytesForCurrentThread() - before;
                    if (!reveal.Running)
                        break;
                    most = Mathf.Max(most, reveal.Petals.Count);
                    if (reveal.Time < stage.eyeTime - .2f)
                        paddleHidden |= !paddle.GetComponent<Renderer>().enabled;
                    roomBack |= reveal.Swapped && room.enabled;
                }
                Assert.IsFalse(reveal.Running, "it ends by itself after 12 s");
                Assert.IsTrue(paddleHidden, "the paddle is not there before the eye of the storm");
                Assert.IsTrue(roomBack, "the grid room is back for the last shot");
                Assert.That(most, Is.InRange(1000, SakuraReveal.PetalCapacity), "a storm of petals, within the mesh");
                Assert.That(allocated, Is.LessThan(64 * 1024), "next to nothing allocated while it plays");
                Assert.That(watch.Elapsed.TotalMilliseconds / (60 * 12), Is.LessThan(12), "CPU per frame (ms, editor)");
                Assert.IsTrue(room.enabled && paddle.GetComponent<Renderer>().enabled);
                Assert.That(camera.nearClipPlane, Is.EqualTo(.3f).Within(1e-4f), "the camera is handed back as it was");
                Assert.That(camera.farClipPlane, Is.EqualTo(1000).Within(1e-3f));
                Assert.That(pivot.localScale, Is.EqualTo(Vector3.one));
                Assert.That(pivot.localPosition, Is.EqualTo(Vector3.zero));
                Debug.Log(string.Format("[Sakura reveal] {0:0.00} ms CPU per frame, at most {1} petals, {2} bytes allocated",
                    watch.Elapsed.TotalMilliseconds / (60 * 12), most, allocated));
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
            Assert.That(cue.clip.name, Is.EqualTo("SFX_Sakura_Intro"));
            Assert.That(cue.time, Is.EqualTo(0));
            Assert.That(cue.clip.length, Is.EqualTo(data.length).Within(.1f), "made for the 12 s reveal");
            Assert.That(cue.clip.channels, Is.EqualTo(2), "kept in stereo");
        }

        [Test]
        public void ThePaddleTurnsToTheCameraAndWearsTheSakuraShader()
        {
            Assert.That(stage.yaw, Is.EqualTo(15 * Mathf.Deg2Rad).Within(1e-3f));
            Assert.That(data.paddleCentre, Is.EqualTo(PaddlePreviewRoom.FloorBelowCentre).Within(1e-3f), "the paddle floats where the shop shows it");
            Assert.That(Shader.Find("PickleVerse/Paddle/Sakura"), Is.Not.Null);
        }
    }
}
