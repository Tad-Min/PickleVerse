// Mục đích tệp: kiểm thử dữ liệu màn trình diễn Blue Phoenix khi mở xem vợt trong Cửa hàng.
// Nhóm chức năng: kiểm thử tự động EditMode. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Linq;
using NUnit.Framework;
using PickleVerse.Shop;
using PickleVerse.VFX;
using UnityEngine;

namespace PickleVerse.Tests.VFX
{
    /// <summary>The baked Blue Phoenix reveal: complete, in order, inside the room, light enough to ship.</summary>
    public sealed class SkinRevealTests
    {
        const string skinId = "paddle.bluephoenix";
        const RevealKind kind = RevealKind.BluePhoenix;
        SkinRevealData data;

        [SetUp]
        public void Load()
        {
            data = SkinReveal.Load(skinId);
            Assert.That(data, Is.Not.Null, "Resources/VFX/Reveals/" + skinId + " is missing (PickleVerse/VFX/Build skin reveals).");
        }

        [Test]
        public void OnlyTheseSkinsHaveAReveal()
        {
            Assert.That(SkinReveal.Load("paddle.gemstone"), Is.Null);
            Assert.That(SkinReveal.Load(""), Is.Null);
            Assert.That(data.skinId, Is.EqualTo(skinId));
            Assert.That(data.kind, Is.EqualTo(kind));
            Assert.That(SkinReveal.PlayerFor(kind), Is.EqualTo(typeof(BluePhoenixReveal)));
        }

        [Test]
        public void EveryChannelAndAssetIsThere()
        {
            foreach (var name in SkinReveal.ChannelsOf(kind))
                Assert.That(data.Curve(name), Is.Not.Null.And.Property("length").GreaterThan(1), name);
            Assert.That(data.camera, Has.Length.EqualTo(6).And.All.Not.Null);
            Assert.That(data.spiritMesh, Is.Not.Null);
            Assert.That(new Object[] { data.spirit, data.flame, data.ember, data.spark, data.puff, data.glow, data.ring }, Has.All.Not.Null);
            Assert.That(data.flame.shader.name, Is.EqualTo("PickleVerse/VFX/Reveal Flame"));
            Assert.That(data.spirit.shader.name, Is.EqualTo("PickleVerse/VFX/Reveal Phoenix"));
            Assert.That(data.spirit.GetTexture("_MainTex"), Is.Not.Null, "the feather atlas");
            Assert.That(data.egg, Is.Not.Null);
            Assert.That(data.egg.shader.name, Is.EqualTo("PickleVerse/VFX/Reveal Egg"));
            Assert.That(data.blackFlame, Is.Not.Null);
            Assert.That(data.flame.GetFloat("_Blue"), Is.EqualTo(1), "blue fire");
            Assert.That(data.blackFlame.GetFloat("_Black"), Is.EqualTo(1), "black edges");
            Assert.That(data.smoke, Is.Not.Null);
        }

        [Test]
        public void TheStoryRunsInOrder()
        {
            Assert.That(data.roarTime, Is.LessThan(data.entryTime));
            Assert.That(data.entryTime, Is.LessThan(data.manifestTime));
            Assert.That(data.manifestTime + 1.5f, Is.LessThan(data.length));
            Assert.That(data.length, Is.EqualTo(10).Within(.01f));
            foreach (var t in data.shockTimes)
                Assert.That(t, Is.InRange(data.roarTime, data.roarTime + 1));
            // the room is dark for the show and white again at the end
            var room = data.Curve("room");
            Assert.That(room.Evaluate(0), Is.LessThan(.05f), "dark from the first frame");
            Assert.That(room.Evaluate(data.length), Is.EqualTo(1).Within(1e-3f));
            Assert.That(data.burstTime, Is.InRange(2, data.roarTime), "the egg bursts before the scream");
            Assert.That(data.beats, Has.Length.GreaterThan(4));
            Assert.That(data.beats.All(b => b.x < data.burstTime && b.y > 0 && b.y <= 1), "the heart beats inside the egg");
            // the paddle is not there while the phoenix flies, and forms as it dives in
            var form = data.Curve("form_r");
            Assert.That(form.Evaluate(data.roarTime), Is.LessThanOrEqualTo(0));
            Assert.That(form.Evaluate(data.entryTime), Is.GreaterThan(.4f));
        }

        [Test]
        public void TheHeadOnlyMovesForwardAndEntersTheFaceOnTime()
        {
            float previous = float.MinValue;
            for (float t = 0; t <= data.length; t += .01f)
            {
                float arc = data.head.Evaluate(t);
                Assert.That(arc, Is.GreaterThanOrEqualTo(previous - 1e-4f), "t = " + t);
                previous = arc;
            }
            Assert.That(data.head.Evaluate(data.entryTime), Is.EqualTo(data.entryArc).Within(.02f));
            Assert.That(data.head.Evaluate(data.burstTime), Is.EqualTo(data.floorArc).Within(.02f), "the head is at the egg when it bursts");
            Assert.That(data.head.Evaluate(data.entryTime + .35f), Is.GreaterThan(data.entryArc + data.bodyLength), "the tail is in the paddle");
        }

        [Test]
        public void PathFramesAreOrthonormal()
        {
            Assert.That(data.pathPosition.Length, Is.GreaterThan(300));
            for (int i = 0; i < data.pathPosition.Length; i++)
            {
                Vector3 f = data.pathForward[i], b = data.pathBack[i], s = data.pathSide[i];
                Assert.That(f.magnitude, Is.EqualTo(1).Within(.01f), "forward " + i);
                Assert.That(b.magnitude, Is.EqualTo(1).Within(.01f), "back " + i);
                Assert.That(Vector3.Dot(f, b), Is.EqualTo(0).Within(.02f), "forward.back " + i);
                Assert.That(Vector3.Dot(f, s), Is.EqualTo(0).Within(.02f), "forward.side " + i);
                Assert.That(Mathf.Abs(Vector3.Dot(Vector3.Cross(f, b), s)), Is.EqualTo(1).Within(.02f), "side " + i);
            }
        }

        [Test]
        public void TheFlightStaysAboveTheFloorAndInsideTheRoom()
        {
            float h = PaddlePreviewRoom.HalfSize - .1f;
            for (float arc = data.floorArc + .1f; arc <= data.entryArc; arc += .01f)
            {
                var p = data.PathPoint(arc, out _, out _, out _);
                Assert.That(p.y, Is.GreaterThan(.08f), "arc " + arc);
                Assert.That(Mathf.Abs(p.x) < h && Mathf.Abs(p.z) < h, "arc " + arc);
            }
            Assert.That(data.entryPoint.y, Is.EqualTo(data.paddleCentre - .206f + data.faceCentre).Within(.01f), "the head enters the face centre");
        }

        [Test]
        public void TheCameraNeverLeavesTheRoom()
        {
            float h = PaddlePreviewRoom.HalfSize - .05f;
            for (float t = 0; t <= data.length; t += .02f)
            {
                var eye = new Vector3(data.camera[0].Evaluate(t), data.camera[1].Evaluate(t), data.camera[2].Evaluate(t));
                Assert.That(Mathf.Abs(eye.x) < h && Mathf.Abs(eye.z) < h && eye.y > .1f && eye.y < PaddlePreviewRoom.Height, "t = " + t + " eye " + eye);
            }
            Assert.That(data.camera[0].length, Is.LessThan(160), "sampled cameras are thinned");
        }

        [Test]
        public void SoundsAreShortMonoAndInOrder()
        {
            var cues = data.sounds;
            Assert.That(cues, Has.Length.EqualTo(4));
            foreach (var cue in cues)
            {
                Assert.That(cue.clip, Is.Not.Null);
                Assert.That(cue.clip.channels, Is.EqualTo(1), cue.clip.name);
                Assert.That(cue.time, Is.InRange(0, data.length), cue.clip.name);
                Assert.That(cue.volume, Is.InRange(.1f, 1), cue.clip.name);
                Assert.That(cue.fadeTo, Is.GreaterThanOrEqualTo(cue.fadeFrom), cue.clip.name);
            }
            var fire = cues.Where(c => c.clip.name == "SFX_Reveal_Fire").ToArray();
            Assert.That(fire, Has.Length.EqualTo(2), "the column of fire, then the ring");
            Assert.That(fire[0].clip.length, Is.InRange(6.5f, 7.6f));
            var crack = cues.Single(c => c.clip.name == "SFX_BluePhoenix_EggCrack");
            var cry = cues.Single(c => c.clip.name == "SFX_BluePhoenix_Cry");
            Assert.That(crack.time, Is.LessThan(data.burstTime));
            Assert.That(crack.time + crack.clip.length, Is.GreaterThan(data.burstTime), "the crack lasts until the egg bursts");
            Assert.That(cry.time, Is.EqualTo(data.roarTime).Within(.05f), "the cry is the scream");
            Assert.That(crack.clip.length, Is.LessThan(2));
            Assert.That(cry.clip.length, Is.LessThan(2));
        }

        [Test]
        public void TheSpiritMeshStaysInBudget()
        {
            var mesh = data.spiritMesh;
            Assert.That(mesh.vertexCount, Is.LessThan(14000));
            Assert.That((long)mesh.GetIndexCount(0) / 3, Is.LessThan(24000));
            // straight, in spine metres: beak or nose at 0, tail tip behind
            Assert.That(mesh.bounds.min.x, Is.LessThan(.05f));
            Assert.That(mesh.bounds.max.x, Is.InRange(1.5f, 2.3f));
        }
    }
}
