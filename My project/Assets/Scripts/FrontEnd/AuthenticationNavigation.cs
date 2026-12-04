// Mục đích tệp: thành phần xác thực điều hướng.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#if !UNITY_SERVER
using System.Collections;
using PickleVerse.Multiplayer;
using PickleVerse.Services;
using PickleVerse.Progression;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.FrontEnd
{
    // Navigation only. This persistent object never owns a Canvas or modal.
    public sealed class AuthenticationNavigation : MonoBehaviour
    {
        public const string SceneName = "Login";
        bool navigating, quitting;
        int checkedMatchSession = -1;
        /// <summary>Start the authentication navigation and attach the required component.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() => new GameObject("Authentication Navigation").AddComponent<AuthenticationNavigation>();
        /// <summary>
        /// Initialize the authentication navigation when Unity loads the component and retain it across scene
        /// changes.
        /// </summary>
        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            AccountRuntime.Ensure().Account.Changed += Check;
            SceneManager.sceneLoaded += SceneLoaded;
        }
        /// <summary>Handle the scene loaded event and start its coroutine.</summary>
        void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            navigating = false;
            Check();
            if (scene.name == "Menu") StartCoroutine(ResumeMatchAfterLogin(scene));
        }
        /// <summary>Resume the match after login.</summary>
        IEnumerator ResumeMatchAfterLogin(Scene menu)
        {
            yield return null;
            while (menu.isLoaded && SceneLoading.IsBlocking) yield return null;
            if (quitting || SceneManager.GetActiveScene() != menu) yield break;

            var account = AccountRuntime.Ensure().Account;
            var progress = ProgressionRuntime.Instance;
            if (!progress.IsAuthenticated || checkedMatchSession == account.SessionVersion) yield break;
            checkedMatchSession = account.SessionVersion;

            var pending = progress.Player.pendingMatch;
            if (progress.Snapshot.catalog.dedicatedServerEnabled && pending != null &&
                pending.kind != MatchKind.BotPractice && System.Guid.TryParse(pending.id, out _))
                _ = MultiplayerApp.Ensure().ResumeDedicatedMatchAsync(pending.id);
        }
        /// <summary>Check the authentication navigation and load the target scene asynchronously.</summary>
        async void Check()
        {
            if (quitting || navigating || SceneManager.GetActiveScene().name == SceneName) return;
            if (WebReplayLauncher.OwnsNavigation) return;
            // Authentication and Menu warm-up share an opaque Loading scene. The
            // prepared transition owns rollback until both account and game data are ready.
            if (SceneLoading.IsPreparedTransition && SceneLoading.Destination == "Menu") return;
            if (ProgressionRuntime.Instance.IsOffline && ProgressionRuntime.Instance.Ready &&
                (SceneManager.GetActiveScene().name == "Menu" || SceneManager.GetActiveScene().name == "Training" || SceneManager.GetActiveScene().name == "Tutorial")) return;
            if (AccountRuntime.Ensure().Account.IsSignedIn && ProgressionRuntime.Instance.Ready) return;
            navigating = true;
            Time.timeScale = 1;
            var app = MultiplayerApp.Instance;
            if (app)
            {
                try
                {
                    if (AccountRuntime.Ensure().Account.IsSignedIn)
                        await app.SignOutFromLobbyAsync();
                    else
                        await app.DisconnectExpiredSessionAsync();
                }
                catch (System.Exception error) { Debug.LogWarning("[Authentication] Session cleanup: " + error.GetType().Name); }
            }
            if (quitting || !this) return;
            SceneManager.LoadSceneAsync(SceneName);
        }
        /// <summary>Finalize the authentication navigation before the application exits and update the quitting.</summary>
        void OnApplicationQuit() => quitting = true;
        /// <summary>Clean up the authentication navigation when Unity destroys the component and update the changed.</summary>
        void OnDestroy()
        {
            if (AccountRuntime.Instance) AccountRuntime.Instance.Account.Changed -= Check;
            SceneManager.sceneLoaded -= SceneLoaded;
        }
    }
}
#endif
