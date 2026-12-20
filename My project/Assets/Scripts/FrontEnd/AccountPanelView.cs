// Mục đích tệp: các mảnh của tờ đăng nhập, đăng ký, xác thực, dựng sẵn trong Prefabs/UI/Login Panel.prefab.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi.
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    /// <summary>Scene-owned UI. The persistent account coordinator never carries login fields into Menu.</summary>
    public sealed class AccountPanelView : MonoBehaviour
    {
        // Ink on paper: a finished step is green, a mistake red, anything else plain.
        public static readonly Color Good = new Color32(31, 107, 94, 255), Wrong = new Color32(193, 52, 28, 255);
        static readonly Color Caption = new Color32(88, 92, 86, 255);
        const float Margin = 32;

        public RectTransform safeArea, card;
        public CanvasGroup form;
        public TMP_Text title, subtitle, feedback, submitLabel, switchLabel, resendLabel;
        public GameObject feedbackIcon;
        public TMP_InputField email, password, confirmPassword, otp;
        public Button submit, switchPage, verifyLink, resend, forgot, back, logout, passwordVisibility, confirmVisibility, quit, offline;
        public Selectable[] navigation;
        int lastWidth, lastHeight;
        float cardWidth;

        void OnEnable()
        {
            lastWidth = 0;
            if (passwordVisibility) passwordVisibility.onClick.AddListener(TogglePassword);
            if (confirmVisibility) confirmVisibility.onClick.AddListener(ToggleConfirm);
        }
        void OnDisable()
        {
            if (passwordVisibility) passwordVisibility.onClick.RemoveListener(TogglePassword);
            if (confirmVisibility) confirmVisibility.onClick.RemoveListener(ToggleConfirm);
            ConcealPasswords();
        }
        void TogglePassword() => Toggle(password, passwordVisibility);
        void ToggleConfirm() => Toggle(confirmPassword, confirmVisibility);
        static void Toggle(TMP_InputField field, Button button)
        {
            field.contentType = field.contentType == TMP_InputField.ContentType.Password
                ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            button.GetComponentInChildren<TMP_Text>().text = field.contentType == TMP_InputField.ContentType.Password ? "HIỆN" : "ẨN";
            field.ForceLabelUpdate();
        }
        /// <summary>Hide both password inputs and update their visibility controls.</summary>
        public void ConcealPasswords()
        {
            Conceal(password, passwordVisibility);
            Conceal(confirmPassword, confirmVisibility);
        }
        static void Conceal(TMP_InputField field, Button button)
        {
            if (!field) return;
            field.contentType = TMP_InputField.ContentType.Password;
            field.ForceLabelUpdate();
            if (button) button.GetComponentInChildren<TMP_Text>().text = "HIỆN";
        }

        /// <summary>Write the line above the button, and mark the field it is about.</summary>
        public void Say(string text, Color color, TMP_InputField wrong = null)
        {
            feedback.text = text ?? "";
            feedback.color = color;
            feedback.transform.parent.gameObject.SetActive(feedback.text.Length > 0);
            feedbackIcon.SetActive(color == Wrong);
            foreach (var field in new[] { email, password, confirmPassword, otp })
            {
                var parts = field.transform.parent.GetComponent<UiParts>();
                parts.Label("Caption").color = field == wrong ? Wrong : Caption;
                parts.Show("Wrong Line", field == wrong);
            }
            FitContent();
        }

        /// <summary>The sheet is as tall as its content, and smaller only on a window that cannot hold it.</summary>
        public void FitContent()
        {
            if (!card || Screen.width <= 0 || Screen.height <= 0) return;
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            if (cardWidth <= 0) cardWidth = card.sizeDelta.x;
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            float height = LayoutUtility.GetPreferredHeight(card);
            card.sizeDelta = new Vector2(cardWidth, height);
            card.localScale = Vector3.one * Mathf.Min(1, (safeArea.rect.height - Margin) / Mathf.Max(1, height));
        }
        void LateUpdate()
        {
            if (lastWidth != Screen.width || lastHeight != Screen.height)
                FitContent();
        }
    }
}
