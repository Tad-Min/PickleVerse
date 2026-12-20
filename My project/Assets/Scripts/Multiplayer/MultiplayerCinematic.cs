// Mục đích tệp: điều phối cảnh camera giới thiệu và chuyển cảnh trong trận trực tuyến.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Linq;
using PickleVerse.LocalMatch;
using PickleVerse.Progression;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.Multiplayer
{
    // Presentation moves only the visual child. Network positions and court rules remain authoritative.
    [DefaultExecutionOrder(500)]
    public sealed class MultiplayerCinematic : MonoBehaviour
    {
        public AnimationClip femaleWalk, maleWalk, femaleWin, maleSuperSaiyan, maleClap;
        public const float IntroDuration = 9.5f;
        const float WalkDuration = 3.8f;
        public bool PlayingIntro { get; private set; }
        public bool ShowingOutcome { get; private set; }
        public bool OutcomeReady { get; private set; }
        public bool PlayerWon { get; private set; }
        public int PresentedCount => presented?.Length ?? 0;
        public bool OwnsPose => PlayingIntro || ShowingOutcome;
        internal bool HasOutcome => outcomeRoot && outcomeRoot.activeSelf;
        MultiplayerCourtUI ui;
        Camera view; CourtCamera follow; StadiumEnvironment stadium;
        MatchEnvironmentLighting outcomeLighting;
        GameObject outcomeRoot;
        ActorPose[] ourTeam, theirTeam;
        MatchHudView hudView;
        float shownStage = -1;
        GameObject[] hud; bool[] hudActive;
        ActorPose[] actors, presented;
        bool finishedIntro, followEnabled;
        Vector3 originCamera; Quaternion originRotation; float originFov, outcomeTime, announcementDeadline;
        sealed class ActorPose
        {
            public NetworkPlayer player; public MatchActor actor; public Vector3 destination, visualPosition, visualScale; public Quaternion rotation, visualRotation;
            public bool paddleActive; public AnimationClip walk;
            public readonly int capturedEnd;
            public readonly bool female;
            /// <summary>Create the actor pose from the supplied p, walk, actor.</summary>
            public ActorPose(NetworkPlayer p, AnimationClip walk, MatchActor actor = null)
            {
                player = p;
                this.actor = actor ? actor : p.Actor;
                this.walk = walk;
                capturedEnd = p.CourtEnd;
                female = p.Female;
                destination = this.actor.transform.position;
                rotation = this.actor.transform.rotation;
                visualPosition = this.actor.visual.localPosition;
                visualRotation = this.actor.visual.localRotation;
                visualScale = this.actor.visual.localScale;
                paddleActive = this.actor.paddle && this.actor.paddle.activeSelf;
            }
            /// <summary>Sample the clip.</summary>
            public void Sample(AnimationClip clip, float time, bool celebration = false)
            {
                if (celebration)
                    actor.SampleCelebration(clip, time);
                else actor.SampleEntrance(clip, time);
                actor.visual.SetLocalPositionAndRotation(visualPosition, visualRotation);
                actor.visual.localScale = visualScale;
            }
            /// <summary>Return the clip for actor pose.</summary>
            public AnimationClip Clip(string name) => actor.clips.FirstOrDefault(c => c.name == name).clip;
            /// <summary>Restore the actor pose state and update object visibility.</summary>
            public void Restore()
            {
                if (!actor)
                    return;
                actor.ResetAt(destination, player && player.IsSpawned ? player.CourtEnd : capturedEnd);
                actor.transform.rotation = rotation;
                actor.visual.SetLocalPositionAndRotation(visualPosition, visualRotation);
                actor.visual.localScale = visualScale;
                if (actor.paddle)
                    actor.paddle.SetActive(paddleActive);
                actor.RefreshPose();
            }
        }
        /// <summary>
        /// Initialize the multiplayer cinematic when Unity loads the component and resolve its Unity component
        /// references.
        /// </summary>
        void Awake()
        {
            ui = GetComponent<MultiplayerCourtUI>();
            hudView = ui.view;
            hudView.Panel.Click("Next", () =>
            {
                if (OutcomeReady && ui.resultScreen)
                    ui.resultScreen.Open();
            });
            // Every player walks in on every machine at the same moment, so this opening cannot be skipped.
            hudView.Panel.Show("Skip Intro", false);
            hudView.Panel.Show("Skip Key", false);
        }
        /// <summary>Capture the multiplayer cinematic and resolve its Unity component references.</summary>
        void Capture()
        {
            if (!HasOutcome)
            {
                view = Camera.main;
                stadium = FindAnyObjectByType<StadiumEnvironment>();
            }
            if (!view)
                return;
            follow = view.GetComponent<CourtCamera>();
            followEnabled = follow && follow.enabled;
            if (follow)
                follow.enabled = false;
            // The shared HUD stays for its name tapes and calls; its own pieces and everything beside it step aside.
            hud = transform.Cast<Transform>().Where(t => t != hudView.transform).Select(t => t.gameObject).ToArray();
            hudActive = hud.Select(h => h.activeSelf).ToArray();
            foreach (var h in hud)
                h.SetActive(false);
            hudView.Panel.Show("Hud", false);
            hudView.ShowRules(false, true);
        }
        /// <summary>Update the multiplayer cinematic after the frame's regular updates and update object visibility.</summary>
        void LateUpdate()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null || PickleVerse.Settings.SceneLoading.IsBlocking)
                return;
            if (HasOutcome)
            {
                if (!view)
                {
                    if (ui.resultScreen) ui.resultScreen.Open();
                    return;
                }
                if (!ShowingOutcome && (ui.EndAnnouncementFinished && (!ui.announcements || !ui.announcements.Busy) ||
                    Time.unscaledTime >= announcementDeadline))
                {
                    if (ui.announcements) ui.announcements.Clear();
                    BeginOutcome();
                }
                if (ShowingOutcome)
                    EvaluateOutcome(Mathf.Min(Time.unscaledDeltaTime, .1f));
                return;
            }
            var match = NetworkMatch.Instance;
            if (!match || !match.IsSpawned || !ui)
                return;
            if (match.IntroStart > 0 && !match.Started && !finishedIntro)
            {
                if (!PlayingIntro)
                {
                    if (NetworkPlayer.All.Count < match.Roster.Count || NetworkPlayer.All.Any(p => !p.Actor))
                        return;
                    actors = NetworkPlayer.All.Select(p => new ActorPose(p, p.Female ? femaleWalk : maleWalk)).ToArray();
                    Capture();
                    int localTeam = actors.First(p => p.player.IsLocalHuman).player.Team;
                    ourTeam = actors.Where(p => p.player.Team == localTeam).ToArray();
                    theirTeam = actors.Where(p => p.player.Team != localTeam).ToArray();
                    if (match.Body)
                        match.Body.gameObject.SetActive(false);
                    PlayingIntro = true;
                    PickleVerse.ArtDirection.ArtDirectionRuntime.SetCinematic(true);
                    shownStage = -1;
                }
                EvaluateIntro(Mathf.Max(0, (float)(match.Runner.SimulationTime - match.IntroStart)));
            }
            else if (PlayingIntro)
                EndIntro();
        }
        /// <summary>Evaluate the intro.</summary>
        void EvaluateIntro(float time)
        {
            if (!view)
                return;
            if (time >= IntroDuration)
            {
                EndIntro();
                return;
            }
            var local = actors.First(p => p.player.IsLocalHuman);
            int team = local.player.Team;
            float stage = time < .8f ? 0 : time < 4.6f ? 1 : time < 8.4f ? 2 : 3;
            // Depth of field frames the two entrance close-ups; the wide court shots stay sharp.
            PickleVerse.ArtDirection.ArtDirectionRuntime.SetCinematic(true, stage == 1 || stage == 2);
            if (stage != shownStage)
            {
                shownStage = stage;
                if (stage == 1 || stage == 2)
                    hudView.ShowEntrance(stage == 1 ? ourTeam.Length > 1 ? "ĐỘI CỦA BẠN" : "BẠN" : theirTeam.Length > 1 ? "ĐỘI ĐỐI THỦ" : "ĐỐI THỦ", (stage == 1 ? ourTeam : theirTeam).Select(Tape).ToArray());
                else hudView.ShowEntrance(null);
            }
            foreach (var p in actors)
            {
                bool ours = p.player.Team == team;
                float elapsed = time - (ours ? .8f : 4.6f);
                float t = Mathf.Clamp01(elapsed / WalkDuration);
                var anchor = p.player.CourtEnd < 0 ? stadium?.nearEntrance : stadium?.farEntrance;
                var start = anchor ? anchor.position : new Vector3(0, 0, p.player.CourtEnd * 10.8f);
                start.x = p.destination.x;
                p.actor.transform.position = Vector3.Lerp(start, p.destination, t);
                p.actor.transform.rotation = p.rotation;
                p.Sample(elapsed > 0 && t < 1 ? p.walk : p.Clip("PKV_Idle_Ready"), elapsed > 0 && t < 1 ? elapsed * .85f : 0);
                if (t > 0 && t < 1)
                    p.actor.EntranceFootsteps(Time.unscaledDeltaTime, Vector3.Distance(start, p.destination) / WalkDuration);
            }
            if (stage == 0)
            {
                view.transform.position = new Vector3(-5, 9.8f, local.player.CourtEnd * 12.2f);
                view.transform.LookAt(Vector3.up * .7f);
                view.fieldOfView = 55;
            }
            else if (stage < 3)
            {
                var group = stage == 1 ? ourTeam : theirTeam;
                Vector3 center = group.Aggregate(Vector3.zero, (s, p) => s + p.actor.transform.position) / group.Length;
                var facing = Quaternion.Euler(0, group[0].player.CourtEnd < 0 ? 0 : 180, 0);
                float t = Mathf.Clamp01((time - (stage == 1 ? .8f : 4.6f)) / WalkDuration);
                // Wider framing keeps both doubles teammates visible throughout their walk.
                var position = center + facing * new Vector3(Mathf.Lerp(2.2f, -.4f, t), 2.3f, group.Length > 1 ? 7.2f : 4.7f);
                view.transform.position = stadium ? stadium.KeepCameraInside(position) : position;
                view.transform.LookAt(center + Vector3.up * .85f);
                view.fieldOfView = 48;
            }
            else
            {
                if (follow)
                    follow.SnapToPlayer();
            }
        }
        static (string, string, Color) Tape(ActorPose pose)
        {
            var match = NetworkMatch.Instance;
            var member = match && match.Roster != null ? match.Roster.Find(pose.player.Identity.ToString()) : null;
            int elo = member?.elo ?? 100;
            string rank = EloPolicy.Rank(elo);
            return (member?.name ?? "Người chơi", $"{rank} {elo:N0}", ScreenUiTheme.RankColor(rank));
        }
        /// <summary>End the intro.</summary>
        void EndIntro()
        {
            foreach (var p in actors ?? Array.Empty<ActorPose>())
                p.Restore();
            if (NetworkMatch.Instance && NetworkMatch.Instance.Body)
                NetworkMatch.Instance.Body.gameObject.SetActive(true);
            PlayingIntro = false;
            PickleVerse.ArtDirection.ArtDirectionRuntime.SetCinematic(false);
            finishedIntro = true;
            hudView.Panel.Show("Intro", false);
            RestoreHud();
            if (follow)
            {
                follow.enabled = followEnabled;
                follow.SnapToPlayer();
            }
        }
        /// <summary>Attempt to capture the outcome and report whether it succeeds.</summary>
        internal bool TryCaptureOutcome(NetworkMatch match, MultiplayerApp app)
        {
            if (!isActiveAndEnabled || outcomeRoot ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return false;
            var local = match.Roster.Find(app.PlayerId);
            var scene = gameObject.scene;
            var lighting = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MatchEnvironmentLighting>())
                .FirstOrDefault(l => l.matchCamera && l.stadium);
            if (local == null || !lighting)
                return false;
            var team = NetworkPlayer.All.Where(p => p && p.IsSpawned && p.Runner == match.Runner &&
                p.Team == local.team && p.Actor && p.Actor.visual).OrderBy(p => p.Index).ToArray();
            var settings = app.Settings;
            if (team.Length == 0 || team.Any(p => !(p.Female ? settings.femaleActorPrefab : settings.maleActorPrefab)))
                return false;
            if (PlayingIntro)
                EndIntro();

            // Keep the rendered venue and local actor copies outside Fusion's scene before it can shut down.
            // The venue keeps its art-direction look (grading, shadow tint) after the court scene is gone.
            PickleVerse.ArtDirection.ArtDirectionRuntime.HoldLook(scene.name);
            outcomeRoot = new GameObject("Finished Match Presentation");
            var root = outcomeRoot.transform;
            root.SetParent(app.transform, false);
            view = lighting.matchCamera;
            stadium = lighting.stadium;
            outcomeLighting = lighting;
            presented = new ActorPose[team.Length];
            for (int i = 0; i < team.Length; i++)
            {
                var player = team[i];
                var source = player.Actor;
                var prefab = player.Female ? settings.femaleActorPrefab : settings.maleActorPrefab;
                var actor = Instantiate(prefab, source.transform.position, source.transform.rotation, root).GetComponent<MatchActor>();
                actor.visual.SetLocalPositionAndRotation(source.visual.localPosition, source.visual.localRotation);
                actor.visual.localScale = source.visual.localScale;
                foreach (var animator in actor.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                foreach (var collider in actor.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                foreach (var body in actor.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
                if (actor.paddle) actor.paddle.SetActive(false);
                presented[i] = new ActorPose(player, null, actor);
                source.gameObject.SetActive(false);
            }

            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            if (eventSystem && eventSystem.gameObject.scene == scene)
                eventSystem.transform.SetParent(root, true);
            if (lighting.sun) lighting.sun.transform.SetParent(root, true);
            view.transform.SetParent(root, true);
            var followCamera = view.GetComponent<CourtCamera>();
            if (followCamera) followCamera.enabled = false;
            stadium.transform.SetParent(root, true);
            lighting.transform.SetParent(root, true);
            transform.SetParent(root, false);
            SceneManager.activeSceneChanged += RefreshOutcomeLighting;
            if (match.Body) match.Body.gameObject.SetActive(false);
            ui.ClearTouch();
            ui.CloseHelp();
            return true;
        }

        /// <summary>Hold the for result.</summary>
        internal void HoldForResult() => outcomeRoot.SetActive(false);

        /// <summary>Present the outcome.</summary>
        internal void PresentOutcome(bool playerWon, string detail)
        {
            PlayerWon = playerWon;
            announcementDeadline = Time.unscaledTime + 5f;
            if (!HasOutcome)
            {
                outcomeRoot.SetActive(true);
                outcomeLighting.Apply(outcomeLighting.selectedNight);
            }
            ui.EnsureEndAnnouncement(detail);
        }

        /// <summary>Refresh the outcome lighting.</summary>
        void RefreshOutcomeLighting(Scene _, Scene __)
        {
            if (HasOutcome && outcomeLighting)
                outcomeLighting.Apply(outcomeLighting.selectedNight);
        }

        /// <summary>Close the outcome.</summary>
        internal void CloseOutcome()
        {
            SceneManager.activeSceneChanged -= RefreshOutcomeLighting;
            PickleVerse.ArtDirection.ArtDirectionRuntime.SetCinematic(false);
            PickleVerse.ArtDirection.ArtDirectionRuntime.HoldLook(null);
            if (!outcomeRoot)
                return;
            outcomeRoot.SetActive(false);
            Destroy(outcomeRoot);
            outcomeRoot = null;
        }

        /// <summary>Begin the outcome.</summary>
        void BeginOutcome()
        {
            Capture();
            originCamera = view.transform.position;
            originRotation = view.transform.rotation;
            originFov = view.fieldOfView;
            ShowingOutcome = true;
            PickleVerse.ArtDirection.ArtDirectionRuntime.SetCinematic(true);
            outcomeTime = 0;
            OutcomeReady = false;
            hudView.SetBanner("Outcome Banner", PlayerWon, PlayerWon ? "THẮNG" : "THUA");
            hudView.Panel.Text("Outcome Team", presented.Length > 1 ? "ĐỘI CỦA BẠN" : "KẾT QUẢ CỦA BẠN");
            hudView.Panel.Show("Next", false);
            hudView.Panel.Show("Outcome", true);
        }
        /// <summary>The summary is open: the celebration goes on behind it without its own banner and button.</summary>
        internal void StandBehindSummary()
        {
            if (!ShowingOutcome)
            {
                if (ui.announcements) ui.announcements.Clear();
                BeginOutcome();
            }
            hudView.Panel.Show("Outcome", false);
        }
        /// <summary>Evaluate the outcome.</summary>
        void EvaluateOutcome(float delta)
        {
            outcomeTime += delta;
            float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01(outcomeTime / 1.25f));
            PickleVerse.ArtDirection.ArtDirectionRuntime.SetCinematic(true, blend > .5f);
            int end = presented[0].capturedEnd;
            var facing = Quaternion.Euler(0, end < 0 ? 0 : 180, 0);
            var anchor = end < 0 ? stadium?.nearResult : stadium?.farResult;
            var center = anchor ? anchor.position : new Vector3(0, 0, end * 4.8f);
            for (int i = 0; i < presented.Length; i++)
            {
                var p = presented[i];
                var stage = center + Vector3.right * (presented.Length == 1 ? 0 : (i == 0 ? -1.15f : 1.15f));
                p.actor.transform.SetPositionAndRotation(Vector3.Lerp(p.destination, stage, blend), Quaternion.Slerp(p.rotation, facing, blend));
                float dance = Mathf.Max(0, outcomeTime - 1.25f);
                AnimationClip clip;
                if (blend < 1)
                    clip = p.Clip("PKV_Idle_Ready");
                else if (!PlayerWon)
                {
                    clip = p.Clip("PKV_Fault_Reaction");
                    dance = clip ? Mathf.Min(dance, clip.length) : 0;
                }
                else if (p.female)
                {
                    clip = femaleWin;
                    dance = clip ? Mathf.Repeat(dance, clip.length) : 0;
                }
                else if (maleSuperSaiyan && dance < maleSuperSaiyan.length)
                    clip = maleSuperSaiyan;
                else
                {
                    clip = maleClap;
                    dance = clip ? Mathf.Repeat(dance - (maleSuperSaiyan ? maleSuperSaiyan.length : 0), clip.length) : 0;
                }
                p.Sample(clip, dance, true);
            }
            float distance = presented.Length > 1 ? 7.2f : 5.8f;
            if (view.aspect < 1.4f)
                distance *= 1.4f / view.aspect;
            // Lift the doubles camera above the net so its top tape cannot cross the result title.
            var target = center + facing * new Vector3(.1f, presented.Length > 1 ? 3.1f : 1.85f, distance);
            var rotation = Quaternion.LookRotation(center + Vector3.up * .65f - target);
            view.transform.SetPositionAndRotation(Vector3.Lerp(originCamera, target, blend), Quaternion.Slerp(originRotation, rotation, blend));
            view.fieldOfView = Mathf.Lerp(originFov, 48, blend);
            if (blend >= 1 && !OutcomeReady)
            {
                OutcomeReady = true;
                hudView.Panel.Show("Next", true);
                if (!ui.resultScreen || !ui.resultScreen.IsVisible)
                    MatchPresentationUi.EnsureEventSystem(outcomeRoot.transform).SetSelectedGameObject(hudView.Panel.Press("Next").gameObject);
            }
        }
        /// <summary>Restore the HUD.</summary>
        void RestoreHud()
        {
            if (hud != null)
                for (int i = 0; i < hud.Length; i++)
                    if (hud[i])
                        hud[i].SetActive(hudActive[i]);
            hudView.Panel.Show("Hud", true);
        }
        /// <summary>Deactivate the multiplayer cinematic when Unity disables the component and update the playing intro.</summary>
        void OnDisable()
        {
            if (PlayingIntro)
                foreach (var p in actors ?? Array.Empty<ActorPose>())
                    p.Restore();
            if (follow)
                follow.enabled = followEnabled;
            if (PlayingIntro || ShowingOutcome)
                PickleVerse.ArtDirection.ArtDirectionRuntime.SetCinematic(false);
            PlayingIntro = ShowingOutcome = false;
        }
        /// <summary>Clean up the multiplayer cinematic when Unity destroys the component and update the active scene changed.</summary>
        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= RefreshOutcomeLighting;
            if (outcomeRoot)
                PickleVerse.ArtDirection.ArtDirectionRuntime.HoldLook(null);
        }
    }
}
