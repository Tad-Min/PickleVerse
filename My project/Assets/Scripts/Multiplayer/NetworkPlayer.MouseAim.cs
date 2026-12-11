// Mục đích tệp: điều khiển đánh bóng bằng chuột cho người chơi trong trận trực tuyến.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Máy khách gửi điểm ngắm và lực; máy chủ lập kế hoạch cú đánh.
using System;
using UnityEngine;
using PickleVerse.LocalMatch;
using PickleVerse.Settings;
using LocalIntent = PickleVerse.LocalMatch.ShotIntent;

namespace PickleVerse.Multiplayer
{
    /// <remarks>
    /// Mouse controls online. The client reads the mouse like the bot match and sends a release once its own plan
    /// says the swing must start. The "shot" message then carries the target, the button and the charge; the authority
    /// keeps the target inside the aim area and plans the kind and contact itself (<see cref="NetworkMatch.TrySwing"/>).
    /// </remarks>
    public sealed partial class NetworkPlayer
    {
        readonly MouseAimControl mouse = new MouseAimControl();
        bool mouseApplied, waitingServe;
        int rallyStrokes, seenHitTeam = -1;

        /// <summary>True while the settings select mouse shots for this player.</summary>
        public bool MouseAim => IsLocalHuman && GameControls.MouseAim;
        /// <summary>The shared mouse control, for the court UI and tests.</summary>
        public MouseAimControl Mouse => mouse;
        float ServeLane => transform.position.x < 0 ? -1 : 1;

        /// <summary>True when this player serves now.</summary>
        bool MouseServing(NetworkMatch match) => match.WaitingServe && match.ServerTeam == Team && match.ServerIndex == Index;

        /// <summary>
        /// Lock the cursor while the match is in play; free it for pauses, menus, answer boxes and between games.
        /// A scheme change in the settings drops any press.
        /// </summary>
        void UpdateMouseLock(NetworkMatch match)
        {
            bool enabled = MouseAim;
            if (enabled != mouseApplied)
            {
                mouseApplied = enabled;
                mouse.Cancel();
                if (match)
                    mouse.Reticle.Reset(MouseServing(match), ServeLane);
            }
            var ui = MultiplayerCourtUI.Instance;
            mouse.SetCursorLock(enabled && match && match.IsSpawned && match.Started && !match.Paused && !match.Finished && !match.BetweenGames &&
                Connected && CanReadKeyboard() && Application.isFocused && !InputBlocked() && !(ui && ui.PointerWanted));
        }

        /// <summary>Count the strokes of the rally from the replicated last hitter: the first two must bounce.</summary>
        void TrackRally(NetworkMatch match)
        {
            // A new rally centres the reticle, in the receiving box for the server, as the bot match does each point.
            if (match.WaitingServe && !waitingServe)
            {
                mouse.Cancel();
                mouse.Reticle.Reset(MouseServing(match), ServeLane);
            }
            waitingServe = match.WaitingServe;
            if (match.WaitingServe || match.LastHitTeam < 0)
            {
                rallyStrokes = 0;
                seenHitTeam = -1;
                return;
            }
            if (match.LastHitTeam != seenHitTeam)
            {
                seenHitTeam = match.LastHitTeam;
                rallyStrokes++;
            }
        }

        /// <summary>Read the mouse once per rendered frame: move the reticle, track the press and send releases.</summary>
        void TickMouse(NetworkMatch match, bool canPlay)
        {
            if (!match || !match.IsSpawned)
                return;
            TrackRally(match);
            bool serve = MouseServing(match), active = canPlay && (serve || match.Ball.live);
            bool cancel = canPlay && CanReadKeyboard() && GameControls.Pressed(GameAction.CancelShot);
            if (mouse.Read(active, serve, CourtEnd, ServeLane, cancel, out var release))
                mouse.Hold(release, mouse.Reticle.World(CourtEnd), Actor.Swinging);
            if (!active && mouse.Pending)
                mouse.Drop();
            if (mouse.Pending && !TryStartMouseShot(match) && mouse.Expire(Time.deltaTime))
                mouse.Notice(match.LastHitTeam == Team ? "Chưa tới lượt đội bạn đánh" : "Bóng ngoài tầm vợt • thả gần lúc bóng tới hơn");
            mouse.UpdatePrompt(active, (ShotFamily family, float charge, float overhold, out bool warning) => PreviewText(match, family, charge, overhold, out warning));
        }

        /// <summary>Send the pending release when the planned contact is inside the swing window.</summary>
        bool TryStartMouseShot(NetworkMatch match)
        {
            if (!mouse.Pending || Actor.Swinging)
                return false;
            var release = mouse.PendingRelease;
            if (MouseServing(match))
            {
                mouse.Drop();
                var context = new ShotContext { family = release.family, charge = release.charge, serving = true };
                SendMouseShot(match, ShotClassifier.Intent(context, mouse.PendingTarget, release.overhold), -1, default);
                return true;
            }
            if (!match.Ball.live || match.LastHitTeam == Team)
                return false;
            Vector3 ball = match.Body ? match.Body.position : match.Ball.position;
            if (!MouseShotPlanner.Plan(PlannerBody.Of(Actor), release.family, release.charge, release.overhold, mouse.PendingTarget,
                    ball, match.Ball.velocity, match.Bounces > 0, rallyStrokes <= 2, out var plan) || !plan.StartNow)
                return false;
            mouse.Drop();
            SendMouseShot(match, plan.intent, plan.contactTime, plan.contactPoint);
            return true;
        }

        /// <summary>Predict the swing locally and send the aimed shot to the authority.</summary>
        void SendMouseShot(NetworkMatch match, LocalIntent local, float delay, Vector3 contact)
        {
            pendingShotMask = 0;
            pendingShot = local;
            var intent = BotMatchGameplayService.FromLocal(local);
            string requestId = Guid.NewGuid().ToString("N");
            if (!IsServer)
            {
                Vector3 predictedBall = contact;
                if (delay <= 0)
                {
                    Vector3 ball = match.Body ? match.Body.position : match.Ball.position;
                    delay = PickleVerse.LocalMatch.PaddleContact.Anticipation(Actor, local, ball, match.Ball.velocity, out predictedBall);
                }
                predictedShots.Add(requestId);
                Actor.RenderNetworkSwing(local, predictedBall, delay, 0);
                SetActiveShotKeys();
            }
            AimedShotServerRpc(intent, LocalAxes(), LocalRun(), requestId, Frame.motionEpoch);
        }

        /// <summary>Predict the shot a release now would play, with a kitchen warning before a volley there.</summary>
        string PreviewText(NetworkMatch match, ShotFamily family, float charge, float overhold, out bool warning)
        {
            warning = false;
            if (MouseServing(match))
                return "Giao bóng • " + MouseAimControl.Percent(charge, overhold);
            if (!match.Ball.live || match.LastHitTeam == Team)
                return "Chuẩn bị • " + MouseAimControl.Percent(charge, overhold);
            Vector3 ball = match.Body ? match.Body.position : match.Ball.position;
            return MouseAimControl.RallyPreview(PlannerBody.Of(Actor), family, charge, overhold, mouse.Reticle.World(CourtEnd),
                ball, match.Ball.velocity, match.Bounces > 0, rallyStrokes <= 2, out warning);
        }

        /// <summary>Show the reticle on the match's ShotAim disc while this player can hit.</summary>
        public void ShowReticle(AimMarkerView view)
        {
            var match = NetworkMatch.Instance;
            bool visible = Actor && match && match.IsSpawned && match.Started && !match.Paused && !match.Finished && !match.BetweenGames &&
                !InputBlocked() && (MouseServing(match) || match.Ball.live && match.LastHitTeam != Team || Actor.Swinging);
            mouse.ShowMarker(view, visible, CourtEnd, Actor);
        }

        /// <summary>
        /// Handle an aimed shot request on the authority. Only the button, the charge and the target are taken from the
        /// client; <see cref="NetworkMatch.TrySwing"/> contains the target and plans the kind.
        /// </summary>
        void AimedShotFrom(int kind, bool attack, Vector2 axes, bool run, string requestId, int epoch, int family, float charge, float overhold, Vector2 target)
        {
            bool finite = !float.IsNaN(charge) && !float.IsInfinity(charge) && !float.IsNaN(overhold) && !float.IsInfinity(overhold) &&
                !float.IsNaN(target.x) && !float.IsInfinity(target.x) && !float.IsNaN(target.y) && !float.IsInfinity(target.y);
            if (!finite || family != (int)ShotFamily.Hard && family != (int)ShotFamily.Soft)
            {
                if (epoch == Frame.motionEpoch && receivedShots.Add(requestId))
                    RejectShotClientRpc(requestId, epoch);
                return;
            }
            ShotFrom(new ShotIntent
            {
                kind = (ShotKind)kind,
                attack = attack,
                aimed = true,
                target = new Vector3(target.x, PickleVerse.Rules.Court.BallRadius, target.y),
                charge = charge,
                overhold = overhold,
                family = (ShotFamily)family,
                aimedKind = PickleVerse.LocalMatch.ShotKind.Drive
            }, axes, run, requestId, epoch);
        }

        /// <summary>Send an aimed shot request to the authority.</summary>
        void AimedShotServerRpc(ShotIntent intent, Vector2 axes, bool run, string requestId, int epoch) =>
            Send("shot", (int)intent.kind, intent.attack, intent.crossCourt, axes.x, axes.y, run, requestId, epoch,
                (int)intent.family, intent.charge, intent.overhold, intent.target.x, intent.target.z);
    }
}
