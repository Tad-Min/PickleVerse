// Mục đích tệp: thành phần Login Exit Button.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#if !UNITY_SERVER
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    /// <summary>Bind the exit icon authored in Login. GameExit still owns confirmation.</summary>
    internal static class LoginExitButton
    {
        public static void Attach(AccountPanelView view)
        {
            if (!view || !view.safeArea) return;
            var button = view.safeArea.Find("Quit Game")?.GetComponent<Button>();
            if (!button) return;
            button.gameObject.SetActive(GameExit.Supported);
            if (!GameExit.Supported)
            {
                if (view.safeArea.Find("Welcome") is RectTransform welcome)
                    welcome.anchoredPosition = new Vector2(-34, welcome.anchoredPosition.y);
                return;
            }
            button.onClick.AddListener(GameExit.Request);
            UiInteractionVfx.BindNavigation(view, button);
        }
    }
}
#endif
