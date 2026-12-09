// Mục đích tệp: thành phần hướng dẫn HUD.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    public sealed class TutorialHud : MonoBehaviour
    {
        public RectTransform safeArea;
        public TMP_Text chapter, title, body, keys, instruction, feedback, progress, nextLabel;
        public Button next, replay, skip, stay, confirmSkip, touchToggle;
        public GameObject skipDialog, touchRoot, keyPanel;
        TutorialDirector tutorial;
        Rect lastSafeArea;
        Vector2 lastResolution;
        bool touchWanted;
        bool touchLayoutDirty = true;
        int lastProgressShot = -1;
        TutorialKind? lastProgressKind;
        /// <summary>Bind the tutorial director.</summary>
        public void Bind(TutorialDirector value)
        {
            tutorial = value;
            next.onClick.AddListener(tutorial.Next);
            replay.onClick.AddListener(tutorial.Replay);
            skip.onClick.AddListener(() =>
            {
                skipDialog.SetActive(true);
                tutorial.SetPaused(true);
                if (EventSystem.current)
                    EventSystem.current.SetSelectedGameObject(stay.gameObject);
            });
            stay.onClick.AddListener(() =>
            {
                skipDialog.SetActive(false);
                tutorial.SetPaused(false);
            });
            confirmSkip.onClick.AddListener(tutorial.ConfirmSkip);
            touchWanted = Application.isMobilePlatform;
            touchToggle.onClick.AddListener(() =>
            {
                touchWanted = !touchWanted;
                ShowLesson();
            });
            skipDialog.SetActive(false);
            GameSettings.Changed += ShowLesson;
        }
        /// <summary>Show the lesson.</summary>
        public void ShowLesson()
        {
            touchLayoutDirty = true;
            if (!tutorial)
                return;
            var lesson = tutorial.Lesson;
            chapter.text = lesson.kind == TutorialKind.Complete ? "ĐÃ HOÀN THÀNH" : "CƠ BẢN  /  " + (tutorial.LessonIndex + 1).ToString("00") + " - 17";
            title.text = lesson.title;
            bool shot = lesson.kind == TutorialKind.Shot, move = lesson.kind == TutorialKind.Movement;
            touchRoot.SetActive((shot || move) && touchWanted);
            bool mouse = tutorial.MouseAim && !touchRoot.activeSelf;
            body.text = TutorialCurriculum.Body(lesson, mouse);
            if (shot && touchRoot.activeSelf && (lesson.mask & 24) != 0)
            {
                string technique = (lesson.mask & 7) == 2 ? "Dink" : (lesson.mask & 7) == 4 ? "Volley" : "Drive";
                body.text = "Giữ nút " + technique + ((lesson.mask & 16) != 0 ? ", kéo sang trái tới CHÉO rồi thả để đánh chéo." : ", kéo sang phải tới LỰC rồi thả để đánh mạnh.") + "\nKéo trở về giữa để đánh thường; kéo xuống HỦY để bỏ cú đánh.";
            }
            var cue = (RectTransform)keyPanel.transform;
            cue.anchorMin = touchRoot.activeSelf ? new Vector2(.255f, .755f) : new Vector2(.04f, .07f);
            cue.anchorMax = touchRoot.activeSelf ? new Vector2(.695f, .875f) : new Vector2(.40f, .205f);
            cue.offsetMin = cue.offsetMax = Vector2.zero;
            keyPanel.SetActive(shot || move);
            keys.text = shot ? (touchRoot.activeSelf ? TouchKeys(lesson.mask) : mouse ? MouseDrill.Hint(TutorialCurriculum.Intent(lesson.mask), lesson.mask, MouseDrill.NeedsCross(lesson.mask)) : GameControls.ShotKeys(lesson.mask)) : touchRoot.activeSelf ? "CẦN DI CHUYỂN" : "" + MovementKeys();
            if (shot && mouse)
                instruction.text = "Di chuột để ngắm • giữ nút rồi thả khi bóng đang tới • nút kia để hủy.";
            else if (shot)
            {
                string modifier = (lesson.mask & 8) != 0 ? GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Power)) : (lesson.mask & 16) != 0 ? GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Cross)) : "";
                int baseMask = lesson.mask & 7;
                string key = GameControls.ShotKeys(baseMask);
                instruction.text = touchRoot.activeSelf ? "Giữ rồi thả khi bóng tới. Kéo xuống để hủy." :
                    modifier.Length > 0 ? "Giữ " + modifier + " → bấm rồi thả " + key + ". Sau đó thả " + modifier + "." : "Bấm rồi thả " + key + " khi bóng đang tới.";
            }
            else instruction.text = "Di chuyển một đoạn, sau đó thử chạy.";
            next.gameObject.SetActive(!shot);
            replay.gameObject.SetActive(!shot && lesson.kind != TutorialKind.Complete);
            nextLabel.text = lesson.kind == TutorialKind.Complete ? "CHỌN CHẾ ĐỘ  →" : "TIẾP TỤC  →";
            touchToggle.gameObject.SetActive(shot || move);
            Refresh();
        }
        /// <summary>Calculate the movement keys from the supplied state.</summary>
        static string MovementKeys() => GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Forward)) + " / " + GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Left)) + " / " + GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Backward)) + " / " + GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Right)) + "  +  " + GameSettings.KeyName(GameSettings.Current.KeyFor(GameAction.Run));
        /// <summary>Return the touch keys for tutorial HUD.</summary>
        static string TouchKeys(int mask)
        {
            return TouchShotGesture.Hint(mask);
        }
        /// <summary>Refresh the tutorial HUD state.</summary>
        public void Refresh()
        {
            if (!tutorial)
                return;
            next.interactable = tutorial.CanContinue;
            // While a mouse button is held the feedback line shows the button, the charge bar and the technique.
            var mouse = tutorial.Mouse;
            feedback.text = tutorial.MouseAim && mouse.Keys.Length > 0 && mouse.Input.Charging != ShotFamily.None ? mouse.Keys + "   " + mouse.Selection : tutorial.Feedback;
            if (lastProgressKind != tutorial.Lesson.kind || lastProgressShot != tutorial.ShotsCompleted)
            {
                lastProgressKind = tutorial.Lesson.kind;
                lastProgressShot = tutorial.ShotsCompleted;
                progress.text = tutorial.Lesson.kind == TutorialKind.Shot ? "ĐÃ LÀM QUEN  " + tutorial.ShotsCompleted + " / 9 CÚ ĐÁNH" : "Khoảng 2–3 phút • Chỉ hướng dẫn cơ bản";
            }
        }
        /// <summary>Update the tutorial HUD once per rendered frame and update object visibility.</summary>
        void Update()
        {
            if (skipDialog.activeSelf && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                skipDialog.SetActive(false);
                tutorial.SetPaused(false);
            }
            var size = new Vector2(Screen.width, Screen.height);
            var area = UiSafeArea.Area;
            if (size != lastResolution || area != lastSafeArea)
            {
                lastResolution = size;
                lastSafeArea = area;
                if (size.x > 0 && size.y > 0)
                {
                    safeArea.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
                    safeArea.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
                    safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
                }
            }
        }
        /// <summary>Update the tutorial HUD after the frame's regular updates and update the touch layout dirty.</summary>
        void LateUpdate()
        {
            if (!tutorial || !touchRoot.activeSelf || !touchLayoutDirty)
                return;
            touchLayoutDirty = false;
            var settings = GameSettings.Current;
            foreach (var control in tutorial.touchControls)
            {
                if (control.Pad)
                    continue;
                int index = control.joystick ? 0 : control.shotMask == 1 ? 1 : control.shotMask == 2 ? 2 : control.shotMask == 4 ? 3 : control.shotMask == 8 ? 7 : 8;
                Vector2 position = settings.touchPositions[index];
                if (settings.leftHanded)
                    position.x = 1 - position.x;
                var rect = (RectTransform)control.transform;
                // Normalized anchors also follow canvas resizing, split-screen and safe area changes.
                rect.anchorMin = rect.anchorMax = position;
                rect.anchoredPosition = Vector2.zero;
            }
        }
        /// <summary>Clean up the tutorial HUD when Unity destroys the component and update the changed.</summary>
        void OnDestroy()
        {
            GameSettings.Changed -= ShowLesson;
        }
    }
}
