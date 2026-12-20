// Mục đích tệp: cách một mảnh giao diện vào vị trí: trượt, rơi như đồ treo, hoặc lần lượt từng hàng.
// Nhóm chức năng: chuyển động giao diện. Chỉ dời vị trí hiển thị, không đổi vùng chạm khi đã đứng yên.
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>
    /// Brings one piece of a panel to its place each time the panel opens. With a stagger the children come in
    /// one after another, which is how lists arrive. Each piece sounds as it sets off (see <see cref="UiCues"/>).
    /// </summary>
    public sealed class UiEntrance : MonoBehaviour
    {
        public enum Style { Slide, Drop, Glide }
        public Style style;
        public Vector2 from = new Vector2(-200, 0);
        public float delay, duration = .28f, stagger;
        [Tooltip("Rows after this one come in together with it.")]
        public int lastRow = 8;
        RectTransform self;
        Vector2 rest;
        float clock = float.MaxValue;
        bool known;
        int sounded;

        /// <summary>Position along the way: 0 at the start, 1 at rest.</summary>
        public static float Progress(Style style, float t)
        {
            t = Mathf.Clamp01(t);
            if (style == Style.Glide)
                return 1 - Mathf.Pow(1 - t, 4);
            if (style == Style.Slide)
            {
                float u = t - 1;
                return 1 + 2.25f * u * u * u + 1.25f * u * u;
            }
            if (t < .45f)
                return t / .45f * (t / .45f);
            float bounce = (t - .45f) / .55f;
            return 1 - .075f * Mathf.Sin(bounce * Mathf.PI * 2) * (1 - bounce);
        }
        float Length => delay + duration + stagger * Mathf.Min(lastRow, transform.childCount);

        void Awake() => Remember();
        void Remember()
        {
            if (known)
                return;
            known = true;
            self = (RectTransform)transform;
            rest = self.anchoredPosition;
        }
        void OnEnable() => Play();
        void OnDisable() => Finish();

        public void Play()
        {
            Remember();
            clock = 0;
            sounded = 0;
        }
        /// <summary>Play every entrance below a panel.</summary>
        public static void PlayAll(Transform panel)
        {
            foreach (var piece in panel.GetComponentsInChildren<UiEntrance>())
                piece.Play();
        }
        void Finish()
        {
            if (clock == float.MaxValue)
                return;
            clock = float.MaxValue;
            Place(float.MaxValue);
        }
        // After the layout groups: a row keeps the height its list gave it and only moves in from the side.
        void LateUpdate()
        {
            if (clock == float.MaxValue)
                return;
            if (clock >= Length)
            {
                Finish();
                return;
            }
            Place(clock);
            Sound(clock);
            clock += UiInteractionVfx.AnimationStep;
        }
        void Sound(float time)
        {
            int due = Started(time, delay, stagger, stagger <= 0 ? 1 : Mathf.Min(lastRow + 1, Rows));
            if (due <= sounded)
                return;
            sounded = due;
            UiCues.Appear(this);
        }
        /// <summary>How many of the pieces have set off by now.</summary>
        public static int Started(float time, float delay, float stagger, int pieces) =>
            time < delay ? 0 : stagger <= 0 ? pieces : Mathf.Min(pieces, 1 + Mathf.FloorToInt((time - delay) / stagger + 1e-4f));
        int Rows
        {
            get
            {
                int rows = 0;
                foreach (Transform child in transform)
                    if (child.gameObject.activeSelf)
                        rows++;
                return rows;
            }
        }
        void Place(float time)
        {
            if (stagger <= 0)
            {
                self.anchoredPosition = rest + from * (1 - Progress(style, (time - delay) / duration));
                return;
            }
            int row = 0;
            float inset = TryGetComponent<LayoutGroup>(out var group) ? group.padding.left : 0;
            foreach (RectTransform child in self)
            {
                if (!child.gameObject.activeSelf)
                    continue;
                float away = 1 - Progress(style, (time - delay - stagger * Mathf.Min(row, lastRow)) / duration);
                child.anchoredPosition = new Vector2(inset + child.pivot.x * child.rect.width + from.x * away, child.anchoredPosition.y);
                row++;
            }
        }
    }
}
