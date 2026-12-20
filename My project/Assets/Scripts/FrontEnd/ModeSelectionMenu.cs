// Mục đích tệp: màn chọn chế độ, chuẩn bị trận với bot và mở phòng riêng.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Giao diện dựng sẵn trong Prefabs/UI/Mode Panel.prefab; mã ở đây đổ dữ liệu và nhận thao tác.
using System.Collections;
using PickleVerse.LocalMatch;
using PickleVerse.Multiplayer.UI;
using PickleVerse.Progression;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    public sealed class ModeSelectionMenu : MonoBehaviour
    {
        [Tooltip("The SafeArea object of the Mode Panel prefab.")]
        public RectTransform safeArea;
        [Tooltip("Court pictures in CourtVenue order.")]
        public Texture2D[] venueDayPreviews, venueNightPreviews;

        public const int CodeLength = 8;
        const int Adaptive = 3;
        static readonly string[] Pages = { "Modes Page", "Bot Page", "Rooms Page" };
        static readonly string[] Levels =
        {
            "Máy phản ứng chậm, hợp để làm quen.",
            "Máy có nhịp đánh cân bằng, hợp để luyện combo.",
            "Máy phản ứng nhanh và đánh chính xác hơn.",
            "Máy tự chỉnh lối đánh và độ khó theo Elo của bạn."
        };
        /// <summary>The named pieces of the panel.</summary>
        public UiParts Panel => panel ? panel : panel = safeArea.GetComponent<UiParts>();
        public bool IsRoomSetup { get; private set; }
        public bool IsBotSetup { get; private set; }
        public CourtVenue SelectedVenue { get; private set; }
        public int SelectedDifficulty { get; private set; }
        public bool SelectedNight { get; private set; }
        public bool Loading { get; private set; }
        UiParts panel;
        TMP_InputField code;
        string modesNote, roomsNote;
        static bool Member => ProgressionRuntime.Instance?.HasMembership == true;

        void Start()
        {
            SelectedDifficulty = BotMatchLaunchSettings.Difficulty;
            if (SelectedDifficulty == Adaptive && !Member) SelectedDifficulty = 1;
            SelectedNight = BotMatchLaunchSettings.Night;
            SelectedVenue = BotMatchLaunchSettings.Venue;
            modesNote = Panel.Label("Modes Note").text;
            roomsNote = Panel.Label("Rooms Note").text;
            Panel.Click("Back", Back);
            Panel.Click("Bot Mode", OpenBot);
            Panel.Click("Online Mode", OpenMultiplayer);
            Panel.Click("Training Mode", OpenTraining);
            Panel.Click("Rooms Mode", OpenRooms);
            Panel.Click("Tutorial", OpenTutorial);
            for (int i = 0; i < Levels.Length; i++)
            {
                int level = i;
                Panel.Click("Difficulty " + (i + 1), () => SetDifficulty(level));
            }
            Panel.Click("Time 1", SelectDay);
            Panel.Click("Time 2", SelectNight);
            Panel.Click("Court 1", SelectProfessional);
            Panel.Click("Court 2", SelectLowPoly);
            Panel.Click("Start", StartBot);
            Panel.Click("Cancel Bot", Back);
            Panel.Click("Create Singles", CreateSinglesRoom);
            Panel.Click("Create Doubles", CreateDoublesRoom);
            Panel.Click("Join Room", JoinPrivateRoom);
            code = Panel.Get<TMP_InputField>("Room Code");
            code.onValidateInput = (text, index, letter) => char.IsLetterOrDigit(letter) ? char.ToUpperInvariant(letter) : '\0';
            code.onValueChanged.AddListener(_ => ShowCode());
            code.onSubmit.AddListener(_ => JoinPrivateRoom());
            foreach (var button in safeArea.GetComponentsInChildren<Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
            ShowCode();
            ProgressionRuntime.Changed += RefreshMembership;
            RefreshMembership();
            ShowModes();
        }
        void OnDestroy() => ProgressionRuntime.Changed -= RefreshMembership;

        /// <summary>Online play, private rooms and the adaptive bot belong to the membership.</summary>
        void RefreshMembership()
        {
            bool locked = !Member;
            ShowLock("Online", locked, "TÌM TRẬN");
            ShowLock("Rooms", locked, "VÀO PHÒNG");
            Panel.Show("Adaptive Lock", locked);
            if (locked && SelectedDifficulty == Adaptive)
                SelectedDifficulty = 1;
            if (IsBotSetup)
                RefreshChoices();
        }
        void ShowLock(string mode, bool locked, string open)
        {
            Panel.Show(mode + " Lock", locked);
            Panel.Text(mode + " Action", locked ? "MỞ KHÓA" : open);
            Panel.Text(mode + " Action Lit", locked ? "MỞ KHÓA" : open);
        }
        /// <summary>Ask for the membership when the account has none.</summary>
        bool RequireMembership()
        {
            if (Member) return true;
#if !UNITY_SERVER
            MembershipPanel.Show(locked: true);
#endif
            return false;
        }

        void Update()
        {
            if (IsRoomSetup)
                MarkNextDigit();
            if (!FrontEndModalInput.IsOpen && !Loading && !SceneLoading.IsBlocking && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Back();
        }

        void Show(string page)
        {
            foreach (string name in Pages)
                Panel.Show(name, name == page);
            IsBotSetup = page == Pages[1];
            IsRoomSetup = page == Pages[2];
            Panel.Show("Back Lobby", page == Pages[0]);
            Panel.Show("Back Modes", page != Pages[0]);
        }
        /// <summary>Show the four modes.</summary>
        public void ShowModes()
        {
            if (Loading)
                return;
            Show(Pages[0]);
            Panel.Text("Modes Note", modesNote);
            Focus(Member ? "Online Mode" : "Bot Mode");
        }
        /// <summary>Open the settings of a match against the bot.</summary>
        public void OpenBot()
        {
            if (Loading)
                return;
            Show(Pages[1]);
            RefreshChoices();
            Focus("Start");
        }
        /// <summary>Open the multiplayer.</summary>
        public void OpenMultiplayer()
        {
            if (Loading || !RequireMembership()) return;
            RoomLaunchRequest.Clear();
            OpenRoomScene("ĐANG MỞ PHÒNG CHỜ");
        }
        /// <summary>Open the page that creates or joins a private room.</summary>
        public void OpenRooms()
        {
            if (Loading || !RequireMembership())
                return;
            Show(Pages[2]);
            Panel.Text("Rooms Note", roomsNote);
            Focus("Create Singles");
        }
        /// <summary>Create the singles room.</summary>
        public void CreateSinglesRoom() => CreateRoom(PickleVerse.Multiplayer.PlayMode.Singles);
        /// <summary>Create the doubles room.</summary>
        public void CreateDoublesRoom() => CreateRoom(PickleVerse.Multiplayer.PlayMode.Doubles);
        void CreateRoom(PickleVerse.Multiplayer.PlayMode mode)
        {
            if (Loading || !RequireMembership())
                return;
            RoomLaunchRequest.Create(mode);
            OpenRoomScene("ĐANG TẠO PHÒNG " + (mode == PickleVerse.Multiplayer.PlayMode.Singles ? "1V1" : "2V2"));
        }
        /// <summary>Join the room whose code was typed.</summary>
        public void JoinPrivateRoom()
        {
            if (Loading || !RequireMembership())
                return;
            if (string.IsNullOrWhiteSpace(code.text))
            {
                Panel.Text("Rooms Note", "Nhập mã phòng mà bạn bè đã chia sẻ.");
                code.ActivateInputField();
                return;
            }
            RoomLaunchRequest.Join(code.text);
            OpenRoomScene("ĐANG VÀO PHÒNG " + code.text);
        }
        /// <summary>The code is typed into an invisible field; each letter shows on its own flip card.</summary>
        void ShowCode()
        {
            for (int i = 0; i < CodeLength; i++)
                Panel.Text("Digit " + (i + 1), i < code.text.Length ? code.text[i].ToString() : "");
        }
        void MarkNextDigit()
        {
            for (int i = 0; i < CodeLength; i++)
                Panel.Picture("Digit Card " + (i + 1)).color = code.isFocused && i == code.text.Length ? ScreenUiTheme.Gold : Color.white;
        }
        void OpenRoomScene(string message)
        {
            if (Loading)
                return;
            if (!Application.CanStreamedLevelBeLoaded("PlayMultiplayer"))
            {
                Panel.Text(IsRoomSetup ? "Rooms Note" : "Modes Note", "Bản game này chưa có màn phòng chờ.");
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
                Panel.Text("Modes Note", "Bản game này chưa có sân luyện tập.");
                return;
            }
            Loading = true;
            PickleVerse.Shop.LobbyNavigation.OpenTraining();
        }
        /// <summary>Play the basic tutorial again.</summary>
        public void OpenTutorial()
        {
            if (!Loading)
                SceneLoading.Load("Tutorial");
        }

        /// <summary>Set the difficulty.</summary>
        public void SetDifficulty(int level)
        {
            if (Loading)
                return;
            int difficulty = Mathf.Clamp(level, 0, Adaptive);
            if (difficulty == Adaptive && !RequireMembership()) return;
            SelectedDifficulty = difficulty;
            RefreshChoices();
        }
        /// <summary>Select the day.</summary>
        public void SelectDay() => SetEnvironment(false);
        /// <summary>Select the night.</summary>
        public void SelectNight() => SetEnvironment(true);
        /// <summary>Select the professional court.</summary>
        public void SelectProfessional() => SetVenue(CourtVenue.Professional);
        /// <summary>Select the outdoor court.</summary>
        public void SelectLowPoly() => SetVenue(CourtVenue.LowPoly);
        void SetVenue(CourtVenue venue)
        {
            if (Loading)
                return;
            SelectedVenue = CourtVenueSelection.Normalize(venue);
            RefreshChoices();
        }
        void SetEnvironment(bool night)
        {
            if (Loading)
                return;
            SelectedNight = night;
            RefreshChoices();
        }
        void RefreshChoices()
        {
            for (int i = 0; i < Levels.Length; i++)
                ScreenUiTheme.Selection(Panel.Press("Difficulty " + (i + 1)), i == SelectedDifficulty);
            ScreenUiTheme.Selection(Panel.Press("Time 1"), !SelectedNight);
            ScreenUiTheme.Selection(Panel.Press("Time 2"), SelectedNight);
            ScreenUiTheme.Selection(Panel.Press("Court 1"), SelectedVenue == CourtVenue.Professional);
            ScreenUiTheme.Selection(Panel.Press("Court 2"), SelectedVenue == CourtVenue.LowPoly);
            Panel.Text("Difficulty Note", Levels[SelectedDifficulty]);
            Panel.Text("Court Name", CourtVenueSelection.DisplayName(SelectedVenue) + (SelectedNight ? ", ban đêm" : ", ban ngày"));
            Panel.Get<RawImage>("Court Photo").texture = (SelectedNight ? venueNightPreviews : venueDayPreviews)[(int)SelectedVenue];
        }
        void Focus(string button)
        {
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(Panel.Press(button).gameObject);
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
        /// <summary>Start the match against the bot.</summary>
        public void StartBot()
        {
            if (Loading || !IsBotSetup)
                return;
            if (SelectedDifficulty == Adaptive && !RequireMembership()) return;
            if (!Application.CanStreamedLevelBeLoaded("BotMatch"))
            {
                Panel.Text("Bot Note", "Bản game này chưa có sân đấu với bot.");
                return;
            }
            Loading = true;
            BotMatchLaunchSettings.Prepare(SelectedDifficulty, SelectedNight, SelectedVenue);
            SceneLoading.Load("BotMatch");
        }
        IEnumerator LoadScene(string sceneName, string message)
        {
            Panel.Text("Loading Text", message);
            Panel.Show("Loading", true);
            EventSystem.current?.SetSelectedGameObject(null);
            yield return null;
            yield return SceneManager.LoadSceneAsync(sceneName);
        }
    }
}
