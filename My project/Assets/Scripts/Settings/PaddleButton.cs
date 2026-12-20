// Mục đích tệp: nút hình cây vợt hai mặt của sảnh và các màn khác.
// Nhóm chức năng: phản hồi của nút bấm. Nút thật (Button) là đối tượng cha; thành phần này chỉ vẽ cây vợt phía trên và chuyển tiếp thao tác chạm.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>
    /// A paddle lying over an existing button: carbon face at rest, ball-yellow face while the button is
    /// pointed at, selected or chosen. A press leans the paddle back and the release swings it at a ball.
    /// Only decoration moves; the touch area and the command stay with the button.
    /// </summary>
    public sealed class PaddleButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public enum Habit { None, Nod, Bounce, Sway, Stamp, Fan, Hop, Notch, Bump, Tilt }

        public const float TurnTime = .217f, ReturnTime = .15f, HabitDelay = .117f, HabitTime = .27f, PressTime = .065f, ContactTime = .035f, SwingTime = .165f, FlightTime = .5f;
        static readonly Color Blue = new Color32(28, 93, 168, 255), Worn = new Color32(168, 172, 172, 255);

        [Tooltip("Rotates and lifts as one piece; its pivot is the throat of the paddle.")]
        public RectTransform swing;
        public Image face, icon, accent;
        public TMP_Text letter;
        public Sprite front, back;
        [Tooltip("Yellow stroke behind the name of the button, on the net tape.")]
        public RectTransform mark;
        public Image ball;
        public Habit habit;
        public Vector2 lift = new Vector2(0, 10.7f);
        public Vector2 shot = new Vector2(-60, 250);
        public float size = 1;
        [Tooltip("The button stands for the current choice and keeps its yellow face.")]
        public bool chosen;

        Selectable button;
        Vector2 rest, iconRest, accentRest, ballRest;
        bool bound, hover, pressed, usable = true, dirty = true;
        float turn, played, press, sinceRelease = 9, flight = 9;

        public bool Lit => chosen || button && button.IsInteractable() && (hover || Focused);
        // Focus is for the keyboard and the gamepad: a click leaves it on the button, which must not keep two paddles yellow.
        bool Focused => EventSystem.current && EventSystem.current.currentSelectedGameObject == button.gameObject && !PointerLast;
        static bool PointerLast
        {
            get
            {
                double keys = Math.Max(LastUse(Keyboard.current), LastUse(Gamepad.current));
                double pointer = Math.Max(LastUse(Mouse.current), LastUse(Touchscreen.current));
                return pointer > 0 && pointer >= keys;
            }
        }
        static double LastUse(InputDevice device) => device != null ? device.lastUpdateTime : 0;

        /// <summary>Paddle angle in degrees while it turns to the yellow face: quick start, 10 degrees past the stop, then settled.</summary>
        public static float TurnAngle(float seconds)
        {
            float t = seconds / TurnTime;
            if (t <= 0)
                return 0;
            if (t >= 1)
                return 180;
            return t <= .77f ? 190 * Mathf.Pow(Mathf.Sin(t / .77f * Mathf.PI / 2), 1.15f)
                : Mathf.Lerp(190, 180, (1 - Mathf.Cos((t - .77f) / .23f * Mathf.PI)) / 2);
        }
        /// <summary>Rise past one and settle back.</summary>
        public static float Spring(float t, float over = 1.6f)
        {
            t = Mathf.Clamp01(t) - 1;
            return 1 + (over + 1) * t * t * t + over * t * t;
        }

        void Awake() => Bind();
        void Bind()
        {
            bound = true;
            button = GetComponentInParent<Selectable>(true);
            usable = chosen || !button || button.IsInteractable();
            if (swing)
                rest = swing.anchoredPosition;
            if (icon)
                iconRest = icon.rectTransform.anchoredPosition;
            if (accent)
                accentRest = accent.rectTransform.anchoredPosition;
            if (ball)
                ballRest = ball.rectTransform.anchoredPosition;
            Pose();
        }
        void OnDisable()
        {
            hover = pressed = false;
            turn = press = 0;
            played = HabitTime;
            sinceRelease = flight = 9;
            Pose();
        }
        public void OnPointerEnter(PointerEventData data) => hover = true;
        public void OnPointerExit(PointerEventData data) => hover = pressed = false;
        // The paddle is the hit graphic, so the button behind it still has to see the press (focus, pressed state).
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && button && button.IsInteractable())
                pressed = true;
            if (button)
                ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerDownHandler);
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (pressed)
                Hit();
            pressed = false;
            if (button)
                ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerUpHandler);
        }
        /// <summary>Swing at the ball.</summary>
        public void Hit()
        {
            sinceRelease = 0;
            flight = 0;
            dirty = true;
        }
        /// <summary>The command is about to run: swing too when no pointer did it (keyboard, gamepad).</summary>
        public void Answer()
        {
            if (sinceRelease > SwingTime)
                Hit();
        }

        void Update() => Advance(Time.unscaledDeltaTime);

        /// <summary>Move every part on by one frame; nothing is touched while the paddle rests.</summary>
        public void Advance(float dt)
        {
            if (!bound)
                Bind();
            dt = Mathf.Min(dt, 1f / 30);
            bool lit = Lit, open = chosen || !button || button.IsInteractable();
            dirty |= open != usable;
            usable = open;
            float before = turn + played + press;
            turn = Mathf.MoveTowards(turn, lit ? TurnTime : 0, lit ? dt : dt * TurnTime / ReturnTime);
            played = !lit ? 0 : turn < HabitDelay ? 0 : Mathf.Min(HabitTime, played + dt);
            press = Mathf.MoveTowards(press, pressed ? 1 : 0, dt / (pressed ? PressTime : ContactTime));
            bool moving = sinceRelease < SwingTime || flight < FlightTime;
            sinceRelease += dt;
            flight += dt;
            if (dirty || moving || !Mathf.Approximately(before, turn + played + press))
                Pose();
        }

        void Pose()
        {
            dirty = false;
            if (!swing)
                return;
            bool leaving = !Lit && turn > 0;
            float angle = leaving ? 180 * Mathf.SmoothStep(0, 1, turn / TurnTime) : TurnAngle(turn);
            bool yellow = angle > 90;
            float narrow = Mathf.Max(.1f, Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)));
            float swingOver = sinceRelease < SwingTime ? Mathf.Sin(sinceRelease / SwingTime * Mathf.PI) : 0;
            float tall = Mathf.Lerp(1, .83f, press) + .05f * swingOver;
            swing.localScale = new Vector3(size * narrow * Mathf.Lerp(1, .96f, press), size * tall, 1);
            float raised = hover || !chosen ? Spring(turn / .18f, 2.2f) : .35f * (turn / TurnTime);
            swing.anchoredPosition = rest + lift * (turn <= 0 ? 0 : leaving ? turn / TurnTime : raised) * Mathf.Lerp(1, .25f, press);
            if (face && front && back)
                face.sprite = yellow ? back : front;
            // A button that cannot be used now looks worn out: grey paddle, faint icon.
            float ink = usable ? 1 : .42f;
            if (face)
                face.color = usable ? Color.white : Worn;
            if (icon)
                icon.color = Faded(yellow ? ScreenUiTheme.Ink : ScreenUiTheme.Text, ink);
            if (accent)
                accent.color = Faded(yellow ? Blue : usable ? ScreenUiTheme.Gold : ScreenUiTheme.Text, ink);
            if (letter)
                letter.color = Faded(yellow ? ScreenUiTheme.Ink : ScreenUiTheme.Text, ink);
            if (mark)
                mark.localScale = new Vector3(Mathf.Clamp01(turn / TurnTime), 1, 1);
            Perform(played > 0 && played < HabitTime ? played / HabitTime : 1);
            if (!ball)
                return;
            bool flying = flight < FlightTime;
            if (ball.enabled != flying)
                ball.enabled = flying;
            if (!flying)
                return;
            float u = Mathf.Pow(flight / FlightTime, .86f);
            ball.rectTransform.anchoredPosition = ballRest + shot * u + Vector2.up * (4 * 90 * u * (1 - u));
            ball.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, .18f, Mathf.Pow(u, .6f));
            ball.rectTransform.localRotation = Quaternion.Euler(0, 0, -540 * u);
            ball.color = new Color(1, 1, 1, Mathf.Clamp01((1 - u) / .12f));
        }

        static Color Faded(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }
        static void Set(RectTransform part, Vector2 position, float degrees, Vector2 scale, float upright)
        {
            part.anchoredPosition = position;
            part.localRotation = Quaternion.Euler(0, 0, upright + degrees);
            part.localScale = new Vector3(scale.x, scale.y, 1);
        }
        float upright = float.NaN;
        /// <summary>The small habit of each icon once the yellow face is up; <paramref name="u"/> runs from 0 to 1.</summary>
        void Perform(float u)
        {
            if (!icon || !accent)
                return;
            var main = icon.rectTransform;
            var extra = accent.rectTransform;
            if (float.IsNaN(upright))
                upright = main.localEulerAngles.z;
            float d = 1 - u, unit = main.rect.height / 200, wave;
            Vector2 up = Quaternion.Euler(0, 0, upright) * Vector2.up, right = Quaternion.Euler(0, 0, upright) * Vector2.right;
            Vector2 a = iconRest, b = accentRest, sa = Vector2.one, sb = Vector2.one;
            float ra = 0, rb = 0;
            switch (habit)
            {
                case Habit.Nod:
                    wave = Mathf.Sin(u * 3 * Mathf.PI) * d;
                    a += up * (10 * unit * Mathf.Abs(wave));
                    rb = 14 * wave;
                    break;
                case Habit.Bounce:
                    b += up * (34 * unit * Mathf.Abs(Mathf.Sin(u * 2.35f * Mathf.PI)) * Mathf.Pow(d, .9f));
                    break;
                case Habit.Sway:
                    wave = Mathf.Cos(u * 3.5f * Mathf.PI) * Mathf.Pow(d, 1.5f);
                    sb.y = 1 - .45f * Mathf.Abs(wave);
                    sa.y = 1 - .28f * Mathf.Abs(wave);
                    b += up * (52 * unit * (1 - sb.y));
                    a += up * (52 * unit * (1 - sa.y));
                    break;
                case Habit.Stamp:
                    sb = Vector2.one * Mathf.LerpUnclamped(1.9f, 1, Spring(u * 2.2f, 2.2f));
                    rb = Mathf.LerpUnclamped(-24, 0, Spring(u * 2.2f, 2.2f));
                    break;
                case Habit.Fan:
                    sa.x = Mathf.LerpUnclamped(.42f, 1, Spring(u * 1.5f, 2.6f));
                    break;
                case Habit.Hop:
                    b += up * (56 * unit * Mathf.Sin(Mathf.PI * Mathf.Min(1, u * 1.7f)));
                    rb = -72 * (1 - Mathf.Pow(1 - Mathf.Min(1, u * 1.5f), 3));
                    if (u >= 1) rb = 0;
                    break;
                case Habit.Notch:
                    ra = u >= 1 ? 0 : -45 * Spring(u * 1.25f, 3);
                    rb = u >= 1 ? 0 : 60 * Spring(u * 1.25f, 2);
                    break;
                case Habit.Bump:
                    wave = Mathf.Sin(u * 2 * Mathf.PI) * d;
                    a += right * (8 * unit * wave);
                    b -= right * (9 * unit * wave);
                    ra = -8 * wave;
                    rb = 9 * wave;
                    break;
                case Habit.Tilt:
                    ra = rb = 9 * Mathf.Sin(u * 2.4f * Mathf.PI) * d;
                    break;
            }
            Set(main, a, ra, sa, upright);
            Set(extra, b, rb, sb, upright);
        }
    }
}
