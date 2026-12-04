// Mục đích tệp: thành phần tài khoản Panel khung nhìn.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    /// <summary>Scene-owned UI. The persistent account coordinator never carries login fields into Menu.</summary>
    public sealed class AccountPanelView : MonoBehaviour
    {
        public RectTransform safeArea, card;
        public CanvasGroup form;
        public TMP_Text title, subtitle, feedback, submitLabel, switchHint, switchLabel, resendLabel;
        public TMP_InputField email, password, confirmPassword, playerName, otp;
        public Button submit, switchPage, verifyLink, resend, forgot, back, logout, close, passwordVisibility, confirmVisibility;
        public Selectable[] navigation;
        public bool profileOnly;
        Rect lastSafe;
        int lastWidth, lastHeight;
        float desiredHeight = 590;

        /// <summary>Activate the account panel view when Unity enables the component and register a UI event listener.</summary>
        void OnEnable()
        {
            lastWidth = 0;
            if (passwordVisibility) passwordVisibility.onClick.AddListener(TogglePassword);
            if (confirmVisibility) confirmVisibility.onClick.AddListener(ToggleConfirm);
        }
        /// <summary>Deactivate the account panel view when Unity disables the component and unregister a UI event listener.</summary>
        void OnDisable()
        {
            if (passwordVisibility) passwordVisibility.onClick.RemoveListener(TogglePassword);
            if (confirmVisibility) confirmVisibility.onClick.RemoveListener(ToggleConfirm);
            ConcealPasswords();
        }
        /// <summary>Toggle the password.</summary>
        void TogglePassword() => Toggle(password, passwordVisibility);
        /// <summary>Toggle the confirm.</summary>
        void ToggleConfirm() => Toggle(confirmPassword, confirmVisibility);
        /// <summary>Toggle the field.</summary>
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
        /// <summary>Resolve its child components for account panel view.</summary>
        static void Conceal(TMP_InputField field, Button button)
        {
            if (!field) return;
            field.contentType = TMP_InputField.ContentType.Password;
            field.ForceLabelUpdate();
            if (button) button.GetComponentInChildren<TMP_Text>().text = "HIỆN";
        }
        /// <summary>Set the height.</summary>
        public void SetHeight(float height)
        {
            desiredHeight = height;
            lastWidth = 0;
            RefreshLayout();
        }
        /// <summary>Fit the content.</summary>
        public void FitContent()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            SetHeight(LayoutUtility.GetPreferredHeight(card));
        }
        /// <summary>Update the account panel view after the frame's regular updates and refresh the layout.</summary>
        void LateUpdate()
        {
            if (lastWidth != Screen.width || lastHeight != Screen.height || lastSafe != PickleVerse.Settings.UiSafeArea.Area)
                RefreshLayout();
        }
        /// <summary>Refresh the layout.</summary>
        public void RefreshLayout()
        {
            if (!safeArea || !card || Screen.width <= 0 || Screen.height <= 0) return;
            lastWidth = Screen.width; lastHeight = Screen.height; lastSafe = PickleVerse.Settings.UiSafeArea.Area;
            safeArea.anchorMin = lastSafe.min / new Vector2(Screen.width, Screen.height);
            safeArea.anchorMax = lastSafe.max / new Vector2(Screen.width, Screen.height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var available = lastSafe.size / Mathf.Max(.01f, canvas.scaleFactor);
            float width = Mathf.Min(444, available.x - 32);
            float scale = Mathf.Min(1, (available.y - 32) / desiredHeight);
            card.sizeDelta = new Vector2(width / Mathf.Max(.5f, scale), desiredHeight);
            card.localScale = Vector3.one * scale;
        }
    }
}
