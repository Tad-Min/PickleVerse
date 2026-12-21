// Mục đích tệp: thành phần phát lại khung nhìn.
// Nhóm chức năng: ghi, lưu và phát lại diễn biến trận đấu. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PickleVerse.Settings;
namespace PickleVerse.Replays
{
    public static class ReplayLaunch
    {
        public static string PlayerId, MatchId;
        public static Action Return;
        public static long? SocialPostId { get; private set; }
        public static Task<IOnlineReplayRepository> ExternalRepository { get; private set; }
        public static TaskCompletionSource<bool> PresentationReady { get; private set; }
        public static bool IsExternal => ExternalRepository != null;
        /// <summary>Select the player.</summary>
        public static void Select(string player, string match, Action onReturn = null, long? socialPostId = null)
        {
            ClearExternal();
            PlayerId = player;
            MatchId = match;
            Return = onReturn;
            SocialPostId = socialPostId;
        }
        /// <summary>Select the external.</summary>
        public static void SelectExternal(string match, Task<IOnlineReplayRepository> repository, Action onReturn)
        {
            Select("", match, onReturn);
            ExternalRepository = repository;
            PresentationReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
        /// <summary>Clear the external.</summary>
        public static void ClearExternal()
        {
            if (ExternalRepository?.Status == TaskStatus.RanToCompletion && ExternalRepository.Result is IDisposable disposable)
                disposable.Dispose();
            PresentationReady?.TrySetCanceled();
            ExternalRepository = null; PresentationReady = null;
        }
        /// <summary>Close the replay launch and load the target scene.</summary>
        public static void Close()
        {
            var callback = Return;
            Return = null;
            PlayerId = MatchId = null;
            SocialPostId = null;
            ClearExternal();
            if (callback != null)
                callback();
            else SceneManager.LoadScene("Menu");
        }
        /// <summary>Reset the replay launch state and clear the external.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            PlayerId = MatchId = null;
            SocialPostId = null;
            Return = null;
            ClearExternal();
        }
    }
    public sealed class ReplayView : MonoBehaviour
    {
        ReplayMetadata metadata;
        IReplayRepository repository;
        Transform[] actors, paddles;
        Transform[][] bones;
        ReplayChunk current, next;
        int chunkIndex = -1;
        double playhead;
        float speed = 1;
        bool playing, loading;
        int seekGeneration;
        static readonly float[] Rates = { .5f, 1, 2 };
        const double Jump = 10;
        [Tooltip("The SafeArea object of the Replay Panel prefab.")]
        public RectTransform safeArea;
        UiParts panel;
        UiRows marks;
        Slider seek;
        float nextLabelUpdate;
        int viewpoint;
        readonly SortedSet<double> rallies = new SortedSet<double>();
        readonly HashSet<ReplayEvent> marked = new HashSet<ReplayEvent>();
        TaskCompletionSource<bool> presentationReady;
        /// <summary>Name tags point this far above the top of the head (m), or above the feet when a character has no head bone.</summary>
        public const float HeadClearance = .14f, TagHeight = 1.7f;
        /// <summary>The bones that mark the top of the head, best first.</summary>
        public static readonly string[] HeadBones = { "mixamorig:HeadTop_End", "mixamorig:Head" };
        /// <summary>Longest name on a tag or on the score board; longer ones end in an ellipsis.</summary>
        public const int MaxName = 18;
        /// <summary>Team colours, the same on the score board marks and on the name tags.</summary>
        public static readonly Color[] TeamColors = { new Color32(28, 93, 168, 255), ScreenUiTheme.Coral };
        RectTransform tagLayer;
        RectTransform[] tags;
        Transform[] heads;
        Vector2[] tagPositions;
        Camera tagCamera, tagCanvasCamera;
        float tagRise;
        public double Playhead => playhead;
        public float PlaybackSpeed => speed;
        public bool IsPlaying => playing;
        public int CachedFrames => (current?.frames.Count ?? 0) + (next?.frames.Count ?? 0);
        /// <summary>Start the replay view after Unity has initialized the scene and resolve its Unity component references.</summary>
        async void Start()
        {
            var external = ReplayLaunch.ExternalRepository;
            presentationReady = ReplayLaunch.PresentationReady;
            try
            {
                BindControls();
                repository = external != null ? await external : ReplayLaunch.SocialPostId.HasValue ? new OnlineReplayRepository(ReplayLaunch.SocialPostId) : ReplayStorage.Repository;
                if (!this) return;
                metadata = repository is IOnlineReplayRepository online ? await online.ReadAsync(ReplayLaunch.PlayerId, ReplayLaunch.MatchId) : repository.Read(ReplayLaunch.PlayerId, ReplayLaunch.MatchId);
                if (!this)
                    return;
                GetComponent<ReplayEnvironment>()?.Apply(metadata?.night ?? false);
                if (metadata == null || metadata.chunks.Count == 0)
                    throw new InvalidDataException("Chưa có dữ liệu replay cho trận này.");
                if (metadata.actors.Count < 2 || metadata.actors.Count > 4)
                    throw new InvalidDataException("Đội hình replay không hợp lệ.");
                actors = new Transform[metadata.actors.Count];
                paddles = new Transform[actors.Length];
                bones = new Transform[actors.Length][];
                for (int i = 0; i < actors.Length; i++)
                {
                    var info = metadata.actors[i];
                    var prefab = Resources.Load<GameObject>("ReplayActors/" + info.visualId);
                    if (!prefab)
                        throw new InvalidDataException("Thiếu hình nhân vật replay: " + info.visualId);
                    actors[i] = Instantiate(prefab, transform).transform;
                    actors[i].name = "Replay / " + info.name;
                    paddles[i] = ReplayRecorder.Find(actors[i], info.paddlePath);
                    if (paddles[i] && !string.IsNullOrEmpty(info.paddleId) && info.paddleId != "paddle.default")
                    {
                        var skin = Resources.Load<GameObject>("ReplayEquipment/" + info.paddleId);
                        if (skin)
                        {
                            foreach (var renderer in paddles[i].GetComponentsInChildren<Renderer>(true))
                                renderer.enabled = false;
                            var instance = Instantiate(skin, paddles[i], false);
                            instance.name = info.skinName;
                        }
                    }
                    bones[i] = new Transform[info.bones.Length];
                    for (int b = 0; b < bones[i].Length; b++)
                        bones[i][b] = ReplayRecorder.Find(actors[i], info.bones[b]);
                }
                seek.maxValue = (float)metadata.duration;
                seek.interactable = true;
                WriteNames();
                WriteTags();
                ShowBoard(true);
                Seek(0);
                SetPlaying(true);
            }
            catch (Exception e)
            {
                Error(e);
            }
        }
        /// <summary>Update the replay view once per rendered frame and update the playing.</summary>
        void Update()
        {
            if (!playing || metadata == null || loading)
                return;
            Seek(Math.Min(metadata.duration, playhead + Time.unscaledDeltaTime * speed));
            if (playhead >= metadata.duration)
            {
                SetPlaying(false);
            }
        }
        /// <summary>Seek the replay view.</summary>
        public async void Seek(double time)
        {
            if (metadata == null)
                return;
            int generation = ++seekGeneration;
            try
            {
                playhead = Math.Max(0, Math.Min(time, metadata.duration));
                int index = 0;
                for (int i = 1; i < metadata.chunks.Count && metadata.chunks[i].start <= playhead; i++)
                    index = i;
                if (index != chunkIndex)
                {
                    loading = true;
                    ReplayChunk loaded, following;
                    if (repository is IOnlineReplayRepository online)
                    {
                        loaded = index == chunkIndex + 1 && next != null ? next : await online.ReadChunkAsync(metadata, metadata.chunks[index]);
                        following = index + 1 < metadata.chunks.Count ? await online.ReadChunkAsync(metadata, metadata.chunks[index + 1]) : null;
                    }
                    else
                    {
                        loaded = repository.ReadChunk(metadata, metadata.chunks[index]);
                        following = index + 1 < metadata.chunks.Count ? repository.ReadChunk(metadata, metadata.chunks[index + 1]) : null;
                    }
                    if (!this || generation != seekGeneration)
                        return;
                    current = loaded;
                    next = following;
                    chunkIndex = index;
                    MarkEvents(loaded);
                    MarkEvents(following);
                }
                int lower = 0;
                while (lower + 1 < current.frames.Count && current.frames[lower + 1].time <= playhead)
                    lower++;
                var a = current.frames[lower];
                var b = lower + 1 < current.frames.Count ? current.frames[lower + 1] : next?.frames[0] ?? a;
                Validate(a);
                Validate(b);
                float t = b.discontinuity || b.time <= a.time ? 0 : Mathf.Clamp01((float)((playhead - a.time) / (b.time - a.time)));
                for (int i = 0; i < actors.Length; i++)
                {
                    ApplyPose(actors[i], a.actors[i].root, b.actors[i].root, 0, t, true);
                    for (int j = 0; j < bones[i].Length; j++)
                        if (bones[i][j])
                            ApplyPose(bones[i][j], a.actors[i].bones, b.actors[i].bones, j * 10, t, false);
                    if (paddles[i])
                        paddles[i].gameObject.SetActive(a.actors[i].paddleVisible);
                }
                var ballObject = transform.Find("Ball");
                if (ballObject)
                {
                    // The scene defines the visual size. A dedicated recording can
                    // contain the unit scale of its physics-only ball transform.
                    ballObject.position = Vector3.Lerp(new Vector3(a.ball[0], a.ball[1], a.ball[2]), new Vector3(b.ball[0], b.ball[1], b.ball[2]), t);
                    if (a.ballRotation?.Length == 4 && b.ballRotation?.Length == 4)
                        ballObject.rotation = Quaternion.Slerp(new Quaternion(a.ballRotation[0], a.ballRotation[1], a.ballRotation[2], a.ballRotation[3]), new Quaternion(b.ballRotation[0], b.ballRotation[1], b.ballRotation[2], b.ballRotation[3]), t);
                }
                if (Time.unscaledTime >= nextLabelUpdate || !playing)
                {
                    nextLabelUpdate = Time.unscaledTime + .1f;
                    panel.Text("Points 1", a.scoreA.ToString());
                    panel.Text("Points 2", a.scoreB.ToString());
                    panel.Text("Games 1", a.gamesA + " ván");
                    panel.Text("Games 2", a.gamesB + " ván");
                    panel.Text("Game", "Ván " + Mathf.Clamp(a.gamesA + a.gamesB + 1, 1, 3));
                    ShowStatus((a.status ?? "").Replace('\n', ' ') + (metadata.complete ? "" : " (bản ghi chưa hoàn tất)"));
                    panel.Text("Time", Clock(playhead));
                    panel.Text("Length", Clock(metadata.duration));
                }
                seek.SetValueWithoutNotify((float)playhead);
                presentationReady?.TrySetResult(true);
            }
            catch (Exception e)
            {
                if (this && generation == seekGeneration)
                    Error(e);
            }
            finally
            {
                if (generation == seekGeneration)
                    loading = false;
            }
        }
        /// <summary>Validate the f.</summary>
        void Validate(ReplayFrame f)
        {
            if (f.ball == null || f.ball.Length != 3 || f.actors == null || f.actors.Length != actors.Length)
                throw new InvalidDataException("Snapshot replay không hợp lệ.");
            for (int i = 0; i < actors.Length; i++)
                if (f.actors[i]?.root?.Length != 10 || f.actors[i].bones == null || f.actors[i].bones.Length != bones[i].Length * 10)
                    throw new InvalidDataException("Pose replay không hợp lệ.");
        }
        /// <summary>Apply the pose.</summary>
        static void ApplyPose(Transform target, float[] a, float[] b, int offset, float t, bool world)
        {
            var p = Vector3.Lerp(new Vector3(a[offset], a[offset + 1], a[offset + 2]), new Vector3(b[offset], b[offset + 1], b[offset + 2]), t);
            var q = Quaternion.Slerp(new Quaternion(a[offset + 3], a[offset + 4], a[offset + 5], a[offset + 6]), new Quaternion(b[offset + 3], b[offset + 4], b[offset + 5], b[offset + 6]), t);
            if (world)
                target.SetPositionAndRotation(p, q);
            else
            {
                target.localPosition = p;
                target.localRotation = q;
            }
            target.localScale = Vector3.Lerp(new Vector3(a[offset + 7], a[offset + 8], a[offset + 9]), new Vector3(b[offset + 7], b[offset + 8], b[offset + 9]), t);
        }
        /// <summary>Update the playing for replay view.</summary>
        /// <summary>The score and the controls mean nothing until a recording is open.</summary>
        void ShowBoard(bool ready)
        {
            panel.Show("Score", ready);
            panel.Show("Bottom", ready);
        }
        void Error(Exception e)
        {
            presentationReady?.TrySetException(e);
            playing = false;
            if (panel)
            {
                SetPlaying(false);
                if (chunkIndex < 0)
                    ShowBoard(false);
                ShowStatus("Không thể xem lại trận: " + e.Message);
            }
            if (seek)
                seek.interactable = false;
            Debug.LogWarning("Replay: " + e.Message);
        }
        static string Clock(double seconds) => TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");
        void ShowStatus(string text)
        {
            panel.Show("Status Tape", !string.IsNullOrWhiteSpace(text));
            panel.Text("Status", text);
        }
        void SetPlaying(bool value)
        {
            playing = value;
            panel.Show("Play", !value);
            panel.Show("Pause", value);
        }
        /// <summary>Names of both sides; two players of a side share one line.</summary>
        void WriteNames()
        {
            for (int team = 0; team < 2; team++)
                panel.Text("Name " + (team + 1), string.Join(", ", metadata.actors.Select((a, i) => (a, i)).Where(x => x.a.team == team).Select(x => DisplayName(x.a, x.i))));
        }
        /// <summary>A name on one line for a seat; a seat recorded without a name is "Người chơi N".</summary>
        public static string DisplayName(ReplayActorInfo actor, int seat)
        {
            string name = (actor?.name ?? "").Replace('\n', ' ').Replace('\r', ' ').Trim();
            if (name.Length == 0)
                return "Người chơi " + (seat + 1);
            return name.Length <= MaxName ? name : name.Substring(0, MaxName - 1).TrimEnd() + "…";
        }
        /// <summary>True when the seat is the player watching: their own history or a post they open. Administrators have no seat.</summary>
        public static bool IsViewer(ReplayActorInfo actor, string viewer)
        {
            if (actor == null || string.IsNullOrWhiteSpace(actor.id) || string.IsNullOrWhiteSpace(viewer))
                return false;
            return Guid.TryParse(actor.id, out var a) && Guid.TryParse(viewer, out var b) ? a == b : string.Equals(actor.id.Trim(), viewer.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        /// <summary>The colour of a team; anything outside the two sides takes the first.</summary>
        public static Color TeamColor(int team) => TeamColors[team == 1 ? 1 : 0];
        /// <summary>One name tag per character: the name, the colour of the team and "BẠN" over the player watching.</summary>
        void WriteTags()
        {
            tagLayer = (RectTransform)panel.Find("Name Tags");
            var layerCanvas = tagLayer.GetComponentInParent<Canvas>();
            tagCanvasCamera = layerCanvas && layerCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? layerCanvas.worldCamera : null;
            tags = new RectTransform[actors.Length];
            heads = actors.Select(FindHead).ToArray();
            tagPositions = new Vector2[actors.Length];
            for (int i = 0; i < 4; i++)
            {
                var tag = panel.Part("Tag " + (i + 1));
                tag.gameObject.SetActive(false);
                if (i >= actors.Length)
                    continue;
                var info = metadata.actors[i];
                tag.Text("Name", DisplayName(info, i));
                tag.Picture("Team").color = tag.Picture("Stem").color = TeamColor(info.team);
                tag.Show("You", IsViewer(info, ReplayLaunch.PlayerId));
                tags[i] = (RectTransform)tag.transform;
                tagRise = ((RectTransform)tag.Find("Stem")).rect.height;
            }
        }
        /// <summary>Keep each name over its character once the frame's pose is in place; allocates nothing.</summary>
        void LateUpdate()
        {
            if (tags == null || !tagLayer)
                return;
            if (!tagCamera || !tagCamera.isActiveAndEnabled)
            {
                var environment = GetComponent<ReplayEnvironment>();
                tagCamera = environment && environment.viewCamera ? environment.viewCamera : Camera.main;
                if (!tagCamera)
                    return;
            }
            var area = tagLayer.rect;
            for (int i = 0; i < tags.Length; i++)
            {
                var tag = tags[i];
                if (!tag)
                    continue;
                var screen = tagCamera.WorldToScreenPoint(TagPoint(actors[i], heads[i]));
                Vector2 local = default;
                bool visible = screen.z > .1f && actors[i].gameObject.activeInHierarchy
                    && RectTransformUtility.ScreenPointToLocalPointInRectangle(tagLayer, screen, tagCanvasCamera, out local);
                if (tag.gameObject.activeSelf != visible)
                    tag.gameObject.SetActive(visible);
                if (visible)
                    tagPositions[i] = local - area.center + Vector2.up * tagRise;
            }
            Separate(tags, tagPositions, area.size);
            for (int i = 0; i < tags.Length; i++)
                if (tags[i] && tags[i].gameObject.activeSelf)
                    tags[i].anchoredPosition = tagPositions[i];
        }
        /// <summary>The top of the head of a character, or null when it has none.</summary>
        public static Transform FindHead(Transform root)
        {
            if (!root)
                return null;
            foreach (var bone in HeadBones)
                foreach (var part in root.GetComponentsInChildren<Transform>(true))
                    if (part.name == bone)
                        return part;
            return null;
        }
        /// <summary>Where a name tag points: just over the head, wherever the character bends or jumps.</summary>
        public static Vector3 TagPoint(Transform root, Transform head) =>
            head ? head.position + Vector3.up * HeadClearance : root.position + Vector3.up * TagHeight;
        /// <summary>
        /// Keep the tags apart and on the screen: two tags that would cover each other (teammates side by side) stack, the higher one
        /// moving up; every tag stays inside the area. Positions are the bottom centre of each tag, from the centre of the area.
        /// </summary>
        public static void Separate(RectTransform[] tags, Vector2[] positions, Vector2 area)
        {
            const float Gap = 2;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < tags.Length; i++)
                    for (int j = i + 1; j < tags.Length; j++)
                    {
                        if (!Shown(tags[i]) || !Shown(tags[j]))
                            continue;
                        var a = tags[i].rect.size; var b = tags[j].rect.size;
                        int low = positions[i].y <= positions[j].y ? i : j, high = low == i ? j : i;
                        float height = (low == i ? a : b).y;
                        if (Mathf.Abs(positions[i].x - positions[j].x) >= (a.x + b.x) * .5f || positions[high].y - positions[low].y >= height + Gap)
                            continue;
                        positions[high].y = positions[low].y + height + Gap;
                    }
            for (int i = 0; i < tags.Length; i++)
            {
                if (!Shown(tags[i]))
                    continue;
                var size = tags[i].rect.size;
                float x = area.x * .5f - size.x * .5f, top = area.y * .5f - size.y, bottom = -area.y * .5f;
                positions[i] = new Vector2(x > 0 ? Mathf.Clamp(positions[i].x, -x, x) : 0, Mathf.Clamp(positions[i].y, bottom, Mathf.Max(bottom, top)));
            }
        }
        static bool Shown(RectTransform tag) => tag && tag.gameObject.activeSelf;
        /// <summary>Mark the rallies and the ends of games on the net tape as their part of the recording is read.</summary>
        void MarkEvents(ReplayChunk chunk)
        {
            if (chunk?.events == null || metadata.duration <= 0)
                return;
            foreach (var item in chunk.events)
            {
                bool rally = item.kind == "NewRally", game = item.kind == "GameEnd" || item.kind == "MatchEnd";
                if (!rally && !game || !marked.Add(item))
                    continue;
                if (rally)
                    rallies.Add(item.time);
                var mark = marks.Add(item.kind);
                var rect = (RectTransform)mark.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(Mathf.Clamp01((float)(item.time / metadata.duration)), .5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(game ? 9 : 4, rect.sizeDelta.y);
                mark.GetComponent<Image>().color = game ? ScreenUiTheme.Coral : new Color32(28, 93, 168, 255);
            }
        }
        /// <summary>Go to the rally before or after this moment, or ten seconds when none is known there.</summary>
        void Step(int direction)
        {
            if (metadata == null)
                return;
            double from = playhead + (direction > 0 ? .5 : -1.5);
            var found = direction > 0 ? rallies.Where(t => t > from).DefaultIfEmpty(-1).First() : rallies.Where(t => t < from).DefaultIfEmpty(-1).Last();
            Seek(found >= 0 ? found : playhead + direction * Jump);
        }
        static readonly (Vector3 position, Vector3 target, float lens)[] Views =
        {
            (new Vector3(0, 15, -20), Vector3.zero, 60), (new Vector3(0, 4.2f, -13.5f), new Vector3(0, .8f, 1), 52),
            (new Vector3(-13.5f, 5.2f, 0), new Vector3(0, .6f, 0), 58), (new Vector3(0, 19, -.1f), Vector3.zero, 52)
        };
        /// <summary>From above, behind the player, from the side, straight down.</summary>
        void NextView()
        {
            var camera = GetComponent<ReplayEnvironment>()?.viewCamera;
            if (!camera)
                return;
            viewpoint = (viewpoint + 1) % Views.Length;
            var view = Views[viewpoint];
            camera.transform.position = view.position;
            camera.transform.LookAt(view.target);
            camera.fieldOfView = view.lens;
        }
        void SetSpeed(int index)
        {
            speed = Rates[index];
            for (int i = 0; i < Rates.Length; i++)
                ScreenUiTheme.Selection(panel.Press("Speed " + (i + 1)), i == index);
        }
        void BindControls()
        {
            if (!UnityEngine.EventSystems.EventSystem.current)
                new GameObject("Replay EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule)).transform.SetParent(transform, false);
            panel = safeArea.GetComponent<UiParts>();
            ShowBoard(false);
            marks = new UiRows(panel.Part("Mark"));
            panel.Show("Back History", !ReplayLaunch.IsExternal);
            panel.Show("Back Plain", ReplayLaunch.IsExternal);
            panel.Click("Back", ReplayLaunch.Close);
            panel.Click("Pause", () => SetPlaying(false));
            panel.Click("Play", () =>
            {
                if (metadata == null)
                    return;
                if (playhead >= metadata.duration)
                    Seek(0);
                SetPlaying(true);
            });
            panel.Click("Previous", () => Step(-1));
            panel.Click("Next", () => Step(1));
            panel.Click("View", NextView);
            for (int i = 0; i < Rates.Length; i++)
            {
                int index = i;
                panel.Click("Speed " + (i + 1), () => SetSpeed(index));
            }
            SetSpeed(1);
            seek = panel.Get<Slider>("Seek");
            seek.interactable = false;
            seek.onValueChanged.AddListener(v => Seek(v));
            foreach (var button in safeArea.GetComponentsInChildren<Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
        }
        /// <summary>Clean up the replay view when Unity destroys the component.</summary>
        void OnDestroy()
        {
            presentationReady?.TrySetCanceled();
            if (actors != null)
                foreach (var actor in actors)
                    if (actor)
                        Destroy(actor.gameObject);
        }
    }
}
