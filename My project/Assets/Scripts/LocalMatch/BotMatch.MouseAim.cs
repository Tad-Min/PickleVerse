// Mục đích tệp: điều khiển đánh bóng bằng chuột trong trận đấu với máy.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Bật bằng Cài đặt → Điều khiển → Chuột; WASD vẫn di chuyển.
using UnityEngine;
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    /// <remarks>
    /// Mouse controls of the bot match (Doc/Proccess/PickleVerse_Mouse_Controls_Research.md, option B). The shared
    /// <see cref="MouseAimControl"/> reads the mouse; a release is planned against the incoming ball, and the shot kind
    /// follows from the button, the target, the charge and the predicted contact. The ShotAim disc shows the target and
    /// the shot panel shows the charge.
    /// </remarks>
    public sealed partial class BotMatch
    {
        readonly MouseAimControl mouse = new MouseAimControl();
        AimMarkerView aimView;
        bool mouseApplied;

        /// <summary>True while the settings select mouse shots for the human player.</summary>
        public bool MouseAim => GameControls.MouseAim;
        /// <summary>The landing target under the reticle.</summary>
        public Vector3 AimTarget => mouse.Reticle.World(human ? human.end : -1);
        /// <summary>The reticle, exposed for diagnostics and tests.</summary>
        public AimReticle Reticle => mouse.Reticle;
        float ServerLane => (Rules.Points[Rules.Server] % 2 == 0 ? 1 : -1) * -Actor(Rules.Server).end;
        bool HumanServing => Phase == MatchPhase.PreServe && Rules != null && Rules.Server == 0;

        /// <summary>Follow the settings: a scheme change drops any press and gives back the marker and the cursor.</summary>
        void ApplyControlScheme()
        {
            bool enabled = MouseAim;
            if (enabled == mouseApplied)
                return;
            mouseApplied = enabled;
            ResetMouseAim();
            CancelMouseShot();
            if (!enabled)
            {
                aimView?.Restore();
                mouse.SetCursorLock(false);
            }
        }

        /// <summary>Centre the reticle for a new point and drop any press or pending swing.</summary>
        void ResetMouseAim()
        {
            CancelMouseShot();
            if (Rules == null || !human || !bot)
                return;
            mouse.Reticle.Reset(Rules.Server == 0, ServerLane);
        }

        /// <summary>Drop the current press and any pending swing.</summary>
        void CancelMouseShot() => mouse.Cancel();

        /// <summary>Lock and hide the OS cursor during play; free it for menus, pauses and focus loss.</summary>
        void UpdateCursorLock()
        {
            ApplyControlScheme();
            mouse.SetCursorLock(MouseAim && focused && !Paused && !SettingsOverlay.IsOpen && !SettingsOverlay.Loading && !SceneLoading.IsBlocking &&
                (Phase == MatchPhase.PreServe || Phase == MatchPhase.Rally || Phase == MatchPhase.Settling ||
                 Phase == MatchPhase.BetweenPoints || Phase == MatchPhase.BetweenGames));
        }

        /// <summary>Restore the cursor when the match is disabled or unloaded.</summary>
        void OnDisable() => mouse.SetCursorLock(false);

        /// <summary>Read the mouse once per rendered frame: move the reticle, track the press and commit releases.</summary>
        void TickMouse(bool cancel)
        {
            bool serve = HumanServing, active = Phase == MatchPhase.Rally || serve;
            if (focused && mouse.Read(active, serve, human.end, ServerLane, cancel, out var release))
            {
                mouse.Hold(release, mouse.Reticle.World(human.end), human.Swinging);
                TryStartMouseShot();
            }
            mouse.UpdatePrompt(active, PreviewText);
        }

        /// <summary>Advance a pending mouse swing on the simulation clock.</summary>
        void StepMouseShot(float dt)
        {
            if (!mouse.Pending || TryStartMouseShot() || !mouse.Pending)
                return;
            if (mouse.Expire(dt))
                mouse.Notice(Rules.ExpectedHitter != 0 ? "Chưa tới lượt bạn đánh" : "Bóng ngoài tầm vợt • thả gần lúc bóng tới hơn");
        }

        /// <summary>Start the pending swing when the planned contact is inside the swing window.</summary>
        bool TryStartMouseShot()
        {
            if (!mouse.Pending)
                return false;
            bool serve = HumanServing;
            if (Phase != MatchPhase.Rally && !serve)
            {
                mouse.Drop();
                return false;
            }
            if (human.Swinging || Paused)
                return false;
            var release = mouse.PendingRelease;
            if (serve)
            {
                mouse.Drop();
                var context = new ShotContext { family = release.family, charge = release.charge, serving = true };
                return RequestShot(0, ShotClassifier.Intent(context, mouse.PendingTarget, release.overhold));
            }
            if (!Rules.Live || Rules.ExpectedHitter != 0)
                return false;
            if (!MouseShotPlanner.Plan(PlannerBody.Of(human), release.family, release.charge, release.overhold,
                    mouse.PendingTarget, BallPosition, BallVelocity, Rules.Bounces > 0, Rules.Stroke <= 2, out var plan) || !plan.StartNow)
                return false;
            mouse.Drop();
            return RequestShot(0, plan.intent, plan.contactTime, plan.contactPoint);
        }

        /// <summary>Launch an aimed shot: scatter the target by charge and contact grade, then solve the flight.</summary>
        Vector3 LaunchAimed(MatchActor actor, ShotIntent shot)
        {
            int seed = unchecked(TotalRallies * 7919 + Rules.Stroke * 131 + actor.playerId * 17 + 1);
            var velocity = ShotTrajectory.LaunchAimed(shot, BallPosition, actor.LastContactGrade, seed, out bool limited);
            if (limited && actor.playerId == 0 && shot.family == ShotFamily.Hard && shot.kind != ShotKind.Serve)
                mouse.Notice("Bóng thấp: lực bị giảm để bóng qua lưới");
            return velocity;
        }

        /// <summary>Predict the shot a release now would play, with a kitchen warning before a volley there.</summary>
        string PreviewText(ShotFamily family, float charge, float overhold, out bool warning)
        {
            warning = false;
            if (HumanServing)
                return "Giao bóng • " + MouseAimControl.Percent(charge, overhold);
            if (!Rules.Live || Rules.ExpectedHitter != 0)
                return "Chuẩn bị • " + MouseAimControl.Percent(charge, overhold);
            return MouseAimControl.RallyPreview(PlannerBody.Of(human), family, charge, overhold, mouse.Reticle.World(human.end),
                BallPosition, BallVelocity, Rules.Bounces > 0, Rules.Stroke <= 2, out warning);
        }

        /// <summary>Show the reticle on the existing ShotAim disc, sized to the landing error and coloured by family.</summary>
        void UpdateAimReticle()
        {
            aimView ??= new AimMarkerView(aimMarker);
            mouse.ShowMarker(aimView, !Paused && (Phase == MatchPhase.Rally || HumanServing), human.end, human);
        }
    }
}
