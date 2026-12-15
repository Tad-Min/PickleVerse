// Mục đích tệp: thành phần Mode Selection menu.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Collections;
using PickleVerse.LocalMatch;
using PickleVerse.Progression;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PickleVerse.FrontEnd
{
    public sealed class ModeSelectionMenu : MonoBehaviour
    {
        public RectTransform safeArea;
        public GameObject modePage, botPage, roomPage;
        public TMP_InputField roomJoinCode;
        public bool IsRoomSetup { get; private set; }
        public TMP_Text breadcrumb, title, subtitle, summary, difficultyDescription, loadingLabel;
        public GameObject loadingOverlay;
        public UnityEngine.UI.Button botButton, startButton;
        public UnityEngine.UI.Button tutorialButton;
        public UnityEngine.UI.Button[] difficultyButtons, environmentButtons;
        public TMP_Text[] difficultySelected, environmentSelected;
        public UnityEngine.UI.RawImage courtPreview;
        public Texture2D dayPreview, nightPreview;
        public UnityEngine.UI.Button[] venueButtons;
        public TMP_Text[] venueSelected;
        public Texture2D[] venueDayPreviews, venueNightPreviews;
        public CourtVenue SelectedVenue { get; private set; }
        public bool IsBotSetup { get; private set; }
        public int SelectedDifficulty { get; private set; }
        public bool SelectedNight { get; private set; }
        public bool Loading { get; private set; }
        Rect previousSafeArea;
        Vector2 previousScreen;
        Coroutine reveal;
        static readonly Color Accent = ScreenUiTheme.Gold;
        static readonly Color Border = new Color(.22f, .34f, .39f);
#if !UNITY_SERVER
        GameObject onlineLock, roomLock, adaptiveLock;
#endif
        static bool Member => ProgressionRuntime.Instance?.HasMembership == true;

        /// <summary>Start the mode selection menu after Unity has initialized the scene and register a UI event listener.</summary>
        void Start()
        {
            foreach (var button in safeArea.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
            SelectedDifficulty = BotMatchLaunchSettings.Difficulty;
            if (SelectedDifficulty == 3 && !Member) SelectedDifficulty = 1;
            SelectedNight = BotMatchLaunchSettings.Night;
            SelectedVenue = BotMatchLaunchSettings.Venue;
            if (roomJoinCode)
                roomJoinCode.onSubmit.AddListener(_ => JoinPrivateRoom());
            ApplySafeArea();
#if !UNITY_SERVER
            foreach (var button in modePage.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (button.name == "MultiplayerMode") onlineLock = LockBadge((RectTransform)button.transform, 48);
                if (button.name == "PrivateRoomMode") roomLock = LockBadge((RectTransform)button.transform, 48);
            }
            if (difficultyButtons.Length > 3 && difficultyButtons[3])
                adaptiveLock = LockBadge((RectTransform)difficultyButtons[3].transform, 32);
#endif
            ProgressionRuntime.Changed += RefreshMembership;
            RefreshMembership();
            ShowModes();
        }

        /// <summary>Clean up the mode selection menu when Unity destroys the component and update the changed.</summary>
        void OnDestroy() => ProgressionRuntime.Changed -= RefreshMembership;

#if !UNITY_SERVER
        /// <summary>Lock the badge.</summary>
        static GameObject LockBadge(RectTransform parent, float size)
        {
            var badge = ArenaForms.Inset("Membership Lock", parent);
            ArenaForms.Pin(badge, Vector2.one, Vector2.one, new Vector2(-10, -10), Vector2.one * size);
            var icon = ArenaForms.Icon("Lock", badge, Resources.Load<Sprite>("UiSprites/Lock"), ScreenUiTheme.Gold);
            ArenaForms.Fill(icon.rectTransform, Vector2.zero, Vector2.one, 7, 7, 7, 7);
            foreach (var graphic in badge.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                graphic.raycastTarget = false;
            return badge.gameObject;
        }
#endif

        /// <summary>Refresh the membership.</summary>
        void RefreshMembership()
        {
            bool locked = !Member;
#if !UNITY_SERVER
            if (onlineLock) onlineLock.SetActive(locked);
            if (roomLock) roomLock.SetActive(locked);
            if (adaptiveLock) adaptiveLock.SetActive(locked);
#endif
            if (locked && SelectedDifficulty == 3)
            {
                SelectedDifficulty = 1;
                if (IsBotSetup) RefreshChoices();
            }
        }

        /// <summary>Check the require membership condition for the mode selection menu.</summary>
        bool RequireMembership()
        {
            if (Member) return true;
#if !UNITY_SERVER
            MembershipPanel.Show(locked: true);
#endif
            return false;
        }

        /// <summary>Update the mode selection menu once per rendered frame and apply the safe area.</summary>
        void Update()
        {
            ApplySafeArea();
            if (!PickleVerse.Settings.FrontEndModalInput.IsOpen && !Loading && !PickleVerse.Settings.SceneLoading.IsBlocking && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Back();
        }

        /// <summary>Apply the safe area.</summary>
        void ApplySafeArea()
        {
            if (!safeArea)
                return;
            Rect area = PickleVerse.Settings.UiSafeArea.Area;
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            if (area == previousSafeArea && screen == previousScreen)
                return;
            previousSafeArea = area;
            previousScreen = screen;
            safeArea.anchorMin = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
            safeArea.anchorMax = new Vector2(area.xMax / screen.x, area.yMax / screen.y);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        }

        /// <summary>Show the modes.</summary>
        public void ShowModes()
        {
            if (Loading)
                return;
            IsBotSetup = false;
            IsRoomSetup = false;
            if (roomPage)
                roomPage.SetActive(false);
            modePage.SetActive(true);
            botPage.SetActive(false);
            if (tutorialButton)
                tutorialButton.gameObject.SetActive(true);
            breadcrumb.text = "CHƠI  /  CHỌN CHẾ ĐỘ";
            title.text = "Chọn chế độ";
            subtitle.text = "Đấu đơn, đấu đôi hoặc tập kỹ thuật theo bài.";
            Reveal(modePage);
            Focus(botButton);
        }

        /// <summary>Open the bot.</summary>
        public void OpenBot()
        {
            if (Loading)
                return;
            IsBotSetup = true;
            IsRoomSetup = false;
            if (roomPage)
                roomPage.SetActive(false);
            modePage.SetActive(false);
            botPage.SetActive(true);
            if (tutorialButton)
                tutorialButton.gameObject.SetActive(false);
            breadcrumb.text = "CHƠI  /  ĐẤU VỚI MÁY";
            title.text = "Chuẩn bị trận đấu";
            subtitle.text = "Chọn đối thủ và bối cảnh phù hợp với bạn.";
            RefreshChoices();
            Reveal(botPage);
            Focus(startButton);
        }

        /// <summary>Open the multiplayer.</summary>
        public void OpenMultiplayer()
        {
            if (Loading || !RequireMembership()) return;
            PickleVerse.Multiplayer.UI.RoomLaunchRequest.Clear();
            OpenRoomScene("Đang mở phòng multiplayer…");
        }

        /// <summary>Open the rooms.</summary>
        public void OpenRooms()
        {
            if (Loading || !roomPage || !RequireMembership())
                return;
            IsBotSetup = false;
            IsRoomSetup = true;
            modePage.SetActive(false);
            botPage.SetActive(false);
            roomPage.SetActive(true);
            if (tutorialButton)
                tutorialButton.gameObject.SetActive(false);
            breadcrumb.text = "CHƠI  /  PHÒNG RIÊNG";
            title.text = "Lập đội. Hẹn đối thủ.";
            subtitle.text = "Tạo phòng riêng hoặc nhập mã để tham gia cùng bạn bè.";
            Reveal(roomPage);
            Focus(roomPage.GetComponentInChildren<UnityEngine.UI.Button>());
        }
        /// <summary>Create the singles room.</summary>
        public void CreateSinglesRoom()
        {
            CreateRoom(PickleVerse.Multiplayer.PlayMode.Singles);
        }
        /// <summary>Create the doubles room.</summary>
        public void CreateDoublesRoom()
        {
            CreateRoom(PickleVerse.Multiplayer.PlayMode.Doubles);
        }
        /// <summary>Create the room.</summary>
        void CreateRoom(PickleVerse.Multiplayer.PlayMode mode)
        {
            if (Loading || !RequireMembership())
                return;
            PickleVerse.Multiplayer.UI.RoomLaunchRequest.Create(mode);
            OpenRoomScene("Đang tạo phòng " + (mode == PickleVerse.Multiplayer.PlayMode.Singles ? "1v1" : "2v2") + "…");
        }
        /// <summary>Join the private room.</summary>
        public void JoinPrivateRoom()
        {
            if (Loading || !RequireMembership())
                return;
            if (!roomJoinCode || string.IsNullOrWhiteSpace(roomJoinCode.text))
            {
                subtitle.text = "Nhập mã phòng mà bạn bè đã chia sẻ.";
                roomJoinCode?.ActivateInputField();
                return;
            }
            PickleVerse.Multiplayer.UI.RoomLaunchRequest.Join(roomJoinCode.text);
            OpenRoomScene("Đang tham gia phòng…");
        }
        /// <summary>Open the room scene.</summary>
        void OpenRoomScene(string message)
        {
            if (Loading)
                return;
            if (!Application.CanStreamedLevelBeLoaded("PlayMultiplayer"))
            {
                subtitle.text = "Chưa tìm thấy phòng PlayMultiplayer trong bản ván.";
                return;
            }
            Loading = true;
            PickleVerse.Multiplayer.MultiplayerApp.OpenDefaultRoomOnLoad = true;
            StartCoroutine(LoadScene("PlayMultiplayer", message));
        }

        /// <summary>Open the training.</summary>
        public void OpenTraining()
        {
            if (Loading || PickleVerse.Shop.LobbyNavigation.IsBusy)
                return;
            if (!Application.CanStreamedLevelBeLoaded("Training"))
            {
                subtitle.text = "Chưa tìm thấy sân luyện tập.";
                return;
            }
            Loading = true;
            PickleVerse.Shop.LobbyNavigation.OpenTraining();
        }

        /// <summary>Reveal the page.</summary>
        void Reveal(GameObject page)
        {
            if (reveal != null)
                StopCoroutine(reveal);
            reveal = StartCoroutine(RevealPage(page.GetComponent<CanvasGroup>()));
        }

        /// <summary>Reveal the page.</summary>
        IEnumerator RevealPage(CanvasGroup group)
        {
            if (!group)
                yield break;
            for (float t = 0; t < .21f; t += Time.unscaledDeltaTime)
            {
                float ease = 1 - Mathf.Pow(1 - t / .21f, 3);
                group.alpha = ease;
                group.transform.localScale = Vector3.one * Mathf.Lerp(.976f, 1, ease);
                yield return null;
            }
            group.transform.localScale = Vector3.one;
            group.alpha = 1;
            reveal = null;
        }

        /// <summary>Set the difficulty.</summary>
        public void SetDifficulty(int level)
        {
            if (Loading)
                return;
            int difficulty = Mathf.Clamp(level, 0, 3);
            if (difficulty == 3 && !RequireMembership()) return;
            SelectedDifficulty = difficulty;
            RefreshChoices();
        }

        /// <summary>Select the day.</summary>
        public void SelectDay()
        {
            SetEnvironment(false);
        }
        /// <summary>Select the night.</summary>
        public void SelectNight()
        {
            SetEnvironment(true);
        }
        /// <summary>Select the professional.</summary>
        public void SelectProfessional()
        {
            SetVenue(CourtVenue.Professional);
        }
        /// <summary>Select the low poly.</summary>
        public void SelectLowPoly()
        {
            SetVenue(CourtVenue.LowPoly);
        }
        /// <summary>Set the venue.</summary>
        void SetVenue(CourtVenue venue)
        {
            if (Loading)
                return;
            SelectedVenue = CourtVenueSelection.Normalize(venue);
            RefreshChoices();
        }
        /// <summary>Set the environment flag.</summary>
        void SetEnvironment(bool night)
        {
            if (Loading)
                return;
            SelectedNight = night;
            RefreshChoices();
        }

        /// <summary>Refresh the choices.</summary>
        void RefreshChoices()
        {
            // The fourth level is the adaptive behaviour-tree bot; players see it as "Tự động".
            if (difficultyButtons != null && difficultyButtons.Length > 3 && difficultyButtons[3])
                foreach (var label in difficultyButtons[3].GetComponentsInChildren<TMP_Text>(true))
                    if (label.text.Trim() == "BhTree")
                        label.text = "Tự động";
            for (int i = 0; i < difficultyButtons.Length; i++)
                MarkChoice(difficultyButtons[i], difficultySelected[i], i == SelectedDifficulty);
            for (int i = 0; i < environmentButtons.Length; i++)
                MarkChoice(environmentButtons[i], environmentSelected[i], i == (SelectedNight ? 1 : 0));
            if (venueButtons != null)
                for (int i = 0; i < venueButtons.Length; i++)
                {
                    bool selected = i == (int)SelectedVenue;
                    PickleVerse.Settings.ScreenUiTheme.Selection(venueButtons[i], selected);
                    if (venueSelected != null && i < venueSelected.Length && venueSelected[i])
                        venueSelected[i].gameObject.SetActive(selected);
                }
            difficultyDescription.text = new[]
            {
                "Dễ  ·  Máy phản ứng chậm hơn, phù hợp để làm quen.",
                "Vừa  ·  Nhịp đấu cân bằng, phù hợp để luyện combo.",
                "Khó  ·  Máy phản ứng nhanh và đánh chính xác hơn.",
                "Tự động  ·  Máy tự điều chỉnh lối đánh và độ khó theo Elo của bạn."
            }[SelectedDifficulty];
            summary.text = "BOT " + new[] { "DỄ", "VỪA", "KHÓ", "TỰ ĐỘNG" }[SelectedDifficulty] + "   /   " + (SelectedNight ? "BAN ĐÊM" : "BAN NGÀY");
            summary.text += "   /   " + CourtVenueSelection.DisplayName(SelectedVenue);
            var previews = SelectedNight ? venueNightPreviews : venueDayPreviews;
            courtPreview.texture = previews != null && previews.Length > (int)SelectedVenue ? previews[(int)SelectedVenue] : (SelectedNight ? nightPreview : dayPreview);
        }

        /// <summary>Mark the choice.</summary>
        static void MarkChoice(UnityEngine.UI.Button button, TMP_Text marker, bool selected)
        {
            var outline = button.GetComponent<UnityEngine.UI.Outline>();
            if (outline)
                outline.effectColor = selected ? Accent : Border;
            marker.gameObject.SetActive(selected);
        }

        /// <summary>Focus the button.</summary>
        static void Focus(UnityEngine.UI.Button button)
        {
            if (EventSystem.current && button)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        /// <summary>Return to mode selection from setup, or return to the lobby from the mode list.</summary>
        public void Back()
        {
            if (Loading)
                return;
            if (IsBotSetup || IsRoomSetup)
                ShowModes();
            else PickleVerse.Shop.LobbyNavigation.ReturnToLobby();
        }

        /// <summary>Start the bot.</summary>
        public void StartBot()
        {
            if (Loading || !IsBotSetup)
                return;
            if (SelectedDifficulty == 3 && !RequireMembership()) return;
            if (!Application.CanStreamedLevelBeLoaded("BotMatch"))
            {
                subtitle.text = "Chưa tìm thấy sân BotMatch trong bản ván.";
                return;
            }
            Loading = true;
            BotMatchLaunchSettings.Prepare(SelectedDifficulty, SelectedNight, SelectedVenue);
            PickleVerse.Settings.SceneLoading.Load("BotMatch");
        }

        /// <summary>Load the scene.</summary>
        IEnumerator LoadScene(string sceneName, string message)
        {
            loadingOverlay.SetActive(true);
            loadingLabel.text = message;
            EventSystem.current?.SetSelectedGameObject(null);
            yield return null;
            yield return SceneManager.LoadSceneAsync(sceneName);
        }
    }
}

