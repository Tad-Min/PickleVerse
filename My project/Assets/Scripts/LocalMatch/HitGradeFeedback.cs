// Mục đích tệp: chữ "Hoàn hảo", "Tốt" bật lên cạnh người chơi khi chạm bóng đúng lúc.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Giao diện dựng sẵn trong Prefabs/UI/Hit Grade.prefab.
using PickleVerse.Settings;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>One small, reused overlay for the local player's confirmed hits.</summary>
    public sealed class HitGradeFeedback : MonoBehaviour
    {
        const float Lifetime = .82f, BodyHeight = 1.75f;
        static readonly Vector2 BesidePlayer = new Vector2(58, 18);
        GameObject root;
        RectTransform panel;
        CanvasGroup opacity;
        UiParts parts;
        MatchAnnouncements[] announcements;
        Vector2 place;
        float age;
        public int ShowCount { get; private set; }
        public HitGrade LastGrade { get; private set; }
        public bool Visible => root && root.activeSelf;
        public string Caption => !root ? "" : LastGrade == HitGrade.Perfect ? "Hoàn hảo" : "Tốt";

        /// <summary>Create the overlay before the first rally, so the first hit costs nothing.</summary>
        public void Prepare()
        {
            if (root)
                return;
            root = Instantiate(ScreenUiTheme.Current.hitGrade);
            root.name = "Local hit rating";
            parts = root.GetComponent<UiParts>();
            panel = (RectTransform)parts.Find("Panel");
            opacity = root.GetComponent<CanvasGroup>();
            announcements = FindObjectsByType<MatchAnnouncements>(FindObjectsInactive.Include);
            Clear();
        }
        public void Show(HitGrade grade)
        {
            if (grade == HitGrade.None)
                return;
            Prepare();
            enabled = true;
            LastGrade = grade;
            ShowCount++;
            age = 0;
            parts.Show("Perfect", grade == HitGrade.Perfect);
            parts.Show("Good", grade != HitGrade.Perfect);
            root.SetActive(true);
            place = BesideActor();
            Render();
        }
        /// <summary>Up and to the right of the player's head, kept inside the screen.</summary>
        Vector2 BesideActor()
        {
            var area = ((RectTransform)root.transform).rect.size;
            var view = Camera.main;
            if (!view || area.x <= 0)
                return area * .5f;
            var screen = view.WorldToViewportPoint(transform.position + Vector3.up * BodyHeight);
            var point = Vector2.Scale(screen.z > 0 ? (Vector2)screen : new Vector2(.5f, .55f), area) + BesidePlayer;
            return new Vector2(Mathf.Clamp(point.x, 60, area.x - panel.rect.width), Mathf.Clamp(point.y, 160, area.y - 120));
        }
        void Update() => Advance(Time.deltaTime);
        public void Advance(float dt)
        {
            if (!Visible)
                return;
            age += Mathf.Max(0, dt);
            if (age >= Lifetime)
            {
                Clear();
                return;
            }
            Render();
        }
        void Render()
        {
            // Referee and lesson calls take priority over this short cue.
            bool covered = false;
            foreach (var notice in announcements)
                if (notice && notice.Busy)
                {
                    covered = true;
                    break;
                }
            float entry = Mathf.Clamp01(age / .12f), exit = Mathf.Clamp01((Lifetime - age) / .2f);
            opacity.alpha = covered ? 0 : Mathf.Clamp01(age / .05f) * exit;
            panel.localScale = Vector3.one * Mathf.LerpUnclamped(.6f, 1, PaddleButton.Spring(entry, 2.6f));
            panel.anchoredPosition = place + new Vector2(0, 16 * age / Lifetime);
            var trail = parts.Find("Trail");
            trail.localScale = new Vector3(Mathf.Clamp01(age / .16f), 1, 1);
        }
        public void Clear()
        {
            if (root)
                root.SetActive(false);
            enabled = false;
        }
        void OnDisable()
        {
            if (root)
                root.SetActive(false);
        }
        void OnDestroy()
        {
            if (root)
                Destroy(root);
        }
    }
}
