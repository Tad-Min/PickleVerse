// Mục đích tệp: biển vải treo bằng dây ở mép trên màn hình.
// Nhóm chức năng: phản hồi của nút bấm. Biển đung đưa khi rê chuột và giật xuống khi bấm; vùng chạm không đổi.
using UnityEngine;
using UnityEngine.EventSystems;

namespace PickleVerse.Settings
{
    /// <summary>Cloth banner on two cords: it sways while pointed at and is tugged down by a press.</summary>
    public sealed class HangingCloth : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        public RectTransform cloth;
        public float sway = 1.3f, tug = 5;
        float wind, time, sincePress = 9;
        bool hover;
        Vector2 rest;

        void Awake() => rest = cloth.anchoredPosition;
        void OnDisable()
        {
            hover = false;
            wind = 0;
            sincePress = 9;
            cloth.anchoredPosition = rest;
            cloth.localRotation = Quaternion.identity;
            cloth.localScale = Vector3.one;
        }
        public void OnPointerEnter(PointerEventData data) => hover = true;
        public void OnPointerExit(PointerEventData data) => hover = false;
        public void OnPointerDown(PointerEventData data) => sincePress = 0;

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30);
            if (!hover && wind <= 0 && sincePress > 1)
                return;
            wind = Mathf.MoveTowards(wind, hover ? 1 : 0, dt * (hover ? 5 : 2.2f));
            time += dt;
            sincePress += dt;
            float pull = sincePress < .07f ? sincePress / .07f : Mathf.Cos((sincePress - .07f) * 14) * Mathf.Exp(-(sincePress - .07f) * 8);
            if (sincePress > 1)
                pull = 0;
            cloth.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 5.2f) * sway * wind);
            cloth.localScale = new Vector3(1 + .006f * Mathf.Sin(time * 7.9f) * wind, 1 + .035f * pull + .012f * Mathf.Sin(time * 6.3f) * wind, 1);
            cloth.anchoredPosition = rest + Vector2.down * (tug * pull);
        }
    }
}
