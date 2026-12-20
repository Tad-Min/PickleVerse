// Mục đích tệp: giao diện của phần hướng dẫn cơ bản: tờ bài học, thẻ phím, lời nhắc và hộp thoại để sau.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Giao diện dựng sẵn trong Prefabs/UI/Tutorial Panel.prefab.
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PickleVerse.LocalMatch
{
    public sealed class TutorialHud : MonoBehaviour
    {
        [Tooltip("The SafeArea object of the Tutorial Panel prefab.")]
        public RectTransform safeArea;
        public GameObject touchRoot;
        TutorialDirector tutorial;
        UiParts panel;
        UiParts Panel => panel ? panel : panel = safeArea.GetComponent<UiParts>();
        ShotCueCard cue;
        bool touchWanted;
        string shownFeedback, shownKeys;
        int shownShots = -1;
        TutorialKind? shownKind;

        /// <summary>Bind the tutorial director.</summary>
        public void Bind(TutorialDirector value)
        {
            tutorial = value;
            cue = new ShotCueCard(Panel);
            foreach (string next in new[] { "Next", "Touch Next" })
                Panel.Click(next, tutorial.Next);
            foreach (string replay in new[] { "Replay", "Touch Replay" })
                Panel.Click(replay, tutorial.Replay);
            Panel.Click("Skip", () => AskToSkip(true));
            Panel.Click("Stay", () => AskToSkip(false));
            Panel.Click("Defer", tutorial.ConfirmSkip);
            touchWanted = Application.isMobilePlatform;
            Panel.Click("Touch Toggle", () =>
            {
                touchWanted = !touchWanted;
                ShowLesson();
            });
            Panel.Show("Skip Dialog", false);
            foreach (var button in safeArea.GetComponentsInChildren<Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
            HudActorClearance.Attach(Panel.Find("Cue").gameObject, () => tutorial && tutorial.player ? tutorial.player.transform : null);
            GameSettings.Changed += ShowLesson;
        }
        void AskToSkip(bool asking)
        {
            Panel.Show("Skip Dialog", asking);
            tutorial.SetPaused(asking);
            if (asking && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(Panel.Press("Stay").gameObject);
        }
        /// <summary>Show the lesson.</summary>
        public void ShowLesson()
        {
            if (!tutorial)
                return;
            var lesson = tutorial.Lesson;
            bool last = lesson.kind == TutorialKind.Complete, shot = lesson.kind == TutorialKind.Shot, move = lesson.kind == TutorialKind.Movement;
            bool touch = (shot || move) && touchWanted, mouse = tutorial.MouseAim && !touch;
            touchRoot.SetActive(touch);

            int count = TutorialCurriculum.Lessons.Length - 1;
            Panel.Text("Chapter", last ? "ĐÃ HỌC XONG" : $"CƠ BẢN {tutorial.LessonIndex + 1} / {count}");
            Panel.Fill("Course Bar", last ? 1 : (tutorial.LessonIndex + 1f) / count);
            string title = lesson.title.Replace(" • ", "\n"), body = touch && shot ? TouchBody(lesson) : TutorialCurriculum.Body(lesson, mouse);
            // The touch buttons need the right side of the screen, so the sheet makes way for a small board on the left.
            Panel.Show("Lesson Sheet", !touch);
            Panel.Show("Touch Sheet", touch);
            Panel.Text(touch ? "Touch Title" : "Title", title);
            Panel.Text(touch ? "Touch Body" : "Body", body);
            Panel.Show("Next", !touch && !shot);
            Panel.Show("Replay", !touch && !shot && !last);
            Panel.Show("Touch Next", !shot);
            Panel.Show("Touch Replay", !shot);
            Panel.Text("Next Label", last ? "CHỌN CHẾ ĐỘ" : "TIẾP TỤC");
            Panel.Show("Touch Toggle", shot || move);
            Panel.Text("Touch Label", touch ? "BÀN PHÍM" : "CẢM ỨNG");
            Panel.Show("Skip", !last);
            Panel.Text("Key Hint", Key(GameAction.Continue) + " để tiếp tục, " + Key(GameAction.Settings) + " để mở cài đặt");
            Panel.Show("Key Hint", !touch);

            Panel.Show("Cue", shot);
            Panel.Show("Move Cue", move && !touch);
            if (move)
                foreach (var (piece, action) in new[] { ("Key Forward", GameAction.Forward), ("Key Left", GameAction.Left), ("Key Backward", GameAction.Backward), ("Key Right", GameAction.Right), ("Key Run", GameAction.Run) })
                    Panel.Text(piece, Key(action));
            shownKeys = shownFeedback = null;
            shownKind = null;
            Refresh();
        }
        static string Key(GameAction action) => GameSettings.KeyName(GameSettings.Current.KeyFor(action)).Replace("Escape", "Esc");
        static string TouchBody(TutorialLesson lesson)
        {
            if ((lesson.mask & 24) == 0)
                return lesson.body;
            string technique = (lesson.mask & 7) == 2 ? "DINK" : (lesson.mask & 7) == 4 ? "VÔ LÊ" : "DRIVE";
            return "Giữ nút " + technique + ((lesson.mask & 16) != 0 ? ", kéo sang trái tới CHÉO rồi thả để đánh chéo." : ", kéo sang phải tới LỰC rồi thả để đánh mạnh.") +
                " Kéo về giữa để đánh thường, kéo xuống HỦY để bỏ cú đánh.";
        }
        /// <summary>How to play the shot of this lesson, in one line.</summary>
        static string Instruction(int mask, bool mouse, bool touch)
        {
            if (mouse)
                return ShotCueCard.MouseGoal(mask) + ", thả khi bóng đang tới";
            if (touch)
                return "Thả khi bóng tới, kéo xuống để hủy";
            string modifier = (mask & 8) != 0 ? Key(GameAction.Power) : (mask & 16) != 0 ? Key(GameAction.Cross) : "";
            return modifier.Length > 0 ? $"Giữ {modifier}, bấm rồi thả {GameControls.ShotKeys(mask & 7)}" : "Thả khi bóng đang tới";
        }
        /// <summary>Refresh the pieces that follow the lesson as it plays.</summary>
        public void Refresh()
        {
            if (!tutorial)
                return;
            bool ready = tutorial.CanContinue;
            Panel.Press("Next").interactable = ready;
            Panel.Press("Touch Next").interactable = ready;
            if (shownFeedback != tutorial.Feedback)
            {
                shownFeedback = tutorial.Feedback;
                Panel.Show("Coach Tape", !string.IsNullOrEmpty(shownFeedback));
                Panel.Text("Coach Text", shownFeedback.Replace(" • ", ". "));
            }
            var lesson = tutorial.Lesson;
            if (lesson.kind == TutorialKind.Shot)
                ShowCue(lesson.mask);
            if (shownKind == lesson.kind && shownShots == tutorial.ShotsCompleted)
                return;
            shownKind = lesson.kind;
            shownShots = tutorial.ShotsCompleted;
            Panel.Text("Progress", lesson.kind == TutorialKind.Shot ? $"Đã làm quen {shownShots} / {TutorialCurriculum.ShotCount} cú đánh" : lesson.kind == TutorialKind.Complete ? "" : "Khoảng 2 đến 3 phút");
        }
        void ShowCue(int mask)
        {
            bool touch = touchRoot.activeSelf, mouse = tutorial.MouseAim && !touch;
            var held = tutorial.Mouse;
            // While a mouse button is held the card shows the button, the charge and the technique.
            if (mouse && held.Input.Charging != ShotFamily.None)
            {
                shownKeys = null;
                cue.Show(MouseAimControl.ButtonName(held.Input.Charging), "ĐANG GIỮ", held.Selection, held.Input.Charge(Time.unscaledTimeAsDouble));
                return;
            }
            string keys = ShotCueCard.Keys(TutorialCurriculum.Intent(mask), mask, mouse, touch);
            if (keys == shownKeys)
                return;
            shownKeys = keys;
            cue.Show(keys, "GIỮ RỒI THẢ", Instruction(mask, mouse, touch));
        }
        void Update()
        {
            if (tutorial && Panel.Find("Skip Dialog").gameObject.activeSelf && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                AskToSkip(false);
        }
        void OnDestroy() => GameSettings.Changed -= ShowLesson;
    }
}
