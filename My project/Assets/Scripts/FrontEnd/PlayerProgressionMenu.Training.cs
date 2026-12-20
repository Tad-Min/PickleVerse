// Mục đích tệp: thành phần người chơi tiến trình menu luyện tập.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Linq;
using PickleVerse.Progression;
using PickleVerse.LocalMatch;
using PickleVerse.Services;
using PickleVerse.Settings;
using UnityEngine;
using TMPro;

namespace PickleVerse.FrontEnd
{
    public sealed partial class PlayerProgressionMenu
    {
        UiParts next, coach, insights;
        UiRows suggestions, lessons;
        /// <summary>Connect the pieces of the training page.</summary>
        void BindTraining()
        {
            next = panel.Part("Next Lesson");
            coach = panel.Part("Coaching");
            insights = panel.Part("Insights");
            suggestions = new UiRows(panel.Part("Suggestion"));
            lessons = new UiRows(panel.Part("Lesson Row"));
            coach.Click("Refresh Coaching", FetchCoaching);
            next.Click("Continue", () =>
            {
                Close();
                TrainingLaunch.Continue();
            });
        }
        /// <summary>Show what to practise next, the coach's notes and every lesson.</summary>
        void RenderTraining(PlayerProfile player)
        {
            EnsureCoachingSummary(player.id);
            var data = TrainingEngine.Ensure(player);
            panel.Text("Passed", $"{data.lessons.Count(r => r.bestStars > 0)} / {TrainingCurriculum.Lessons.Length}");
            panel.Text("Practice Time", Duration(data.lessons.Sum(r => r.seconds) + (data.active != null && !data.active.completed ? data.active.seconds : 0)));
            next.Text("Next Title", TrainingCurriculum.Find(TrainingEngine.Recommended(data)).title);
            RenderCoaching();
            var mostWrong = data.lessons.OrderByDescending(r => r.errors.Sum(e => e.count)).FirstOrDefault();
            var mostRetried = data.lessons.OrderByDescending(r => r.retries).FirstOrDefault();
            insights.Text("Most Wrong", mostWrong == null || mostWrong.errors.Count == 0 ? "Chưa có lỗi" : TrainingCurriculum.Find(mostWrong.id).title);
            insights.Text("Most Retried", mostRetried == null || mostRetried.retries == 0 ? "Chưa làm lại bài nào" : $"{TrainingCurriculum.Find(mostRetried.id).title}, {mostRetried.retries} lượt");
            // The order on the page is the order in which the pieces are placed here.
            insights.transform.SetAsLastSibling();
            lessons.Clear();
            foreach (var lesson in TrainingCurriculum.Lessons)
            {
                var record = data.lessons.Find(x => x.id == lesson.id);
                var row = lessons.Add("Lesson " + lesson.id);
                bool open = TrainingEngine.Unlocked(data, lesson);
                int stars = record?.bestStars ?? 0;
                row.Text("Title", lesson.title);
                row.Text("Best", record == null || record.attempts == 0 ? "Chưa tập" : $"Tốt nhất {record.bestAccuracy * 100:0}%, {record.attempts} lượt, làm lại {record.retries}");
                row.Text("Error", LessonTrouble(record));
                for (int i = 1; i <= 3; i++)
                {
                    row.Show("Star " + i, i <= stars);
                    row.Show("Star Off " + i, i > stars);
                }
                var practice = row.Click("Practice", () =>
                {
                    Close();
                    TrainingLaunch.Open(lesson.id);
                });
                practice.interactable = open;
                practice.GetComponentInChildren<TMP_Text>(true).text = open ? record == null || record.attempts == 0 ? "LUYỆN" : "LUYỆN LẠI" : "CHƯA MỞ";
            }
        }
        static string LessonTrouble(TrainingLessonRecord record)
        {
            var error = record?.errors.OrderByDescending(e => e.count).FirstOrDefault();
            string text = error == null ? "" : $"{TrainingCurriculum.ErrorName(error.error)}, {error.count} lần";
            if (record == null || record.accuracyHistory.Count == 0)
                return text;
            return (text.Length > 0 ? text + ". " : "") + "Gần đây " + string.Join(", ", record.accuracyHistory.TakeLast(4).Select(v => $"{v * 100:0}%"));
        }
        string coachingOwner, coachingError;
        bool coachingLoading;
        CoachingSummary coaching;
        int coachingRequest;

        void ResetCoachingSummary()
        {
            coachingRequest++;
            coachingOwner = coachingError = null;
            coaching = null;
            coachingLoading = false;
        }
        /// <summary>Ensure the coaching summary is initialized for use.</summary>
        void EnsureCoachingSummary(string owner)
        {
            if (ProgressionRuntime.Instance?.Snapshot?.catalog?.hybridCoachingEnabled != true) return;
            if (coachingOwner == owner) return;
            ResetCoachingSummary();
            coachingOwner = owner;
            FetchCoaching();
        }
        /// <summary>Process fetch coaching and refresh the displayed state.</summary>
        async void FetchCoaching()
        {
            if (coachingLoading) return;
            int request = ++coachingRequest;
            var account = AccountRuntime.Ensure().Account;
            int session = account.SessionVersion;
            coachingLoading = true;
            coachingError = null;
            coaching = null;
            bool Current() => this && request == coachingRequest && session == account.SessionVersion;
            // A cached Task can complete synchronously during Render; defer to avoid re-entry.
            await System.Threading.Tasks.Task.Yield();
            try
            {
                if (!Current()) return;
                    Refresh();
                var result = await CoachingRuntime.Instance.LoadSummary();
                if (Current()) coaching = result;
            }
            catch (System.Exception) { if (Current()) coachingError = "Chưa tải được góp ý. Bấm cập nhật để thử lại."; }
            finally
            {
                if (this && request == coachingRequest)
                {
                    coachingLoading = false;
                    if (session != account.SessionVersion) ResetCoachingSummary();
                            Refresh();
                }
            }
        }
        /// <summary>Show the coach's notes of the last match, or why there are none.</summary>
        void RenderCoaching()
        {
            bool enabled = ProgressionRuntime.Instance?.Snapshot?.catalog?.hybridCoachingEnabled == true;
            coach.gameObject.SetActive(enabled);
            suggestions.Clear();
            if (!enabled) return;
            coach.Press("Refresh Coaching").interactable = !coachingLoading;
            string message = coachingError ?? (coachingLoading ? "Đang tải góp ý…" : coaching?.status switch
            {
                "processing" or "pending" => "Đang phân tích trận gần nhất.",
                "missing" => "Chưa nhận được dữ liệu phân tích của trận gần nhất.",
                "failed" => "Chưa phân tích được trận gần nhất.",
                "disabled" => "Phân tích AI đang tạm tắt.",
                _ => "Hoàn thành một trận để nhận góp ý."
            });
            var analysis = coaching?.status == "ready" ? coaching.analysis : null;
            if (analysis != null)
            {
                message = CoachingAnalysisText.Describe(analysis);
                if (analysis.recommendations == null || analysis.recommendations.Count == 0)
                    message += "\nChưa có bài tập đề xuất cho trận này.";
            }
            coach.Text("Coach Text", message);
            if (analysis?.recommendations == null) return;
            foreach (var drill in analysis.recommendations.Take(3))
            {
                string id = drill.id;
                var row = suggestions.Add("Suggested " + id);
                row.Text("Title", drill.title);
                row.Text("Reason", drill.reason);
                row.Click("Practice", () => { Close(); TrainingLaunch.Open(id); });
            }
        }
    }
}
