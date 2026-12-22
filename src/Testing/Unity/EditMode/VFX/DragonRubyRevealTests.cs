// Mục đích tệp: kiểm thử màn trình diễn Dragon Ruby "Hỏa Long Xuất Thế" (phim, âm thanh của người dùng, nối sang vợt thật, bỏ qua).
// Nhóm chức năng: kiểm thử tự động EditMode. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.IO;
using System.Linq;
using NUnit.Framework;
using PickleVerse.Audio;
using PickleVerse.Settings;
using PickleVerse.Shop;
using PickleVerse.VFX;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PickleVerse.Tests.VFX
{
    /// <summary>The Dragon Ruby reveal: a film at 60 pictures a second with the user's sound that ends on the real paddle in the real room.</summary>
    public sealed class DragonRubyRevealTests
    {
        const string Film = "Assets/VFX/PaddleSkins/DragonRuby/Reveal/Film/PKV_DragonRuby_Reveal.mp4";
        SkinRevealData data;

        [SetUp]
        public void Load()
        {
            data = SkinReveal.Load("paddle.dragonruby");
            Assert.That(data, Is.Not.Null, "Resources/VFX/Reveals/paddle.dragonruby is missing (PickleVerse/VFX/Build Dragon Ruby reveal).");
        }

        [Test]
        public void TheStoryRunsInOrder()
        {
            Assert.That(data.kind, Is.EqualTo(RevealKind.DragonRuby));
            Assert.That(SkinReveal.PlayerFor(data.kind), Is.EqualTo(typeof(DragonRubyReveal)));
            foreach (var name in SkinReveal.ChannelsOf(data.kind))
                Assert.That(data.Curve(name), Is.Not.Null.And.Property("length").GreaterThan(1), name);
            var film = data.film;
            Assert.That(data.length, Is.EqualTo(29.5f).Within(.01f));
            Assert.That(new[] { 0, film.floorBreaks, data.roarTime, film.paddleRises, data.entryTime, data.manifestTime, film.blast, film.room, film.fadeFrom, film.fadeTo, data.length },
                Is.Ordered.Ascending, "the floor breaks, the dragon roars, the black paddle rises, the dragon goes in, the blast, the room");
            Assert.That(film.fadeTo, Is.LessThanOrEqualTo(data.length - data.handBack + 1e-3f), "the real paddle is there before the camera moves to the usual view");
            Assert.That(film.fadeTo - film.fadeFrom, Is.InRange(.2f, .8f));
        }

        [Test]
        public void TheFilmIsSharpSmoothAndLightEnoughToShip()
        {
            Assert.That(data.film.material, Is.Not.Null);
            Assert.That(data.film.material.shader.name, Is.EqualTo("PickleVerse/VFX/Reveal Film"));
            Assert.IsFalse(ShaderUtil.ShaderHasError(data.film.material.shader));
            Assert.That(data.film.material.passCount, Is.EqualTo(1), "one pass over the finished frame");
            var file = new FileInfo(Path.Combine(Application.dataPath, "..", Film));
            Assert.IsTrue(file.Exists, Film);
            Assert.That(file.Length, Is.InRange(10L << 20, 50L << 20), "GitHub warns above 50 MB");
            // the Linux editor of the CI imports no H.264 films: there the file is all there is to check
            if (Application.platform == RuntimePlatform.LinuxEditor)
                return;
            var clip = data.film.clip;
            Assert.That(clip, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(clip), Is.EqualTo(Film));
            Assert.That(new[] { clip.width, clip.height }, Is.EqualTo(new[] { 1920u, 1080u }));
            Assert.That(clip.frameRate, Is.EqualTo(60).Within(.01));
            Assert.That(clip.length, Is.EqualTo(data.length).Within(.02));
            Assert.That(clip.audioTrackCount, Is.EqualTo(0), "the sound is a cue, at the effects volume");
        }

        [Test]
        public void TheUsersSoundPlaysTheWholeReveal()
        {
            Assert.That(data.sounds, Has.Length.EqualTo(1));
            var cue = data.sounds[0];
            Assert.That(cue.clip, Is.Not.Null);
            Assert.That(cue.clip.name, Is.EqualTo("SFX_DragonRuby_Reveal"));
            Assert.That(cue.time, Is.EqualTo(0));
            Assert.That(cue.volume, Is.EqualTo(1));
            Assert.That(cue.clip.length, Is.EqualTo(data.length).Within(.05f), "made for this film");
            Assert.That(cue.clip.channels, Is.EqualTo(2), "kept in stereo");
        }

        [Test]
        public void TheLastShotStandsWhereTheRealCameraStands()
        {
            float h = PaddlePreviewRoom.HalfSize - .05f;
            for (float t = data.film.fadeFrom; t <= data.length; t += .02f)
            {
                var eye = new Vector3(data.camera[0].Evaluate(t), data.camera[1].Evaluate(t), data.camera[2].Evaluate(t));
                var look = new Vector3(data.camera[3].Evaluate(t), data.camera[4].Evaluate(t), data.camera[5].Evaluate(t));
                Assert.That(Mathf.Abs(eye.x) < h && Mathf.Abs(eye.z) < h && eye.y > .1f && eye.y < PaddlePreviewRoom.Height, "t = " + t + " eye " + eye);
                Assert.That(Vector3.Angle(eye - look, PaddlePreviewRoom.ViewDirection), Is.LessThan(1), "the shop's own direction at " + t);
                Assert.That(look.y, Is.EqualTo(data.paddleCentre).Within(.06f));
            }
            Assert.That(data.paddleCentre, Is.EqualTo(PaddlePreviewRoom.FloorBelowCentre).Within(1e-3f), "the film's paddle floats where the real one does");
            // the paddle turns steadily: no jump in the angle where the film ends or at the end
            var yaw = data.Curve("yaw");
            for (float t = data.film.fadeFrom; t < data.length - .02f; t += .02f)
                Assert.That(Mathf.Abs(yaw.Evaluate(t + .02f) - yaw.Evaluate(t)) * Mathf.Rad2Deg / .02f, Is.LessThan(25), "degrees a second at " + t);
        }

        [Test]
        public void TheFilmFillsEveryScreenWithoutBeingStretched()
        {
            foreach (var aspect in new[] { 4f / 3, 1.6f, 16f / 9, 2, 20f / 9, 21f / 9 })
            {
                var fit = DragonRubyReveal.Fit(aspect);
                Assert.That(Mathf.Max(fit.x, fit.y), Is.EqualTo(1).Within(1e-4f), "as much of the picture as fits at " + aspect);
                Assert.That(Mathf.Min(fit.x, fit.y), Is.GreaterThan(.7f), "at " + aspect);
                Assert.That(fit.x * 16 / 9 / fit.y, Is.EqualTo(aspect).Within(1e-3f), "round things stay round at " + aspect);
            }
        }

        [Test]
        public void PlaysTheWholeFilmThenShowsTheRealPaddle()
        {
            var rig = new Rig();
            try
            {
                var reveal = rig.studio.AddComponent<DragonRubyReveal>();
                reveal.Play(rig.preview, data);
                Assert.IsTrue(reveal.Running);
                Assert.IsTrue(MusicHold.IsHeld, "the background music pauses for the reveal's own sound");
                var post = rig.camera.GetUniversalAdditionalCameraData();
                var room = rig.studio.GetComponentInChildren<PaddlePreviewRoom>(true).GetComponent<Renderer>();
                long allocated = 0;
                bool filmAlone = true, dissolve = true, real = true;
                for (int frame = 0; frame < 60 * 31 && reveal.Running; frame++)
                {
                    long before = System.GC.GetAllocatedBytesForCurrentThread();
                    reveal.Advance(1 / 60f);
                    if (frame > 5)
                        allocated += System.GC.GetAllocatedBytesForCurrentThread() - before;
                    if (!reveal.Running)
                        break;
                    float t = reveal.Time;
                    if (t < data.film.fadeFrom - .02f)
                        filmAlone &= reveal.FilmShown && !room.enabled && !rig.paddle.enabled && !post.renderPostProcessing;
                    else if (t > data.film.fadeFrom + .02f && t < data.film.fadeTo - .02f)
                        dissolve &= reveal.FilmShown && room.enabled && rig.paddle.enabled && post.renderPostProcessing;
                    else if (t > data.film.fadeTo + .02f)
                        real &= !reveal.FilmShown && room.enabled && rig.paddle.enabled && post.renderPostProcessing;
                }
                Assert.IsFalse(reveal.Running, "it ends by itself after the film");
                Assert.IsTrue(filmAlone, "only the film is drawn while it plays, without the room's grading");
                Assert.IsTrue(dissolve, "the graded room under the film while it dissolves");
                Assert.IsTrue(real, "then the real room and paddle");
                Assert.IsFalse(MusicHold.IsHeld, "the background music resumes when the film is over");
                Assert.That(allocated, Is.LessThan(16 * 1024), "next to nothing allocated while it plays");
                rig.AssertHandedBack();
                Assert.That(Mathf.DeltaAngle(rig.preview.yaw, -data.Curve("yaw").Evaluate(data.length) * Mathf.Rad2Deg), Is.EqualTo(0).Within(.5f), "the paddle goes on turning from where the film left it");
            }
            finally
            {
                Object.DestroyImmediate(rig.studio);
            }
        }

        [TestCase(1f), TestCase(12f), TestCase(28.4f), TestCase(29f)]
        public void SkippingShowsTheRealPaddleAtOnce(float at)
        {
            var rig = new Rig();
            try
            {
                var reveal = rig.studio.AddComponent<DragonRubyReveal>();
                reveal.Play(rig.preview, data);
                while (reveal.Running && reveal.Time < at)
                    reveal.Advance(1 / 60f);
                Assert.IsTrue(reveal.Running);
                reveal.Skip();
                Assert.IsFalse(reveal.Running);
                Assert.IsFalse(reveal.FilmShown);
                Assert.IsFalse(MusicHold.IsHeld, "skipping brings the music back at once");
                rig.AssertHandedBack();
                // and it can be watched again
                reveal.Play(rig.preview, data);
                reveal.Advance(1 / 60f);
                reveal.Advance(1 / 60f);
                Assert.IsTrue(reveal.Running && reveal.FilmShown);
                reveal.Stop();
                rig.AssertHandedBack();
            }
            finally
            {
                Object.DestroyImmediate(rig.studio);
            }
        }

        /// <summary>A preview studio with a paddle, as in the Shop.</summary>
        sealed class Rig
        {
            public readonly GameObject studio = new GameObject("Studio");
            public readonly PaddlePreview preview;
            public readonly Camera camera;
            public readonly Renderer paddle;

            public Rig()
            {
                var pivot = new GameObject("Pivot").transform;
                pivot.SetParent(studio.transform, false);
                camera = new GameObject("Camera").AddComponent<Camera>();
                camera.enabled = false;
                camera.transform.SetParent(studio.transform, false);
                camera.transform.localPosition = new Vector3(2.5f, .3f, -6.5f);
                camera.fieldOfView = 34;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                camera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                preview = studio.AddComponent<PaddlePreview>();
                preview.pivot = pivot;
                preview.previewCamera = camera;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(pivot, false);
                paddle = cube.GetComponent<Renderer>();
                preview.models = new[] { cube };
            }

            public void AssertHandedBack()
            {
                Assert.IsTrue(studio.GetComponentInChildren<PaddlePreviewRoom>(true).GetComponent<Renderer>().enabled, "the room is back");
                Assert.IsTrue(paddle.enabled, "the paddle is shown");
                var post = camera.GetUniversalAdditionalCameraData();
                Assert.IsTrue(post.renderPostProcessing, "the room's grading is back");
                Assert.That(post.antialiasing, Is.EqualTo(AntialiasingMode.SubpixelMorphologicalAntiAliasing));
                Assert.That(camera.fieldOfView, Is.EqualTo(34).Within(1e-3f));
                Assert.That(preview.pivot.localPosition, Is.EqualTo(Vector3.zero));
                Assert.IsFalse(preview.Directed, "the player turns the paddle again");
                Assert.IsFalse(studio.GetComponentInChildren<DragonRubyReveal>(true).FilmShown, "the film is off the screen");
            }
        }
    }
}
