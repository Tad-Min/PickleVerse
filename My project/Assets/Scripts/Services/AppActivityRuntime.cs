// Mục đích tệp: thành phần App Activity thời gian chạy.
// Nhóm chức năng: giao tiếp API, tài khoản và các dịch vụ hỗ trợ game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Threading.Tasks;
using UnityEngine;

namespace PickleVerse.Services
{
    // App lifetime telemetry is independent of scenes, match clocks and Time.timeScale.
    public sealed class AppActivityRuntime : MonoBehaviour
    {
        public static AppActivityRuntime Instance { get; private set; }
        AccountService account;
        AppActivitySession session;
        bool allowQuit, quitRequested;
        public string Error => session?.Error;
        public double Seconds => session?.Seconds ?? 0;
        /// <summary>Reset the app activity runtime state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Instance = null;
        }
        /// <summary>Start the app activity runtime.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
#if !UNITY_SERVER
            Ensure();
#endif
        }
        /// <summary>Resolve the app activity runtime and initialize it when needed.</summary>
        public static AppActivityRuntime Ensure()
        {
            if (!Instance)
                new GameObject("App Activity Session").AddComponent<AppActivityRuntime>();
            return Instance;
        }
        /// <summary>Initialize the app activity runtime when Unity loads the component and release its Unity objects.</summary>
        void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var runtime = AccountRuntime.Ensure();
            account = runtime.Account;
            session = new AppActivitySession(account, runtime.Api, () => Time.realtimeSinceStartupAsDouble);
            account.BeforeSessionEnd = () => FlushAsync(true);
            Application.wantsToQuit += WantsToQuit;
        }
        /// <summary>Update the app activity runtime once per rendered frame.</summary>
        void Update() => session?.Tick();
        /// <summary>Flush the close.</summary>
        public Task FlushAsync(bool close = false) => session?.FlushAsync(close) ?? Task.CompletedTask;
        /// <summary>Check the wants to quit condition for the app activity runtime.</summary>
        bool WantsToQuit()
        {
            if (allowQuit || !account.IsSignedIn)
                return true;
            if (!quitRequested)
            {
                quitRequested = true;
                FinishQuit();
            }
            return false;
        }
        /// <summary>Finish the quit.</summary>
        async void FinishQuit()
        {
            await Task.WhenAny(FlushAsync(true), Task.Delay(2500));
            allowQuit = true;
            Application.Quit();
        }
        /// <summary>Finalize the app activity runtime before the application exits.</summary>
        void OnApplicationQuit()
        {
            if (!allowQuit && account != null && account.IsSignedIn)
                _ = FlushAsync(true);
        }
        /// <summary>Clean up the app activity runtime when Unity destroys the component.</summary>
        void OnDestroy()
        {
            if (Instance != this)
                return;
            session?.Dispose();
            if (account != null)
                account.BeforeSessionEnd = null;
            Application.wantsToQuit -= WantsToQuit;
            Instance = null;
        }
    }
}
