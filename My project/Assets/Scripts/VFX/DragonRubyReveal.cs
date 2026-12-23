// Mục đích tệp: màn trình diễn Dragon Ruby "Hỏa Long Xuất Thế" khi mở xem vợt (phim dựng trong Blender, nối liền sang vợt thật).
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Shop;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Video;

namespace PickleVerse.VFX
{
    /// <summary>
    /// "Hỏa Long Xuất Thế": lightning breaks the floor, the dragon climbs out of the ring of fire in a whirlwind, roars, and flies into a
    /// black paddle whose artwork burns in; fire fills the screen and burns away on the paddle in the grid room. The show is a film rendered
    /// in Blender (<see cref="FilmStage"/>), decoded by the video hardware, so its cost is one textured triangle. Its last shot stands exactly
    /// where the real camera and paddle stand: the film dissolves into them and the player can turn the paddle at once.
    /// The clock waits until the film's first picture is there; without a playable film the paddle is shown straight away.
    /// </summary>
    public sealed class DragonRubyReveal : SkinReveal
    {
        /// <summary>Timeline channels read from the data: the paddle's turn in the last shot.</summary>
        public static readonly string[] Channels = { "yaw" };
        /// <summary>Longest wait for the film (s), and how far the clock may run ahead of the picture shown (s).</summary>
        const float PrepareSeconds = 5, Lead = .1f;
        const float FilmAspect = 16f / 9f;
        static readonly int FilmTexId = Shader.PropertyToID("_FilmTex"), FitId = Shader.PropertyToID("_Fit"), AlphaId = Shader.PropertyToID("_Alpha");

        protected override string[] ChannelNames => Channels;
        protected override Gradient EmberColors => Plain();
        protected override Gradient PuffColors => Plain();

        VideoPlayer player;
        Renderer roomRenderer;
        Material material;
        RevealFilmPass pass;
        UniversalAdditionalCameraData cameraData;
        AntialiasingMode savedAntialiasing;
        bool savedPost, rolling, failed;
        double deadline;

        /// <summary>The film is on screen (alone or dissolving).</summary>
        internal bool FilmShown { get; private set; }
        /// <summary>Plays the film; null outside Play Mode.</summary>
        internal VideoPlayer Player => player;

        protected override void BuildActor()
        {
            material = Own(new Material(data.film.material));
            pass = new RevealFilmPass(material);
            player = null;
            if (!Application.isPlaying)
                return;
            player = Child("Film").AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.renderMode = VideoRenderMode.APIOnly;
            player.audioOutputMode = VideoAudioOutputMode.None;       // the sound is a cue of the reveal, at the effects volume
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            player.waitForFirstFrame = true;
            player.skipOnDrop = true;
            player.errorReceived += OnError;
        }

        void OnError(VideoPlayer source, string message)
        {
            failed = true;
            Debug.LogWarning("The Dragon Ruby film could not play; showing the paddle. " + message, this);
        }

        protected override void BeginActor()
        {
            roomRenderer = room ? room.GetComponent<Renderer>() : null;
            cameraData = preview.previewCamera.GetUniversalAdditionalCameraData();
            if (cameraData)
            {
                savedPost = cameraData.renderPostProcessing;
                savedAntialiasing = cameraData.antialiasing;
            }
            rolling = failed = false;
            if (!player)
                return;
            deadline = UnityEngine.Time.realtimeSinceStartupAsDouble + PrepareSeconds;
            player.clip = data.film.clip;
            if (player.clip)
            {
                player.Prepare();
                player.Play();                                       // starts as soon as it is prepared
            }
            else
                failed = true;
        }

        protected override bool Hold()
        {
            if (!player || rolling || failed)
                return false;
            if (player.isPrepared && player.frame >= 0 && player.texture)
            {
                rolling = true;
                material.SetTexture(FilmTexId, player.texture);
            }
            else if (UnityEngine.Time.realtimeSinceStartupAsDouble > deadline)
                OnError(player, "It was not ready in time.");
            return !rolling;
        }

        protected override bool Failed => failed;

        /// <summary>Sound and dissolve follow the picture on screen: never behind it, never more than <see cref="Lead"/> ahead.</summary>
        protected override float Clock(float time)
        {
            if (!player || !rolling || !player.isPlaying)
                return time;
            float shown = (float)player.time;
            return Mathf.Clamp(time, shown, shown + Lead);
        }

        bool Waiting => player && !rolling;

        protected override void StepActor(float dt)
        {
            // until the first picture is there: the empty room in the usual view
            bool film = !Waiting && t < data.film.fadeTo, blend = film && t >= data.film.fadeFrom;
            SetRoom(!film || blend);
            paddleVisible = !film && !Waiting || blend;
            ShowFilm(film);
            if (film)
            {
                material.SetVector(FitId, Fit(preview.previewCamera.aspect));
                material.SetFloat(AlphaId, blend ? 1 - Ease(data.film.fadeFrom, data.film.fadeTo, t) : 1);
            }
            else if (rolling && player && player.isPlaying)
                player.Stop();
        }

        /// <summary>The part of the picture that covers a screen of this aspect (scale around its centre): the screen is always filled.</summary>
        internal static Vector4 Fit(float aspect) => new Vector4(Mathf.Min(1, aspect / FilmAspect), Mathf.Min(1, FilmAspect / aspect), 0, 0);

        /// <summary>The room and its grading, or neither: the film is graded already and hides everything.</summary>
        void SetRoom(bool shown)
        {
            if (roomRenderer)
                roomRenderer.enabled = shown;
            if (!cameraData)
                return;
            cameraData.renderPostProcessing = shown && savedPost;
            cameraData.antialiasing = shown ? savedAntialiasing : AntialiasingMode.None;
        }

        void ShowFilm(bool on)
        {
            if (FilmShown == on)
                return;
            FilmShown = on;
            if (on)
                RenderPipelineManager.beginCameraRendering += Queue;
            else
                RenderPipelineManager.beginCameraRendering -= Queue;
        }

        void Queue(ScriptableRenderContext context, Camera camera)
        {
            if (preview && camera == preview.previewCamera && cameraData)
                cameraData.scriptableRenderer.EnqueuePass(pass);
        }

        protected override void EndActor()
        {
            ShowFilm(false);
            SetRoom(true);
            if (player)
            {
                player.Stop();
                player.clip = null;
                material.SetTexture(FilmTexId, null);
            }
            rolling = false;
        }

        void OnDisable() => ShowFilm(false);

        // ---- the last shot ------------------------------------------------------------------------------------------------------------
        protected override float ShakeAmount() => 0;
        protected override float HintShare => Mathf.Clamp01((data.film.fadeFrom - t) / .5f);
        protected override float HandBack(float time) => Waiting ? 1 : base.HandBack(time);
        protected override float BlenderYaw(float time) => data.Curve("yaw") is AnimationCurve c ? c.Evaluate(time) : data.restYaw;

        protected override void CameraAt(float time, out Vector3 eye, out Vector3 look, out float lens)
        {
            base.CameraAt(time, out eye, out look, out _);
            lens = data.film.lens;
        }

        /// <summary>The real camera sees what the film shows on this screen: its whole width on a wide one, its whole height on a narrow one.</summary>
        protected override float Fov(float aspect, float lens) => 2 * Mathf.Atan(18f / lens / Mathf.Max(aspect, FilmAspect)) * Mathf.Rad2Deg;

        static Gradient Plain() => new Gradient();
    }
}
