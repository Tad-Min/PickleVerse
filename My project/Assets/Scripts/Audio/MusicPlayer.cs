// Mục đích tệp: thành phần nhạc người chơi.
// Nhóm chức năng: phát nhạc, hiệu ứng âm thanh và điều khiển âm lượng. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.Audio
{
    /// <summary>One persistent stereo playlist, at most two streaming voices during a crossfade.</summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        public static MusicPlayer Instance { get; private set; }
        public MusicLibrary Library { get; private set; }
        public int CurrentIndex { get; private set; }
        public MusicTrack Track => Library && Library.tracks.Length > 0 ? Library.tracks[CurrentIndex] : null;
        public bool Allowed { get; private set; }
        public bool UserPaused { get; private set; }
        public bool Loading { get; private set; }
        public bool Playing => Allowed && !UserPaused && !appPaused && sources != null && sources[primary].isPlaying;
        public string Error { get; private set; } = "";
        const string AutoNextKey = "PickleVerse.Music.AutoNext";
        /// <summary>Whether the next track starts by itself when one ends. Kept on this device.</summary>
        public bool AutoNext
        {
            get => PlayerPrefs.GetInt(AutoNextKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(AutoNextKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }
        public float Position => sources != null && sources[primary].clip == Track?.clip ? sources[primary].time : savedPosition;
        public float Duration => Track?.clip ? Track.clip.length : 0;
        public event Action Changed;
        AudioSource[] sources;
        float[] weights = new float[2];
        int primary;
        float musicVolume, savedPosition;
        bool fading, appPaused;
        // MusicHold: the gain of the hold fade, the voices it paused
        float holdGain = 1;
        readonly bool[] pausedByHold = new bool[2];
        bool holdPaused;
        double scheduledAt;
        MusicUI view;
        static bool trainingExercise;

        /// <summary>Reset the music player state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            Instance = null;
            trainingExercise = false;
        }
        /// <summary>Update the active scene changed for music player.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (!Application.isBatchMode)
                SceneManager.activeSceneChanged += SceneChanged;
        }
        /// <summary>Apply the music policy for the currently active scene outside batch mode.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InitialScene()
        {
            if (!Application.isBatchMode)
                SceneChanged(default, SceneManager.GetActiveScene());
        }
        /// <summary>Handle the scene changed event and attach the required component.</summary>
        static void SceneChanged(Scene before, Scene next)
        {
            if (next.name != "Training")
                trainingExercise = false;
            if (MusicScenePolicy.Allows(next.name, trainingExercise) && !Instance)
                new GameObject("Front End Music").AddComponent<MusicPlayer>();
            if (Instance)
                Instance.ApplyScene(next.name);
        }
        /// <summary>Exercise silence is separate from the listener's music pause preference.</summary>
        public static void SetTrainingExercise(bool exercising)
        {
            trainingExercise = exercising;
            var scene = SceneManager.GetActiveScene();
            if (scene.name == "Training")
                SceneChanged(default, scene);
        }
        /// <summary>Initialize the music player when Unity loads the component and release its Unity objects.</summary>
        void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Library = Resources.Load<MusicLibrary>("Audio/Front End Music");
            if (!Library || Library.tracks.Length == 0)
            {
                Debug.LogError("Front-end music library missing.");
                return;
            }
            musicVolume = GameSettings.Current.music;
            sources = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Music Voice " + i);
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0;
                source.dopplerLevel = 0;
                source.reverbZoneMix = 0;
                source.priority = 128;
                source.volume = 0;
                sources[i] = source;
            }
            SettingsRuntime.AudioLevelsChanged += LevelsChanged;
            if (Library.uiPrefab)
            {
                var ui = Instantiate(Library.uiPrefab, transform, false);
                view = ui.GetComponent<MusicUI>();
                view.Bind(this);
            }
        }
        /// <summary>Apply the scene.</summary>
        void ApplyScene(string scene)
        {
            bool wasAllowed = Allowed;
            Allowed = MusicScenePolicy.Allows(scene, trainingExercise);
            if (!Allowed)
            {
                savedPosition = Position;
                StopAllCoroutines();
                Loading = fading = false;
                if (sources != null)
                    foreach (var source in sources)
                    {
                        source.Stop();
                        source.clip = null;
                    }
                weights[0] = weights[1] = 0;
            }
            else if (!wasAllowed && !UserPaused && sources != null)
                StartTrack(CurrentIndex, false);
            if (view)
                view.ApplyScene(scene);
            Changed?.Invoke();
        }
        /// <summary>Select the music player.</summary>
        public void Select(int index)
        {
            if (!Allowed || index < 0 || index >= Library.tracks.Length)
                return;
            UserPaused = false;
            StartTrack(index, true);
        }
        /// <summary>Select the next track, wrapping around at the end of the library.</summary>
        public void Next()
        {
            Select(MusicScenePolicy.Wrap(CurrentIndex + 1, Library.tracks.Length));
        }
        /// <summary>Select the previous track, wrapping around at the start of the library.</summary>
        public void Previous()
        {
            Select(MusicScenePolicy.Wrap(CurrentIndex - 1, Library.tracks.Length));
        }
        /// <summary>Toggle the pause.</summary>
        public void TogglePause()
        {
            if (!Allowed || sources == null)
                return;
            if (!UserPaused)
            {
                savedPosition = Position;
                StopAllCoroutines();
                Loading = fading = false;
                UserPaused = true;
                for (int i = 0; i < 2; i++)
                    if (i == primary)
                        sources[i].Pause();
                    else
                    {
                        sources[i].Stop();
                        sources[i].clip = null;
                    }
                weights[primary] = 1;
                weights[1 - primary] = 0;
                ApplyLevels();
            }
            else
            {
                UserPaused = false;
                if (sources[primary].clip == Track.clip)
                {
                    sources[primary].UnPause();
                    scheduledAt = AudioSettings.dspTime;
                }
                else StartTrack(CurrentIndex, false);
            }
            Changed?.Invoke();
        }
        /// <summary>Seek the fraction.</summary>
        public void Seek(float fraction)
        {
            if (!Allowed || Loading || Duration <= 0)
                return;
            savedPosition = Mathf.Clamp01(fraction) * Mathf.Max(0, Duration - .15f);
            if (sources[primary].clip == Track.clip)
                sources[primary].time = savedPosition;
            Changed?.Invoke();
        }
        /// <summary>Start the track.</summary>
        void StartTrack(int index, bool restart)
        {
            StopAllCoroutines();
            Loading = true;
            fading = false;
            Error = "";
            if (restart)
                savedPosition = 0;
            CurrentIndex = index;
            sources[1 - primary].Stop();
            sources[1 - primary].clip = null;
            weights[1 - primary] = 0;
            weights[primary] = sources[primary].isPlaying ? 1 : 0;
            ApplyLevels();
            Changed?.Invoke();
            StartCoroutine(PrepareAndPlay());
        }
        /// <summary>Prepare the and play.</summary>
        IEnumerator PrepareAndPlay()
        {
            var clip = Track.clip;
            if (!clip)
            {
                Fail("Không tìm thấy bài nhạc.");
                yield break;
            }
            if (clip.loadState != AudioDataLoadState.Loaded)
                clip.LoadAudioData();
            float deadline = Time.realtimeSinceStartup + 10;
            while (clip.loadState != AudioDataLoadState.Loaded)
            {
                if (clip.loadState == AudioDataLoadState.Failed || Time.realtimeSinceStartup > deadline)
                {
                    Fail("Không thể tải bài nhạc. Hãy chọn bài khác.");
                    yield break;
                }
                yield return null;
            }
            if (!Allowed || UserPaused)
                yield break;
            int outgoing = primary, incoming = sources[primary].clip ? 1 - primary : primary;
            var next = sources[incoming];
            next.clip = clip;
            next.time = Mathf.Clamp(savedPosition, 0, Mathf.Max(0, clip.length - .15f));
            weights[incoming] = 0;
            ApplyLevels();
            scheduledAt = AudioSettings.dspTime + .04;
            next.PlayScheduled(scheduledAt);
            while (AudioSettings.dspTime < scheduledAt)
                yield return null;
            primary = incoming;
            Loading = false;
            fading = true;
            Changed?.Invoke();
            float elapsed = 0;
            while (elapsed < Library.crossfade)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Library.crossfade);
                if (outgoing != incoming)
                    weights[outgoing] = 1 - t;
                weights[incoming] = t;
                ApplyLevels();
                yield return null;
            }
            weights[incoming] = 1;
            if (outgoing != incoming)
            {
                sources[outgoing].Stop();
                sources[outgoing].clip = null;
                weights[outgoing] = 0;
            }
            fading = false;
            ApplyLevels();
            Changed?.Invoke();
        }
        /// <summary>Stop the active operation for music player.</summary>
        void Fail(string error)
        {
            Loading = false;
            UserPaused = true;
            Error = error;
            foreach (var source in sources)
            {
                source.Stop();
                source.clip = null;
            }
            weights[0] = weights[1] = 0;
            Changed?.Invoke();
        }
        /// <summary>Update the music player once per rendered frame.</summary>
        void Update()
        {
            Hold();
            if (Allowed && !UserPaused && !appPaused && !holdPaused && !Loading && !fading && sources != null && sources[primary].clip && !sources[primary].isPlaying && AudioSettings.dspTime > scheduledAt + .2)
            {
                if (AutoNext)
                    Next();
                else Finish();
            }
        }
        /// <summary>The track ended and the next one was not asked for: wait at its start.</summary>
        void Finish()
        {
            sources[primary].Stop();
            sources[primary].clip = null;
            weights[primary] = savedPosition = 0;
            UserPaused = true;
            Changed?.Invoke();
        }
        /// <summary>
        /// While MusicHold is held (a skin's reveal plays its intro), fade out and pause the voices where they are; once released, resume
        /// them and fade back in. The listener's own pause wins: music they paused stays paused.
        /// </summary>
        void Hold()
        {
            if (sources == null)
                return;
            bool held = MusicHold.IsHeld;
            float gain = MusicHold.Step(holdGain, held, Time.unscaledDeltaTime);
            if (gain != holdGain)
            {
                holdGain = gain;
                ApplyLevels();
            }
            if (held && holdGain <= 0)
            {
                for (int i = 0; i < sources.Length; i++)
                    if (sources[i].isPlaying)
                    {
                        sources[i].Pause();
                        pausedByHold[i] = holdPaused = true;
                    }
            }
            else if (!held && holdPaused)
            {
                holdPaused = false;
                for (int i = 0; i < sources.Length; i++)
                    if (pausedByHold[i])
                    {
                        pausedByHold[i] = false;
                        if (Allowed && !UserPaused && !appPaused && sources[i].clip)
                            sources[i].UnPause();
                    }
                scheduledAt = AudioSettings.dspTime;
            }
        }
        /// <summary>Handle the levels changed event and apply the levels.</summary>
        void LevelsChanged(float master, float music, float effects)
        {
            musicVolume = music;
            ApplyLevels();
            Changed?.Invoke();
        }
        /// <summary>Apply the levels.</summary>
        void ApplyLevels()
        {
            if (sources == null)
                return;
            for (int i = 0; i < 2; i++)
                sources[i].volume = weights[i] * Library.gain * musicVolume * holdGain;
        }
        /// <summary>Pause or resume music according to the application state.</summary>
        void OnApplicationPause(bool pause)
        {
            appPaused = pause;
            if (sources == null)
                return;
            foreach (var source in sources)
                if (pause)
                    source.Pause();
                else if (Allowed && !UserPaused && !holdPaused)
                    source.UnPause();
        }
        /// <summary>Clean up the music player when Unity destroys the component and update the audio levels changed.</summary>
        void OnDestroy()
        {
            if (Instance != this)
                return;
            SettingsRuntime.AudioLevelsChanged -= LevelsChanged;
            Instance = null;
        }
    }
}
