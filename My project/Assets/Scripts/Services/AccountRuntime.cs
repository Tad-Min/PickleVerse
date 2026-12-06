// Mục đích tệp: thành phần tài khoản thời gian chạy.
// Nhóm chức năng: giao tiếp API, tài khoản và các dịch vụ hỗ trợ game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Threading.Tasks;
using PickleVerse.Services.Api;
using UnityEngine;

namespace PickleVerse.Services
{
    [DefaultExecutionOrder(-200)]
    public sealed class AccountRuntime : MonoBehaviour
    {
        public static AccountRuntime Instance { get; private set; }
        public AccountService Account { get; private set; }
        internal ApiClient Api { get; private set; }
        public BackendApiSettings Settings { get; private set; }
        bool checkingSession;
        double nextSessionCheck;
        /// <summary>Reset the account runtime state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
        }
        /// <summary>Start the account runtime.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
#if !UNITY_SERVER
            Ensure();
#endif
        }
        /// <summary>Resolve the account runtime and initialize it when needed.</summary>
        public static AccountRuntime Ensure()
        {
            if (!Instance)
                new GameObject("Online Account").AddComponent<AccountRuntime>();
            return Instance;
        }
        /// <summary>Initialize the account runtime when Unity loads the component and release its Unity objects.</summary>
        void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Settings = Resources.Load<BackendApiSettings>("BackendApiSettings");
            if (!Settings)
                Settings = ScriptableObject.CreateInstance<BackendApiSettings>();
            var transport = gameObject.AddComponent<UnityApiTransport>();
            transport.Settings = Settings;
            Api = new ApiClient(transport);
            Account = new AccountService(Api);
        }
        /// <summary>Update the account runtime once per rendered frame and update the next session check.</summary>
        void Update()
        {
            if (!Account.IsSignedIn || checkingSession || Time.realtimeSinceStartupAsDouble < nextSessionCheck)
                return;
            nextSessionCheck = Time.realtimeSinceStartupAsDouble + 3;
            _ = CheckSession();
        }
        /// <summary>Check the session.</summary>
        async Task CheckSession()
        {
            checkingSession = true;
            try { await Account.CheckSessionAsync(); }
            catch (Exception error) when (error is ApiException || error is OperationCanceledException) { }
            finally { checkingSession = false; }
        }
        /// <summary>Handle application focus changes for the account runtime and update the next session check.</summary>
        void OnApplicationFocus(bool focused)
        {
            if (focused) nextSessionCheck = 0;
        }
        /// <summary>Handle application pause or resume for the account runtime and update the next session check.</summary>
        void OnApplicationPause(bool paused)
        {
            if (!paused) nextSessionCheck = 0;
        }
        /// <summary>Clean up the account runtime when Unity destroys the component and update the instance.</summary>
        void OnDestroy()
        {
            if (Instance == this)
            {
                Account?.Clear();
                Instance = null;
            }
        }
    }
}
