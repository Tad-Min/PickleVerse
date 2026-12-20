// Mục đích tệp: nút CHƠI của sảnh, bấm là giao bóng vào sân.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các số đo lấy từ bản dựng Blender, đơn vị là khung 1280 x 720 của sảnh.
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    /// <summary>
    /// The PLAY block: the ball waits above the court corner, bounces on the paddle while the button is
    /// pointed at, and a press serves it over the net. The block itself sinks like a real key.
    /// </summary>
    public sealed class ServeButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public const float ServeTime = .46f, BounceTime = .317f, ContactTime = .10f, FlightTime = .53f, ReturnTime = 2;
        public RectTransform block, arrow, paddle;
        public Image ball, shadow;
        public Sprite[] spin;
        [Tooltip("Ball waiting above the block, on the paddle, at the hit, and landing on the far court.")]
        public Vector2 waiting = new Vector2(144, 159), bouncing = new Vector2(61, 97), contact = new Vector2(157, 165), landing = new Vector2(427, 423);

        Selectable button;
        Vector2 blockRest, arrowRest, paddleRest;
        bool hover, pressed;
        float clock, over, sink, served = -1;

        public bool Serving => served >= 0;

        void Awake()
        {
            button = GetComponent<Selectable>();
            blockRest = block.anchoredPosition;
            arrowRest = arrow.anchoredPosition;
            paddleRest = paddle.anchoredPosition;
        }
        // The ball comes back when the lobby is shown again, not while it is leaving.
        void OnEnable() => Rest();
        void OnDisable() => hover = pressed = false;
        public void OnPointerEnter(PointerEventData data) => hover = true;
        public void OnPointerExit(PointerEventData data) => hover = pressed = false;
        public void OnPointerDown(PointerEventData data) => pressed = button && button.IsInteractable();
        public void OnPointerUp(PointerEventData data) => pressed = false;

        /// <summary>Swing and send the ball over the net.</summary>
        public void Serve() => served = 0;
        /// <summary>Bring the ball and the paddle back for the next serve.</summary>
        public void Rest()
        {
            served = -1;
            over = sink = 0;
            if (block)
                Pose();
        }

        void Update()
        {
            float dt = UiInteractionVfx.AnimationStep;
            clock += dt;
            if (served >= 0)
                served += dt;
            if (served > ReturnTime)
                Rest();
            over = Mathf.MoveTowards(over, hover && served < 0 ? 1 : 0, dt / .17f);
            bool down = pressed || (served >= 0 && served < ContactTime);
            sink = Mathf.MoveTowards(sink, down ? 1 : 0, dt / (down ? .065f : .12f));
            Pose();
        }

        /// <summary>Turn of the paddle in degrees around its grip: drawn back, through the ball, and home again.</summary>
        public static float SwingAngle(float seconds)
        {
            if (seconds < 0)
                return 0;
            if (seconds < .05f)
                return Mathf.SmoothStep(0, 26, seconds / .05f);
            if (seconds < .15f)
                return Mathf.Lerp(26, -57, (seconds - .05f) / .10f);
            return Mathf.SmoothStep(-57, 0, (seconds - .20f) / .22f);
        }

        void Pose()
        {
            float beat = Mathf.Repeat(clock, BounceTime) / BounceTime, height = Mathf.Sin(beat * Mathf.PI);
            Vector2 press = new Vector2(-2, 2) * over + new Vector2(7.3f, -6.6f) * sink;
            block.anchoredPosition = blockRest + press;
            arrow.anchoredPosition = arrowRest + press + new Vector2(6, .4f) * (Mathf.Sin(Mathf.Min(1, beat * 1.4f) * Mathf.PI) * over);
            float dip = Mathf.Max(0, 1 - beat * 6) * over;
            paddle.anchoredPosition = paddleRest + press * .4f + Vector2.down * (2 * dip);
            paddle.localRotation = Quaternion.Euler(0, 0, served >= 0 ? SwingAngle(served) : 8 * sink);

            float idle = Mathf.Abs(Mathf.Sin(clock * Mathf.PI * 1.15f)), scale = 1, dark = 0;
            Vector2 place;
            if (served < 0)
            {
                place = Vector2.Lerp(waiting + Vector2.up * (20 * idle - 2.6f), bouncing + new Vector2(9, 20) * height, Mathf.SmoothStep(0, 1, over));
                place = Vector2.Lerp(place, contact, sink);
                scale = Mathf.Lerp(1, 1 + .34f * height, over * (1 - sink));
                dark = over > .5f ? .5f * (1 - .4f * height) : 0;
            }
            else if (served < ContactTime)
                place = contact;
            else
            {
                float u = Mathf.Pow(Mathf.Clamp01((served - ContactTime) / FlightTime), .86f);
                place = Vector2.Lerp(contact, landing, u) + Vector2.up * (4 * 140 * u * (1 - u));
                scale = Mathf.Lerp(1.05f, .155f, Mathf.Pow(u, .62f));
            }
            ball.enabled = served < ContactTime + FlightTime;
            ball.rectTransform.anchoredPosition = place;
            ball.rectTransform.localScale = Vector3.one * scale;
            if (spin != null && spin.Length > 0)
                ball.sprite = spin[(int)(clock * (served >= 0 ? 84 : over > 0 ? 48 : 21)) % spin.Length];
            if (!shadow)
                return;
            shadow.rectTransform.anchoredPosition = bouncing + new Vector2(-5 - 17 * height, -7 - 20 * height);
            var tint = shadow.color;
            tint.a = dark;
            shadow.color = tint;
        }
    }
}
