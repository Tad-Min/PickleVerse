// Mục đích tệp: hiển thị lời mời xác nhận trận và xử lý chấp nhận hoặc từ chối tham gia.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Giao diện dựng sẵn trong Prefabs/UI/Ready Check.prefab;
// mã ở đây đổ dữ liệu, phát phim và tiếng, và cho các mảnh vào chỗ theo nhịp của phim (ReadyCheckTimeline).
using System;
using System.Collections.Generic;
using PickleVerse.Audio;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using L = PickleVerse.Multiplayer.ReadyCheckTimeline;

namespace PickleVerse.Multiplayer
{
    public sealed class ReadyCheckSeat
    {
        public string id = "", name = "", gender = "";
        public int team, elo;
        public bool ready, bot;
    }

    /// <summary>Everything the match-found screen shows, refreshed in place every frame (no allocations).</summary>
    public sealed class ReadyCheckSnapshot
    {
        public bool accepted, busy, canAccept;
        public PlayMode mode = PlayMode.Singles;
        public float seconds, totalSeconds;
        public string localId = "";
        public readonly List<ReadyCheckSeat> seats = new List<ReadyCheckSeat>();
        public int ReadyCount { get { int n = 0; foreach (var s in seats) if (s.ready) n++; return n; } }
        public bool AllReady => seats.Count > 0 && ReadyCount == seats.Count;
    }

    /// <summary>
    /// Match found on the night street court: the trailer cut plays (court lamps switch on, the ball clips the net tape
    /// and rests on it), the players' cards and the flip clock land as the cinema bars open, and the ball waits on the
    /// tape while everyone decides. A card turns over the moment its player accepts. When all have accepted the finale
    /// plays (the ball drops over, the lights flare, VÀO SÂN!). The server adds Matchmaking:ReadyIntroSeconds in front of
    /// the confirmation window, so the intro never costs decision time. Graphics settings are never changed here.
    /// </summary>
    public sealed class MatchReadyOverlay : MonoBehaviour
    {
        /// <summary>Play Mode previews and tests: when set it replaces MultiplayerApp as the data source.</summary>
        public static Func<ReadyCheckSnapshot, bool> PreviewSource;
        public static Action PreviewAccept, PreviewDecline;
        const float Q = 1 / 1.5f;   // drawing pixels (1920 x 1080) to the window's units (1280 x 720)

        readonly ReadyCheckSnapshot snapshot = new ReadyCheckSnapshot();
        readonly List<ReadyCheckSeat> pool = new List<ReadyCheckSeat>(), left = new List<ReadyCheckSeat>(), right = new List<ReadyCheckSeat>();
        readonly List<Card> cards = new List<Card>();
        GameObject root;
        ReadyCheckMedia media;
        UiParts rootParts, window;
        RectTransform windowRect, title, modeTape, clock, bottom, count, countLit, hintBand, go;
        RawImage film, finaleFilm;
        Image flash;
        CanvasGroup group;
        TMP_Text hint, tens, ones, countText, countLitText, mode;
        RectTransform tensCard, onesCard;
        Button accept, cancel;
        GameObject accepted;
        VideoPlayer introPlayer, finalePlayer;
        AudioSource voice;
        Camera suspended, backdrop;
        bool visible, filmStarted, finaleStarted, closing, controlsShown;
        double shownAt, filmAt;
        float allReadyAt = -1, closeAt = -1, offset, digitChangedAt = -9, finaleShownAt = -1;
        int shownSecond = -1, shownHint = -1, seatKey, shownCount = -1;
        Scene shownScene;
        Graphic[] titleInk, goInk;
        Color[] titleBase, goBase;

        sealed class Card
        {
            public UiParts parts;
            public RectTransform rect;
            public Vector2 rest;
            public int side;
            public float arrive, readyAt = -1;
            public bool shownReady;
            public string id;
        }

        // ------------------------------------------------------------------------------------------ data
        /// <summary>Read the app.</summary>
        public static bool Read(MultiplayerApp app, ReadyCheckSnapshot s, List<ReadyCheckSeat> pool)
        {
            if (!app || !app.ReadyCheckActive || app.Roster == null)
                return false;
            s.mode = app.Mode;
            s.seconds = app.ReadySeconds;
            s.totalSeconds = Mathf.Max(1, app.ReadyConfirmationSeconds);
            s.accepted = app.ReadyCheckAccepted;
            s.busy = app.ReadyCheckBusy;
            s.canAccept = app.CanAcceptMatch;
            s.localId = app.PlayerId ?? "";
            s.seats.Clear();
            var members = app.Roster.members;
            for (int i = 0; i < members.Count; i++)
            {
                while (pool.Count <= i) pool.Add(new ReadyCheckSeat());
                var seat = pool[i];
                var m = members[i];
                seat.id = m.id ?? "";
                seat.name = string.IsNullOrEmpty(m.name) ? "Người chơi" : m.name;
                seat.gender = m.gender ?? "";
                seat.elo = m.elo;
                seat.team = m.team;
                seat.bot = m.bot;
                seat.ready = m.ready || m.bot || (seat.id == s.localId && s.accepted);
                s.seats.Add(seat);
            }
            return true;
        }

        /// <summary>Local team on the left (local player first); everyone else on the right.</summary>
        public static void Arrange(IReadOnlyList<ReadyCheckSeat> seats, string localId, List<ReadyCheckSeat> leftSide, List<ReadyCheckSeat> rightSide)
        {
            leftSide.Clear();
            rightSide.Clear();
            int localTeam = 0;
            foreach (var s in seats)
                if (s.id == localId) localTeam = s.team;
            foreach (var s in seats)
                (s.team == localTeam ? leftSide : rightSide).Add(s);
            for (int i = 1; i < leftSide.Count; i++)
                if (leftSide[i].id == localId)
                {
                    var me = leftSide[i];
                    leftSide.RemoveAt(i);
                    leftSide.Insert(0, me);
                }
        }

        /// <summary>The trailer cut up to the moment Accept/Cancel and the clock are in place.</summary>
        public static float IntroSeconds => L.Buttons + L.Rise;

        /// <summary>
        /// When Accept/Cancel and the countdown appear: after the intro, but never later than the grace the server
        /// added in front of the visible confirmation (so the delay can never eat into a player's decision time).
        /// </summary>
        public static float ControlsDelay(float remaining, float confirmation, float intro, bool accepted)
            => accepted ? 0 : Mathf.Clamp(remaining - confirmation, 0, intro);

        /// <summary>Seconds shown to the player: the confirmation window only, never the intro grace.</summary>
        public static float VisibleSeconds(float remaining, float confirmation) => Mathf.Clamp(remaining, 0, Mathf.Max(0, confirmation));

        /// <summary>The line under the clock.</summary>
        public static string HintText(float seconds, bool accepted, bool busy, bool canAccept, bool allReady)
        {
            if (allReady) return "MỌI NGƯỜI ĐÃ SẴN SÀNG";
            if (accepted) return "CHỜ MỌI NGƯỜI XÁC NHẬN";
            if (busy) return "ĐANG GỬI…";
            if (!canAccept) return "ĐANG KẾT NỐI NGƯỜI CHƠI…";
            return $"TỰ HỦY SAU {Mathf.Max(0, Mathf.CeilToInt(seconds)):00} GIÂY";
        }

        /// <summary>Return the initial for match ready overlay.</summary>
        public static string Initial(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            return char.ToUpperInvariant(name.Trim()[0]).ToString();
        }

        // ------------------------------------------------------------------------------------------ lifecycle
        /// <summary>The screen is put together once at start, out of sight, so a match found never waits for it.</summary>
        void Start() { if (!Application.isBatchMode && !root) Build(); }

        void Update()
        {
            bool show = PreviewSource != null ? PreviewSource(snapshot) : Read(MultiplayerApp.Instance, snapshot, pool);
            if (!show)
            {
                // The last accept can end the ready check in the same frame: the finale still plays.
                if (visible && allReadyAt < 0 && Approved()) { foreach (var seat in snapshot.seats) seat.ready = true; StartFinale(Now()); }
                if (visible) Close();
                return;
            }
            if (!root && !Build()) return;
            if (!visible || closing) Show();
            Tick();
        }

        bool Build()
        {
            var theme = ScreenUiTheme.Current;
            if (!theme || !theme.readyCheck)
            {
                Debug.LogError("[ReadyCheck] The Ready Check prefab is missing from the screen theme.");
                enabled = false;
                return false;
            }
            root = Instantiate(theme.readyCheck, transform);
            root.name = theme.readyCheck.name;
            media = root.GetComponent<ReadyCheckMedia>();
            rootParts = root.GetComponent<UiParts>();
            group = root.GetComponent<CanvasGroup>();
            window = rootParts.Part("Window");
            windowRect = (RectTransform)window.transform;
            film = rootParts.Get<RawImage>("Film");
            finaleFilm = rootParts.Get<RawImage>("Finale Film");
            flash = rootParts.Picture("Flash");
            title = (RectTransform)window.Find("Title");
            modeTape = (RectTransform)window.Find("Mode Tape");
            mode = window.Label("Mode");
            clock = (RectTransform)window.Find("Clock");
            tensCard = (RectTransform)window.Find("Tens Card");
            onesCard = (RectTransform)window.Find("Ones Card");
            tens = window.Label("Tens");
            ones = window.Label("Ones");
            count = (RectTransform)window.Find("Count Tape");
            countLit = (RectTransform)window.Find("Count Tape Lit");
            countText = window.Label("Count");
            countLitText = window.Label("Count Lit");
            hintBand = (RectTransform)window.Find("Hint Band");
            hint = window.Label("Hint");
            go = (RectTransform)window.Find("Go");
            accepted = window.Find("Accepted").gameObject;
            accept = window.Click("Accept", () =>
            {
                if (PreviewAccept != null) { PreviewAccept(); return; }
                var app = MultiplayerApp.Instance;
                if (app) _ = app.AcceptMatchAsync();
            });
            cancel = window.Click("Cancel", () =>
            {
                if (PreviewDecline != null) { PreviewDecline(); return; }
                var app = MultiplayerApp.Instance;
                if (app) _ = app.DeclineMatchAsync();
            });
            UiInteractionVfx.BindNavigation(this, accept);
            UiInteractionVfx.BindNavigation(this, cancel);
            Rest();
            titleInk = Merge(title.GetComponentsInChildren<Graphic>(true), modeTape.GetComponentsInChildren<Graphic>(true)); titleBase = Colors(titleInk);
            goInk = go.GetComponentsInChildren<Graphic>(true); goBase = Colors(goInk);
            introPlayer = Player("Ready Check Intro", false);
            finalePlayer = Player("Ready Check Finale", false);
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0;
            voice.ignoreListenerPause = true;
            voice.priority = 40;
            SettingsRuntime.AudioLevelsChanged += Levels;
            root.SetActive(false);
            return true;
        }

        VideoPlayer Player(string name, bool loop)
        {
            var host = new GameObject(name);
            host.transform.SetParent(transform, false);
            var p = host.AddComponent<VideoPlayer>();
            p.playOnAwake = false;
            p.isLooping = loop;
            p.renderMode = VideoRenderMode.APIOnly;
            p.audioOutputMode = VideoAudioOutputMode.None;
            p.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            p.waitForFirstFrame = true;
            p.skipOnDrop = true;
            p.errorReceived += (source, message) => Debug.LogWarning("[ReadyCheck] The film could not play; the interface runs on its own clock. " + message, this);
            return p;
        }

        void Levels(float master, float music, float effects) { if (voice) voice.volume = effects; }

        void Show()
        {
            visible = true;
            closing = false;
            filmStarted = finaleStarted = controlsShown = false;
            shownAt = Time.unscaledTimeAsDouble;
            shownScene = SceneManager.GetActiveScene();
            filmAt = -1;
            allReadyAt = closeAt = finaleShownAt = -1;
            goSounded = false;
            shownSecond = shownHint = shownCount = -1;
            // Times of the match before would turn the clock's digits and hold back this one's sounds.
            digitChangedAt = -9;
            lastCueT = -1;
            seatKey = 0;
            root.SetActive(true);
            group.alpha = 1;
            film.texture = null;
            film.color = Color.black;
            finaleFilm.texture = null;
            finaleFilm.color = Color.clear;
            flash.color = new Color(1, .985f, .925f, 0);
            go.gameObject.SetActive(true);
            Fade(goInk, goBase, 0);
            // Accept/Cancel come in with the intro unless the server gave less grace than the intro lasts.
            offset = Mathf.Min(0, ControlsDelay(snapshot.seconds, snapshot.totalSeconds, IntroSeconds, snapshot.accepted) - IntroSeconds);
            // A match found while the one before is still fading out starts its film from the first frame.
            introPlayer.Stop();
            finalePlayer.Stop();
            if (media && media.intro)
            {
                introPlayer.clip = media.intro;
                introPlayer.Prepare();
            }
            if (media && media.finale)
            {
                finalePlayer.clip = media.finale;
                finalePlayer.Prepare();
            }
            voice.volume = SettingsRuntime.EffectsVolume;
            MusicHold.Hold(this); musicHeld = true;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        static bool Approved()
        {
            if (PreviewSource != null) return PreviewApproved;
            var app = MultiplayerApp.Instance;
            return app && app.ReadyCheckApproved;
        }
        /// <summary>Preview only: the ready check ended because everyone accepted.</summary>
        public static bool PreviewApproved;

        /// <summary>
        /// The ready check ended. After a finale the screen stays dark until the loading screen covers it or the scene
        /// changes (or the connection gave up); otherwise it fades.
        /// </summary>
        void Close()
        {
            if (allReadyAt >= 0)
            {
                float since = Now() - allReadyAt;
                bool covered = SceneLoading.IsBlocking || SceneManager.GetActiveScene() != shownScene;
                if (since < L.Dark || !covered && Approved() && since < 50) { Tick(); return; }
                Hide();
                return;
            }
            if (allReadyAt < 0)
            {
                if (!closing) { closing = true; closeAt = Now(); }
                float a = 1 - Mathf.Clamp01((Now() - closeAt) / .3f);
                group.alpha = a;
                if (a > 0) return;
            }
            Hide();
        }

        void Hide()
        {
            visible = closing = false;
            if (root) root.SetActive(false);
            if (introPlayer) introPlayer.Stop();
            if (finalePlayer) finalePlayer.Stop();
            if (voice) voice.Stop();
            MusicHold.Release(this);
            Resume();
        }

        void OnDisable() { if (visible) Hide(); }

        void OnDestroy()
        {
            SettingsRuntime.AudioLevelsChanged -= Levels;
            MusicHold.Release(this);
            Resume();
        }

        /// <summary>
        /// While the film covers the screen the 3D scene behind is not drawn: the court and lobby wait. A camera that draws
        /// nothing keeps the Editor from showing "No cameras rendering".
        /// </summary>
        void Suspend()
        {
            if (suspended) return;
            var main = Camera.main;
            if (main && main.enabled) { suspended = main; main.enabled = false; }
            if (!backdrop)
            {
                var host = new GameObject("Ready Check Backdrop Camera", typeof(Camera));
                host.transform.SetParent(transform, false);
                backdrop = host.GetComponent<Camera>();
                backdrop.cullingMask = 0;
                backdrop.clearFlags = CameraClearFlags.SolidColor;
                backdrop.backgroundColor = Color.black;
                backdrop.depth = -100;
                backdrop.allowHDR = backdrop.allowMSAA = false;
            }
            backdrop.enabled = true;
        }

        void Resume()
        {
            if (backdrop) backdrop.enabled = false;
            if (suspended) suspended.enabled = true;
            suspended = null;
        }

        /// <summary>Seconds of the intro film: its own clock once the first frame shows, the wall clock before or without it.</summary>
        float Now()
        {
            if (filmAt >= 0) return (float)(Time.unscaledTimeAsDouble - filmAt);
            return 0;
        }

        // ------------------------------------------------------------------------------------------ per frame
        void Tick()
        {
            double now = Time.unscaledTimeAsDouble;
            if (!filmStarted)
            {
                bool ready = introPlayer.clip && introPlayer.isPrepared;
                // A film that cannot start in time is left out; the interface keeps its rhythm on the wall clock.
                if (ready || now - shownAt > .8 || !introPlayer.clip)
                {
                    filmStarted = true;
                    filmAt = now;
                    if (ready)
                    {
                        introPlayer.Play();
                        film.texture = introPlayer.texture;
                        film.color = Color.white;
                    }
                    if (media && media.introSound) voice.PlayOneShot(media.introSound);
                }
                // Until then every piece waits out of sight at its first pose; the screen is black.
            }
            if (filmStarted) Suspend();
            if (!film.texture && introPlayer.texture) { film.texture = introPlayer.texture; film.color = Color.white; }
            float t = filmStarted ? Now() : 0;
            // The film holds three rounds of the waiting loop; a longer confirmation goes round the loop again.
            if (filmStarted && introPlayer.isPlaying && introPlayer.time > L.FilmSeconds - .1f) introPlayer.time = L.Intro;
            Cover(film); Cover(finaleFilm);

            var s = snapshot;
            int key = SeatKey(s);
            if (key != seatKey) { seatKey = key; Seat(s); }
            if (s.AllReady && allReadyAt < 0) StartFinale(t);

            float lv = L.Leaving(t, allReadyAt);
            var shake = L.Shake(t, offset) * Q;
            windowRect.anchoredPosition = shake;

            // title
            float tt = t - offset;
            float sc = L.TitleScale(tt);
            title.localScale = modeTape.localScale = new Vector3(sc, sc, 1);
            Fade(titleInk, titleBase, L.TitleAlpha(tt));
            title.anchoredPosition = titleRest + new Vector2(0, L.TitleLeave * Q * lv);
            modeTape.anchoredPosition = modeRest + new Vector2(0, L.TitleLeave * Q * lv);

            // cards
            foreach (var c in cards) Place(c, t, lv);

            // clock, count, hint and buttons rise from below
            float away = L.RiseAway(tt, L.Clock);
            float drop = (L.BottomFrom * away + L.BottomLeave * lv) * Q;
            // Pieces stay switched on and wait below the screen, so nothing is rebuilt while the film plays.
            Move(clock, ClockRest, drop); Move(count, CountRest, drop); Move(countLit, CountRest, drop); Move(hintBand, BandRest, drop); Move((RectTransform)hint.transform, HintRest, drop);
            float bottomAway = L.RiseAway(tt, L.Buttons);
            float bdrop = (400 * bottomAway + L.BottomLeave * lv) * Q;
            bool controls = tt >= L.Buttons;
            Clock(s, t);
            Buttons(s, controls, bdrop);
            if (controls && !controlsShown)
            {
                controlsShown = true;
                UiCues.Appear(clock);
                if (EventSystem.current && !s.accepted && accept.gameObject.activeInHierarchy) EventSystem.current.SetSelectedGameObject(accept.gameObject);
            }
            // pieces arriving sound like cards being dealt
            Cue(tt, L.Title, title); Cue(tt, L.Clock, clock);

            // The lobby music steps aside for the trailer cut and comes back while everyone decides.
            if (musicHeld && allReadyAt < 0 && t > IntroSeconds + .3f) { musicHeld = false; MusicHold.Release(this); }
            Finale(t);
        }
        bool musicHeld, goSounded;

        Vector2 ClockRest, CountRest, BandRest, HintRest, AcceptRest, CancelRest, AcceptedRest;
        readonly Dictionary<RectTransform, Vector2> seatRest = new Dictionary<RectTransform, Vector2>();
        bool rested;
        /// <summary>
        /// Remember where the prefab draws every moving piece: once, before anything has moved. The overlay lives as long as
        /// the app and leaves its pieces outside the screen, so a place read later could be one nobody can see.
        /// </summary>
        void Rest()
        {
            if (rested) return;
            rested = true;
            ClockRest = clock.anchoredPosition; CountRest = count.anchoredPosition; BandRest = hintBand.anchoredPosition; HintRest = ((RectTransform)hint.transform).anchoredPosition;
            AcceptRest = ((RectTransform)accept.transform).anchoredPosition; CancelRest = ((RectTransform)cancel.transform).anchoredPosition; AcceptedRest = ((RectTransform)accepted.transform).anchoredPosition;
            titleRest = title.anchoredPosition; modeRest = modeTape.anchoredPosition;
            foreach (var (holder, seats) in new[] { ("Singles", 2), ("Doubles", 4) })
                for (int n = 1; n <= seats; n++)
                {
                    var seat = (RectTransform)window.Part(holder).Part("Seat " + n).transform;
                    seatRest[seat] = seat.anchoredPosition;
                }
        }
        Vector2 titleRest, modeRest;
        static Graphic[] Merge(Graphic[] a, Graphic[] b) { var r = new Graphic[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }
        static Color[] Colors(Graphic[] g) { var c = new Color[g.Length]; for (int i = 0; i < g.Length; i++) c[i] = g[i].color; return c; }
        static void Fade(Graphic[] g, Color[] rest, float a)
        {
            for (int i = 0; i < g.Length; i++) { var c = rest[i]; c.a *= a; if (g[i].color != c) g[i].color = c; }
        }

        float lastCueT = -1;
        void Cue(float t, float at, Component piece)
        {
            if (lastCueT < at && t >= at) UiCues.Appear(piece);
        }
        void LateUpdate() { if (visible) lastCueT = Now() - offset; }

        static void Move(RectTransform r, Vector2 rest, float down) => r.anchoredPosition = rest - new Vector2(0, down);
        static void SetActive(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        /// <summary>Fill the film image like a cover: no bars, centre kept.</summary>
        static void Cover(RawImage image)
        {
            if (!image.texture) return;
            float source = image.texture.width / (float)Mathf.Max(1, image.texture.height), target = Screen.width / (float)Mathf.Max(1, Screen.height);
            var r = target > source ? new Rect(0, (1 - source / target) * .5f, 1, source / target) : new Rect((1 - target / source) * .5f, 0, target / source, 1);
            if (image.uvRect != r) image.uvRect = r;
        }

        // ------------------------------------------------------------------------------------------ seats
        void Seat(ReadyCheckSnapshot s)
        {
            Rest();
            cards.Clear();
            Arrange(s.seats, s.localId, left, right);
            bool doubles = s.mode == PlayMode.Doubles || left.Count > 1 || right.Count > 1;
            var singles = window.Part("Singles"); var pairs = window.Part("Doubles");
            singles.gameObject.SetActive(!doubles); pairs.gameObject.SetActive(doubles);
            mode.text = doubles ? "GHÉP TRẬN ĐẤU ĐÔI 2V2" : "XẾP HẠNG ĐẤU ĐƠN 1V1";
            var holder = doubles ? pairs : singles;
            int n = 1;
            for (int side = 0; side < 2; side++)
            {
                var list = side == 0 ? left : right;
                for (int i = 0; i < (doubles ? 2 : 1); i++, n++)
                {
                    var parts = holder.Part("Seat " + n);
                    var seat = i < list.Count ? list[i] : null;
                    parts.gameObject.SetActive(seat != null);
                    if (seat == null) continue;
                    var c = new Card { parts = parts, rect = (RectTransform)parts.transform, side = side == 0 ? -1 : 1, id = seat.id };
                    c.rest = seatRest[c.rect];
                    c.arrive = (side == 0 ? L.Mine : L.Theirs) + i * L.Pair;
                    bool own = seat.id == s.localId;
                    parts.Text("Name", seat.name + (own ? " (BẠN)" : ""));
                    parts.Text("Elo", $"{seat.elo:N0} Elo");
                    parts.Show("Portrait", own);
                    parts.Show("Avatar", !own);
                    if (own && media) parts.Picture("Portrait").sprite = seat.gender == "Female" ? media.femalePortrait : media.malePortrait;
                    if (!own) ScreenUiTheme.Avatar(parts.Find("Avatar"), seat.name);
                    var mate = parts.Find("Mate Tape");
                    if (mate) mate.gameObject.SetActive(!own);
                    // Bots and those who accepted before the screen opened arrive already turned over.
                    c.shownReady = seat.ready;
                    c.readyAt = seat.ready ? -99 : -1;
                    Face(c, seat.ready);
                    cards.Add(c);
                }
            }
        }

        static void Face(Card c, bool ready)
        {
            c.parts.Show("Frame Lit", ready);
            c.parts.Show("Ready Tape", ready);
            c.parts.Show("Wait Tape", !ready);
        }

        void Place(Card c, float t, float lv)
        {
            var seat = Find(snapshot, c.id);
            if (seat != null && seat.ready && c.readyAt == -1) c.readyAt = t;
            float tt = t - offset;
            float away = L.CardAway(tt, c.arrive);
            if (!c.parts.gameObject.activeSelf) return;
            float width = c.readyAt >= 0 ? L.FlipWidth(t, c.readyAt) : 1;
            bool face = c.readyAt == -99 || c.readyAt >= 0 && L.Flipped(t, c.readyAt);
            if (face != c.shownReady)
            {
                c.shownReady = face;
                Face(c, face);
                if (face) UiCues.Appear(c.parts);
            }
            float pop = c.readyAt >= 0 ? L.FlipPop(t, c.readyAt) : 1;
            c.rect.localScale = new Vector3(width * pop, (1 + .03f * (1 - width)) * pop, 1);
            c.rect.anchoredPosition = c.rest + new Vector2(c.side * (L.CardFrom * away + L.CardLeave * lv) * Q, 0);
            if (lastCueT < c.arrive && tt >= c.arrive) UiCues.Appear(c.parts);
        }

        static ReadyCheckSeat Find(ReadyCheckSnapshot s, string id)
        {
            foreach (var seat in s.seats) if (seat.id == id) return seat;
            return null;
        }

        /// <summary>Changes only when the line-up changes (no per-frame allocation).</summary>
        static int SeatKey(ReadyCheckSnapshot s)
        {
            if (s.seats.Count == 0) return 0;
            unchecked
            {
                int h = 17 * 31 + (int)s.mode;
                h = h * 31 + s.localId.GetHashCode();
                foreach (var seat in s.seats) h = (h * 31 + seat.id.GetHashCode()) * 31 + seat.team;
                return h == 0 ? 1 : h;
            }
        }

        // ------------------------------------------------------------------------------------------ clock and buttons
        void Clock(ReadyCheckSnapshot s, float t)
        {
            float visibleSeconds = VisibleSeconds(s.seconds, s.totalSeconds);
            int second = Mathf.Max(0, Mathf.CeilToInt(visibleSeconds));
            bool urgent = !s.accepted && !s.AllReady && second <= 3;
            if (second != shownSecond)
            {
                if (shownSecond >= 0) digitChangedAt = t;
                bool tensChange = shownSecond < 0 || second / 10 != shownSecond / 10;
                shownSecond = second;
                tens.text = (second / 10 % 10).ToString();
                ones.text = (second % 10).ToString();
                tens.color = ones.color = urgent ? ScreenUiTheme.Coral : ScreenUiTheme.Ink;
                tensTurns = tensChange;
            }
            float h = L.DigitHeight(t - digitChangedAt);
            onesCard.localScale = new Vector3(1, h, 1);
            tensCard.localScale = new Vector3(1, tensTurns ? h : 1, 1);
            int ready = s.ReadyCount, total = s.seats.Count, key = ready * 64 + total;
            if (key != shownCount)
            {
                shownCount = key;
                bool all = total > 0 && ready == total;
                countText.text = countLitText.text = $"{ready}/{total} SẴN SÀNG";
                SetActive(count, !all); SetActive(countLit, all);
            }
            int hk = second * 16 + (s.accepted ? 1 : 0) + (s.busy ? 2 : 0) + (s.canAccept ? 4 : 0) + (s.AllReady ? 8 : 0);
            if (hk != shownHint)
            {
                shownHint = hk;
                hint.text = HintText(visibleSeconds, s.accepted, s.busy, s.canAccept, s.AllReady);
                hint.color = s.AllReady ? ScreenUiTheme.Gold : urgent ? ScreenUiTheme.SoftCoral : ScreenUiTheme.Text;
            }
        }
        bool tensTurns;

        void Buttons(ReadyCheckSnapshot s, bool controls, float drop)
        {
            var a = (RectTransform)accept.transform; var c = (RectTransform)cancel.transform; var d = (RectTransform)accepted.transform;
            Move(a, AcceptRest, drop); Move(c, CancelRest, drop); Move(d, AcceptedRest, drop);
            SetActive(a, !s.accepted); SetActive(c, !s.accepted); SetActive(d, s.accepted);
            bool canAccept = controls && s.canAccept;
            if (accept.interactable != canAccept) accept.interactable = canAccept;
            bool canCancel = controls && !s.busy && !s.accepted;
            if (cancel.interactable != canCancel) cancel.interactable = canCancel;
        }

        // ------------------------------------------------------------------------------------------ finale
        void StartFinale(float t)
        {
            allReadyAt = t;
            if (finalePlayer.clip && finalePlayer.isPrepared) { finalePlayer.Play(); finaleStarted = true; }
            if (media && media.finaleSound) voice.PlayOneShot(media.finaleSound);
            MusicHold.Hold(this); musicHeld = true;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        void Finale(float t)
        {
            if (allReadyAt < 0) return;
            if (!finaleStarted && finalePlayer.clip && finalePlayer.isPrepared) { finalePlayer.Play(); finaleStarted = true; }
            if (finaleStarted && finalePlayer.texture)
            {
                if (finaleShownAt < 0 && finalePlayer.frame > 0) finaleShownAt = t;
                finaleFilm.texture = finalePlayer.texture;
                float k = finaleShownAt < 0 ? 0 : Mathf.Clamp01((t - finaleShownAt) / .2f);
                finaleFilm.color = new Color(1, 1, 1, L.Smooth(k));
            }
            bool goIn = t >= allReadyAt + L.GoAt;
            if (goIn && !goSounded) { goSounded = true; UiCues.Appear(go); }
            if (goIn)
            {
                float sc = L.GoScale(t, allReadyAt); go.localScale = new Vector3(sc, sc, 1);
                Fade(goInk, goBase, L.GoAlpha(t, allReadyAt));
            }
            float white = L.FlashWhite(t, allReadyAt), dark = L.FlashDark(t, allReadyAt);
            var ink = new Color(.055f, .11f, .125f);
            flash.color = dark > 0 ? Color.Lerp(new Color(1, .985f, .925f, white), new Color(ink.r, ink.g, ink.b, 1), dark) : new Color(1, .985f, .925f, white);
        }
    }
}
