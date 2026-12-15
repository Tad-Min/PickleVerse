// Mục đích tệp: thành phần trận đấu HUD Layout.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.Settings
{
    // Retain the original HUD root paths and cinematic visibility lists.
    // Only corner offsets change when the device safe area changes.
    public sealed class MatchHudLayout : MonoBehaviour
    {
        public RectTransform scoreboard, notice, settings, help, leave, returnToRoom, technique;
        public TMPro.TMP_Text settingsKey, helpKey;
        void Start()
        {
            foreach (var item in new[] { settings, help, leave, returnToRoom })
                if (item) UiInteractionVfx.BindNavigation(this, item.GetComponent<UnityEngine.UI.Button>());
        }

        /// <summary>Refresh the keys.</summary>
        public void RefreshKeys()
        {
            // Return the name for match HUD layout.
            string Name(GameAction action)
            {
                string name = GameSettings.KeyName(GameSettings.Current.KeyFor(action));
                return name == "Escape" ? "Esc" : name;
            }
            if (settingsKey)
                settingsKey.text = Name(GameAction.Settings);
            if (helpKey)
                helpKey.text = Name(GameAction.Help);
        }
        Canvas canvas; Rect last; Vector2 size; float lastScale; bool refreshText;
        TMPro.TMP_Text[] labels;
        RectTransform dialog;
        float noticeWidth;

        public void SetDialog(RectTransform visibleDialog)
        {
            if (!notice || dialog == visibleDialog) return;
            if (!dialog) noticeWidth = notice.rect.width;
            dialog = visibleDialog;
            if (!dialog) notice.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, noticeWidth);
            size = Vector2.zero;
            Apply();
        }
        /// <summary>
        /// Activate the match HUD layout when Unity enables the component and resolve its Unity component
        /// references.
        /// </summary>
        void OnEnable()
        {
            canvas = GetComponent<Canvas>();
            size = Vector2.zero;
            Apply();
        }
        /// <summary>Update the match HUD layout once per rendered frame.</summary>
        void Update()
        {
            Apply();
        }
        /// <summary>Update the match HUD layout after the frame's regular updates and update the refresh text.</summary>
        void LateUpdate()
        {
            if (!refreshText || !scoreboard)
                return;
            refreshText = false;
            // Fixed-size HUD labels can keep their rect while their screen scale
            // changes. Rebind SDF geometry once after CanvasScaler has updated.
            Canvas.ForceUpdateCanvases();
            if (labels == null)
                labels = scoreboard.GetComponentsInChildren<TMPro.TMP_Text>(true);
            foreach (var text in labels)
                if (text && text.isActiveAndEnabled)
                {
                    text.SetVerticesDirty();
                    text.SetMaterialDirty();
                    text.ForceMeshUpdate();
                }
        }
        /// <summary>Apply the match HUD layout and resolve its Unity component references.</summary>
        void Apply()
        {
            var screen = new Vector2(Screen.width, Screen.height);
            var area = UiSafeArea.Area;
            if (!canvas)
                canvas = GetComponent<Canvas>();
            float scale = Mathf.Max(.01f, canvas ? canvas.scaleFactor : 1);
            if (screen == size && area == last && Mathf.Approximately(scale, lastScale))
                return;
            size = screen;
            last = area;
            lastScale = scale;
            refreshText = true;
            ApplyInsets(area.xMin / scale, (screen.x - area.xMax) / scale, (screen.y - area.yMax) / scale, area.yMin / scale);
        }
        /// <summary>Apply the insets.</summary>
        public void ApplyInsets(float left, float right, float top, float bottom)
        {
            Place(scoreboard, left + 18, -top - 18);
            if (dialog && notice)
            {
                var bounds = ((RectTransform)transform).rect;
                float width = Mathf.Min(dialog.rect.width, bounds.width - left - right - 36);
                float y = bounds.height * .5f - dialog.anchoredPosition.y + dialog.rect.height * .5f + 12;
                notice.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                Place(notice, (bounds.width - width + left - right) * .5f,
                    -Mathf.Min(y, bounds.height - bottom - notice.rect.height - 10));
            }
            else Place(notice, left + 18, -top - 238);
            Place(settings, -right - 18, -top - 18);
            Place(help, -right - 18, -top - 70);
            Place(leave, -right - 18, -top - 116);
            Place(returnToRoom, -right - 18, -top - 116);
            Place(technique, 0, bottom + 18);
        }
        /// <summary>Place the rect.</summary>
        static void Place(RectTransform rect, float x, float y)
        {
            if (rect)
                rect.anchoredPosition = new Vector2(x, y);
        }
    }
}
