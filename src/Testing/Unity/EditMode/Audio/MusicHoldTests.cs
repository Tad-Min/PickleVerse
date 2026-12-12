// Mục đích tệp: kiểm thử việc tạm dừng nhạc nền trong lúc màn trình diễn mở đầu của vợt phát âm thanh riêng.
// Nhóm chức năng: kiểm thử tự động EditMode.
using NUnit.Framework;
using PickleVerse.Audio;
using UnityEngine;

namespace PickleVerse.Tests
{
    /// <summary>The background music is silent while any owner holds it, and only then; it fades out quickly and back in gently.</summary>
    public sealed class MusicHoldTests
    {
        GameObject first, second;

        [SetUp]
        public void Create()
        {
            first = new GameObject("Reveal A");
            second = new GameObject("Reveal B");
        }

        [TearDown]
        public void Destroy()
        {
            MusicHold.Release(first);
            MusicHold.Release(second);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void TheMusicIsHeldUntilTheLastOwnerLetsGo()
        {
            Assert.IsFalse(MusicHold.IsHeld);
            MusicHold.Hold(first);
            MusicHold.Hold(first);
            MusicHold.Hold(second);
            Assert.IsTrue(MusicHold.IsHeld);
            MusicHold.Release(first);
            Assert.IsTrue(MusicHold.IsHeld, "the other reveal still plays");
            MusicHold.Release(second);
            Assert.IsFalse(MusicHold.IsHeld, "holding twice counts once");
            MusicHold.Release(second);
            Assert.IsFalse(MusicHold.IsHeld);
        }

        [Test]
        public void ADestroyedOwnerLetsGo()
        {
            MusicHold.Hold(first);
            Object.DestroyImmediate(first);
            Assert.IsFalse(MusicHold.IsHeld, "a reveal destroyed mid-play does not keep the music silent");
            MusicHold.Hold(null);
            Assert.IsFalse(MusicHold.IsHeld);
        }

        [Test]
        public void TheMusicFadesOutQuicklyAndBackInGently()
        {
            float gain = 1;
            int frames = 0;
            while (gain > 0 && frames < 1000)
            {
                gain = MusicHold.Step(gain, true, 1 / 60f);
                frames++;
            }
            Assert.That(frames / 60f, Is.EqualTo(MusicHold.FadeOut).Within(.02f), "silent within a third of a second, as the intro starts");
            frames = 0;
            while (gain < 1 && frames < 1000)
            {
                gain = MusicHold.Step(gain, false, 1 / 60f);
                frames++;
            }
            Assert.That(frames / 60f, Is.EqualTo(MusicHold.FadeIn).Within(.02f), "back in under a second");
            Assert.That(MusicHold.Step(1, false, 1), Is.EqualTo(1), "never louder than the listener's level");
            Assert.That(MusicHold.Step(0, true, 1), Is.EqualTo(0));
        }
    }
}
