// Mục đích tệp: thành phần Equip Button Behavior.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    public sealed class EquipButtonBehavior : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public enum EquipState { Unowned, Equip, Equipped }
        public EquipState currentState = EquipState.Equip;
        public Image background, border;
        public TextMeshProUGUI text;
        public GameObject[] decorativeHandles;
        public Button button;
        [SerializeField] Sprite hoverSprite;
        public Outline hoverOutline;
        Sprite restingSprite;
        bool hovered;
        void Awake()
        {
            if (background)
                restingSprite = background.sprite;
        }
        /// <summary>Activate the equip button behavior when Unity enables the component and update the visuals.</summary>
        void OnEnable()
        {
            hovered = false;
            UpdateVisuals();
        }
        /// <summary>Deactivate the equip button behavior when Unity disables the component and update the hovered.</summary>
        void OnDisable()
        {
            hovered = false;
        }
        /// <summary>Set the state.</summary>
        public void SetState(EquipState state)
        {
            currentState = state;
            UpdateVisuals();
        }
        /// <summary>Handle the pointer entering the control and update the visuals.</summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            UpdateVisuals();
        }
        /// <summary>Handle the pointer leaving the control and update the visuals.</summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            UpdateVisuals();
        }
        /// <summary>Update the visuals.</summary>
        void UpdateVisuals()
        {
            if (!button)
                button = GetComponent<Button>();
            bool available = currentState == EquipState.Equip, glow = available && hovered;
            Color navy = new Color(.05f, .1f, .2f), cream = new Color(.95f, .95f, .9f), grey = new Color(.6f, .6f, .6f);
            if (button)
                button.interactable = available;
            if (background)
            {
                background.sprite = glow && hoverSprite ? hoverSprite : restingSprite;
                background.color = available ? glow ? Color.white : cream : new Color(.1f, .1f, .15f, .6f);
            }
            if (border)
            {
                border.color = available ? glow ? Color.cyan : navy : grey;
                float thickness = available ? 4 : 2;
                border.rectTransform.offsetMin = new Vector2(thickness, thickness);
                border.rectTransform.offsetMax = new Vector2(-thickness, -thickness);
            }
            if (text)
            {
                text.text = currentState == EquipState.Unowned ? "CHƯA SỞ HỮU" : currentState == EquipState.Equipped ? "ĐÃ TRANG BỊ" : "TRANG BỊ";
                text.color = available ? glow ? cream : navy : grey;
            }
            if (hoverOutline)
            {
                hoverOutline.enabled = glow;
                hoverOutline.effectColor = Color.cyan;
            }
            if (decorativeHandles == null)
                return;
            foreach (var handle in decorativeHandles)
            {
                if (!handle)
                    continue;
                handle.SetActive(available);
                var image = handle.GetComponent<Image>();
                if (image)
                    image.color = glow ? Color.cyan : navy;
            }
        }
    }
}
