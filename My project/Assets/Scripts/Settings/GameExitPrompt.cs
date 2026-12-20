// Mục đích tệp: thành phần Game Exit Prompt.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    /// <summary>"Quit the game?" confirmation shared by the login screen and the window close button.</summary>
    public sealed class GameExitPrompt : MonoBehaviour
    {
        static GameExitPrompt instance;
        public static bool IsOpen => instance && instance.root && instance.root.activeSelf;
        GameObject root, events;
        UiParts sheet;
        bool quitting;

        /// <summary>Reset the game exit prompt static state at the start of a new play session and update the instance.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
        }
        /// <summary>Show the game exit prompt and retain it across scene changes.</summary>
        public static void Show()
        {
            if (!instance)
            {
                var go = Instantiate(ScreenUiTheme.Current.exitPrompt);
                go.name = "Game Exit Prompt";
                DontDestroyOnLoad(go);
                instance = go.GetComponent<GameExitPrompt>();
            }
            instance.Open();
        }
        /// <summary>Hide the game exit prompt.</summary>
        public static void Hide()
        {
            if (instance)
                instance.Close();
        }

        void Awake()
        {
            root = transform.Find("Cover").gameObject;
            sheet = root.transform.Find("SafeArea/Window").GetComponent<UiParts>();
            sheet.Click("Stay", Close);
            sheet.Click("Quit", Confirm);
        }
        /// <summary>Open the game exit prompt and update object visibility.</summary>
        void Open()
        {
            if (IsOpen)
                return;
            quitting = false;
            sheet.Text("Message", "Tiến trình của bạn đã được lưu. Hẹn gặp lại trên sân.");
            sheet.Press("Stay").interactable = sheet.Press("Quit").interactable = true;
            root.SetActive(true);
            FrontEndModalInput.TryAcquire(this);
            if (!EventSystem.current)
            {
                // Some scenes (loading screens) have no EventSystem; borrow one only while the prompt is open.
                events = new GameObject("Exit Prompt EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(sheet.Press("Stay").gameObject);
        }
        /// <summary>Close the game exit prompt and update object visibility.</summary>
        void Close()
        {
            if (!root || quitting)
                return;
            root.SetActive(false);
            FrontEndModalInput.Release(this);
            if (events)
                Destroy(events);
            events = null;
        }
        /// <summary>Confirm the game exit prompt.</summary>
        void Confirm()
        {
            if (quitting)
                return;
            quitting = true;
            sheet.Text("Message", "Đang thoát…");
            sheet.Press("Stay").interactable = sheet.Press("Quit").interactable = false;
            GameExit.Quit();
        }
        /// <summary>Update the game exit prompt once per rendered frame.</summary>
        void Update()
        {
            if (!IsOpen || quitting)
                return;
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            // Enter/Submit goes through the selected button; Esc always means "stay".
            if (keyboard.escapeKey.wasPressedThisFrame)
                Close();
        }

        /// <summary>Clean up the game exit prompt when Unity destroys the component and release the owned resource.</summary>
        void OnDestroy()
        {
            if (instance == this)
            {
                FrontEndModalInput.Release(this);
                instance = null;
            }
        }
    }
}
