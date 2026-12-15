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
        public OfflineSocialMenu social;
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
            var progression = GetComponent<PlayerProgressionMenu>();
            if (progression && progression.editButton)
                progression.editButton.gameObject.SetActive(false);
            // Keep the reference pose stable during hover/focus; the card still
            // responds with its accent/shine and the paddle keeps its strike.
            var feedback = playButton.GetComponent<LobbyUiFeedback>();
            if (feedback && feedback.symbol == paddle)
                feedback.symbol = null;
            paddle.localScale = Vector3.one;
            basePaddle = paddle.anchoredPosition;
            baseBall = ball.anchoredPosition;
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
        }
        /// <summary>Advance the play.</summary>
        public void AdvancePlay(float dt)
        {
            if (!playing)
                return;
            animationTime += dt;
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
            {
                ResetPlay();
                if (ProgressionRuntime.Instance?.IsOffline == true)
                    LobbyNavigation.OpenTraining();
                else
                    LobbyNavigation.OpenModes();
            }
        }
        /// <summary>Reset the play.</summary>
        void ResetPlay()
        {
            playing = false;
            animationTime = 0;
            if (playButton)
                playButton.interactable = true;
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
            // Tiles can be added at runtime (the signed-in "!" appeals tile), so lay out what is visible.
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
            // The bottom strip shares a baseline with the record on its own canvas.
            float scale = Mathf.Min(1f, Mathf.Min(size.y / 720f, size.x / 1000f));
            float target = touch ? Mathf.Clamp(44 * DpUnits(Dpi, Mathf.Min(Screen.width, Screen.height), canvas.scaleFactor), 58, 80) : 58;
            float height = 87 * scale;
            float gap = 2 * scale;
            float playWidth = 355 * scale;
            float navWidth = Mathf.Min(81 * tiles * scale, size.x - playWidth - 156 * scale);
            Place(nav, Vector2.right, Vector2.right, Vector2.zero, new Vector2(navWidth, height));
            navigation.constraintCount = tiles;
            navigation.spacing = new Vector2(gap, 0);
            navigation.cellSize = new Vector2((navWidth - (tiles - 1) * gap) / tiles, height);
            Place(profile, Vector2.up, Vector2.up, Vector2.zero, new Vector2(260, 72) * scale);
            Place(wallet, Vector2.one, Vector2.one, new Vector2(-7, -7) * scale, new Vector2(116, 59) * scale);
#if !UNITY_SERVER
            if (showMembership)
            {
                Vector2 top = new Vector2(.5f, 1);
                Place((RectTransform)membershipButton.transform, top, top, Vector2.zero, new Vector2(270 * scale, touch ? target : 44 * scale));
            }
#endif
            Place(play, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(playWidth, 134 * scale));
            float artwork = 136 * scale;
            Vector2 paddleAnchor = new Vector2(.225f, .51f);
            Vector2 ballAnchor = new Vector2(.385f, .78f);
            Place(paddle, paddleAnchor, Vector2.one * .5f, Vector2.zero, Vector2.one * artwork);
            Place(ball, ballAnchor, Vector2.one * .5f, Vector2.zero, Vector2.one * (artwork * .34f));
            // The ball approaches this contact point during the wind-up, then
            // follows the existing outgoing curve after the 0.15s strike.
            Vector2 contact = new Vector2(.42f, .30f) * (artwork / 2.2f);
            ballContactOffset = Vector2.Scale(paddleAnchor - ballAnchor, play.rect.size)
                + Vector2.right * (theme.paddleX.Evaluate(theme.impactTime) * playWidth) + contact;
            flash.rectTransform.anchorMin = flash.rectTransform.anchorMax = ballAnchor;
            flash.rectTransform.anchoredPosition = ballContactOffset;
            Place(drawerHandle, new Vector2(0, .58f), new Vector2(0, .5f), Vector2.zero, new Vector2(target, 118 * scale));
            if (character)
                Place(character, new Vector2(1, .54f), new Vector2(1, .5f), Vector2.zero, new Vector2(target, 2 * target));
            if (music)
                ArrangeMusicWidget(music);
            social?.ConfigureDrawerLayout();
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
            float height = right.y - corner.y;
            Place(widget.mini, Vector2.zero, Vector2.right, (Vector2)corner - area.rect.min - Vector2.right * (height * 2 / 87),
                new Vector2(height * 147 / 87, height));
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

