// Mục đích tệp: điều khiển đánh bóng bằng chuột trong bài luyện tập.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Mỗi bài giữ kỹ thuật của nó; chuột chọn nút, lực và điểm rơi.
using UnityEngine;
using PickleVerse.Progression;
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    /// <remarks>
    /// With mouse shots a drill keeps its technique and its scripted feed. The release must use the technique's button
    /// (and the power charge when the drill asks for power), keeps the drill's timing checks, and lands near the
    /// reticle instead of the engine's target, so the target ring is met by aiming at it.
    /// </remarks>
    public sealed partial class TrainingDirector
    {
        readonly MouseAimControl mouse = new MouseAimControl();
        AimMarkerView aimView;
        bool mouseApplied;

        /// <summary>True while the settings select mouse shots.</summary>
        public bool MouseAim => GameControls.MouseAim;
        /// <summary>The shared mouse control, for the HUD and tests.</summary>
        public MouseAimControl Mouse => mouse;
        /// <summary>The technique the current trial asks for.</summary>
        public ShotIntent ExpectedShot => expected;
        bool MouseServing => Lesson != null && Lesson.skill == TrainingSkill.Serve;
        float ServerLane => ((rules?.Points[0] ?? 0) % 2 == 0 ? 1 : -1) * -player.end;
        bool MouseActive => Phase == TrainingPhase.Practice && !Paused && !PartnerTurn && !hit && !outgoing;

        /// <summary>Lock the cursor during a practice attempt; free it for the catalogue, briefing, results and menus.</summary>
        void UpdateCursorLock()
        {
            bool enabled = MouseAim;
            if (enabled != mouseApplied)
            {
                mouseApplied = enabled;
                mouse.Cancel();
                if (!enabled)
                    aimView?.Restore();
            }
            mouse.SetCursorLock(enabled && Application.isFocused && !Paused && !leaving && !SettingsOverlay.IsOpen && !SettingsOverlay.Loading &&
                !SceneLoading.IsBlocking && (Phase == TrainingPhase.Practice || Phase == TrainingPhase.Recovery));
        }

        /// <summary>Give the cursor back when the training scene is disabled or unloaded.</summary>
        void OnDisable() => mouse.SetCursorLock(false);

        /// <summary>Centre the reticle for the next trial.</summary>
        void ResetMouseAim()
        {
            mouse.Cancel();
            if (Lesson != null && player)
                mouse.Reticle.Reset(MouseServing, ServerLane);
        }

        /// <summary>Read the mouse once per rendered frame and check a release against the drill.</summary>
        void TickMouse()
        {
            bool active = MouseActive;
            if (mouse.Read(active, MouseServing, player.end, ServerLane, GameControls.Pressed(GameAction.CancelShot), out var release))
                MouseInput(release);
            mouse.UpdatePrompt(active, PreviewText);
        }

        /// <summary>Play the drill's technique with a mouse release, or fail the trial when the button or power is wrong.</summary>
        void MouseInput(MouseShotRelease release)
        {
            if (!MouseActive)
                return;
            string problem = MouseDrill.Check(expected, ExpectedMask, release);
            var shot = MouseDrill.Shot(expected, release, mouse.Reticle.World(player.end));
            float? rawTiming = incoming && Lesson.skill != TrainingSkill.Serve && problem == null ? flightTime + shot.ContactDelay - feed.duration : (float?)null;
            telemetry?.RawMouse(release, Time.unscaledTimeAsDouble, problem == null ? shot : (ShotIntent?)null, rawTiming);
            if (problem != null)
            {
                Fail(TrainingError.WrongInput);
                Feedback = "Sai nút hoặc lực • " + problem;
                mouse.Notice(problem);
                return;
            }
            Commit(shot);
        }

        /// <summary>Name the drill's technique while a button is held, or the button the drill needs.</summary>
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

        /// <summary>Launch an aimed return toward the reticle, scattered by charge and contact grade.</summary>
        Vector3 LaunchAimed(MatchActor actor, ShotIntent shot)
        {
            int seed = unchecked((Session?.trials ?? 0) * 7919 + (Session?.contacts ?? 0) * 131 + actor.playerId * 17 + 1);
            return ShotTrajectory.LaunchAimed(shot, ballPosition, actor.LastContactGrade, seed, out _);
        }

        /// <summary>Show the reticle during a practice attempt with mouse shots; keep the disc hidden otherwise.</summary>
        void UpdateAimReticle()
        {
            if (!aimMarker)
                return;
            aimView ??= new AimMarkerView(aimMarker);
            mouse.ShowMarker(aimView, MouseAim && Phase == TrainingPhase.Practice && !Paused && !PartnerTurn, player.end, player);
        }
    }
}
