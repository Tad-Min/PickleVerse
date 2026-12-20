// Mục đích tệp: thẻ lựa chọn nhấc lên khi được trỏ hoặc chọn bằng bàn phím.
// Nhóm chức năng: phản hồi của nút bấm. Nút thật (Button) nằm cùng đối tượng; thành phần này chỉ dời phần hình và đổi mảnh sáng, tối.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>
    /// One card of a set laid side by side. The card under the pointer or the keyboard focus rises and shows its lit
    /// pieces; it stays up until another card of the same parent is picked, so one of them is always ready to press.
    /// </summary>
    public sealed class LiftCard : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public const float RiseTime = .16f;
        [Tooltip("Moves; the touch area stays.")]
        public RectTransform body;
        public float rise = 10.7f;
        public GameObject[] resting, lit;
        public bool raised;
        Vector2 rest;
        float amount;
        bool bound;

        void Awake() => Bind();
        void Bind()
        {
            if (bound)
                return;
            bound = true;
            rest = body.anchoredPosition;
            amount = raised ? 1 : 0;
            Show();
            Pose();
        }
        // A card that slides in under a resting pointer is not a choice; a click selects the card anyway.
        public void OnPointerEnter(PointerEventData data)
        {
            if (data.IsPointerMoving())
                Raise();
        }
        public void OnSelect(BaseEventData data) => Raise();

        /// <summary>Bring this card up and lay the others down.</summary>
        public void Raise()
        {
            foreach (Transform other in transform.parent)
                if (other.TryGetComponent<LiftCard>(out var card))
                    card.Set(card == this);
        }
        void Set(bool up)
        {
            Bind();
            if (raised == up)
                return;
            raised = up;
            Show();
        }
        void Show()
        {
            foreach (var piece in resting)
                piece.SetActive(!raised);
            foreach (var piece in lit)
                piece.SetActive(raised);
        }
        void Update() => Advance(Time.unscaledDeltaTime);
        public void Advance(float seconds)
        {
            float target = raised ? 1 : 0;
            if (amount == target)
                return;
            amount = Mathf.MoveTowards(amount, target, seconds / RiseTime);
            Pose();
        }
        void Pose() => body.anchoredPosition = rest + new Vector2(0, rise * (raised ? PaddleButton.Spring(amount) : amount * amount));
        void OnDisable()
        {
            if (!bound)
                return;
            amount = raised ? 1 : 0;
            Pose();
        }
    }
}
