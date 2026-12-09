// Mục đích tệp: điều khiển đánh bóng bằng chuột trong phần hướng dẫn.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Mỗi bài đánh bóng kiểm tra nút, lực và hướng ngắm.
using UnityEngine;
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    /// <remarks>
    /// With mouse shots each shot lesson checks the release instead of the key combination: the technique's button,
    /// the power charge for the power lessons and a cross-court target for the cross lessons. As with the keys, a
    /// correct release is held until the ball arrives, and the return lands near the reticle.
    /// </remarks>
    public sealed partial class TutorialDirector
    {
        readonly MouseAimControl mouse = new MouseAimControl();
        AimMarkerView aimView;
        ShotIntent mouseShot;
        bool mouseBuffered, mouseApplied;

        /// <summary>True while the settings select mouse shots.</summary>
        public bool MouseAim => GameControls.MouseAim;
        /// <summary>The shared mouse control, for the HUD and tests.</summary>
        public MouseAimControl Mouse => mouse;
        bool MouseActive => Lesson.kind == TutorialKind.Shot && !Paused && successTimer <= 0;

        /// <summary>Lock the cursor during the shot lessons; free it for the other lessons, pauses and menus.</summary>
        void UpdateCursorLock()
        {
            bool enabled = MouseAim;
            if (enabled != mouseApplied)
            {
                mouseApplied = enabled;
                mouse.Cancel();
                mouseBuffered = false;
                if (!enabled)
                    aimView?.Restore();
            }
            mouse.SetCursorLock(enabled && Application.isFocused && !Paused && !SettingsOverlay.IsOpen && !SettingsOverlay.Loading &&
                !SceneLoading.IsBlocking && Lesson.kind == TutorialKind.Shot);
        }

        /// <summary>Give the cursor back when the tutorial scene is disabled or unloaded.</summary>
        void OnDisable() => mouse.SetCursorLock(false);

        /// <summary>Centre the reticle for a new lesson.</summary>
        void ResetMouseAim()
        {
            mouse.Cancel();
            mouseBuffered = false;
            mouse.Reticle.Reset(false, 1);
        }

        /// <summary>Read the mouse once per rendered frame and check a release against the lesson.</summary>
        void TickMouse()
        {
            bool active = MouseActive;
            if (mouse.Read(active, false, player.end, 1, GameControls.Pressed(GameAction.CancelShot), out var release))
                MouseInput(release);
            mouse.UpdatePrompt(active, PreviewText);
        }

        /// <summary>Hold a correct release for the incoming ball, or say what the lesson needs.</summary>
        void MouseInput(MouseShotRelease release)
        {
            if (!MouseActive)
                return;
            var target = mouse.Reticle.World(player.end);
            string problem = TutorialCurriculum.MouseProblem(Lesson.mask, release, target, player.transform.position.x);
            if (problem != null)
            {
                Feedback = problem + ". Giữ đúng nút rồi thả khi bóng đang tới.";
                mouse.Notice(problem);
                return;
            }
            mouseShot = MouseDrill.Shot(expected, release, target);
            mouseBuffered = buffered = true;
            Feedback = "Đã chọn đúng cú đánh. Đón bóng đang tới.";
        }

        /// <summary>Name the lesson's technique while a button is held, or the button the lesson needs.</summary>
        string PreviewText(ShotFamily family, float charge, float overhold, out bool warning)
        {
            warning = false;
            var needed = MouseDrill.Family(expected.kind);
            if (needed != ShotFamily.None && needed != family)
            {
                warning = true;
                return "Bài này dùng " + MouseAimControl.ButtonName(needed);
            }
            return ShotIntent.Name(expected.kind) + " • " + MouseAimControl.Percent(charge, overhold);
        }

        /// <summary>Launch the lesson's return toward the reticle, scattered by charge and contact grade.</summary>
        Vector3 LaunchAimed(MatchActor actor, ShotIntent shot)
        {
            int seed = unchecked(LessonIndex * 7919 + ShotsCompleted * 131 + Mathf.RoundToInt(Elapsed * 10) + 1);
            return ShotTrajectory.LaunchAimed(shot, ballPosition, actor.LastContactGrade, seed, out _);
        }

        /// <summary>Show the reticle during the shot lessons with mouse shots; keep the disc hidden otherwise.</summary>
        void UpdateAimReticle()
        {
            if (!aimMarker)
                return;
            aimView ??= new AimMarkerView(aimMarker);
            mouse.ShowMarker(aimView, MouseAim && Lesson.kind == TutorialKind.Shot && !Paused, player.end, player);
        }
    }
}
