// Mục đích tệp: điều khiển đánh bóng bằng chuột dùng chung cho đấu máy, trận trực tuyến, luyện tập và hướng dẫn.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Người chơi chọn trong Cài đặt → Điều khiển → Chuột.
using UnityEngine;
using UnityEngine.InputSystem;
using PickleVerse.Rules;
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    /// <summary>
    /// The mouse shot controls every mode shares when Settings → Điều khiển selects Chuột. The mouse moves a landing
    /// target on the opponent's half; holding the left button charges a hard shot and the right button a soft one;
    /// releasing swings. WASD and Shift still move. This class reads the mouse, keeps the press, the reticle, a
    /// release waiting for the ball and the shot panel text; each mode decides what a release plays (the bot match and
    /// online plan a rally shot, training and the tutorial check it against the drill).
    /// </summary>
    public sealed class MouseAimControl
    {
        /// <summary>A preview of the shot a release would play now, and whether it is a fault to warn about.</summary>
        public delegate string Preview(ShotFamily family, float charge, float overhold, out bool warning);

        public const float SwingWaitLimit = .35f, NoticeSeconds = 1.4f, IdleRadius = .18f, PreviewInterval = .08f;
        public static readonly Color HardColor = new Color(1f, .74f, .48f), SoftColor = new Color(.51f, .9f, .8f),
            IdleColor = new Color(.92f, .96f, 1f), WarningColor = new Color(1f, .42f, .42f);
        public readonly MouseShotInput Input = new MouseShotInput();
        public readonly AimReticle Reticle = new AimReticle();
        /// <summary>True while this control holds the OS cursor locked and hidden.</summary>
        public bool CursorLocked { get; private set; }
        /// <summary>True while a release waits for the ball to come into the swing window.</summary>
        public bool Pending { get; private set; }
        public MouseShotRelease PendingRelease { get; private set; }
        public Vector3 PendingTarget { get; private set; }
        /// <summary>First line of the shot panel: the button and the charge bar. Empty when nothing is held or shown.</summary>
        public string Keys { get; private set; } = "";
        /// <summary>Second line of the shot panel: the predicted shot, a wait message or a short notice.</summary>
        public string Selection { get; private set; } = "";
        /// <summary>True when the preview warns that the shot would be a fault (a volley in the kitchen).</summary>
        public bool Warning { get; private set; }
        float pendingWait, noticeUntil, nextPreview;
        string notice = "", shownFeedback = "";

        /// <summary>The on-screen name of the button of a shot family.</summary>
        public static string ButtonName(ShotFamily family) => family == ShotFamily.Soft ? "CHUỘT PHẢI" : "CHUỘT TRÁI";
        /// <summary>The colour of the reticle and charge bar for a shot family.</summary>
        public static Color FamilyColor(ShotFamily family) => family == ShotFamily.Soft ? SoftColor : family == ShotFamily.Hard ? HardColor : IdleColor;
        /// <summary>Charge as a percentage, with a note once the press is held past full charge.</summary>
        public static string Percent(float charge, float overhold) => Mathf.RoundToInt(Mathf.Clamp01(charge) * 100) + "%" + (overhold > 0 ? " • giữ quá lâu" : "");

        /// <summary>Ten-segment charge bar in the family's colour.</summary>
        public static string ChargeBar(float charge, ShotFamily family)
        {
            int filled = Mathf.RoundToInt(Mathf.Clamp01(charge) * 10);
            return "<color=#" + (family == ShotFamily.Soft ? "83E6CD" : "F9BC7A") + ">" + new string('|', filled) +
                   "</color><color=#5A6470>" + new string('|', 10 - filled) + "</color>";
        }

        /// <summary>
        /// Rally preview shared by the bot match and online: the shot a release now would play, with a warning when it
        /// would be a volley while the player stands in the kitchen.
        /// </summary>
        public static string RallyPreview(in PlannerBody body, ShotFamily family, float charge, float overhold, Vector3 target,
            Vector3 ball, Vector3 velocity, bool bounced, bool mustBounce, out bool warning)
        {
            warning = false;
            string percent = Percent(charge, overhold);
            if (!MouseShotPlanner.Plan(body, family, charge, overhold, target, ball, velocity, bounced, mustBounce, out var plan))
                return "Chờ bóng • " + percent;
            warning = plan.Volley && body.inKitchen;
            string text = ShotIntent.Name(plan.intent.kind) + " • " + percent;
            return warning ? text + "\n<color=#FF6B6B>Đang trong vùng cấm vô lê: vô lê sẽ phạm lỗi</color>" : text;
        }

        /// <summary>Lock and hide the OS cursor while <paramref name="locked"/>; give it back otherwise.</summary>
        public void SetCursorLock(bool locked)
        {
            if (locked == CursorLocked)
                return;
            CursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            // The click that focused the window, or any press begun before the lock, never fires a shot.
            if (locked)
                Input.Cancel();
        }

        /// <summary>
        /// Read the mouse once per rendered frame: move the reticle and track the press. Outside play
        /// (<paramref name="active"/> false) a held button stays ignored until it is released, as with the keys.
        /// Returns true with the release when the player lets go of a button during play.
        /// </summary>
        public bool Read(bool active, bool serving, int end, float serverLane, bool cancel, out MouseShotRelease release)
        {
            release = default;
            var mouse = Mouse.current;
            bool reading = mouse != null && CursorLocked;
            if (reading)
            {
                Reticle.Move(mouse.delta.ReadValue(), end, serving, serverLane);
                if (mouse.middleButton.wasPressedThisFrame)
                    Reticle.Reset(serving, serverLane);
            }
            bool hard = reading && mouse.leftButton.isPressed, soft = reading && mouse.rightButton.isPressed;
            double now = Time.unscaledTimeAsDouble;
            if (!active)
            {
                Input.Cancel();
                Input.Tick(hard, soft, false, now, out _);
                return false;
            }
            // Preserve a click whose press and release both arrived between two rendered frames.
            bool tapHard = reading && mouse.leftButton.wasPressedThisFrame && !hard;
            bool tapSoft = reading && mouse.rightButton.wasPressedThisFrame && !soft;
            if (tapHard || tapSoft)
                Input.Tick(hard || tapHard, soft || tapSoft, cancel, now, out _);
            bool released = Input.Tick(hard, soft, cancel, now, out release);
            if (Input.Feedback != shownFeedback)
            {
                shownFeedback = Input.Feedback;
                if (shownFeedback.Length > 0)
                    Notice(shownFeedback);
            }
            return released;
        }

        /// <summary>Keep a release until the ball reaches the swing window; a release during a swing may wait longer.</summary>
        public void Hold(MouseShotRelease release, Vector3 target, bool swinging)
        {
            PendingRelease = release;
            PendingTarget = target;
            pendingWait = MouseShotPlanner.EarlyBuffer + (swinging ? SwingWaitLimit : 0);
            Pending = true;
        }

        /// <summary>Forget the pending release once it has started a swing or can no longer start one.</summary>
        public void Drop() => Pending = false;

        /// <summary>Count down the pending release on the simulation clock; true once it has run out and been dropped.</summary>
        public bool Expire(float dt)
        {
            if (!Pending)
                return false;
            pendingWait -= dt;
            if (pendingWait > 0)
                return false;
            Pending = false;
            return true;
        }

        /// <summary>Drop the current press, any pending release and the shot panel text.</summary>
        public void Cancel()
        {
            Input.Cancel();
            Pending = false;
            Warning = false;
            Keys = Selection = "";
        }

        /// <summary>Show a short notice in the shot panel.</summary>
        public void Notice(string text)
        {
            notice = text;
            noticeUntil = Time.unscaledTime + NoticeSeconds;
        }

        /// <summary>
        /// Refresh the shot panel text: the button, the charge bar and the preview while a button is held during play;
        /// then the pending wait or a notice. <paramref name="preview"/> runs at most every <see cref="PreviewInterval"/>.
        /// </summary>
        public void UpdatePrompt(bool active, Preview preview)
        {
            double now = Time.unscaledTimeAsDouble;
            var family = Input.Charging;
            if (family != ShotFamily.None && active)
            {
                float charge = Input.Charge(now), overhold = Input.Overhold(now);
                Keys = ButtonName(family) + "  " + ChargeBar(charge, family);
                if (Time.unscaledTime >= nextPreview)
                {
                    nextPreview = Time.unscaledTime + PreviewInterval;
                    bool warning = false;
                    Selection = preview != null ? preview(family, charge, overhold, out warning) : Percent(charge, overhold);
                    Warning = warning;
                }
                return;
            }
            nextPreview = 0;
            Warning = false;
            if (Pending)
            {
                Keys = ButtonName(PendingRelease.family);
                Selection = "Chờ bóng tới…";
            }
            else if (Time.unscaledTime < noticeUntil)
            {
                Keys = "CHUỘT";
                Selection = notice;
            }
            else Keys = Selection = "";
        }

        /// <summary>
        /// Show the reticle on <paramref name="view"/>: the landing error of the held press, the pending release or the
        /// actor's aimed swing, in the family's colour; a small white disc when nothing is held.
        /// </summary>
        public void ShowMarker(AimMarkerView view, bool visible, int end, MatchActor actor)
        {
            if (view == null)
                return;
            if (!visible)
            {
                view.Hide();
                return;
            }
            double now = Time.unscaledTimeAsDouble;
            var family = Input.Charging;
            var target = Reticle.World(end);
            float radius = IdleRadius;
            var color = IdleColor;
            if (family != ShotFamily.None)
            {
                radius = ShotTrajectory.ScatterRadius(family, Input.Charge(now), Input.Overhold(now), HitGrade.Good, false);
                color = Warning ? WarningColor : FamilyColor(family);
            }
            else if (Pending)
            {
                radius = ShotTrajectory.ScatterRadius(PendingRelease.family, PendingRelease.charge, PendingRelease.overhold, HitGrade.Good, false);
                color = FamilyColor(PendingRelease.family);
                target = PendingTarget;
            }
            else if (actor && actor.Swinging && actor.Intent.aimed)
            {
                var shot = actor.Intent;
                radius = ShotTrajectory.ScatterRadius(shot.family, shot.charge, shot.overhold, HitGrade.Good, shot.BeforeBounce);
                color = FamilyColor(shot.family);
                target = shot.target;
            }
            view.Show(target, radius, color);
        }
    }

    /// <summary>
    /// Checks a mouse release against a drill written for a key mask (training and the tutorial). The drill keeps its
    /// technique, so its scripted feed still fits: the release must use the technique's button, and the power charge
    /// when the mask asks for power. A cross drill is met by aiming at the cross target.
    /// </summary>
    public static class MouseDrill
    {
        /// <summary>The button of a technique: soft for the dink, drop and reset, hard for the rest; a serve takes either.</summary>
        public static ShotFamily Family(ShotKind kind) =>
            kind == ShotKind.Dink || kind == ShotKind.Drop || kind == ShotKind.Reset || kind == ShotKind.Lob ? ShotFamily.Soft :
            kind == ShotKind.Serve ? ShotFamily.None : ShotFamily.Hard;
        /// <summary>True when the drill's key mask holds the power key.</summary>
        public static bool NeedsPower(int mask) => (mask & 8) != 0;
        /// <summary>True when the drill's key mask holds the cross-court key.</summary>
        public static bool NeedsCross(int mask) => (mask & 16) != 0;
        /// <summary>True when the target lies across the court from a player at <paramref name="playerX"/>.</summary>
        public static bool CrossCourt(Vector3 target, float playerX) => target.x * Mathf.Sign(playerX == 0 ? 1 : playerX) <= -.4f;

        /// <summary>Null when the release plays the drill's technique; otherwise what the player should change.</summary>
        public static string Check(ShotIntent expected, int mask, MouseShotRelease release)
        {
            var family = Family(expected.kind);
            if (family != ShotFamily.None && release.family != family)
                return "Bài này dùng " + MouseAimControl.ButtonName(family);
            if (NeedsPower(mask) && (release.family != ShotFamily.Hard || release.charge < ShotClassifier.PowerCharge))
                return "Giữ " + MouseAimControl.ButtonName(ShotFamily.Hard) + " tới ít nhất " + Mathf.RoundToInt(ShotClassifier.PowerCharge * 100) + "% lực";
            return null;
        }

        /// <summary>The drill's technique played with the release: its kind, the reticle target and the charge.</summary>
        public static ShotIntent Shot(ShotIntent expected, MouseShotRelease release, Vector3 target) =>
            new ShotIntent(expected.kind, expected.power, expected.cross)
            {
                aimed = true,
                target = target,
                charge = Mathf.Clamp01(release.charge),
                overhold = Mathf.Clamp01(release.overhold),
                family = release.family
            };

        /// <summary>Short cue for the drill: the button, the power charge when needed and where to aim.</summary>
        public static string Hint(ShotIntent expected, int mask, bool target = true)
        {
            var family = Family(expected.kind);
            string button = family == ShotFamily.None ? "CHUỘT TRÁI / PHẢI" : MouseAimControl.ButtonName(family);
            string power = NeedsPower(mask) ? " ≥ " + Mathf.RoundToInt(ShotClassifier.PowerCharge * 100) + "%" : "";
            string aim = !target ? "" : NeedsCross(mask) ? " • ngắm chéo sân" : " • ngắm vòng đích";
            return "GIỮ " + button + power + aim;
        }
    }

    /// <summary>
    /// Shows the mouse reticle on an authored ShotAim disc: moves it to the target, sizes it to the landing error and
    /// tints it without creating a material instance. A green "+" marks its centre at one size on the screen, over the
    /// net and the players, in the size and colour of the settings. <see cref="Restore"/> returns the disc to its authored look, without the "+".
    /// </summary>
    public sealed class AimMarkerView
    {
        /// <summary>The "+" at the centre of the aim (its shader keeps it one size on the screen).</summary>
        public const string CrossPath = "Match/AimCross";
        readonly Transform marker;
        static readonly int CrossSize = Shader.PropertyToID("_Size"), CrossColor = Shader.PropertyToID("_Color");
        GameObject cross;
        Renderer crossRenderer;
        MaterialPropertyBlock crossBlock;
        float shownSize = -1;
        Color shownColor;
        bool captured;
        Vector3 authoredScale;
        float diameter = 1;
        MaterialPropertyBlock block;

        /// <summary>Wrap a ShotAim disc. A null marker shows nothing.</summary>
        public AimMarkerView(Transform marker) => this.marker = marker;
        public Transform Marker => marker;
        /// <summary>True while the "+" shows at the centre of the aim.</summary>
        public bool CrossVisible => cross && cross.activeInHierarchy;

        /// <summary>Show the disc at <paramref name="target"/> with a radius in metres and a colour.</summary>
        public void Show(Vector3 target, float radius, Color color)
        {
            if (!marker)
                return;
            Capture();
            StyleCross();
            marker.gameObject.SetActive(true);
            target.y = .022f;
            marker.position = target;
            float scale = Mathf.Max(.2f, radius * 2) / diameter;
            marker.localScale = new Vector3(authoredScale.x * scale, authoredScale.y, authoredScale.z * scale);
            if (!marker.TryGetComponent<Renderer>(out var renderer))
                return;
            block ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>Give the "+" the size and colour of the settings; a change in the pause menu shows on the next frame.</summary>
        void StyleCross()
        {
            if (!crossRenderer)
                return;
            var settings = GameSettings.Current;
            float size = Crosshair.HalfHeight(settings);
            var color = Crosshair.ColorOf(settings);
            if (size == shownSize && color == shownColor)
                return;
            shownSize = size;
            shownColor = color;
            crossBlock ??= new MaterialPropertyBlock();
            crossBlock.SetFloat(CrossSize, size);
            crossBlock.SetVector(CrossColor, color.linear);
            crossRenderer.SetPropertyBlock(crossBlock);
        }

        /// <summary>Hide the disc.</summary>
        public void Hide()
        {
            if (marker)
                marker.gameObject.SetActive(false);
        }

        /// <summary>Return the disc to its authored size and material colour.</summary>
        public void Restore()
        {
            if (!captured || !marker)
                return;
            captured = false;
            if (cross)
                cross.SetActive(false);
            marker.localScale = authoredScale;
            if (marker.TryGetComponent<Renderer>(out var renderer))
                renderer.SetPropertyBlock(null);
        }

        /// <summary>Remember the authored size before the reticle resizes the disc.</summary>
        void Capture()
        {
            if (captured)
                return;
            captured = true;
            authoredScale = marker.localScale;
            diameter = Mathf.Max(.01f, marker.lossyScale.x);
            if (!cross)
            {
                var prefab = Resources.Load<GameObject>(CrossPath);
                if (prefab)
                {
                    // a child of the disc: moved, hidden and destroyed with it
                    cross = Object.Instantiate(prefab, marker, false);
                    cross.name = prefab.name;
                    crossRenderer = cross.GetComponent<Renderer>();
                }
            }
            if (cross)
                cross.SetActive(true);
        }
    }
}
