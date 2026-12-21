// Mục đích tệp: kiểm thử phần gom số liệu HLV theo từng loại cú đánh và phần tách lý do của bài tập đề xuất.
// Nhóm chức năng: kiểm thử tự động EditMode.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PickleVerse.Progression;

namespace PickleVerse.Tests
{
    /// <summary>The figures under THÔNG SỐ in a match's detail, and the count beside each suggested drill.</summary>
    public sealed class MatchStatisticsTests
    {
        static TechniqueMetric M(string technique, string code, int opportunities, int errors) =>
            new TechniqueMetric { technique = technique, code = code, opportunities = opportunities, errors = errors };

        // The figures of the screenshot the player sent: every rule of a kind of shot is listed, most of them with no error.
        static List<TechniqueMetric> Sent() => new List<TechniqueMetric>
        {
            M("Drive", "Miss", 36, 3), M("Drop", "Miss", 1, 1), M("Drive", "Net", 36, 0), M("Drive", "Out", 36, 0), M("Drive", "ServeFeet", 36, 0),
            M("Drive", "WrongInput", 36, 0), M("Drive", "Spacing", 36, 0), M("Drive", "DoubleBounce", 36, 0), M("Drop", "Net", 1, 0), M("Drop", "Out", 1, 0),
            M("Serve", "Out", 0, 0),
        };

        [Test]
        public void RulesOfOneKindOfShotBecomeOneLine()
        {
            var figures = MatchStatistics.Summarize(Sent());
            Assert.That(figures.shots.Select(s => s.title), Is.EqualTo(new[] { "Đánh bạt", "Bỏ nhỏ" }), "kinds never played are left out");
            var drive = figures.shots[0];
            Assert.That((drive.shots, drive.errors, drive.Clean), Is.EqualTo((36, 3, 33)));
            Assert.That(MatchStatistics.Faults(drive), Is.EqualTo("Đánh hụt 3"));
            Assert.That((figures.Shots, figures.Errors, figures.Clean), Is.EqualTo((37, 4, 33)));
            Assert.That(MatchStatistics.Percent(figures.CleanShare, true, true), Is.EqualTo("89%"));
            Assert.That(MatchStatistics.Percent(figures.shots[1].CleanShare, true, false), Is.EqualTo("0%"));
        }

        [Test]
        public void MostErrorsComeFirstThenMostPlayed()
        {
            var figures = MatchStatistics.Summarize(new[] { M("Serve", "Out", 12, 0), M("Volley", "Kitchen", 8, 2), M("Volley", "Net", 8, 1), M("Dink", "Net", 20, 0), M("Smash", "Miss", 3, 3) });
            Assert.That(figures.shots.Select(s => s.technique), Is.EqualTo(new[] { "Volley", "Smash", "Dink", "Serve" }));
            Assert.That(MatchStatistics.Faults(figures.shots[0]), Is.EqualTo("Vô lê trong vùng cấm 2 · Bóng chạm lưới 1"));
            Assert.That(MatchStatistics.Faults(figures.shots[3]), Is.EqualTo("Không có lỗi"));
        }

        [Test]
        public void ClearOfFaultsNeverBelowNothing()
        {
            var shot = MatchStatistics.Summarize(new[] { M("Lob", "Out", 2, 2), M("Lob", "Late", 2, 1) }).shots.Single();
            Assert.That((shot.errors, shot.Clean, shot.CleanShare), Is.EqualTo((3, 0, 0f)), "one shot can break two rules");
            Assert.That(MatchStatistics.Summarize(null).Empty, Is.True);
            Assert.That(MatchStatistics.Title("Spin"), Is.EqualTo("Spin"));
            Assert.That(MatchStatistics.Title(""), Is.EqualTo("Cú khác"));
        }

        [TestCase(.996f, true, true, "99%")]
        [TestCase(.004f, true, true, "1%")]
        [TestCase(1f, false, true, "100%")]
        [TestCase(.5f, true, true, "50%")]
        public void PercentNeverHidesAFaultOrACleanShot(float share, bool error, bool clean, string shown) =>
            Assert.That(MatchStatistics.Percent(share, error, clean), Is.EqualTo(shown));

        [TestCase("Đánh hụt khi vô lê: 5/13 lần quan sát trong trận này", true, "Đánh hụt khi vô lê", 5, 13, "trận này")]
        [TestCase("Bóng chạm lưới khi dink: 2/5 lần quan sát trong các phiên gần đây", true, "Bóng chạm lưới khi dink", 2, 5, "các phiên gần đây")]
        [TestCase("Không trả bóng trước lần nảy thứ hai khi trả giao bóng: 1/4 lần quan sát", true, "Không trả bóng trước lần nảy thứ hai khi trả giao bóng", 1, 4, "")]
        [TestCase("Tiếp tục lộ trình luyện tập hiện tại.", false, "Tiếp tục lộ trình luyện tập hiện tại.", 0, 0, "")]
        [TestCase(null, false, "", 0, 0, "")]
        public void DrillReasonSplitsIntoWhatAndHowOften(string reason, bool counted, string what, int errors, int total, string period)
        {
            Assert.That(MatchStatistics.SplitReason(reason, out var w, out var e, out var t, out var p), Is.EqualTo(counted));
            Assert.That((w, e, t, p), Is.EqualTo((what, errors, total, period)));
        }
    }
}
