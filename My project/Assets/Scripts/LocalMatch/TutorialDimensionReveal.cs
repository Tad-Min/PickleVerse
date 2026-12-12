// Mục đích tệp: vẽ dần các đường kích thước của sân trong bài hướng dẫn (đường kích thước, đường gióng, số đo, chú thích vùng).
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>
    /// Draws the court measurements of a lesson in, as on a technical drawing, each time the group is shown: the extension lines grow from
    /// the court corners, the dimension lines from the number out to their arrowheads, then the numbers and captions fade in. It only
    /// animates the lines and texts authored under it in the scene; their final positions and colours are the authored ones. Nothing is
    /// allocated per frame.
    /// </summary>
    public sealed class TutorialDimensionReveal : MonoBehaviour
    {
        [Tooltip("Seconds one line takes to draw.")]
        [Min(.01f)] public float duration = .45f;
        [Tooltip("Seconds between the start of one line and the next.")]
        [Min(0)] public float stagger = .07f;
        [Tooltip("Seconds after the last line starts before the texts fade in.")]
        [Min(0)] public float textDelay = .15f;

        LineRenderer[] lines;
        TMP_Text[] texts;
        Vector3[][] authored, buffer;
        Color[] lineStart, lineEnd, textColor;
        float shownAt;
        bool done;

        /// <summary>Seconds the whole group takes to appear.</summary>
        public float Length => (lines != null ? Mathf.Max(0, lines.Length - 1) * stagger + textDelay : 0) + duration;

        void Awake() => Capture();

        void Capture()
        {
            if (lines != null)
                return;
            lines = GetComponentsInChildren<LineRenderer>(true);
            texts = GetComponentsInChildren<TMP_Text>(true);
            authored = new Vector3[lines.Length][];
            buffer = new Vector3[lines.Length][];
            lineStart = new Color[lines.Length];
            lineEnd = new Color[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                authored[i] = new Vector3[lines[i].positionCount];
                lines[i].GetPositions(authored[i]);
                buffer[i] = new Vector3[authored[i].Length];
                lineStart[i] = lines[i].startColor;
                lineEnd[i] = lines[i].endColor;
            }
            textColor = new Color[texts.Length];
            for (int i = 0; i < texts.Length; i++)
                textColor[i] = texts[i].color;
        }

        void OnEnable()
        {
            Capture();
            shownAt = Time.unscaledTime;
            done = false;
            Step(0);
        }

        void OnDisable() => Step(Length);     // leave the authored state behind (scene saves, editor previews)

        void Update()
        {
            if (!done)
                Step(Time.unscaledTime - shownAt);
        }

        /// <summary>The group at a time since it was shown (tests and previews call it directly).</summary>
        public void Step(float time)
        {
            Capture();
            for (int i = 0; i < lines.Length; i++)
            {
                float k = Ease((time - i * stagger) / duration);
                var from = authored[i];
                var to = buffer[i];
                // each line grows out of its last point: the court corner for an extension line, the number for a dimension line
                var origin = from[from.Length - 1];
                for (int p = 0; p < from.Length; p++)
                    to[p] = Vector3.LerpUnclamped(origin, from[p], k);
                lines[i].SetPositions(to);
                lines[i].startColor = Faded(lineStart[i], k);
                lines[i].endColor = Faded(lineEnd[i], k);
            }
            float textStart = Mathf.Max(0, lines.Length - 1) * stagger + textDelay;
            float kt = Ease((time - textStart) / duration);
            for (int i = 0; i < texts.Length; i++)
                texts[i].color = Faded(textColor[i], kt);
            done = time >= Length;
        }

        static Color Faded(Color c, float k) => new Color(c.r, c.g, c.b, c.a * k);

        static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3 - 2 * x);
        }
    }
}
