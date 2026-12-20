using NUnit.Framework;
using PickleVerse.FrontEnd;

namespace PickleVerse.Tests
{
    /// <summary>The offline bar says where the progress is and what its button does.</summary>
    public sealed class TrainingAccessBannerTests
    {
        /// <summary>Verify that offline without pending work explains local save.</summary>
        [Test]
        public void OfflineWithoutPendingWorkExplainsLocalSave()
        {
            var text = TrainingAccessOverlay.Describe(true, 0, null, false);
            Assert.That(text.title, Is.EqualTo("Đang luyện tập ngoại tuyến"));
            Assert.That(text.attention, Is.True);
            Assert.That(text.action, Is.EqualTo("Đăng nhập"));
            StringAssert.Contains("đăng nhập để đồng bộ", text.detail);
        }

        /// <summary>Verify that offline with pending work counts it.</summary>
        [Test]
        public void OfflineWithPendingWorkCountsIt()
        {
            var text = TrainingAccessOverlay.Describe(true, 3, "ignored", false);
            StringAssert.StartsWith("3 mục chờ đồng bộ", text.detail);
        }

        /// <summary>Verify that signed-in with pending work offers sync.</summary>
        [Test]
        public void SignedInWithPendingWorkOffersSync()
        {
            var text = TrainingAccessOverlay.Describe(false, 2, null, true);
            Assert.That(text.title, Is.EqualTo("Đang đồng bộ tiến trình"));
            Assert.That(text.action, Is.EqualTo("Đồng bộ"));
            Assert.That(text.attention, Is.True);
            StringAssert.StartsWith("2 mục chờ xác nhận", text.detail);
        }

        /// <summary>Verify that settled state shows the last message or a default.</summary>
        [Test]
        public void SettledStateShowsTheLastMessageOrADefault()
        {
            Assert.That(TrainingAccessOverlay.Describe(false, 0, "Không thể kết nối máy chủ.", true).detail, Is.EqualTo("Không thể kết nối máy chủ."));
            var settled = TrainingAccessOverlay.Describe(false, 0, "", true);
            Assert.That(settled.detail, Is.EqualTo("Tiến trình đã đồng bộ."));
            Assert.That(settled.attention, Is.False);
        }
    }
}
