// Mục đích tệp: dựng khung menu chính và điều phối các khu vực giao diện ở sảnh.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Progression;
using PickleVerse.Settings;
using PickleVerse.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PickleVerse.FrontEnd
{
    [DefaultExecutionOrder(100)]
    public sealed class HomeMenuShell : MonoBehaviour
    {
        public LobbyUiTheme theme;
        public RectTransform safe, profile, wallet, nav, play, drawerHandle, character;
        public RectTransform paddle, ball;
        public UnityEngine.UI.Image flash;
        public TMP_Text playTitle, playHint;
        public UnityEngine.UI.Button playButton;
        public UnityEngine.UI.GridLayoutGroup navigation;
        [Tooltip("Net tape with the names of the dock buttons, drawn in front of the paddles.")]
        public RectTransform dockTape;
        public ServeButton serve;
        public bool IsPlayingAnimation => playing;
        public float AnimationTime => animationTime;
#if UNITY_EDITOR
        [System.NonSerialized] public float editorPreviewDpi;
#endif
        public float Dpi
        {
            get
            {
#if UNITY_EDITOR
                if(editorPreviewDpi>0)return editorPreviewDpi;
#endif
                return Screen.dpi;
            }
        }
        bool playing;
        float animationTime;
        Vector2 lastSize, basePaddle, baseBall, ballContactOffset;
        bool lastTouch, lastPortrait;
        int lastTiles;
        float lastDpi;
        UnityEngine.UI.CanvasScaler scaler;
        Canvas canvas;
        HomeLobbyPresentation home;
        PickleVerse.Audio.MusicUI music;
        bool portraitView;
        public UnityEngine.UI.Button membershipButton;
#if !UNITY_SERVER
        TMP_Text membershipLabel;
#endif
        /// <summary>Initialize the home menu shell when Unity loads the component and resolve its Unity component references.</summary>
        void Awake()
        {
            canvas = GetComponent<Canvas>();
            scaler = GetComponent<UnityEngine.UI.CanvasScaler>();
            home = FindAnyObjectByType<HomeLobbyPresentation>();
#if !UNITY_SERVER
            if (membershipButton)
            {
                membershipLabel = membershipButton.GetComponentInChildren<TMP_Text>(true);
                membershipButton.onClick.AddListener(() => MembershipPanel.Show());
            }
#endif
            if (!serve)
            {
                paddle.localScale = Vector3.one;
                basePaddle = paddle.anchoredPosition;
                baseBall = ball.anchoredPosition;
            }
            ApplyLayout(true);
        }
        void Start()
        {
            foreach (var button in nav.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
            UiInteractionVfx.BindNavigation(this, profile.GetComponent<UnityEngine.UI.Button>());
            UiInteractionVfx.BindNavigation(this, drawerHandle.GetComponent<UnityEngine.UI.Button>());
            foreach (var button in character.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                UiInteractionVfx.BindNavigation(this, button);
#if !UNITY_SERVER
            UiInteractionVfx.BindNavigation(this, membershipButton);
#endif
        }

        /// <summary>Update the home menu shell after the frame's regular updates and apply the layout.</summary>
        void LateUpdate()
        {
            ApplyLayout(false);
            bool portrait = Screen.height > Screen.width;
            if (home && (portrait || portraitView))
            {
                home.RefreshView();
                var actor = home.IsMaleSelected ? home.maleVisual : home.femaleVisual;
                if (portrait && actor && home.lobbyCamera)
                    home.lobbyCamera.transform.LookAt(actor.position + Vector3.up * .9f);
            }
            portraitView = portrait;
            if (playing)
                AdvancePlay(UiInteractionVfx.AnimationStep);
        }
        /// <summary>Activate the home menu shell when Unity enables the component and update the menu layout requested.</summary>
        void OnEnable()
        {
            ProgressionRuntime.Instance?.DiscoverMembership();
            PickleVerse.Audio.MusicUI.MenuLayoutRequested += ArrangeMusicWidget;
            if (!music)
                music = FindAnyObjectByType<PickleVerse.Audio.MusicUI>(FindObjectsInactive.Include);
            if (music)
                ArrangeMusicWidget(music);
        }
        /// <summary>Deactivate the home menu shell when Unity disables the component and reset the play.</summary>
        void OnDisable()
        {
            PickleVerse.Audio.MusicUI.MenuLayoutRequested -= ArrangeMusicWidget;
            ResetPlay();
        }
        /// <summary>Play the home menu shell.</summary>
        public void Play()
        {
            if (playing || FrontEndModalInput.IsOpen || SettingsOverlay.IsOpen || SettingsOverlay.Loading || LobbyNavigation.IsBusy)
                return;
            playing = true;
            animationTime = 0;
            playButton.interactable = false;
            if (serve)
                serve.Serve();
        }
        /// <summary>Advance the play.</summary>
        public void AdvancePlay(float dt)
        {
            if (!playing)
                return;
            animationTime += dt;
            if (serve)
            {
                if (animationTime >= ServeButton.ServeTime)
                    LeaveLobby();
                return;
            }
            paddle.localRotation = Quaternion.Euler(0, 0, theme.paddleAngle.Evaluate(animationTime) - theme.paddleAngle.Evaluate(0));
            paddle.anchoredPosition = basePaddle + Vector2.right * (theme.paddleX.Evaluate(animationTime) * play.rect.width);
            float travel = play.rect.width * .38f;
            float approach = Mathf.SmoothStep(0, 1, animationTime / Mathf.Max(.01f, theme.impactTime));
            ball.anchoredPosition = baseBall + ballContactOffset * approach + new Vector2(theme.ballX.Evaluate(animationTime) * travel, theme.ballY.Evaluate(animationTime) * travel);
            float hit = Mathf.Clamp01((animationTime - theme.impactTime) / .15f);
            var tint = flash.color;
            tint.a = animationTime < theme.impactTime ? 0 : Mathf.Sin(hit * Mathf.PI) * .9f;
            flash.color = tint;
            flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(.4f, 1.15f, hit);
            if (animationTime >= theme.strikeDuration)
                LeaveLobby();
        }
        /// <summary>Open the next screen once the ball is on its way.</summary>
        void LeaveLobby()
        {
            playing = false;
            if (playButton)
                playButton.interactable = true;
            if (!serve)
                ResetPlay();
            if (ProgressionRuntime.Instance?.IsOffline == true)
                LobbyNavigation.OpenTraining();
            else
                LobbyNavigation.OpenModes();
        }
        /// <summary>Reset the play.</summary>
        void ResetPlay()
        {
            playing = false;
            animationTime = 0;
            if (playButton)
                playButton.interactable = true;
            if (serve)
                return;
            if (paddle)
            {
                paddle.anchoredPosition = basePaddle;
                paddle.localRotation = Quaternion.identity;
            }
            if (ball)
                ball.anchoredPosition = baseBall;
            if (flash)
            {
                var c = flash.color;
                c.a = 0;
                flash.color = c;
            }
        }
        /// <summary>Width of one paddle in the dock, in canvas units.</summary>
        const float DockTile = 82.7f;
        /// <summary>Return the dp units for home menu shell.</summary>
        public static float DpUnits(float dpi, float pixelHeight, float canvasScale)
        {
            return (dpi >= 100 && dpi <= 1000 ? dpi / 160f : pixelHeight / 360f) / Mathf.Max(.01f, canvasScale);
        }
        /// <summary>Lay out the lobby controls for the current screen size and input mode.</summary>
        void ApplyLayout(bool force)
        {
            if (!safe || Screen.width <= 0 || Screen.height <= 0)
                return;
            bool portrait = Screen.height > Screen.width;
            if (scaler && !Mathf.Approximately(scaler.matchWidthOrHeight, portrait ? 0 : 1))
                scaler.matchWidthOrHeight = portrait ? 0 : 1;
#if !UNITY_SERVER
            bool showMembership = membershipButton && ProgressionRuntime.Instance?.IsAuthenticated == true;
            if (membershipButton && membershipButton.gameObject.activeSelf != showMembership)
            {
                membershipButton.gameObject.SetActive(showMembership);
                force = true;
            }
            if (showMembership && membershipLabel)
                membershipLabel.text = ProgressionRuntime.Instance.HasMembership ? "Thành viên" : "Mua thành viên";
#endif
            Vector2 size = safe.rect.size;
            bool touch = Application.isMobilePlatform || Touchscreen.current != null;
            // Lay out the tiles that are visible.
            int tiles = 0;
            for (int i = 0; i < nav.childCount; i++)
                if (nav.GetChild(i).gameObject.activeSelf)
                    tiles++;
            tiles = Mathf.Max(1, tiles);
            if (!force && size == lastSize && touch == lastTouch && portrait == lastPortrait && lastDpi == Dpi && tiles == lastTiles)
                return;
            lastTiles = tiles;
            lastSize = size;
            lastTouch = touch;
            lastPortrait = portrait;
            lastDpi = Dpi;
            // Sizes are the Blender layout (1920 x 1080) in this canvas' 1280 x 720 units. Below 1080 pixels of
            // height the dock grows a little so its names stay readable.
            float scale = Mathf.Min(1f, Mathf.Min(size.y / 720f, size.x / 1000f));
            float target = touch ? Mathf.Clamp(44 * DpUnits(Dpi, Mathf.Min(Screen.width, Screen.height), canvas.scaleFactor), 58, 80) : 58;
            float playWidth = 417 * scale;
            float room = Mathf.Max(200, size.x - playWidth - 12 * scale);
            float tile = DockTile * scale * Mathf.Clamp(1080f / Mathf.Max(1, canvas.pixelRect.height), 1, 1.2f);
            tile = Mathf.Min(tile, room / (tiles + 1.4f));
            float dock = tile / DockTile;
            Place(nav, Vector2.right, Vector2.right, new Vector2(-12 * dock, 0), new Vector2(tile * tiles, 117 * dock));
            navigation.constraintCount = tiles;
            navigation.spacing = Vector2.zero;
            navigation.cellSize = new Vector2(DockTile, 117);
            nav.sizeDelta = new Vector2(DockTile * tiles, 117);
            nav.localScale = Vector3.one * dock;
            if (dockTape)
            {
                Place(dockTape, Vector2.right, Vector2.right, Vector2.zero, new Vector2(DockTile * tiles + 12, 60));
                dockTape.localScale = Vector3.one * dock;
            }
            Place(profile, Vector2.up, Vector2.up, Vector2.zero, new Vector2(287, 87));
            profile.localScale = Vector3.one * scale;
            Place(wallet, Vector2.one, Vector2.one, Vector2.zero, new Vector2(306, 60));
            wallet.localScale = Vector3.one * scale;
#if !UNITY_SERVER
            if (showMembership)
            {
                Vector2 top = new Vector2(.5f, 1);
                var banner = (RectTransform)membershipButton.transform;
                Place(banner, top, top, Vector2.zero, new Vector2(230, 70));
                banner.localScale = Vector3.one * scale;
            }
#endif
            Place(play, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(417, 140));
            play.localScale = Vector3.one * scale;
            float side = Mathf.Max(1, target / 66) * scale;
            Place(drawerHandle, new Vector2(0, .607f), new Vector2(0, .5f), Vector2.zero, new Vector2(66, 70));
            drawerHandle.localScale = Vector3.one * side;
            if (character)
            {
                Place(character, new Vector2(1, .558f), new Vector2(1, .5f), Vector2.zero, new Vector2(66, 141));
                character.localScale = Vector3.one * side;
            }
            if (music)
                ArrangeMusicWidget(music);
        }
        /// <summary>Process arrange music widget and update the music.</summary>
        public void ArrangeMusicWidget(PickleVerse.Audio.MusicUI widget)
        {
            music = widget;
            if (!widget || !widget.mini || !widget.safeArea || !nav || nav.rect.height <= 0)
                return;
            // The persistent music canvas and lobby can use different CanvasScaler settings.
            var area = widget.safeArea;
            var corner = area.InverseTransformPoint(nav.TransformPoint(nav.rect.min));
            var right = area.InverseTransformPoint(nav.TransformPoint(nav.rect.max));
            // The music paddle is the first one of the dock, with the net post beside it; the tape continues without a seam.
            float height = right.y - corner.y;
            Place(widget.mini, Vector2.zero, Vector2.right, (Vector2)corner - area.rect.min, new Vector2(104.4f, 117));
            widget.mini.localScale = Vector3.one * (height / 117);
        }
        /// <summary>Place the r.</summary>
        static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.sizeDelta = size;
            r.anchoredPosition = position;
        }
    }
}

