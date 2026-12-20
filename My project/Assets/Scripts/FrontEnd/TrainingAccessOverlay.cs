// Mục đích tệp: thành phần luyện tập truy cập lớp phủ giao diện.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#if !UNITY_SERVER
using System;
using PickleVerse.Progression;
using PickleVerse.Services;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    /// <summary>Account choice, cached training entry and durable-sync feedback.</summary>
    public sealed class TrainingAccessOverlay : MonoBehaviour
    {
        /// <summary>Wording of the sync/offline banner for one state (pure, unit-tested).</summary>
        public readonly struct BannerText
        {
            public readonly string title, detail, action;
            public readonly bool attention;
            /// <summary>Create the banner text from the supplied title, detail, action.</summary>
            public BannerText(string title, string detail, string action, bool attention)
            {
                this.title = title; this.detail = detail; this.action = action; this.attention = attention;
            }
        }

        /// <summary>Return the describe for training access overlay.</summary>
        public static BannerText Describe(bool offline, int pending, string message, bool signedIn)
        {
            string action = signedIn ? "Đồng bộ" : "Đăng nhập";
            if (offline)
                return new BannerText("Đang luyện tập ngoại tuyến",
                    pending > 0 ? pending + " mục chờ đồng bộ · tự gửi khi bạn đăng nhập" : "Tiến trình được lưu trên máy · đăng nhập để đồng bộ",
                    action, true);
            if (pending > 0)
                return new BannerText("Đang đồng bộ tiến trình", pending + " mục chờ xác nhận · XP và sao đang tạm tính", action, true);
            return new BannerText("Đồng bộ tiến trình", string.IsNullOrEmpty(message) ? "Tiến trình đã đồng bộ." : message, action, false);
        }

        TrainingAccessView view;
        HomeMenuShell home;
        RectTransform banner, cover;
        Button offlineEntry;
        bool busy, showingFailures;
        int shownMode;    // 0 hidden, 1 onboarding choice, 2 sync details
        int failureIndex;
        string tutorialPlayer, lastMessage, sceneName = "";
        float messageUntil;
        int tutorialSession = -1;
        Scene nameScene;
        /// <summary>Start the training access overlay and attach the required component.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() => new GameObject("Training Access").AddComponent<TrainingAccessOverlay>();
        /// <summary>Initialize the training access overlay when Unity loads the component and retain it across scene changes.</summary>
        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += Loaded;
            SceneManager.activeSceneChanged += ActiveSceneChanged;
        }
        /// <summary>Bind the scene for training access overlay.</summary>
        void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive && scene != SceneManager.GetActiveScene()) return;
            BindScene(scene);
        }
        /// <summary>Handle the active scene changed event and bind the scene.</summary>
        void ActiveSceneChanged(Scene previous, Scene current)
        {
            // Sign-in activates the already-loaded Menu after preparing the account.
            if (current.isLoaded) BindScene(current);
        }
        /// <summary>Bind the scene.</summary>
        void BindScene(Scene scene)
        {
            if ((view && view.gameObject.scene == scene) || (offlineEntry && offlineEntry.gameObject.scene == scene)) return;

            FrontEndModalInput.Release(this);
            view = null;
            offlineEntry = null;
            home = null;
            if (scene.name == "Login")
            {
                var account = InScene<AccountPanelView>(scene);
                if (!account) return;
                offlineEntry = account.offline;
                if (offlineEntry)
                {
                    offlineEntry.onClick.AddListener(EnterOffline);
                    UiInteractionVfx.BindNavigation(account, offlineEntry);
                }
                return;
            }
            if (scene.name != "Menu" && scene.name != "Training" && scene.name != "Tutorial") return;

            home = InScene<HomeMenuShell>(scene);
            view = InScene<TrainingAccessView>(scene);
            if (view) Bind();
        }

        // Login and Menu may both be loaded during a prepared scene transition.
        static T InScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var component = root.GetComponentInChildren<T>(true);
                if (component) return component;
            }
            return null;
        }

        static void Show(Component piece, bool visible)
        {
            if (piece && piece.gameObject.activeSelf != visible)
                piece.gameObject.SetActive(visible);
        }
        static void EnterOffline()
        {
            if (ProgressionRuntime.Instance.TryEnterOffline()) SceneLoading.Load("Menu");
        }

        /// <summary>Connect the banner, the first-visit question and the sync sheet authored in this scene.</summary>
        void Bind()
        {
            shownMode = 0;
            banner = (RectTransform)view.Banner.transform;
            cover = view.Cover;
            view.Banner.Click("Sync", Sync);
            view.Banner.Click("Details", () =>
            {
                showingFailures = true;
                failureIndex = 0;
            });
            view.Dialog.Click("Newcomer", () => Choose(true));
            view.Dialog.Click("Experienced", () => Choose(false));
            view.Dialog.Click("Previous", () => failureIndex--);
            view.Dialog.Click("Next", () => failureIndex++);
            view.Dialog.Click("Sheet Close", () => showingFailures = false);
            cover.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
        }

        /// <summary>Update the training access overlay once per rendered frame and release the owned resource.</summary>
        void Update()
        {
            var runtime = ProgressionRuntime.Instance;
            if (!runtime) return;
            if (offlineEntry)
            {
                Show(offlineEntry, runtime.HasOfflineProfile && !SceneLoading.IsBlocking && !ModerationOverlay.IsOpen);
                return;
            }
            if (!view) return;
            // Scene.name allocates on every call; read it once per active scene.
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene != nameScene) { nameScene = activeScene; sceneName = activeScene.name; }
            string scene = sceneName;
            bool playable = scene == "Menu" || scene == "Training" || scene == "Tutorial";
            bool needsChoice = scene == "Menu" && runtime.Ready && runtime.Snapshot.catalog.contentSchemaVersion >= 2 && string.IsNullOrEmpty(runtime.Snapshot.experienceChoice);
            bool showModal = playable && !SceneLoading.IsBlocking && (needsChoice || showingFailures);
            if (showModal && !FrontEndModalInput.IsOwnedBy(this)) showModal = FrontEndModalInput.TryAcquire(this);
            Show(cover, showModal);
            if (!showModal) FrontEndModalInput.Release(this);
            if (showModal) RefreshModal(runtime, needsChoice);
            if (!showModal) shownMode = 0;

            if (runtime.SyncMessage != lastMessage) { lastMessage = runtime.SyncMessage; messageUntil = Time.unscaledTime + 10; }
            bool visible = playable && runtime.Ready && (runtime.IsOffline || runtime.PendingOperations > 0 || runtime.SyncFailures.Count > 0 || !string.IsNullOrEmpty(lastMessage) && Time.unscaledTime < messageUntil);
            bool anotherModalIsOpen = FrontEndModalInput.IsOpen && !FrontEndModalInput.IsOwnedBy(this);
            // The dialog already explains the state; keep the banner out from behind its dimmer.
            bool bannerVisible = visible && !showModal && !SceneLoading.IsBlocking && !anotherModalIsOpen;
            Show(banner, bannerVisible);
            if (bannerVisible) RefreshBanner(runtime);

            if (scene == "Menu" && runtime.Ready && !showModal && !SceneLoading.IsBlocking && runtime.Snapshot.experienceChoice == "NEW" && !runtime.Snapshot.tutorial.completed && !runtime.Snapshot.tutorial.skipped)
            {
                string player = runtime.Player.id; int session = AccountRuntime.Ensure().Account.SessionVersion;
                if (tutorialPlayer != player || tutorialSession != session) { tutorialPlayer = player; tutorialSession = session; SceneLoading.Load("Tutorial"); }
            }
        }

        (bool offline, int pending, int failed, bool signedIn, string message, TrainingAccessView view) shownBanner;
        /// <summary>Text is rebuilt only when the underlying state changes (no per-frame string work).</summary>
        void RefreshBanner(ProgressionRuntime runtime)
        {
            var state = (runtime.IsOffline, runtime.PendingOperations, runtime.SyncFailures.Count, AccountRuntime.Ensure().Account.IsSignedIn, runtime.SyncMessage, view);
            if (state == shownBanner) return;
            shownBanner = state;
            var text = Describe(shownBanner.offline, shownBanner.pending, shownBanner.message, shownBanner.signedIn);
            view.Banner.Text("Banner Title", text.title);
            view.Banner.Text("Banner Detail", text.detail);
            view.Banner.Press("Sync").GetComponentInChildren<TMP_Text>(true).text = text.action;
            view.Banner.Show("Offline Icon", shownBanner.offline);
            view.Banner.Show("Sync Icon", !shownBanner.offline);
            view.Banner.Show("Details", shownBanner.failed > 0 || !string.IsNullOrEmpty(shownBanner.message));
        }

        /// <summary>Refresh the modal.</summary>
        void RefreshModal(ProgressionRuntime runtime, bool needsChoice)
        {
            var dialog = view.Dialog;
            int mode = needsChoice ? 1 : 2;
            bool opening = shownMode != mode;    // also when the dialog switches content while open
            shownMode = mode;
            if (opening)
            {
                dialog.Show("Onboarding", needsChoice);
                dialog.Show("Sync Sheet", !needsChoice);
                dialog.Text("Choice Note", "");
                EventSystem.current?.SetSelectedGameObject(dialog.Press(needsChoice ? "Newcomer" : "Sheet Close").gameObject);
            }
            if (needsChoice)
            {
                dialog.Press("Newcomer").interactable = dialog.Press("Experienced").interactable = !busy;
                return;
            }
            int count = runtime.SyncFailures.Count;
            failureIndex = Mathf.Clamp(failureIndex, 0, Mathf.Max(0, count - 1));
            // Previous and next only when there is something to page through.
            dialog.Show("Previous", count > 1);
            dialog.Show("Next", count > 1);
            dialog.Press("Previous").interactable = failureIndex > 0;
            dialog.Press("Next").interactable = failureIndex + 1 < count;
            if (count == 0)
            {
                dialog.Text("Heading", "Đồng bộ tiến trình");
                dialog.Text("Message", runtime.SyncMessage ?? "Không có lượt bị từ chối.");
                return;
            }
            var failure = runtime.SyncFailures[failureIndex];
            var lesson = failure.attempt?.definition ?? TrainingCurriculum.Find(failure.attempt?.lessonId);
            dialog.Text("Heading", $"Chưa đồng bộ {failureIndex + 1} / {count}");
            dialog.Text("Message", (failure.attempt != null ? (lesson?.title ?? "Lượt luyện tập") + "\n" : "") + failure.message);
        }

        /// <summary>Choose the is new.</summary>
        async void Choose(bool isNew)
        {
            if (busy) return; busy = true; view.Dialog.Text("Choice Note", "Đang lưu lựa chọn…");
            try
            {
                await ProgressionRuntime.Instance.SetExperienceAsync(isNew);
                if (!this) return;
                if (isNew) { tutorialPlayer = ProgressionRuntime.Instance.Player.id; tutorialSession = AccountRuntime.Ensure().Account.SessionVersion; FrontEndModalInput.Release(this); SceneLoading.Load("Tutorial"); }
            }
            catch (Exception error) { if (this && view) view.Dialog.Text("Choice Note", error.Message); }
            finally { busy = false; }
        }
        /// <summary>Synchronize the training access overlay.</summary>
        async void Sync()
        {
            if (!AccountRuntime.Ensure().Account.IsSignedIn) { ProgressionRuntime.Instance.ExitOffline(); SceneLoading.Load("Login"); return; }
            try { await ProgressionRuntime.Instance.SyncOfflineAsync(); }
            catch (Exception error) { Debug.LogWarning("[Training] Sync pending (" + error.GetType().Name + ")."); }
        }
        /// <summary>Clean up the training access overlay when Unity destroys the component and release the owned resource.</summary>
        void OnDestroy()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.activeSceneChanged -= ActiveSceneChanged;
            FrontEndModalInput.Release(this);
        }
    }
}
#endif
