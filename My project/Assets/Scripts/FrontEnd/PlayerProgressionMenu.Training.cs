// Mục đích tệp: thành phần người chơi tiến trình menu luyện tập.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Linq;
using PickleVerse.Progression;
using PickleVerse.LocalMatch;
using PickleVerse.Services;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PickleVerse.FrontEnd
{
    public sealed partial class PlayerProgressionMenu
    {
        public Button trainingTab;
        /// <summary>Configure the training UI.</summary>
        public void ConfigureTrainingUI()
        {
            if (!trainingTab)
            {
                var existing = left.Find("Training Progress");
                trainingTab = existing ? existing.GetComponent<Button>() : MakeButton("Training Progress", left, "LUYỆN TẬP", () => { }, new Vector2(.08f, .205f), new Vector2(.92f, .295f), Card, White, 16);
            }
            if (Application.isPlaying)
                trainingTab.onClick.AddListener(() => Open(View.Training));
            SetTrainingTabRect(trainingTab, .205f, .295f);
            SetTrainingTabRect(dailyTab, .105f, .195f);
            SetTrainingTabRect(weeklyTab, .005f, .095f);
            if (!Application.isPlaying)
                trainingTab.gameObject.SetActive(false);
        }
        /// <summary>Set the training tab rect.</summary>
        static void SetTrainingTabRect(Button b, float bottom, float top)
        {
            var r = (RectTransform)b.transform;
            r.anchorMin = new Vector2(.08f, bottom);
            r.anchorMax = new Vector2(.92f, top);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
        /// <summary>Build the training progress.</summary>
        void BuildTrainingProgress(PlayerProfile player, bool rebuild = true)
        {
            EnsureCoachingSummary(player.id);
            var data = TrainingEngine.Ensure(player);
            int complete = data.lessons.Count(r => r.bestStars > 0);
            string resume = TrainingEngine.Recommended(data);
            summaryText.text = $"{complete}/{TrainingCurriculum.Lessons.Length} bài đã đạt\nTiếp theo: {TrainingCurriculum.Find(resume).title}";
            Fill(summaryFill, complete / (float)TrainingCurriculum.Lessons.Length);
            Label(bonusButton).text = "TIẾP TỤC LUYỆN";
            bonusButton.interactable = true;
            bonusButton.onClick.RemoveAllListeners();
            bonusButton.onClick.AddListener(() =>
            {
                Close();
                TrainingLaunch.Continue();
            });
            Tab(trainingTab, true);
            Tab(dailyTab, false);
            Tab(weeklyTab, false);
            if (!rebuild)
                return;
            BuildCoachingRows();
            var mostWrong = data.lessons.OrderByDescending(r => r.errors.Sum(e => e.count)).FirstOrDefault();
            var mostRetried = data.lessons.OrderByDescending(r => r.retries).FirstOrDefault();
            var insights = Row("Insights", 86);
            string[] labels = { "THỜI GIAN LUYỆN", "SAI NHIỀU NHẤT", "ÔN LẠI NHIỀU NHẤT" };
            string[] values = { ProgressionRuntime.FormatTime(data.lessons.Sum(r => r.seconds) + (data.active != null && !data.active.completed ? data.active.seconds : 0)), mostWrong == null || mostWrong.errors.Count == 0 ? "Chưa có lỗi" : TrainingCurriculum.Find(mostWrong.id).title, mostRetried == null || mostRetried.retries == 0 ? "Chưa làm lại" : TrainingCurriculum.Find(mostRetried.id).title + " · " + mostRetried.retries + " lượt" };
            for (int i = 0; i < 3; i++)
            {
                float x = .025f + i * .33f;
                Text("Label" + i, insights, labels[i], 11, Muted, new Vector2(x, .60f), new Vector2(x + .30f, .94f), Vector2.zero, Vector2.zero);
                Text("Value" + i, insights, values[i], 15, i == 0 ? Lime : White, new Vector2(x, .08f), new Vector2(x + .30f, .61f), Vector2.zero, Vector2.zero);
            }
            foreach (var d in TrainingCurriculum.Lessons)
            {
                var r = data.lessons.Find(x => x.id == d.id);
                var row = Row("Training " + d.id, 132);
                bool unlocked = TrainingEngine.Unlocked(data, d);
                Text("Title", row, d.title, 20, White, new Vector2(.025f, .65f), new Vector2(.73f, .97f), Vector2.zero, Vector2.zero);
                string stars = r == null || r.bestStars == 0 ? "Chưa đạt" : r.bestStars + "/3 sao";
                Text("Mastery", row, stars + " • Tốt nhất " + (r == null ? "0%" : r.bestAccuracy.ToString("P0")) + " • " + (r?.attempts ?? 0) + " lượt • Làm lại " + (r?.retries ?? 0), 15, Muted, new Vector2(.025f, .35f), new Vector2(.75f, .65f), Vector2.zero, Vector2.zero);
                var error = r?.errors.OrderByDescending(e => e.count).FirstOrDefault();
                string detail = error == null ? "Chưa ghi nhận lỗi" : TrainingCurriculum.ErrorName(error.error) + " • " + error.count + " lần";
                if (r != null && r.accuracyHistory.Count > 0)
                    detail += "\nGần đây: " + string.Join(" → ", r.accuracyHistory.TakeLast(4).Select(v => v.ToString("P0")));
                Text("Errors", row, detail, 14, Mint, new Vector2(.025f, .025f), new Vector2(.75f, .36f), Vector2.zero, Vector2.zero);
                var b = MakeButton("Practice", row, unlocked ? "LUYỆN LẠI" : "CHƯA MỞ", () =>
                {
                    Close();
                    TrainingLaunch.Open(d.id);
                }, new Vector2(.78f, .26f), new Vector2(.97f, .77f), unlocked ? Mint : Surface, unlocked ? Ink : Muted, 14);
                b.interactable = unlocked;
            }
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
            listRevision++;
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
                listRevision++;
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
                    listRevision++;
                    Refresh();
                }
            }
        }
        /// <summary>Build the coaching rows.</summary>
        void BuildCoachingRows()
        {
            if (ProgressionRuntime.Instance?.Snapshot?.catalog?.hybridCoachingEnabled != true) return;
            var row = Row("Coaching", 152);
            Text("Title", row, "GÓP Ý SAU BUỔI CHƠI", 18, Mint, new Vector2(.025f, .72f), new Vector2(.70f, .96f), Vector2.zero, Vector2.zero);
            var refresh = MakeButton("RefreshCoaching", row, "CẬP NHẬT", FetchCoaching,
                new Vector2(.77f, .73f), new Vector2(.97f, .95f), Mint, Ink, 13);
            refresh.interactable = !coachingLoading;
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
            Text("Body", row, message, 14, White, new Vector2(.025f, .04f), new Vector2(.97f, .70f), Vector2.zero, Vector2.zero);
            if (analysis?.recommendations == null) return;
            foreach (var drill in analysis.recommendations.Take(3))
            {
                string id = drill.id;
                var suggestion = Row("Suggested " + id, 94);
                Text("Title", suggestion, drill.title, 17, White, new Vector2(.025f, .52f), new Vector2(.74f, .95f), Vector2.zero, Vector2.zero);
                Text("Reason", suggestion, drill.reason, 13, Muted, new Vector2(.025f, .06f), new Vector2(.74f, .52f), Vector2.zero, Vector2.zero);
                MakeButton("Practice", suggestion, "LUYỆN", () => { Close(); TrainingLaunch.Open(id); },
                    new Vector2(.79f, .25f), new Vector2(.97f, .77f), Mint, Ink, 15);
            }
        }
    }
}
