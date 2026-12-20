// Mục đích tệp: thành phần xã hội sảnh menu.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PickleVerse.Replays;
using PickleVerse.Services;
using PickleVerse.Services.Api;
using PickleVerse.Settings;
using PickleVerse.Shop;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PickleVerse.FrontEnd
{
    internal sealed partial class SocialLobbyMenu : MonoBehaviour
    {
        const string Base = "api/Game/social/";
        OfflineSocialMenu friends;
        UiParts panel, picker, confirm, screen;
        UiRows posts, comments, conversations, mine, theirs, choices;
        AccountService Account => AccountRuntime.Ensure().Account;
        Guid Self => Account.Profile?.UserId ?? Guid.Empty;
        VideoPlayer player;
        RenderTexture videoSurface;
        SocialLobbyConnection live;
        int liveSession = -1;
        CancellationTokenSource request = new CancellationTokenSource();
        bool submitting, renderingMessages;
        long? next;
        int offset;
        enum ScreenView { Feed, Compose, Comments, Inbox, Whispers, Direct }
        static string PageOf(ScreenView view) => view == ScreenView.Whispers ? "Inbox" : view.ToString();
        ScreenView view;
        /// <summary>True while the drawer shows a page of this component.</summary>
        bool Opened => friends && friends.IsOpen && friends.Page == PageOf(view);
        Post selected;
        Guid recipient, conversation, messageId;
        string recipientName, messageBody;
        bool canSend, whispers;
        readonly List<Whisper> whispersReceived = new List<Whisper>();
        readonly List<Message> messages = new List<Message>();

        [Serializable] sealed class Page<T> { public T[] items; public long? nextBefore; }
        [Serializable] sealed class Post
        {
            public long postId;
            public Guid authorId;
            public Guid? mediaId, replayMatchId;
            public Guid[] exclude;
            public string author, body, audience;
            public DateTime createdAt;
            public bool hasVideo, liked;
            public int likes, comments;
        }
        [Serializable] sealed class Comment { public long commentId; public Guid authorId; public string author, body; }
        [Serializable] sealed class InboxItem
        {
            public Guid conversationId, playerId;
            public string playerName, lastMessage;
            public int unread;
            public bool canSend;
        }
        [Serializable] sealed class Message { public long messageId; public Guid conversationId, senderId; public string body; }
        [Serializable] sealed class Whisper { public Guid senderId, recipientId; public string sender, body; }
        [Serializable] sealed class ConversationLookup { public Guid? conversationId; }
        [Serializable] sealed class FriendPage { public Friend[] players; public bool hasMore; public int offset; }
        [Serializable] sealed class Friend { public Guid id; public string name, relationship; }
        [Serializable] sealed class Playback { public string path; }

        /// <summary>Connect the pages of the drawer.</summary>
        public void Bind(OfflineSocialMenu source)
        {
            friends = source;
            panel = source.Panel;
            picker = panel.Part("Picker");
            confirm = panel.Part("Delete Post");
            screen = panel.Part("Video Player");
            posts = new UiRows(panel.Part("Post"));
            comments = new UiRows(panel.Part("Comment Row"));
            conversations = new UiRows(panel.Part("Conversation"));
            mine = new UiRows(panel.Part("Message Mine"));
            theirs = new UiRows(panel.Part("Message Theirs"));
            choices = new UiRows(picker.Part("Choice Row"));
            BindFeed();
            BindDirect();
            friends.Leaving += Leave;
            Account.Changed += AccountChanged;
        }
        /// <summary>Stop the work of the page that is being left.</summary>
        void Leave()
        {
            request.Cancel();
            StopVideo();
            picker.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
        }

        /// <summary>Keep the lobby connection alive while a signed-in player is in the lobby.</summary>
        void Update()
        {
            if (!friends) return;
            bool lobby = SceneManager.GetActiveScene().name == "Menu" && Account.IsSignedIn && !Account.IsRestricted;
            if (lobby && live == null)
            {
                liveSession = Account.SessionVersion;
                live = new SocialLobbyConnection();
                live.Received += OnLiveMessage;
                live.Connected += RefreshDirect;
                _ = live.Run();
            }
            else if (!lobby && live != null) StopLive();
            if (!lobby && friends.IsOpen) friends.Close();
        }

        /// <summary>Stop the live.</summary>
        void StopLive()
        {
            if (live == null) return;
            live.Received -= OnLiveMessage;
            live.Connected -= RefreshDirect;
            live.Dispose();
            live = null;
            whispersReceived.Clear();
        }
        /// <summary>Handle the account changed event and stop the live.</summary>
        void AccountChanged()
        {
            if (liveSession != Account.SessionVersion || !Account.IsSignedIn || Account.IsRestricted)
            {
                StopLive();
                friends.Close();
            }
        }
        /// <summary>Clean up the social lobby menu when Unity destroys the component and cancel its pending work.</summary>
        void OnDestroy()
        {
            if (AccountRuntime.Instance) Account.Changed -= AccountChanged;
            StopLive();
            StopVideo();
            request.Cancel();
            request.Dispose();
        }
        /// <summary>Deactivate the social lobby menu when Unity disables the component and stop the live.</summary>
        void OnDisable()
        {
            StopLive();
            if (friends) friends.Close();
        }

        /// <summary>Handle the live message callback and refresh the direct.</summary>
        void OnLiveMessage(string method, JArray args)
        {
            if (args == null || args.Count != 1) return;
            if (method == "MessageChanged")
            {
                if (Opened && (view == ScreenView.Inbox || view == ScreenView.Direct && !whispers))
                    RefreshDirect();
                return;
            }
            if (method != "WhisperReceived") return;
            var message = args[0].ToObject<Whisper>();
            if (message == null) return;
            AddWhisper(message);
            if (!friends.IsOpen)
            {
                if (FrontEndModalInput.IsOpen) return;
                OpenDirect(message.senderId, message.sender, false);
                return;
            }
            if (Opened && view == ScreenView.Direct && whispers && recipient == message.senderId) RenderWhispers();
            else if (Opened && view == ScreenView.Whispers) OpenWhispers();
            else friends.Notice("Thì thầm mới từ " + message.sender);
        }
        /// <summary>Add the whisper.</summary>
        void AddWhisper(Whisper message)
        {
            if (whispersReceived.Count == 50) whispersReceived.RemoveAt(0);
            whispersReceived.Add(message);
        }
        /// <summary>Refresh the direct.</summary>
        void RefreshDirect()
        {
            if (!Opened) return;
            if (view == ScreenView.Inbox) _ = LoadInbox(reset: true);
            else if (view == ScreenView.Direct && !whispers) _ = LoadMessages(reset: true);
        }

        /// <summary>Show one page of the drawer and drop the work of the page before it.</summary>
        bool Open(ScreenView next, string title, string subtitle = "")
        {
            if (!Account.IsSignedIn || !friends.OpenPage(PageOf(next), title, subtitle)) return false;
            request.Cancel();
            request.Dispose();
            request = new CancellationTokenSource();
            submitting = renderingMessages = pendingDirectRefresh = false;
            view = next;
            this.next = null;
            offset = 0;
            return true;
        }
        Transform PageRoot => panel.Find(PageOf(view) + " Page");
        void Tail(string message, UnityEngine.Events.UnityAction more = null) => OfflineSocialMenu.Tail(PageRoot, message, more);
        ScrollRect List(string name) => panel.Get<ScrollRect>(name);
        /// <summary>Calculate the cursor from the supplied state.</summary>
        static string Cursor(long? before) => before.HasValue ? "?before=" + before.Value.ToString(CultureInfo.InvariantCulture) : "";
        /// <summary>Read the path.</summary>
        Task<T> Get<T>(string path, CancellationToken token) => Account.SendAuthorizedAsync<T>("GET", Base + path, cancellation: token);
        /// <summary>Send the method.</summary>
        Task<T> Send<T>(string method, string path, object body, CancellationToken token)
            => Account.SendAuthorizedAsync<T>(method, Base + path, body, token);
        /// <summary>Run the action.</summary>
        async Task Run(Func<CancellationToken, Task> action)
        {
            if (submitting) return;
            submitting = true;
            var token = request.Token;
            try { await action(token); }
            catch (OperationCanceledException) { }
            catch (Exception error) { if (this && !token.IsCancellationRequested) friends.Notice(error.Message); }
            finally { if (this && !token.IsCancellationRequested) submitting = false; }
        }
    }
}
#endif
