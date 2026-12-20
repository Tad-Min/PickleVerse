// Mục đích tệp: thành phần xã hội sảnh menu Feed.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#if !UNITY_SERVER
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PickleVerse.Replays;
using PickleVerse.Services;
using PickleVerse.Services.Api;
using PickleVerse.Settings;
using PickleVerse.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PickleVerse.FrontEnd
{
    internal sealed partial class SocialLobbyMenu
    {
        const int MaxVideoBytes = 250_000_000;
        static readonly string[] Audiences = { "community", "private", "friends", "friends_except" };
        static readonly string[] AudienceNames = { "Cộng đồng", "Chỉ mình tôi", "Bạn bè", "Bạn bè ngoại trừ" };
        readonly HashSet<Guid> exclusions = new HashSet<Guid>();
        TMP_InputField caption, commentText;
        Guid? mediaId, replayId;
        int audience;

        void BindFeed()
        {
            caption = panel.Get<TMP_InputField>("Post Text");
            caption.onValueChanged.AddListener(text => panel.Text("Post Length", $"{text.Length} / 2000"));
            commentText = panel.Get<TMP_InputField>("Comment Text");
            commentText.onSubmit.AddListener(_ => SendComment());
            panel.Click("Write", () => Compose(null));
            panel.Click("Refresh Feed", OpenFeed);
            panel.Click("Back To Feed", OpenFeed);
            panel.Click("Send Comment", SendComment);
            for (int i = 0; i < Audiences.Length; i++)
            {
                int choice = i;
                panel.Click("Audience " + (i + 1), () => SetAudience(choice));
            }
            panel.Click("Exclude", () => _ = Run(ChooseExclusions));
            panel.Click("Pick Video", PickVideo);
            panel.Click("Remove Video", () =>
            {
                if (submitting) return;
                SetVideo(null);
            });
            panel.Click("Pick Replay", () => _ = Run(ChooseReplay));
            panel.Click("Remove Replay", () => SetReplay(null));
            panel.Click("Publish", () => _ = Run(SavePost));
            panel.Click("Cancel Post", OpenFeed);
            picker.Click("Picker Done", () => picker.gameObject.SetActive(false));
            confirm.Click("Delete No", () => confirm.gameObject.SetActive(false));
            screen.Click("Play Pause", () =>
            {
                if (!player) return;
                if (player.isPlaying) player.Pause(); else player.Play();
            });
            screen.Click("Close Video", StopVideo);
        }

        /// <summary>Open the feed.</summary>
        public void OpenFeed()
        {
            if (!Open(ScreenView.Feed, "Bảng tin", "Cộng đồng PickleVerse")) return;
            posts.Clear();
            Tail("Đang tải bảng tin…");
            _ = LoadFeed(true);
        }
        /// <summary>Load the feed.</summary>
        Task LoadFeed(bool reset) => Run(async token =>
        {
            if (reset) next = null;
            var page = await Get<Page<Post>>("posts" + Cursor(next), token);
            token.ThrowIfCancellationRequested();
            if (reset) posts.Clear();
            foreach (var post in page.items) AddPost(post);
            next = page.nextBefore;
            Tail(posts.Count == 0 ? "Bảng tin chưa có bài đăng." : null, next.HasValue ? () => _ = LoadFeed(false) : null);
            if (reset) List("Feed List").verticalNormalizedPosition = 1;
        });
        /// <summary>Add the post.</summary>
        void AddPost(Post post)
        {
            var row = posts.Add("Post" + post.postId);
            row.Text("Author", post.author);
            ScreenUiTheme.Avatar(row.Find("Avatar"), post.author, post.authorId == Self);
            row.Text("Info", post.createdAt.ToUniversalTime().AddHours(7).ToString("dd/MM HH:mm") + ", " + AudienceNames[Math.Max(0, Array.IndexOf(Audiences, post.audience))]);
            row.Text("Post Body", post.body);
            row.Show("Post Body", !string.IsNullOrEmpty(post.body));
            row.Show("Replay", post.replayMatchId.HasValue);
            row.Click("Watch Replay", () => PlayReplay(post));
            row.Show("Video", post.hasVideo);
            row.Click("Watch Video", () => _ = Run(token => PlayVideo(post, token)));
            ShowLike(row, post);
            row.Click("Like", () => _ = Run(async token =>
            {
                var updated = await Send<Post>("PUT", $"posts/{post.postId}/like", new { Liked = !post.liked }, token);
                post.liked = updated.liked;
                post.likes = updated.likes;
                ShowLike(row, post);
            }));
            row.Click("Comments", () => OpenComments(post)).GetComponentInChildren<TMP_Text>().text = $"Bình luận {post.comments}";
            bool own = post.authorId == Self;
            row.Show("Edit", own);
            row.Show("Delete", own);
            row.Click("Edit", () => Compose(post));
            row.Click("Delete", () => ConfirmDelete(post));
        }
        static void ShowLike(UiParts row, Post post)
        {
            var like = row.Press("Like").transform;
            like.Find("Label").GetComponent<TMP_Text>().text = $"Thích {post.likes}";
            like.Find("Label").GetComponent<TMP_Text>().color = post.liked ? ScreenUiTheme.Coral : ScreenUiTheme.Faded;
            like.Find("Icon").GetComponent<Image>().color = post.liked ? ScreenUiTheme.Coral : ScreenUiTheme.Faded;
        }
        /// <summary>Confirm the delete.</summary>
        void ConfirmDelete(Post post)
        {
            confirm.gameObject.SetActive(true);
            confirm.Click("Delete Yes", () => _ = Run(async token =>
            {
                await Send<ApiMessage>("DELETE", $"posts/{post.postId}", null, token);
                OpenFeed();
            }));
        }

        /// <summary>Open the writing page, empty or with an existing post.</summary>
        void Compose(Post post)
        {
            if (!Open(ScreenView.Compose, post == null ? "Viết bài" : "Sửa bài", "Nội dung, người xem và tệp đính kèm")) return;
            selected = post;
            exclusions.Clear();
            exclusions.UnionWith(post?.exclude ?? Array.Empty<Guid>());
            caption.text = post?.body ?? "";
            SetAudience(post == null ? 0 : Math.Max(0, Array.IndexOf(Audiences, post.audience)));
            SetVideo(post?.mediaId);
            SetReplay(post?.replayMatchId);
            panel.Press("Publish").GetComponentInChildren<TMP_Text>().text = post == null ? "ĐĂNG BÀI" : "LƯU BÀI";
        }
        void SetAudience(int choice)
        {
            audience = choice;
            for (int i = 0; i < Audiences.Length; i++)
                ScreenUiTheme.Selection(panel.Press("Audience " + (i + 1)), i == choice);
            panel.Show("Exclude", choice == 3);
            ShowExclusions();
        }
        void ShowExclusions() =>
            panel.Press("Exclude").GetComponentInChildren<TMP_Text>().text = exclusions.Count == 0 ? "CHỌN NGƯỜI KHÔNG ĐƯỢC XEM" : $"KHÔNG CHO {exclusions.Count} NGƯỜI XEM";
        void SetVideo(Guid? media, string name = null)
        {
            mediaId = media;
            panel.Text("Video Status", !media.HasValue ? "Tối đa 250 MB, 15 phút" : name ?? "Đã đính kèm video");
            panel.Show("Pick Video", !media.HasValue);
            panel.Show("Remove Video", media.HasValue);
        }
        void SetReplay(Guid? match, string name = null)
        {
            replayId = match;
            panel.Text("Replay Status", !match.HasValue ? "Trận đã hoàn tất của bạn" : name ?? "Đã đính kèm bản ghi");
            panel.Show("Pick Replay", !match.HasValue);
            panel.Show("Remove Replay", match.HasValue);
        }

        /// <summary>Choose the replay.</summary>
        async Task ChooseReplay(CancellationToken token)
        {
            OpenPicker("Chọn trận đấu");
            var replays = await Account.SendAuthorizedAsync<ReplayMetadata[]>("GET", "api/Game/replays", cancellation: token);
            token.ThrowIfCancellationRequested();
            choices.Clear();
            foreach (var replay in replays.Where(replay => replay.complete).OrderByDescending(replay => replay.startedUtcTicks).Take(50))
            {
                string date = new DateTime(replay.startedUtcTicks, DateTimeKind.Utc).AddHours(7).ToString("dd/MM/yyyy HH:mm");
                AddChoice(date + ", " + string.Join(", ", replay.actors.Select(actor => actor.name)), false, _ =>
                {
                    SetReplay(Guid.Parse(replay.matchId), date);
                    picker.gameObject.SetActive(false);
                });
            }
            if (choices.Count == 0) AddChoice("Chưa có trận nào có bản ghi.", false, null);
        }

        /// <summary>Choose the exclusions.</summary>
        async Task ChooseExclusions(CancellationToken token)
        {
            OpenPicker("Ẩn bài với ai?");
            choices.Clear();
            int skip = 0;
            bool more;
            do
            {
                var page = await Account.SendAuthorizedAsync<FriendPage>("GET", $"api/Game/social?view=friends&offset={skip}", cancellation: token);
                token.ThrowIfCancellationRequested();
                foreach (var friend in page.players.Where(friend => friend.relationship == "friend"))
                    AddChoice(friend.name, exclusions.Contains(friend.id), row =>
                    {
                        if (!exclusions.Remove(friend.id))
                        {
                            if (exclusions.Count >= 200) return;
                            exclusions.Add(friend.id);
                        }
                        row.Show("Picked", exclusions.Contains(friend.id));
                        ShowExclusions();
                    });
                skip += page.players.Length;
                more = page.hasMore;
            } while (more && skip > 0);
            if (choices.Count == 0) AddChoice("Danh sách bạn bè trống.", false, null);
        }
        void OpenPicker(string title)
        {
            choices.Clear();
            picker.Text("Picker Title", title);
            picker.gameObject.SetActive(true);
        }
        void AddChoice(string name, bool picked, Action<UiParts> choose)
        {
            var row = choices.Add();
            row.Text("Choice", name);
            row.Show("Picked", picked);
            row.Show("Box", choose != null);
            var press = row.GetComponent<Button>();
            press.onClick.RemoveAllListeners();
            press.interactable = choose != null;
            if (choose != null) press.onClick.AddListener(() => choose(row));
        }

        /// <summary>Open the platform's video picker if the social post editor can accept an upload.</summary>
        void PickVideo()
        {
#if UNITY_EDITOR
            _ = Run(token =>
            {
                string path = UnityEditor.EditorUtility.OpenFilePanel("Chọn video MP4", "", "mp4");
                return UploadPickedVideo(path, Path.GetFileName(path), token);
            });
#elif UNITY_STANDALONE_WIN
            _ = Run(PickWindowsVideo);
#elif UNITY_ANDROID
            _ = Run(PickAndroidVideo);
#else
            friends.Notice("Tải video hiện có trên bản Windows và Android.");
#endif
        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        async Task PickWindowsVideo(CancellationToken token)
        {
            string path;
            try
            {
                path = await WindowsFilePicker.PickAsync("Chọn video MP4", "Video MP4", "mp4");
            }
            catch (Exception error)
            {
                throw new InvalidOperationException("Không mở được hộp chọn tệp video.", error);
            }
            await UploadPickedVideo(path, Path.GetFileName(path), token);
        }
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        async Task PickAndroidVideo(CancellationToken token)
        {
            string path = Path.Combine(Application.temporaryCachePath, $"social-video-{Guid.NewGuid():N}.mp4");
            using var picker = new AndroidJavaClass("com.pickleverse.social.VideoPicker");
            using var selection = picker.CallStatic<AndroidJavaObject>("pick",
                UnityEngine.Android.AndroidApplication.currentActivity, path, MaxVideoBytes);
            try
            {
                while (!selection.Call<bool>("isDone"))
                    await Task.Delay(100, token);
                token.ThrowIfCancellationRequested();

                string error = selection.Call<string>("getError");
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                string name = selection.Call<string>("getDisplayName");
                if (!string.IsNullOrEmpty(name)) await UploadPickedVideo(path, name, token);
            }
            finally
            {
                selection.Call("release");
            }
        }
#endif
        /// <summary>Upload the picked video.</summary>
        async Task UploadPickedVideo(string path, string name, CancellationToken token)
        {
            if (string.IsNullOrEmpty(path)) return;
            token.ThrowIfCancellationRequested();
            if (new FileInfo(path).Length > MaxVideoBytes)
                throw new InvalidOperationException("Video vượt quá 250 MB.");

            var label = panel.Label("Video Status");
            string previousText = label.text;
            bool uploading = true;
            var progress = new Progress<float>(value =>
            {
                if (uploading && !token.IsCancellationRequested && label)
                    label.text = value >= .999f ? "Đang kiểm tra video…" : $"Đang tải {value:P0}";
            });
            label.text = "Đang tải 0%";
            try
            {
                Guid uploaded = await SocialTransport.UploadVideo(path, progress, token);
                token.ThrowIfCancellationRequested();
                SetVideo(uploaded, name);
            }
            catch
            {
                if (!token.IsCancellationRequested && label) label.text = previousText;
                throw;
            }
            finally
            {
                uploading = false;
            }
        }
        /// <summary>Save the post.</summary>
        async Task SavePost(CancellationToken token)
        {
            var body = new { Body = caption.text, Audience = Audiences[audience], MediaId = mediaId, ReplayMatchId = replayId,
                Exclude = audience == 3 ? exclusions.ToArray() : Array.Empty<Guid>() };
            await Send<Post>(selected == null ? "POST" : "PUT", selected == null ? "posts" : "posts/" + selected.postId, body, token);
            OpenFeed();
        }
        /// <summary>Open the comments.</summary>
        void OpenComments(Post post)
        {
            if (!Open(ScreenView.Comments, "Bình luận", "Bài đăng của " + post.author)) return;
            selected = post;
            commentText.text = "";
            comments.Clear();
            Tail("Đang tải bình luận…");
            _ = LoadComments(true);
        }
        void SendComment()
        {
            var post = selected;
            string text = commentText.text.Trim();
            if (text.Length == 0) return;
            _ = Run(async token =>
            {
                await Send<Comment>("POST", $"posts/{post.postId}/comments", new { Body = text }, token);
                OpenComments(post);
            });
        }
        /// <summary>Load the comments.</summary>
        Task LoadComments(bool reset) => Run(async token =>
        {
            var post = selected;
            var page = await Get<Page<Comment>>($"posts/{post.postId}/comments" + Cursor(next), token);
            token.ThrowIfCancellationRequested();
            if (reset) comments.Clear();
            foreach (var item in page.items)
            {
                var row = comments.Add("Comment");
                row.Text("Author", item.author);
                row.Text("Comment Body", item.body);
                ScreenUiTheme.Avatar(row.Find("Avatar"), item.author, item.authorId == Self);
                row.Show("Delete Comment", item.authorId == Self || post.authorId == Self);
                row.Click("Delete Comment", () => _ = Run(async ct =>
                {
                    await Send<ApiMessage>("DELETE", $"posts/{post.postId}/comments/{item.commentId}", null, ct);
                    OpenComments(post);
                }));
            }
            next = page.nextBefore;
            Tail(comments.Count == 0 ? "Chưa có bình luận." : null, next.HasValue ? () => _ = LoadComments(false) : null);
            if (reset) List("Comment List").verticalNormalizedPosition = 1;
        });

        /// <summary>Play the replay.</summary>
        void PlayReplay(Post post)
        {
            friends.Close();
            ReplayLaunch.Select(Self.ToString("N"), post.replayMatchId.Value.ToString("N"), () =>
            {
                LobbyNavigation.ReturnToLobby();
                if (this) StartCoroutine(RestoreFeed());
            }, post.postId);
            LobbyNavigation.OpenReplay();
        }
        /// <summary>Restore the feed.</summary>
        System.Collections.IEnumerator RestoreFeed()
        {
            while (LobbyNavigation.IsBusy) yield return null;
            OpenFeed();
        }

        /// <summary>Play the video.</summary>
        async Task PlayVideo(Post post, CancellationToken token)
        {
            var grant = await Send<Playback>("POST", $"posts/{post.postId}/video-playback", null, token);
            StopVideo();
            token.ThrowIfCancellationRequested();
            videoSurface = new RenderTexture(1280, 720, 0);
            screen.Get<RawImage>("Surface").texture = videoSurface;
            screen.gameObject.SetActive(true);
            player = screen.gameObject.AddComponent<VideoPlayer>();
            player.source = VideoSource.Url;
            player.url = SocialTransport.Url(grant.path);
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = videoSurface;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            player.aspectRatio = VideoAspectRatio.FitInside;
            player.playOnAwake = false;
            player.errorReceived += (_, __) => { StopVideo(); friends.Notice("Không phát được video. Bài có thể đã đổi quyền xem."); };
            player.prepareCompleted += source => source.Play();
            player.Prepare();
        }
        /// <summary>Stop the video.</summary>
        void StopVideo()
        {
            screen.gameObject.SetActive(false);
            if (player) { player.Stop(); Destroy(player); }
            if (videoSurface)
            {
                screen.Get<RawImage>("Surface").texture = null;
                videoSurface.Release();
                Destroy(videoSurface);
            }
            player = null;
            videoSurface = null;
        }
    }
}
#endif
