// Mục đích tệp: thành phần xã hội sảnh menu Direct.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#if !UNITY_SERVER
using System;
using System.Linq;
using System.Threading.Tasks;
using PickleVerse.Services.Api;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.FrontEnd
{
    internal sealed partial class SocialLobbyMenu
    {
        int messagesVersion;
        bool pendingDirectRefresh;
        TMP_InputField chat;
        void BindDirect()
        {
            chat = panel.Get<TMP_InputField>("Chat Text");
            chat.onSubmit.AddListener(text =>
            {
                _ = SendDirect();
                chat.ActivateInputField();
            });
            panel.Click("Send", () => _ = SendDirect());
            panel.Click("Back To Inbox", () => { if (whispers) OpenWhispers(); else OpenInbox(); });
            panel.Click("Inbox Friends", OpenInbox);
            panel.Click("Inbox Whispers", OpenWhispers);
        }
        void ShowInboxTab(bool friendsTab)
        {
            ScreenUiTheme.Selection(panel.Press("Inbox Friends"), friendsTab);
            ScreenUiTheme.Selection(panel.Press("Inbox Whispers"), !friendsTab);
            conversations.Clear();
        }
        /// <summary>Open the inbox.</summary>
        public void OpenInbox()
        {
            if (!Open(ScreenView.Inbox, "Hộp thư", "Tin nhắn với bạn bè")) return;
            ShowInboxTab(true);
            Tail("Đang tải hộp thư…");
            _ = LoadInbox(true);
        }
        /// <summary>Load the inbox.</summary>
        Task LoadInbox(bool reset) => Run(async token =>
        {
            int requestedOffset = reset ? 0 : offset;
            var items = await Get<InboxItem[]>("conversations?offset=" + requestedOffset, token);
            token.ThrowIfCancellationRequested();
            if (reset) conversations.Clear();
            foreach (var item in items.Take(20))
                AddConversation(item.playerName, item.lastMessage, item.unread, () => OpenDirect(item.playerId, item.playerName, item.canSend, item.conversationId));
            offset = requestedOffset + 20;
            int unread = items.Sum(item => item.unread);
            if (reset && unread > 0) panel.Text("Subtitle", $"{unread} tin chưa đọc");
            Tail(conversations.Count == 0 ? "Chưa có tin nhắn bạn bè." : null, items.Length > 20 ? () => _ = LoadInbox(false) : null);
            if (reset) List("Inbox List").verticalNormalizedPosition = 1;
        });
        void AddConversation(string name, string preview, int unread, UnityEngine.Events.UnityAction open)
        {
            var row = conversations.Add();
            row.Text("Name", name);
            row.Text("Preview", (preview ?? "").Replace('\n', ' '), unread > 0 ? ScreenUiTheme.Text : ScreenUiTheme.Muted);
            ScreenUiTheme.Avatar(row.Find("Avatar"), name);
            row.Show("Unread", unread > 0);
            row.Text("Unread Count", unread > 99 ? "99+" : unread.ToString());
            row.GetComponent<Image>().color = unread > 0 ? ScreenUiTheme.CarbonLight : ScreenUiTheme.Carbon;
            var press = row.GetComponent<Button>();
            press.onClick.RemoveAllListeners();
            press.onClick.AddListener(open);
        }
        /// <summary>Open the whispers.</summary>
        void OpenWhispers()
        {
            if (!Open(ScreenView.Whispers, "Hộp thư", "Chỉ giữ trong phiên này, chỉ gửi được khi người nhận ở sảnh")) return;
            ShowInboxTab(false);
            foreach (var latest in whispersReceived.Where(message => message.senderId != Self).Reverse()
                .GroupBy(message => message.senderId).Select(group => group.First()))
                AddConversation(latest.sender, latest.body, 0, () => OpenDirect(latest.senderId, latest.sender, false));
            Tail(conversations.Count == 0 ? "Chưa có thì thầm trong phiên sảnh này." : null);
        }

        /// <summary>Open the direct.</summary>
        public void OpenDirect(Guid player, string name, bool friend, Guid existing = default)
        {
            if (!Open(ScreenView.Direct, name)) return;
            recipient = player;
            recipientName = name;
            conversation = existing;
            canSend = friend;
            whispers = !friend && existing == Guid.Empty;
            messages.Clear();
            messageId = Guid.Empty;
            messageBody = null;
            mine.Clear();
            theirs.Clear();
            bool open = canSend || whispers;
            panel.Text("Chat Name", name);
            panel.Text("Chat Info", whispers ? "Thì thầm, chỉ hai người thấy" : friend ? "Bạn bè" : "Không còn là bạn bè");
            ScreenUiTheme.Avatar(panel.Find("Chat Avatar"), name);
            panel.Show("Chat Text", open);
            panel.Show("Send", open);
            panel.Show("Chat Closed", !open);
            chat.text = "";
            ((TMP_Text)chat.placeholder).text = whispers ? "Thì thầm trong sảnh…" : $"Nhắn cho {name}…";
            if (whispers) RenderWhispers();
            else
            {
                Tail("Đang tải tin nhắn…");
                _ = LoadMessages(true);
            }
        }
        /// <summary>Load the messages.</summary>
        async Task LoadMessages(bool reset)
        {
            if (!Opened) return;
            if (renderingMessages)
            {
                pendingDirectRefresh |= reset;
                return;
            }
            renderingMessages = true;
            var token = request.Token;
            int version = ++messagesVersion;
            try
            {
                if (conversation == Guid.Empty)
                {
                    var lookup = await Get<ConversationLookup>("conversation?player=" + recipient.ToString("D"), token);
                    token.ThrowIfCancellationRequested();
                    conversation = lookup.conversationId ?? Guid.Empty;
                }
                if (conversation != Guid.Empty)
                {
                    var page = await Get<Page<Message>>($"conversations/{conversation:D}/messages" + Cursor(reset ? null : next), token);
                    token.ThrowIfCancellationRequested();
                    if (reset) messages.Clear();
                    foreach (var message in page.items)
                        if (!messages.Any(previous => previous.messageId == message.messageId)) messages.Add(message);
                    next = page.nextBefore;
                    if (messages.Count > 0)
                        await Send<ApiMessage>("PUT", $"conversations/{conversation:D}/read", new { Through = messages.Max(message => message.messageId) }, token);
                }
                if (token.IsCancellationRequested) return;
                mine.Clear();
                theirs.Clear();
                Tail(messages.Count == 0 ? "Bắt đầu cuộc trò chuyện." : null, next.HasValue ? () => _ = LoadMessages(false) : null);
                foreach (var message in messages.OrderBy(message => message.messageId))
                    AddMessage(message.senderId == Self, message.body);
                ShowMessages(reset);
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { if (!token.IsCancellationRequested && this) friends.Notice(error.Message); }
            finally
            {
                if (!token.IsCancellationRequested && version == messagesVersion)
                {
                    renderingMessages = false;
                    if (pendingDirectRefresh)
                    {
                        pendingDirectRefresh = false;
                        _ = LoadMessages(true);
                    }
                }
            }
        }
        /// <summary>Send the direct.</summary>
        Task SendDirect() => Run(async token =>
        {
            var text = chat.text.Trim();
            if (text.Length == 0) return;
            if (whispers)
            {
                if (live == null) throw new InvalidOperationException("Đang kết nối dịch vụ thì thầm.");
                await live.Invoke("Whisper", recipient, text);
                if (token.IsCancellationRequested) return;
                AddWhisper(new Whisper { senderId = Self, sender = "Bạn", body = text, recipientId = recipient });
                RenderWhispers();
            }
            else
            {
                if (messageId == Guid.Empty || text != messageBody)
                {
                    messageId = Guid.NewGuid();
                    messageBody = text;
                }
                var receipt = await Send<Message>("POST", "messages", new { PlayerId = recipient, ClientMessageId = messageId, Body = text }, token);
                conversation = receipt.conversationId;
                messageId = Guid.Empty;
                messageBody = null;
                await LoadMessages(true);
            }
            if (!token.IsCancellationRequested) chat.text = "";
        });
        /// <summary>Render the whispers.</summary>
        void RenderWhispers()
        {
            mine.Clear();
            theirs.Clear();
            var thread = whispersReceived.Where(message => message.senderId == recipient || message.recipientId == recipient).ToArray();
            Tail(thread.Length == 0 ? "Thì thầm chỉ gửi khi người nhận đang ở sảnh." : null);
            foreach (var message in thread) AddMessage(message.senderId == Self, message.body);
            ShowMessages(true);
        }
        const float BubbleWidth = 330, BubblePadding = 32;
        /// <summary>Add one bubble: yellow on the right for the player, chalk on the left for the other side.</summary>
        void AddMessage(bool own, string body)
        {
            var row = (own ? mine : theirs).Add();
            var label = row.Label("Message");
            label.text = body;
            row.Get<LayoutElement>("Bubble").preferredWidth = Mathf.Ceil(Mathf.Min(BubbleWidth, label.GetPreferredValues(body, BubbleWidth - BubblePadding, 0).x + BubblePadding + 1));
        }
        /// <summary>Scroll to the newest message, or stay at the older ones that were just loaded.</summary>
        void ShowMessages(bool newest)
        {
            var list = List("Message List");
            LayoutRebuilder.ForceRebuildLayoutImmediate(list.content);
            list.verticalNormalizedPosition = newest ? 0 : 1;
        }
    }
}
#endif
