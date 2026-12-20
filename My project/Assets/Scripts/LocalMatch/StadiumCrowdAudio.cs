using System.Collections.Generic;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.LocalMatch
{
    public sealed class StadiumCrowdAudio : MonoBehaviour
    {
        [SerializeField] AudioClip chatter;
        [SerializeField, Range(0f, 1f)] float chatterVolume = .25f;
        [SerializeField] AudioClip applause;
        [SerializeField, Range(0f, 1f)] float applauseVolume = .5f;

        static readonly List<StadiumCrowdAudio> venues = new List<StadiumCrowdAudio>();
        AudioSource chatterSource, applauseSource;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetVenues() => venues.Clear();

        void OnEnable()
        {
            if (!Application.isPlaying || Application.isBatchMode)
                return;
            venues.Add(this);
            // Both clips are read while the court loads; reading them when play began froze the first serve for 0.1 s.
            foreach (var clip in new[] { chatter, applause })
                if (clip && clip.loadState == AudioDataLoadState.Unloaded)
                    clip.LoadAudioData();
            SettingsRuntime.AudioLevelsChanged += ApplyVolume;
            ApplyVolume(0, 0, SettingsRuntime.EffectsVolume);
        }

        void OnDisable()
        {
            venues.Remove(this);
            SettingsRuntime.AudioLevelsChanged -= ApplyVolume;
            if (chatterSource)
                chatterSource.Stop();
            if (applauseSource)
                applauseSource.Stop();
        }

        public static void SetAmbience(Scene scene, bool playing)
        {
            var venue = InScene(scene);
            if (venue)
                venue.SetAmbience(playing);
        }

        public static void PlayApplause(Scene scene)
        {
            var venue = InScene(scene);
            if (venue && venue.applause)
            {
                if (!venue.applauseSource)
                    venue.applauseSource = venue.CreateSource(venue.applause, false, venue.applauseVolume);
                venue.applauseSource.Play();
            }
        }

        static StadiumCrowdAudio InScene(Scene scene)
        {
            foreach (var venue in venues)
                if (venue.gameObject.scene == scene)
                    return venue;
            return null;
        }

        void SetAmbience(bool playing)
        {
            if (!playing)
            {
                if (chatterSource)
                    chatterSource.Stop();
                return;
            }
            if (!chatter)
                return;
            if (!chatterSource)
                chatterSource = CreateSource(chatter, true, chatterVolume);
            if (!chatterSource.isPlaying)
                chatterSource.Play();
        }

        AudioSource CreateSource(AudioClip clip, bool loop, float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = volume * SettingsRuntime.EffectsVolume;
            return source;
        }

        void ApplyVolume(float master, float music, float effects)
        {
            if (chatterSource)
                chatterSource.volume = chatterVolume * effects;
            if (applauseSource)
                applauseSource.volume = applauseVolume * effects;
        }
    }
}
