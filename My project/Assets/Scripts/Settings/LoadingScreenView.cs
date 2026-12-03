// Mục đích tệp: thành phần Loading màn hình khung nhìn.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PickleVerse.Settings
{
    public sealed class LoadingScreenView : MonoBehaviour
    {
        public CanvasGroup group;
        public RawImage artwork, nextArtwork;
        public Texture2D[] pictures;
        public VideoClip[] movies;
        public string[] pictureCaptions;
        public TMP_Text destination, status, percentage, caption, tip;
        public RectTransform track, fill, ball;
        public RawImage ballImage;
        public Texture2D[] ballFrames;
        public float DisplayedProgress { get; private set; }
        public float TargetProgress { get; private set; }
        float age, changeTime; int picture, shownPercent = -1, shownBall = -1;
        int lastWidth, lastHeight;
        static int nextPicture;
        CinematicArtwork currentMotion, nextMotion;
        bool preparingNext;
        float fadeAge = -1;
        /// <summary>Initialize the loading screen view when Unity loads the component and retain it across scene changes.</summary>
        void Awake()
        {
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
                SceneLoading.Attach(this);
            }
        }
        /// <summary>Begin the scene.</summary>
        public void Begin(string scene)
        {
            age = changeTime = 0;
            DisplayedProgress = TargetProgress = 0;
            shownPercent = shownBall = -1;
            group.alpha = 1;
            destination.text = scene == "Menu" ? "SẢNH PICKLEVERSE" : scene == "Replay" ? "XEM LẠI TRẬN ĐẤU" : scene == "BotMatch" ? "ĐẤU VỚI MÁY" : scene == "Training" ? "HỌC VIỆN PICKLEVERSE" : scene == "Tutorial" ? "LÀM QUEN SÂN ĐẤU" : "ĐẤU TRỰC TUYẾN";
            tip.text = scene == "Menu" ? "Hành trình của bạn. Sân đấu của bạn." : scene == "MultiplayerCourt" ? "Một đội hình. Cùng nhịp đấu." : "Giữ nhịp di chuyển. Đón bóng. Tỏa sáng.";
            picture = pictures.Length > 0 ? nextPicture++ % pictures.Length : 0;
            currentMotion = artwork.GetComponent<CinematicArtwork>();
            nextMotion = nextArtwork.GetComponent<CinematicArtwork>();
            KeepArtworkBehindContent();
            preparingNext = false;
            fadeAge = -1;
            if (nextMotion) nextMotion.Stop();
            PlayArtwork(artwork, currentMotion, picture);
            artwork.color = Color.white;
            if (caption && pictureCaptions.Length > picture)
                caption.text = pictureCaptions[picture];
            nextArtwork.color = new Color(1, 1, 1, 0);
            UpdateLayout();
            RenderProgress();
        }
        /// <summary>Set the progress.</summary>
        public void SetProgress(float value, string message)
        {
            TargetProgress = Mathf.Max(TargetProgress, Mathf.Clamp01(value));
            if (status.text != message)
                status.text = message;
        }
        /// <summary>Update the loading screen view once per rendered frame and stop the active operation.</summary>
        void Update()
        {
            age += Time.unscaledDeltaTime;
            changeTime += Time.unscaledDeltaTime;
            DisplayedProgress = Mathf.MoveTowards(DisplayedProgress, TargetProgress, Time.unscaledDeltaTime * .65f);
            RenderProgress();
            if (Screen.width != lastWidth || Screen.height != lastHeight)
                UpdateLayout();
            if (pictures.Length < 2 || changeTime < 6)
                return;
            int next = (picture + 1) % pictures.Length;
            if (!preparingNext)
            {
                preparingNext = true;
                nextArtwork.transform.SetSiblingIndex(artwork.transform.GetSiblingIndex() + 1);
                PlayArtwork(nextArtwork, nextMotion, next);
            }
            if (changeTime < 7 || (nextMotion && !nextMotion.IsReady && !nextMotion.Failed))
                return;
            if (fadeAge < 0) fadeAge = age;
            float weight = Mathf.Clamp01((age - fadeAge) / .85f);
            nextArtwork.color = new Color(1, 1, 1, weight);
            if (weight >= 1)
            {
                picture = next;
                artwork.color = new Color(1, 1, 1, 0);
                if (currentMotion) currentMotion.Stop();
                (artwork, nextArtwork) = (nextArtwork, artwork);
                (currentMotion, nextMotion) = (nextMotion, currentMotion);
                preparingNext = false;
                fadeAge = -1;
                changeTime = 0;
                if (caption && pictureCaptions.Length > picture)
                    caption.text = pictureCaptions[picture];
            }
        }
        /// <summary>Keep the loading artwork underneath its foreground controls.</summary>
        void KeepArtworkBehindContent()
        {
            var parent = artwork.rectTransform.parent;
            if (parent == nextArtwork.rectTransform.parent && parent.name == "LoadingArtwork")
                return;
            var layer = new GameObject("LoadingArtwork", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            layer.SetAsFirstSibling();
            artwork.rectTransform.SetParent(layer, false);
            nextArtwork.rectTransform.SetParent(layer, false);
        }
        /// <summary>Play the artwork.</summary>
        void PlayArtwork(RawImage image, CinematicArtwork motion, int index)
        {
            var poster = pictures.Length > index ? pictures[index] : null;
            bool rendering = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            if (motion) motion.Play(rendering && movies != null && movies.Length > index ? movies[index] : null, poster);
            else image.texture = poster;
            Crop(image);
        }
        /// <summary>Render the progress.</summary>
        void RenderProgress()
        {
            int number = TargetProgress >= 1 && DisplayedProgress >= .9999f ? 100 : Mathf.Min(99, Mathf.FloorToInt(DisplayedProgress * 100));
            if (number != shownPercent)
            {
                percentage.SetText("{0:0}%", number);
                shownPercent = number;
            }
            fill.anchorMax = new Vector2(DisplayedProgress, 1);
            float width = track.rect.width;
            ball.anchoredPosition = new Vector2(width * DisplayedProgress, 0);
            if (ballFrames.Length > 0)
            {
                int frame = Mathf.FloorToInt(width * DisplayedProgress / (Mathf.PI * ball.rect.height) * ballFrames.Length) % ballFrames.Length;
                if (frame != shownBall)
                {
                    ballImage.texture = ballFrames[frame];
                    shownBall = frame;
                }
            }
        }
        /// <summary>Update the layout.</summary>
        void UpdateLayout()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            Crop(artwork);
            Crop(nextArtwork);
        }
        /// <summary>Update the uv rect for loading screen view.</summary>
        static void Crop(RawImage image)
        {
            if (!image || !image.texture)
                return;
            float source = (float)image.texture.width / image.texture.height, target = (float)Screen.width / Mathf.Max(1, Screen.height);
            image.uvRect = target > source ? new Rect(0, (1 - source / target) * .5f, 1, source / target) : new Rect((1 - target / source) * .5f, 0, target / source, 1);
        }
    }
}
