// Mục đích tệp: hiển thị danh sách bài tập, tờ hướng dẫn, HUD trong lượt tập và kết quả sau khi hoàn thành.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Giao diện dựng sẵn trong Prefabs/UI/Academy panel.prefab.
using System.Collections.Generic;
using System.Linq;
using PickleVerse.Progression;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.LocalMatch
{
    public sealed class TrainingHud : MonoBehaviour
    {
        const int Columns = 3, Filters = 5, TrialBalls = 12;
        static readonly Color Waiting = new Color32(127, 140, 139, 255);

        [Tooltip("The root of the Academy Panel prefab.")]
        public UiParts panel;
        public MatchAnnouncements announcements;
        TrainingDirector training;
        UiRows lessons;
        ScrollRect list;
        ShotCueCard cue;
        int filter = -1;
        // The order of hits and misses inside the attempt; the saved attempt holds only the totals.
        readonly List<bool> outcomes = new List<bool>();
        string shownAttempt = "", shownTip = "", shownTally = "";

        /// <summary>Bind the owner.</summary>
        public void Bind(TrainingDirector owner)
        {
            training = owner;
            lessons = new UiRows(panel.Part("Lesson"));
            cue = new ShotCueCard(panel);
            bool offline = ProgressionRuntime.Instance?.IsOffline == true;
            panel.Show("Back Modes", !offline);
            panel.Show("Back Home", offline);
            panel.Click("Back", training.BackToModes);
            panel.Click("Practice Lessons", training.Catalogue);
            panel.Click("Settings", () => SettingsOverlay.Open(training));
            var briefing = panel.Part("Brief Sheet");
            briefing.Click("Start", () => training.StartLesson());
            briefing.Click("Briefing Lessons", training.Catalogue);
            var results = panel.Part("Result Sheet");
            results.Click("Retry", training.Retry);
            results.Click("Next", training.NextLesson);
            results.Click("Result Lessons", training.Catalogue);
            for (int i = 0; i < Filters; i++)
            {
                int tier = i - 1;
                panel.Click("Filter " + (i + 1), () =>
                {
                    filter = tier;
                    ShowCatalogue();
                });
            }
            list = panel.Get<ScrollRect>("Lesson List");
            list.onValueChanged.AddListener(_ => ShowRemaining());
            HudActorClearance.Attach(panel.Find("Cue").gameObject, () => training && training.player ? training.player.transform : null);
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
        }
        void Pages(TrainingPhase phase)
        {
            panel.Show("Court", phase == TrainingPhase.Catalogue);
            panel.Show("Catalogue", phase == TrainingPhase.Catalogue);
            panel.Show("Briefing", phase == TrainingPhase.Briefing);
            panel.Show("Practice", phase == TrainingPhase.Practice || phase == TrainingPhase.Recovery);
            panel.Show("Results", phase == TrainingPhase.Finished);
        }

        // ---- list of lessons
        public void ShowCatalogue()
        {
            Pages(TrainingPhase.Catalogue);
            var data = TrainingEngine.Ensure(ProgressionRuntime.Instance.Player);
            var all = TrainingCurriculum.Lessons;
            panel.Text("Overview", $"{all.Count(d => TrainingEngine.Completed(data, d.id))} / {all.Length} bài đã đạt, chấm từ 1 đến 3 sao");
            for (int i = 0; i < Filters; i++)
                ScreenUiTheme.Selection(panel.Press("Filter " + (i + 1)), i == filter + 1);
            string recommended = TrainingEngine.Recommended(data);
            lessons.Clear();
            foreach (var lesson in all.Where(d => filter < 0 || d.tier == filter))
                Fill(lessons.Add("Lesson " + lesson.id), lesson, data, lesson.id == recommended);
            list.verticalNormalizedPosition = 1;
            Canvas.ForceUpdateCanvases();
            ShowRemaining();
        }
        void Fill(UiParts card, TrainingDrill lesson, TrainingProfile data, bool recommended)
        {
            bool open = TrainingEngine.Unlocked(data, lesson), done = TrainingEngine.Completed(data, lesson.id);
            recommended &= open;
            int stars = data.lessons.Find(r => r.id == lesson.id)?.bestStars ?? 0;
            var art = panel.Get<DrillArt>("Catalogue").Draw(card, lesson.skill);
            card.Show("Chosen", recommended);
            card.Picture("Field").color = open ? art.field : ScreenUiTheme.CarbonLight;
            card.Picture("Icon").color = open ? ScreenUiTheme.Text : ScreenUiTheme.Faded;
            card.Picture("Accent").color = open ? ScreenUiTheme.Gold : ScreenUiTheme.Muted;
            card.Text("Title", lesson.title, open ? ScreenUiTheme.Text : ScreenUiTheme.Muted);
            card.Text("Info", lesson.TierName + (open && !done ? $", {lesson.reward:N0} Tokenpad lần đầu" : ""));
            card.Show("Stars", open && !recommended);
            ShowStars(card, stars);
            card.Show("Need", !open);
            if (!open)
                card.Text("Need Text", "Cần: " + string.Join(", ", lesson.prerequisites.Select(id => TrainingCurriculum.Find(id)?.title)));
            card.Show("Open", open && !recommended);
            card.Show("Open Next", recommended);
            card.Text("Open Label", done ? "ÔN LẠI" : "LUYỆN TẬP");
            card.Text("Open Next Label", data.active != null && !data.active.completed && data.active.lessonId == lesson.id ? "LUYỆN TIẾP" : done ? "ÔN LẠI" : "LUYỆN TẬP");
            foreach (string button in new[] { "Open", "Open Next" })
                UiInteractionVfx.BindNavigation(this, card.Click(button, () => training.Select(lesson.id)));
        }
        static void ShowStars(UiParts parts, int stars)
        {
            for (int i = 1; i <= 3; i++)
            {
                parts.Show("Star " + i, i <= stars);
                parts.Show("Star Empty " + i, i > stars);
            }
        }
        /// <summary>How many lessons are still below the edge of the list.</summary>
        void ShowRemaining()
        {
            var grid = list.content.GetComponent<GridLayoutGroup>();
            float bottom = list.content.anchoredPosition.y + list.viewport.rect.height;
            int rows = Mathf.FloorToInt((bottom - grid.padding.top + grid.spacing.y + 1) / (grid.cellSize.y + grid.spacing.y));
            int left = lessons.Count - rows * Columns;
            panel.Text("More", left > 0 ? $"Còn {left} bài nữa, cuộn để xem" : "");
        }

        // ---- the sheet before a lesson
        public void ShowBriefing()
        {
            Pages(TrainingPhase.Briefing);
            var lesson = training.Lesson;
            bool review = TrainingEngine.Completed(TrainingEngine.Ensure(ProgressionRuntime.Instance.Player), lesson.id);
            var sheet = panel.Part("Brief Sheet");
            panel.Get<DrillArt>("Catalogue").Draw(sheet, lesson.skill);
            sheet.Text("Brief Title", lesson.title);
            sheet.Text("Brief Body", lesson.explanation);
            sheet.Text("Brief Tip", Controls(lesson.coaching));
            sheet.Text("Goal 1", $"Đạt {lesson.required} trên {lesson.trials} cú");
            sheet.Show("Reward", !review);
            sheet.Show("Review Note", review);
            sheet.Text("Reward Tokenpad", lesson.reward.ToString("N0"));
            sheet.Text("Reward Xp", "+" + lesson.xp + " XP");
            sheet.Text("Start Label", review ? "ÔN LẠI" : "BẮT ĐẦU");
            sheet.Text("Brief Note", "");
        }

        // ---- during a lesson
        public void ShowPractice()
        {
            Pages(TrainingPhase.Practice);
            Refresh();
        }
        public void Refresh()
        {
            if (!training || training.Lesson == null)
                return;
            if (training.Phase == TrainingPhase.Briefing)
                panel.Part("Brief Sheet").Text("Brief Note", training.StartNote);
            if (training.Session == null)
                return;
            ShowTrials(training.Session);
            if (shownTip != training.Feedback)
                panel.Text("Coach Text", Controls(shownTip = training.Feedback));
            ShowCue();
        }
        void ShowTrials(TrainingAttempt attempt)
        {
            if (shownAttempt != attempt.id)
            {
                shownAttempt = attempt.id;
                shownTally = "";
                outcomes.Clear();
                panel.Text("Drill", training.Lesson.title);
                for (int i = 0; i < TrialBalls; i++)
                    panel.Show("Trial " + (i + 1), training.Lesson.trials <= TrialBalls && i < training.Lesson.trials);
            }
            string tally = training.Lesson.trials > TrialBalls ? $"{attempt.successes} đạt, lượt {attempt.trials} / {training.Lesson.trials}"
                : $"{attempt.successes} đạt, {attempt.trials - attempt.successes} hỏng";
            if (tally == shownTally)
                return;
            panel.Text("Tally", shownTally = tally);
            int known = outcomes.Count(hit => hit);
            while (outcomes.Count < attempt.trials)
            {
                bool hit = known < attempt.successes;
                known += hit ? 1 : 0;
                outcomes.Add(hit);
            }
            for (int i = 0; i < TrialBalls; i++)
                panel.Picture("Trial " + (i + 1)).color = i >= outcomes.Count ? Waiting : outcomes[i] ? ScreenUiTheme.Gold : ScreenUiTheme.Coral;
        }
        void ShowCue()
        {
            bool touch = training.touchRoot && training.touchRoot.activeSelf, mouse = training.MouseAim && !touch;
            string keys = ShotCueCard.Keys(training.ExpectedShot, training.ExpectedMask, mouse, touch);
            var held = training.Mouse;
            if (training.Phase == TrainingPhase.Recovery)
                cue.Show("", "VỀ VỊ TRÍ", "Theo vòng sáng trên sân");
            else if (training.PartnerTurn)
                cue.Show("", "BÓNG CỦA ĐỒNG ĐỘI", "Giữ cùng hàng, đừng tranh bóng");
            else if (training.Returning)
                cue.Show("", "THEO DÕI BÓNG", "Xem bóng rơi so với vòng đích");
            else if (mouse && held.Input.Charging != ShotFamily.None)
                cue.Show(MouseAimControl.ButtonName(held.Input.Charging), "ĐANG GIỮ", held.Selection, held.Input.Charge(Time.unscaledTimeAsDouble));
            else if (training.Lesson.skill == TrainingSkill.Serve)
                cue.Show(keys, "GIỮ RỒI THẢ", mouse ? "Ngắm ô chéo rồi thả để giao" : "Thả để giao bóng");
            else if (!training.Receiving)
                cue.Show(keys, "CHỜ BÓNG", mouse ? ShotCueCard.MouseGoal(training.ExpectedMask) : "HLV sắp đưa bóng");
            else if (training.ReleaseIn > .2f)
                cue.Show(keys, "GIỮ RỒI THẢ", $"Thả sau {training.ReleaseIn:0.0} giây", 1 - Mathf.Clamp01(training.ReleaseIn / 1.5f));
            else cue.Show(keys, "THẢ NGAY", mouse ? "Thả chuột" : "Thả nút đánh", 1);
        }

        // ---- results
        public void ShowResults()
        {
            Pages(TrainingPhase.Finished);
            var attempt = training.Session;
            var lesson = training.Lesson;
            var sheet = panel.Part("Result Sheet");
            bool saved = attempt.completed;
            sheet.Text("Result Title", !saved ? "CHƯA LƯU KẾT QUẢ" : !attempt.passed ? "CHƯA ĐẠT" : attempt.review ? "ÔN LẠI XONG" : "HOÀN THÀNH");
            ShowStars(sheet, attempt.stars);
            sheet.Text("Hits", attempt.successes + " / " + attempt.trials);
            sheet.Text("Accuracy", Mathf.RoundToInt((float)attempt.Accuracy * 100) + "%");
            sheet.Text("Offset", attempt.contacts == 0 ? "–" : attempt.Timing.ToString("0.00") + " GIÂY");
            var frequent = attempt.errors.OrderByDescending(e => e.count).FirstOrDefault();
            sheet.Text("Focus", !saved ? "Kết quả chưa gửi được lên máy chủ." : frequent == null ? "Kiểm soát tốt, không mắc lỗi nào." : $"Cần chú ý: {TrainingCurriculum.ErrorName(frequent.error)}, {frequent.count} lần.");
            sheet.Text("Focus Tip", !saved ? training.Feedback : frequent == null ? "Hãy thử bài khó hơn." : TrainingCurriculum.Tip(frequent.error));
            bool paid = saved && attempt.rewardTokenpad > 0;
            sheet.Show("Reward", paid);
            sheet.Show("No Reward", !paid);
            sheet.Text("Reward Tokenpad", "+" + attempt.rewardTokenpad.ToString("N0"));
            sheet.Text("Reward Xp", "+" + attempt.rewardXp + " XP");
            sheet.Text("No Reward", !saved ? "Bấm GỬI LẠI khi có mạng." : attempt.passed ? "Ôn lại không nhận thưởng. Sao và thống kê vẫn được lưu." : $"Cần {lesson.required} cú đạt để qua bài.");
            sheet.Text("Retry Label", !saved ? "GỬI LẠI" : TrainingEngine.Completed(ProgressionRuntime.Instance.Player.training, lesson.id) ? "ÔN LẠI" : "LUYỆN LẠI");
            sheet.Press("Next").interactable = attempt.passed;
            CoachingSessionView.Bind(sheet.Press("Coach"), attempt.id, "training");
        }

        /// <summary>The coaching text names the keys of this player, or the touch pieces on a phone.</summary>
        string Controls(string text)
        {
            if (Application.isMobilePlatform || training && training.touchRoot && training.touchRoot.activeSelf)
                return text.Replace("A/D", "cần di chuyển ngang").Replace("di chuyển W", "kéo cần lên");
            string Key(GameAction action) => GameSettings.KeyName(GameSettings.Current.KeyFor(action));
            return text.Replace("A/D", Key(GameAction.Left) + "/" + Key(GameAction.Right)).Replace("di chuyển W", "di chuyển " + Key(GameAction.Forward));
        }
    }
}
