// Mục đích tệp: tiếng của giao diện: tiếng đánh bóng khi bấm nút, tiếng lật thẻ khi một mảnh giao diện hiện ra.
// Nhóm chức năng: phát nhạc, hiệu ứng âm thanh và điều khiển âm lượng. Dùng chung cho mọi màn; không cần gắn gì vào từng nút.
using System;
using System.Collections.Generic;
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PickleVerse.Audio
{
    /// <summary>
    /// Tells which object a pointer clicks, by the rules of <see cref="InputSystemUIInputModule"/>: pressed and released over
    /// the same object, without having dragged the list it lies in.
    /// </summary>
    public sealed class UiClick
    {
        GameObject pressed;
        bool draggable;
        Vector2 start;

        public void Down(GameObject hit, Vector2 position)
        {
            pressed = hit ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) : null;
            draggable = hit && ExecuteEvents.GetEventHandler<IDragHandler>(hit);
            start = position;
        }
        public void Move(Vector2 position, float threshold)
        {
            if (draggable && (position - start).sqrMagnitude >= threshold * threshold)
                pressed = null;
        }
        /// <summary>The clicked object, or null when the release ends something else than a click.</summary>
        public GameObject Up(GameObject hit)
        {
            var clicked = pressed && hit && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) == pressed ? pressed : null;
            pressed = null;
            return clicked;
        }
    }

    /// <summary>
    /// A screen often brings in many pieces at once. They are dealt like cards: a few flips close together, each softer than
    /// the one before, instead of one loud pile.
    /// </summary>
    public sealed class CardDeal
    {
        public const float Gap = .055f, Rest = .4f, Softer = .82f;
        public const int Most = 6;
        double last = double.NegativeInfinity;
        int count;

        /// <summary>The loudness of the next flip, or 0 when it would only blur the ones before it.</summary>
        public float Next(double now)
        {
            if (now - last >= Rest)
                count = 0;
            else if (now - last < Gap || count >= Most)
                return 0;
            last = now;
            return Mathf.Pow(Softer, count++);
        }
    }

    /// <summary>
    /// Sounds of the interface, shared by every scene. A press of any button hits the ball; every piece of a screen that comes
    /// in flips a card. It runs before the EventSystem (-1000), whose commands may close the screen that was pressed.
    /// </summary>
    [DefaultExecutionOrder(-1100)]
    public sealed class UiSounds : MonoBehaviour
    {
        // The flip is the louder recording: at these gains both sound equally loud, and the press is heard over the music.
        // It begins with 60 ms of near silence; without them it falls on the landing of the piece.
        public const float PressGain = 1, CardGain = .28f, CardLead = .06f;
        const int PressVoices = 3, CardVoices = CardDeal.Most;

        static UiSounds instance;
        public static event Action Pressed, Dealt;

        readonly UiClick click = new UiClick();
        readonly CardDeal deal = new CardDeal();
        readonly List<RaycastResult> hits = new List<RaycastResult>();
        readonly System.Random pitch = new System.Random(5417);
        AudioSource[] presses, cards;
        int nextPress, nextCard;
        PointerEventData pointer;
        EventSystem pointerOwner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            Pressed = Dealt = null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance || Application.isBatchMode)
                return;
            var root = new GameObject("UI Audio");
            root.AddComponent<UiSounds>();
            DontDestroyOnLoad(root);
        }

        void Awake()
        {
            if (instance && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            var library = Resources.Load<SfxLibrary>("Audio/Match SFX");
            if (!library || !library.uiPress || !library.uiCard)
            {
                Debug.LogError("The sounds of the interface are missing.");
                enabled = false;
                return;
            }
            presses = Voices("UI Press", library.uiPress, PressVoices);
            cards = Voices("UI Card", library.uiCard, CardVoices);
            UiCues.Appeared += Deal;
        }
        AudioSource[] Voices(string name, AudioClip clip, int count)
        {
            if (clip.loadState != AudioDataLoadState.Loaded)
                clip.LoadAudioData();
            var voices = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                var voice = new GameObject(name + " " + (i + 1));
                voice.transform.SetParent(transform, false);
                voices[i] = voice.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0;
                voices[i].reverbZoneMix = 0;
                voices[i].priority = 48;
                voices[i].clip = clip;
            }
            return voices;
        }
        void OnDestroy()
        {
            if (instance != this)
                return;
            UiCues.Appeared -= Deal;
            instance = null;
        }

        void Update()
        {
            var events = EventSystem.current;
            var module = events ? events.currentInputModule as InputSystemUIInputModule : null;
            var button = module && module.leftClick ? module.leftClick.action : null;
            var point = module && module.point ? module.point.action : null;
            if (button == null || point == null)
                return;
            var position = point.ReadValue<Vector2>();
            if (button.WasPressedThisFrame())
                click.Down(Under(events, position), position);
            click.Move(position, events.pixelDragThreshold);
            if (button.WasReleasedThisFrame() && IsButton(click.Up(Under(events, position))))
                Press();
            // Keyboard and gamepad.
            var submit = module.submit ? module.submit.action : null;
            if (submit != null && events.sendNavigationEvents && submit.WasPerformedThisFrame() && IsButton(events.currentSelectedGameObject))
                Press();
        }
        GameObject Under(EventSystem events, Vector2 position)
        {
            if (pointer == null || pointerOwner != events)
                pointer = new PointerEventData(pointerOwner = events);
            pointer.position = position;
            hits.Clear();
            events.RaycastAll(pointer, hits);
            foreach (var hit in hits)
                if (hit.gameObject)
                    return hit.gameObject;
            return null;
        }
        /// <summary>A control whose press does something now. Sliders and text fields are not pressed but used.</summary>
        public static bool IsButton(GameObject target) =>
            target && target.TryGetComponent<Selectable>(out var control) && (control is Button || control is Toggle) && control.IsActive() && control.IsInteractable();

        void Press()
        {
            Play(presses, ref nextPress, PressGain, 0);
            Pressed?.Invoke();
        }
        void Deal()
        {
            float gain = deal.Next(Time.realtimeSinceStartupAsDouble);
            if (gain <= 0)
                return;
            Play(cards, ref nextCard, CardGain * gain, CardLead);
            Dealt?.Invoke();
        }
        void Play(AudioSource[] voices, ref int next, float gain, float from)
        {
            var voice = voices[next];
            next = (next + 1) % voices.Length;
            voice.Stop();
            voice.volume = gain * SettingsRuntime.EffectsVolume;
            voice.pitch = .97f + (float)pitch.NextDouble() * .06f;
            voice.time = from;
            voice.Play();
        }
    }
}
