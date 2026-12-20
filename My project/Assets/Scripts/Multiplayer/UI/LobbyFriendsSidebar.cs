// Mục đích tệp: cột bạn bè bên phải màn phòng chờ: tìm bạn, xem trạng thái và gửi lời mời.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Giao diện dựng sẵn trong Prefabs/UI/Room Panel.prefab (mảnh "Friends").
using System;
using System.Linq;
using System.Threading.Tasks;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Multiplayer.UI
{
    /// <summary>Lists the player's real friends beside the room and sends room invitations.</summary>
    [RequireComponent(typeof(UiParts))]
    public sealed class LobbyFriendsSidebar : MonoBehaviour
    {
        static readonly Color InRoom = new Color32(236, 164, 98, 255), Busy = new Color32(232, 73, 47, 255), Offline = new Color32(96, 110, 112, 255);
        PlayMultiplayerPresenter presenter;
        UiParts panel;
        UiRows sections, friends, more;
        TMP_InputField search;
        int generation;
        bool loading, sending, inviteReady, solo;
        float searchAt = -1, nextRefresh;
        public InvitableFriendsPage Page { get; private set; } = new InvitableFriendsPage();

        void Awake()
        {
            presenter = GetComponentInParent<PlayMultiplayerPresenter>(true);
            panel = GetComponent<UiParts>();
            sections = new UiRows(panel.Part("Section Row"));
            friends = new UiRows(panel.Part("Friend Row"));
            more = new UiRows(panel.Part("More Row"));
            search = panel.Get<TMP_InputField>("Friend Search");
            search.onValueChanged.AddListener(_ => searchAt = Time.unscaledTime + .3f);
            Render();
        }
        void Start() => _ = Fetch(false);

        /// <summary>Put the cursor in the search box; an empty seat leads here.</summary>
        public void FocusSearch()
        {
            search.Select();
            search.ActivateInputField();
            if (Page.Players.Length > 0)
                panel.Text("Friends Status", "Bấm Mời ở tên người bạn muốn thêm vào phòng.");
        }

        void Update()
        {
            bool ready = presenter && presenter.CanInviteFriends, alone = presenter && presenter.IsSolo;
            if (ready != inviteReady || alone != solo)
            {
                inviteReady = ready;
                solo = alone;
                Render();
                if (Page.Players.Length > 0)
                    ShowHint();
            }
            if (searchAt >= 0 && Time.unscaledTime >= searchAt)
            {
                searchAt = -1;
                _ = Fetch(false);
            }
            else if (!loading && !sending && Page.Offset == 0 && Time.unscaledTime >= nextRefresh)
                _ = Fetch(false);
        }

        /// <summary>Load the first page again, or add the next one to it.</summary>
        public async Task Fetch(bool append)
        {
            var runtime = RoomInvitationsRuntime.Instance;
            nextRefresh = Time.unscaledTime + 5;
            if (runtime == null || runtime.Client == null)
            {
                Page = new InvitableFriendsPage();
                Render();
                panel.Text("Friends Status", "Đăng nhập để xem bạn bè và gửi lời mời.");
                return;
            }
            int run = ++generation;
            loading = true;
            if (Page.Players.Length == 0)
                panel.Text("Friends Status", "Đang tải danh sách bạn bè…");
            try
            {
                await runtime.PublishNowAsync();
                var page = await runtime.Client.FriendsAsync(search.text, append ? Page.Offset + 50 : 0);
                if (!this || run != generation)
                    return;
                if (append)
                    page.Players = Page.Players.Concat(page.Players).GroupBy(p => p.Id).Select(g => g.Last()).ToArray();
                Page = page;
                Render();
                ShowHint();
            }
            catch (Exception error)
            {
                if (this && run == generation)
                    panel.Text("Friends Status", error.Message);
            }
            finally
            {
                if (run == generation)
                    loading = false;
            }
        }
        void ShowHint() => panel.Text("Friends Status", Page.Players.Length == 0
            ? string.IsNullOrWhiteSpace(search.text) ? "Chưa có bạn bè. Kết bạn từ mục Bạn bè ở sảnh chính." : "Không tìm thấy bạn phù hợp."
            : inviteReady ? "Chỉ bạn đang ở sảnh mới nhận được lời mời."
            : presenter && presenter.IsSolo ? "Chọn Đấu đôi để mời bạn vào phòng." : "Phòng chưa sẵn sàng để mời bạn.");

        void Render()
        {
            var scroll = panel.Get<ScrollRect>("Friend List");
            // A fresh list starts at the top; later refreshes keep the reader's scroll position.
            float position = friends.Count == 0 ? 1 : scroll.verticalNormalizedPosition;
            sections.Clear();
            friends.Clear();
            more.Clear();
            var ordered = Page.Players.OrderBy(p => Rank(p.Status)).ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
            int online = ordered.Count(p => p.Status != "offline");
            if (online > 0)
                sections.Add().Text("Section", "TRỰC TUYẾN");
            for (int i = 0; i < ordered.Length; i++)
            {
                if (i == online)
                    sections.Add().Text("Section", "NGOẠI TUYẾN");
                Show(friends.Add("Friend " + (i + 1)), ordered[i]);
            }
            if (Page.HasMore)
                more.Add().Click("More", () => _ = Fetch(true));
            panel.Text("Online Count", Page.Players.Length == 0 ? "" : online + " trực tuyến");
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = position;
        }
        void Show(UiParts row, InvitableFriend friend)
        {
            bool online = friend.Status != "offline";
            ScreenUiTheme.Avatar(row.Find("Avatar"), friend.Name);
            row.Picture("Presence").color = PresenceColor(friend.Status);
            row.Text("Friend Name", friend.Name, online ? ScreenUiTheme.Text : ScreenUiTheme.Muted);
            row.Text("Friend State", $"{PresenceText(friend.Status)}, {friend.Elo:N0} Elo");
            row.Show("Invited", friend.Pending);
            row.Show("Invite", friend.CanInvite && !friend.Pending && inviteReady);
            row.Click("Invite", () => _ = SendAsync(friend)).interactable = !sending;
        }

        /// <summary>Invite a friend to this room.</summary>
        public async Task SendAsync(InvitableFriend friend)
        {
            if (sending || !friend.CanInvite || !inviteReady)
                return;
            sending = true;
            Render();
            try
            {
                await RoomInvitationsRuntime.Instance.PublishNowAsync();
                await RoomInvitationsRuntime.Instance.Client.SendAsync(friend.Id);
                if (!this)
                    return;
                friend.Pending = true;
                friend.CanInvite = false;
                panel.Text("Friends Status", "Đã gửi lời mời cho " + friend.Name + ".");
            }
            catch (Exception error)
            {
                if (this)
                    panel.Text("Friends Status", error.Message);
            }
            finally
            {
                sending = false;
                if (this)
                    Render();
            }
        }

        static int Rank(string status) => status == "lobby" ? 0 : status == "in_room" ? 1 : status == "busy" ? 2 : 3;
        static string PresenceText(string status) => status == "lobby" ? "Ở sảnh" : status == "in_room" ? "Trong phòng" : status == "busy" ? "Đang bận" : "Ngoại tuyến";
        static Color PresenceColor(string status) => status == "lobby" ? ScreenUiTheme.Gold : status == "in_room" ? InRoom : status == "busy" ? Busy : Offline;
    }
}
