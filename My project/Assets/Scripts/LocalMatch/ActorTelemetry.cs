// Mục đích tệp: thành phần nhân vật dữ liệu đo lường.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Progression;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    public sealed class ActorTelemetry : MonoBehaviour
    {
        CoachingSession session;
        MatchActor actor;
        bool prepared;
        ShotTelemetry pending, lastContact, lastVolley;
        int inputStroke = -1, currentStroke, currentRally, currentBounces;
        int? currentGame;
        /// <summary>Bind the actor.</summary>
        public static ActorTelemetry Bind(MatchActor actor, CoachingSession session)
        {
            var recorder = actor.GetComponent<ActorTelemetry>() ?? actor.gameObject.AddComponent<ActorTelemetry>();
            if (recorder.session != session) { recorder.pending=null; recorder.lastContact=null; recorder.lastVolley=null; recorder.prepared=false; recorder.inputStroke=-1; }
            recorder.actor = actor; recorder.session = session;
            return recorder;
        }
        /// <summary>Update the prepared for actor telemetry.</summary>
        public void Input(ShotIntent intent)
        {
            if (prepared) { prepared = false; return; }
            pending = session?.Attempt(intent.kind.ToString(), intent.kind == ShotKind.Serve ? "Serve" : intent.kind.ToString(),
                "client-observed", Time.unscaledTimeAsDouble);
            if (pending != null) { pending.rally = currentRally; pending.bounces = currentBounces; pending.gameNumber = currentGame; }
            inputStroke = currentStroke;
        }
        /// <summary>Record the current practice trial outcome on the pending shot telemetry.</summary>
        public void Trial(string kind, string technique, string referenceId = null)
        {
            pending = session?.Attempt(kind, technique, "training-trial", Time.unscaledTimeAsDouble);
            lastContact = lastVolley = null;
            if (pending != null) pending.referenceId = referenceId;
            prepared = true;
        }
        /// <summary>Process raw input and update the raw pressed at.</summary>
        public void RawInput(ShotInput input, ShotIntent? intent, float? timingError)
        {
            if (pending == null) return;
            // Ghi thời điểm và vị trí lúc người chơi thao tác. Python ưu tiên dấu vết này khi chấm sớm hoặc muộn.
            pending.rawPressedAt = input.PressedAt;
            pending.rawReleasedAt = input.ReleasedAt;
            pending.rawInputMask = input.ObservedMask;
            pending.rawPosition = Vector(actor.transform.position);
            pending.rawTimingError = timingError;
            pending.rawTechnique = intent?.kind.ToString();
            pending.rawCrossCourt = intent?.cross;
            pending.rawPower = intent?.power;
        }
        /// <summary>
        /// Record a mouse release like <see cref="RawInput"/>. The mask keeps the key-bit meaning of the contract: the
        /// hard button maps to the drive bit, the soft button to the dink bit, and a power charge adds the power bit.
        /// </summary>
        public void RawMouse(MouseShotRelease release, double releasedAt, ShotIntent? intent, float? timingError)
        {
            if (pending == null) return;
            pending.rawPressedAt = releasedAt - release.held;
            pending.rawReleasedAt = releasedAt;
            pending.rawInputMask = (release.family == ShotFamily.Soft ? 2 : 1) | (release.family == ShotFamily.Hard && release.charge >= ShotClassifier.PowerCharge ? 8 : 0);
            pending.rawPosition = Vector(actor.transform.position);
            pending.rawTimingError = timingError;
            pending.rawTechnique = intent?.kind.ToString();
            pending.rawCrossCourt = intent?.cross;
            pending.rawPower = intent?.power;
        }
        /// <summary>Update the last contact for actor telemetry.</summary>
        public void Contact(Vector3 point, bool volley, bool success)
        {
            var shot = pending;
            if (shot == null) return;
            lastContact = shot;
            if (volley) lastVolley=shot;
            shot.contact = Vector(point); shot.leftFoot = Point(actor.Feet(true)); shot.rightFoot = Point(actor.Feet(false));
            shot.timingError = actor.SwingTime - actor.ContactDelay;
            // Đánh dấu phần game đã hỗ trợ để bộ luật biết dữ liệu nào phản ánh thao tác của người chơi.
            // A mouse shot lands where the player aimed, so its target is the player's choice, not the engine's.
            shot.assisted = true; shot.engineAimed = !actor.Intent.aimed;
            shot.volley = volley; shot.kitchen = actor.InKitchen; shot.outcome = success ? "Contact" : "Fault";
            shot.bounces = shot.kind == "Serve" || volley ? 0 : 1;
        }
        /// <summary>Update the volley for actor telemetry.</summary>
        public void Outcome(string outcome)
        {
            var shot = outcome == "Momentum" ? lastVolley ?? lastContact ?? pending : outcome == "Out" || outcome == "Net" ? lastContact ?? pending : pending;
            if (shot == null) return;
            shot.outcome = outcome;
            if (outcome == "Kitchen") { shot.volley = true; shot.kitchen = true; }
            if (outcome == "Momentum") { shot.volley = true; shot.momentum = true; }
        }
        /// <summary>Attach the player's recovery outcome to the pending telemetry sample.</summary>
        public void Recovery(bool recovered)
        {
            if (pending != null) pending.recovered = recovered;
        }
        /// <summary>Update the landing for actor telemetry.</summary>
        public void Landing(Vector3 point) { if (lastContact != null) lastContact.landing = Vector(point); }
        /// <summary>Process net clearance and update the net clearance.</summary>
        public void NetClearance(float height) { if (lastContact != null) lastContact.netClearance = height; }
        /// <summary>Update the current stroke for actor telemetry.</summary>
        public void Context(int stroke, int rally, int bounces, int? game = null)
        {
            currentStroke=stroke; currentRally=rally; currentBounces=bounces;
            currentGame = game;
        }
        /// <summary>Process missed opportunity and update the pending state.</summary>
        public void MissedOpportunity(bool serve, int stroke, int rally, int game)
        {
            if (pending == null || inputStroke != stroke || pending.rally != rally)
                pending=session?.Attempt(serve ? "Serve" : "Unknown",serve ? "Serve" : "Unknown","missed-opportunity",Time.unscaledTimeAsDouble);
            if (pending != null) { pending.rally=rally; pending.gameNumber=game; pending.outcome=serve ? "LateServe" : "Miss"; }
        }
        /// <summary>Request a checkpoint for the current coaching telemetry session.</summary>
        public void Checkpoint() { if (session != null) CoachingRuntime.Instance?.Checkpoint(session); }
        /// <summary>Create the vector for actor telemetry.</summary>
        static float[] Vector(Vector3 v) => new[] { v.x, v.y, v.z };
        /// <summary>Convert a Unity position to the three-coordinate telemetry payload.</summary>
        static float[] Point(PickleVerse.Rules.CourtPoint p) => new[] { p.x, p.y, p.z };
    }
}
