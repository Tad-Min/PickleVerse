// Mục đích tệp: ngăn bạn bè của sảnh: danh sách bạn, tìm người chơi, người đã chặn và bảng xếp hạng.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Ngăn được dựng sẵn trong Prefabs/UI/Social Panel.prefab; bảng tin và tin nhắn nằm ở SocialLobbyMenu.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PickleVerse.Progression;
using PickleVerse.Services;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    [DefaultExecutionOrder(20)]
    public sealed class OfflineSocialMenu : MonoBehaviour
    {
        [Tooltip("Paddle on the left edge of the lobby.")]
        public Button friendsButton;
        [Tooltip("Root of the Social Panel prefab.")]
        public RectTransform modal;

        internal static readonly string[] Pages = { "Friends", "Ranking", "Feed", "Compose", "Comments", "Inbox", "Direct" };
        static readonly string[] Tabs = { "Friends Tab", "Ranking Tab", "Feed Tab", "Chat Tab" };
        enum List { Friends, Directory, Blocked, Ranking }

        [Serializable]
        sealed class OnlinePlayer { public string id, name, relationship; public int elo, position, requestId; }
        [Serializable]
        sealed class OnlinePage { public List<OnlinePlayer> players = new List<OnlinePlayer>(); public int total, myPosition, playerCount, friendCount, offset; public bool hasMore; }

        internal UiParts Panel { get; private set; }
        internal string Page { get; private set; } = "Friends";
        /// <summary>Raised before the drawer shows another page and before it closes.</summary>
        internal event Action Leaving;
        public bool IsOpen { get; private set; }

        OnlinePage page = new OnlinePage();
        UiRows friendRows, topRows, rankRows, selfRows;
        List list;
        bool loading, mutating, priorInteraction;
        int fetchGeneration;
        float searchAt = -1, noticeUntil;
        string openedPlayer;
        UiParts selfRow;
        CanvasGroup menuInteraction;
        GameObject priorSelection;

        /// <summary>Connect the lobby paddle and the authored drawer.</summary>
        void Awake()
        {
            Panel = modal.Find("SafeArea/Window").GetComponent<UiParts>();
            friendRows = new UiRows(Panel.Part("Friend Row"));
            topRows = new UiRows(Panel.Part("Rank Row Top"));
            rankRows = new UiRows(Panel.Part("Rank Row"));
            selfRows = new UiRows(Panel.Part("Rank Row Self"));
            var safe = transform.Find("HomeSafeArea");
            menuInteraction = safe.GetComponent<CanvasGroup>();
            if (!menuInteraction)
                menuInteraction = safe.gameObject.AddComponent<CanvasGroup>();

            friendsButton.onClick.AddListener(OpenFriends);
            Panel.Click("Friends Tab", OpenFriends);
            Panel.Click("Ranking Tab", OpenLeaderboard);
            Panel.Click("Close", Close);
            modal.Find("Dismiss").GetComponent<Button>().onClick.AddListener(Close);
            Panel.Click("My Friends", () => Show(List.Friends));
            Panel.Click("Find Friends", () => Show(List.Directory));
            Panel.Click("Blocked", () => Show(List.Blocked));
            Panel.Click("My Place", ShowMyPosition);
            Panel.Click("Copy My Id", () =>
            {
                GUIUtility.systemCopyBuffer = AccountRuntime.Ensure().Account.Profile?.UserId.ToString("N") ?? "";
                Notice("Đã sao chép mã người chơi.");
            });
            foreach (string name in new[] { "Search Friends", "Search Ranking" })
                Panel.Get<TMP_InputField>(name).onValueChanged.AddListener(_ => searchAt = Time.unscaledTime + .3f);
#if !UNITY_SERVER
            var social = gameObject.AddComponent<SocialLobbyMenu>();
            social.Bind(this);
            Panel.Click("Feed Tab", social.OpenFeed);
            Panel.Click("Chat Tab", social.OpenInbox);
#endif
            foreach (string tab in Tabs)
                UiInteractionVfx.BindNavigation(this, Panel.Press(tab));
            ProgressionRuntime.Changed += RenderSelf;
            modal.gameObject.SetActive(false);
        }
        void OnDestroy()
        {
            ProgressionRuntime.Changed -= RenderSelf;
            FrontEndModalInput.Release(this);
        }
        /// <summary>The account gate switches this component off when the player signs out.</summary>
        void OnDisable()
        {
            page = new OnlinePage();
            Close();
        }
        void Update()
        {
            if (!IsOpen)
                return;
            if (noticeUntil > 0 && Time.unscaledTime >= noticeUntil)
                Notice("", 0);
            if (searchAt >= 0 && Time.unscaledTime >= searchAt)
            {
                searchAt = -1;
                _ = FetchAsync(0);
            }
#if !UNITY_SERVER
            if (ModerationOverlay.IsOpen)
                return;
#endif
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Close();
        }

        /// <summary>Open the friends.</summary>
        public void OpenFriends() => Show(List.Friends);
        /// <summary>Open the leaderboard.</summary>
        public void OpenLeaderboard() => Show(List.Ranking);

        void Show(List next)
        {
            bool ranking = next == List.Ranking;
            if (!OpenPage(ranking ? "Ranking" : "Friends", ranking ? "Bảng xếp hạng" : "Bạn bè", ""))
                return;
            list = next;
            openedPlayer = null;
            Search.SetTextWithoutNotify("");
            searchAt = -1;
            Panel.Show("Me", true);
            ScreenUiTheme.Selection(Panel.Press("My Friends"), list == List.Friends);
            ScreenUiTheme.Selection(Panel.Press("Find Friends"), list == List.Directory);
            ScreenUiTheme.Selection(Panel.Press("Blocked"), list == List.Blocked);
            _ = FetchAsync(0);
        }
        TMP_InputField Search => Panel.Get<TMP_InputField>(list == List.Ranking ? "Search Ranking" : "Search Friends");

        /// <summary>
        /// Show one page of the drawer and open the drawer first when it is closed. Returns false when another
        /// window has the input.
        /// </summary>
        internal bool OpenPage(string name, string title, string subtitle)
        {
            if (!isActiveAndEnabled)
                return false;
            bool arriving = !IsOpen;
            if (arriving)
            {
                GetComponent<PlayerProgressionMenu>().Close();
                if (!FrontEndModalInput.TryAcquire(this))
                    return false;
                priorSelection = EventSystem.current?.currentSelectedGameObject;
                priorInteraction = menuInteraction.interactable;
                menuInteraction.interactable = false;
                IsOpen = true;
                modal.SetAsLastSibling();
            }
            else
                Leaving?.Invoke();
            fetchGeneration++;
            loading = false;
            Page = name;
            foreach (string other in Pages)
                Panel.Show(other + " Page", other == name);
            Panel.Show("Me", false);
            Panel.Show("Title", name != "Direct");
            Panel.Show("Subtitle", name != "Direct");
            Panel.Text("Title", title);
            Panel.Text("Subtitle", subtitle);
            Notice("", 0);
            int tab = name == "Friends" ? 0 : name == "Ranking" ? 1 : name == "Inbox" || name == "Direct" ? 3 : 2;
            for (int i = 0; i < Tabs.Length; i++)
                Panel.Press(Tabs[i]).GetComponentInChildren<PaddleButton>(true).chosen = i == tab;
            if (arriving)
            {
                modal.GetComponent<UiModalPresentation>().Show();
                EventSystem.current?.SetSelectedGameObject(Panel.Press("Close").gameObject);
            }
            return true;
        }
        /// <summary>One line at the foot of the drawer. It clears itself after a few seconds.</summary>
        internal void Notice(string message, float seconds = 6)
        {
            Panel.Text("Feedback", message);
            noticeUntil = seconds > 0 ? Time.unscaledTime + seconds : 0;
        }
        /// <summary>Close the drawer and give the lobby its input back.</summary>
        public void Close()
        {
            if (!IsOpen)
                return;
            IsOpen = false;
            fetchGeneration++;
            loading = false;
            searchAt = -1;
            Leaving?.Invoke();
            modal.GetComponent<UiModalPresentation>().Hide();
            FrontEndModalInput.Release(this);
            if (menuInteraction)
                menuInteraction.interactable = priorInteraction;
            if (EventSystem.current && priorSelection && priorSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(priorSelection);
        }

        /// <summary>Load one page of fifty players of the current list.</summary>
        async Task FetchAsync(int offset, bool focusSelf = false)
        {
            int generation = ++fetchGeneration;
            loading = true;
            if (offset == 0)
                page = new OnlinePage();
            Render();
            try
            {
                string view = list switch { List.Ranking => "leaderboard", List.Blocked => "blocked", List.Directory => "directory", _ => "friends" };
                var result = await AccountRuntime.Ensure().Account.SendAuthorizedAsync<OnlinePage>("GET", "api/Game/social?view=" + view + "&q=" + Uri.EscapeDataString(Search.text) + "&offset=" + offset);
                if (!this || !IsOpen || generation != fetchGeneration)
                    return;
                foreach (var player in result.players)
                    player.id = Guid.Parse(player.id).ToString("N");
                if (offset > 0 && !focusSelf)
                    result.players = page.players.Concat(result.players).GroupBy(p => p.id).Select(g => g.Last()).ToList();
                page = result;
                loading = false;
                Render();
                if (offset == 0)
                    Scroll.verticalNormalizedPosition = 1;
                if (focusSelf)
                    FocusSelf();
            }
            catch (Exception error)
            {
                if (!this || !IsOpen || generation != fetchGeneration)
                    return;
                loading = false;
                Render();
                Notice(error.Message);
            }
        }
        ScrollRect Scroll => Panel.Get<ScrollRect>(list == List.Ranking ? "Ranking List" : "Friend List");
        Transform PageRoot => Panel.Find(Page + " Page");

        void Render()
        {
            if (!IsOpen || Page != "Friends" && Page != "Ranking")
                return;
            RenderSelf();
            friendRows.Clear();
            topRows.Clear();
            rankRows.Clear();
            selfRows.Clear();
            selfRow = null;
            bool ranking = list == List.Ranking;
            string me = ProgressionRuntime.Exists ? (ProgressionRuntime.Instance.Player.id ?? "").Replace("-", "") : "";
            foreach (var player in page.players)
                if (ranking) AddRank(player, string.Equals(player.id, me, StringComparison.OrdinalIgnoreCase));
                else AddFriend(player);
            Panel.Text("Subtitle", ranking ? $"{page.total:N0} người chơi, Elo giảm dần" : list == List.Blocked ? "Người chơi bạn đã chặn" : list == List.Directory ? "Tìm theo tên hoặc mã, rồi gửi lời mời kết bạn" : "Bấm vào một người để xem các thao tác");
            Panel.Text(ranking ? "Ranking Count" : "Friend Count", ranking ? $"{page.total:N0} người chơi" : list == List.Friends ? $"{page.friendCount:N0} bạn" : $"{page.total:N0} người");
            string empty = loading ? "Đang tải danh sách…" : !string.IsNullOrWhiteSpace(Search.text) ? "Không tìm thấy tên hoặc mã phù hợp."
                : list == List.Friends ? "Danh sách đang trống. Bấm TÌM BẠN để gửi lời mời." : "Danh sách đang trống.";
            Tail(PageRoot, page.players.Count == 0 ? empty : null, page.hasMore && !loading ? () => _ = FetchAsync(page.offset + 50) : null);
        }
        /// <summary>The last two rows of every list: a message when there is nothing to show, and a button for older entries.</summary>
        internal static void Tail(Transform page, string message, UnityEngine.Events.UnityAction more)
        {
            foreach (var row in page.GetComponentsInChildren<UiParts>(true))
            {
                if (row.name == "Info Row")
                {
                    row.gameObject.SetActive(message != null);
                    row.Text("Info", message ?? "");
                    row.transform.SetAsLastSibling();
                }
                else if (row.name == "More Row")
                {
                    row.gameObject.SetActive(more != null);
                    row.Click("More", more);
                    row.transform.SetAsLastSibling();
                }
            }
        }
        void RenderSelf()
        {
            if (!IsOpen || !ProgressionRuntime.Exists)
                return;
            var player = ProgressionRuntime.Instance.Player;
            string rank = EloPolicy.Rank(player.elo);
            ScreenUiTheme.Avatar(Panel.Find("My Avatar"), player.playerName, true);
            Panel.Text("My Name", player.playerName);
            Panel.Text("My Id", "Mã " + ShortId(player.id));
            Panel.Picture("My Ball").color = ScreenUiTheme.RankColor(rank);
            Panel.Text("My Rank", rank, ScreenUiTheme.RankColor(rank));
            Panel.Text("My Elo", $"{player.elo:N0} Elo");
            Panel.Text("My Position", page.myPosition > 0 ? page.myPosition.ToString() : "…");
            Panel.Text("My Position Caption", page.myPosition > 0 ? $"trên {page.playerCount}" : "hạng");
        }
        /// <summary>First eight characters of a player id; enough to tell players apart, the copy button gives the whole id.</summary>
        internal static string ShortId(string id)
        {
            id = (id ?? "").Replace("-", "").ToUpperInvariant();
            return id.Length > 8 ? id.Substring(0, 8) : id;
        }

        void AddRank(OnlinePlayer player, bool self)
        {
            var row = (self ? selfRows : player.position <= 3 ? topRows : rankRows).Add(player.id);
            if (self)
                selfRow = row;
            string rank = EloPolicy.Rank(player.elo);
            row.Text("Position", player.position.ToString());
            row.Text("Name", player.name + (self ? " (bạn)" : ""));
            row.Text("Elo", player.elo.ToString("N0"));
            row.Picture("Rank Ball").color = ScreenUiTheme.RankColor(rank);
            ScreenUiTheme.Avatar(row.Find("Avatar"), player.name, self);
            if (!self && player.position <= 3)
                row.Text("Rank", rank);
        }

        void AddFriend(OnlinePlayer player)
        {
            string relation = player.relationship;
            var row = friendRows.Add(player.id);
            // An invitation waits for an answer, so its buttons are always out.
            bool open = openedPlayer == player.id || relation == "incoming";
            row.Text("Name", player.name);
            row.Text("Sub", relation switch { "incoming" => "Muốn kết bạn với bạn", "outgoing" => "Đã gửi lời mời, đang chờ", "blocked" => "Đã chặn", _ => "Mã " + ShortId(player.id) });
            row.Text("Elo", player.elo.ToString("N0"));
            row.Picture("Rank Ball").color = ScreenUiTheme.RankColor(EloPolicy.Rank(player.elo));
            ScreenUiTheme.Avatar(row.Find("Avatar"), player.name);
            row.GetComponent<Image>().color = open ? ScreenUiTheme.CarbonLight : ScreenUiTheme.Carbon;
            var press = row.GetComponent<Button>();
            press.onClick.RemoveAllListeners();
            press.onClick.AddListener(() =>
            {
                openedPlayer = openedPlayer == player.id ? null : player.id;
                Render();
            });
            row.Show("Chat", relation == "friend");
            row.Click("Chat", () => Message(player));
            row.Show("Add", relation != "friend" && relation != "blocked" && relation != "incoming" && relation != "outgoing");
            row.Click("Add", () => ChangeFriend(player, "request")).interactable = !mutating;
            row.Show("Actions", open);
            var size = row.GetComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = open ? 114.7f : 64;
            if (!open)
                return;
            switch (relation)
            {
                case "friend":
                    Choice(row, 1, "Nhắn tin", () => Message(player));
                    Choice(row, 2, "Xóa bạn", () => ChangeFriend(player, "remove"));
                    Choice(row, 3, "Chặn", () => ChangeFriend(player, "block"));
                    break;
                case "incoming":
                    Choice(row, 1, "Đồng ý", () => ChangeFriend(player, "accept"));
                    Choice(row, 2, "Từ chối", () => ChangeFriend(player, "decline"));
                    Choice(row, 3, "Chặn", () => ChangeFriend(player, "block"));
                    break;
                case "blocked":
                    Choice(row, 1, "Bỏ chặn", () => ChangeFriend(player, "unblock"));
                    Choice(row, 2, null, null);
                    Choice(row, 3, null, null);
                    break;
                default:
                    Choice(row, 1, relation == "outgoing" ? "Đã gửi" : "Kết bạn", () => ChangeFriend(player, "request"), relation != "outgoing");
                    Choice(row, 2, "Thì thầm", () => Message(player));
                    Choice(row, 3, "Chặn", () => ChangeFriend(player, "block"));
                    break;
            }
        }
        void Choice(UiParts row, int slot, string label, UnityEngine.Events.UnityAction action, bool enabled = true)
        {
            string key = "Action " + slot;
            row.Show(key, label != null);
            if (label == null)
                return;
            var button = row.Click(key, action);
            button.GetComponentInChildren<TMP_Text>(true).text = label;
            button.interactable = enabled && !mutating;
        }
        void Message(OnlinePlayer player)
        {
#if !UNITY_SERVER
            GetComponent<SocialLobbyMenu>().OpenDirect(Guid.Parse(player.id), player.name, player.relationship == "friend");
#endif
        }
        /// <summary>Change the friend.</summary>
        async void ChangeFriend(OnlinePlayer player, string action)
        {
            if (mutating)
                return;
            mutating = true;
            Render();
            try
            {
                await AccountRuntime.Ensure().Account.SendAuthorizedAsync<PickleVerse.Services.Api.ApiMessage>("POST", "api/Game/social", new { PlayerId = Guid.Parse(player.id), Action = action, RequestId = player.requestId });
                openedPlayer = null;
                mutating = false;
                if (!this || !IsOpen || Page != "Friends")
                    return;
                await FetchAsync(0);
                if (this)
                    Notice(action == "request" ? "Đã gửi lời mời kết bạn." : "Danh sách đã được cập nhật.");
            }
            catch (Exception error)
            {
                if (this)
                    Notice(error.Message);
            }
            finally
            {
                mutating = false;
                if (this)
                    Render();
            }
        }
        /// <summary>Show the my position.</summary>
        public void ShowMyPosition()
        {
            Search.SetTextWithoutNotify("");
            searchAt = -1;
            _ = FetchAsync(Math.Max(0, (page.myPosition - 1) / 50 * 50), true);
        }
        /// <summary>Scroll to the player's own row.</summary>
        void FocusSelf()
        {
            if (!selfRow)
                return;
            Canvas.ForceUpdateCanvases();
            var row = (RectTransform)selfRow.transform;
            float room = Scroll.viewport.rect.height, overflow = Mathf.Max(0, Scroll.content.rect.height - room);
            float top = -row.anchoredPosition.y - row.rect.height * .5f;
            Scroll.verticalNormalizedPosition = overflow <= 0 ? 1 : 1 - Mathf.Clamp01((top - (room - row.rect.height) * .5f) / overflow);
        }
    }
}
