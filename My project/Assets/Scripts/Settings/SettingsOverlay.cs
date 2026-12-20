// Mục đích tệp: thành phần cài đặt lớp phủ giao diện.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace PickleVerse.Settings
{
    public interface ISettingsLeaveConfirmation
    {
        string LeaveConfirmation { get; }
    }
    public interface ISettingsHost
    {
        bool IsGameplay { get; }
        bool IsPaused { get; }
        bool CanSignOut { get; }
        /// <summary>Set whether the settings host is paused.</summary>
        void SetPaused(bool paused);
        /// <summary>Return to menu.</summary>
        void LeaveToMenu();
        /// <summary>Sign out of the active account through the current scene's session flow.</summary>
        Task SignOutAsync();
    }

    /// <summary>A host that can name the signed-in player on the first settings page.</summary>
    public interface ISettingsAccount
    {
        string PlayerName { get; }
    }

    public static class SettingsOverlay
    {
        public const string SceneName = "Settings";
        public static bool IsOpen { get; private set; }
        public static bool Loading { get; private set; }
        public static ISettingsHost Host { get; private set; }
        static MonoBehaviour owner;
        static bool previousPause;
        static GameObject previousSelection;
        static Canvas[] coveredCanvases = Array.Empty<Canvas>();

        /// <summary>Reset the settings overlay state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            IsOpen = Loading = false;
            Host = null;
            owner = null;
            coveredCanvases = Array.Empty<Canvas>();
        }
        /// <summary>Open the host.</summary>
        public static async void Open(ISettingsHost host = null)
        {
            if (IsOpen || Loading)
                return;
            host = host ?? SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>()).OfType<ISettingsHost>().FirstOrDefault();
            Host = host;
            owner = host as MonoBehaviour;
            previousPause = host?.IsPaused ?? false;
            previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            coveredCanvases = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Canvas>()).Where(c => c.enabled).ToArray();
            foreach (var canvas in coveredCanvases)
                canvas.enabled = false;
            host?.SetPaused(true);
            IsOpen = Loading = true;
            try
            {
                var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
                while (!load.isDone)
                    await Task.Yield();
            }
            catch (Exception e)
            {
                Debug.LogError("Unable to open Settings: " + e.Message);
                IsOpen = false;
                RestoreCanvases();
                if (owner)
                    host?.SetPaused(previousPause);
            }
            finally
            {
                Loading = false;
            }
        }
        /// <summary>Attach the standalone.</summary>
        public static void AttachStandalone()
        {
            if (!IsOpen)
            {
                IsOpen = true;
                Host = null;
                owner = null;
            }
        }
        /// <summary>Close the force resume.</summary>
        public static async void Close(bool forceResume = false)
        {
            if (Loading)
                return;
            Loading = true;
            var host = Host;
            var context = owner;
            var scene = SceneManager.GetSceneByName(SceneName);
            if (scene.IsValid() && scene.isLoaded)
            {
                var unload = SceneManager.sceneCount == 1 ? SceneManager.LoadSceneAsync("Menu") : SceneManager.UnloadSceneAsync(scene);
                while (unload != null && !unload.isDone)
                    await Task.Yield();
            }
            IsOpen = Loading = false;
            Host = null;
            owner = null;
            RestoreCanvases();
            if (context)
                host.SetPaused(forceResume ? false : previousPause);
            if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(previousSelection);
        }
        /// <summary>Notify the destroyed.</summary>
        public static void NotifyDestroyed()
        {
            if (Loading)
                return;
            if (owner)
                Host?.SetPaused(previousPause);
            RestoreCanvases();
            IsOpen = false;
            Host = null;
            owner = null;
        }
        /// <summary>Restore the canvases.</summary>
        static void RestoreCanvases()
        {
            foreach (var canvas in coveredCanvases)
                if (canvas)
                    canvas.enabled = true;
            coveredCanvases = Array.Empty<Canvas>();
        }
    }

}
