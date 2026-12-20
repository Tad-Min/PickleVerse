// Mục đích tệp: hàng đợi lời gọi của trọng tài và băng chữ hiện giữa sân.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Giao diện dựng sẵn trong Prefabs/UI/Match Call.prefab.
using System;
using System.Collections.Generic;
using PickleVerse.Settings;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    public enum AnnouncementTone { Neutral, Fault, Success, ChangeEnds }

    /// <summary>What the break between two games shows.</summary>
    public sealed class GameBreak
    {
        public string title, own, rival, next, games;
        public int ownPoints, rivalPoints;
        public bool won;
        /// <summary>The player may end the break early.</summary>
        public bool skippable;
    }

    /// <summary>Referee calls, one after another. The big tape comes in from one side and its two lines from the other.</summary>
    public sealed class MatchAnnouncements : MonoBehaviour
    {
        public BotMatch match;
        [Tooltip("The root of the Match Call prefab.")]
        public RectTransform panel;
        public float enterSeconds = .24f, exitSeconds = .2f;
        // Training advances this alongside its lesson simulation, including pause and QA stepping.
        public bool externallyDriven;
        public bool Suspended { get; set; }
        sealed class Notice
        {
            public string title, body;
            public float duration;
            public AnnouncementTone tone;
            public Action started, finished;
            public GameBreak pause;
        }
        static readonly string[] Tapes = { "Plain", "Fault", "Success", "Ends" };
        readonly Queue<Notice> pending = new Queue<Notice>();
        readonly Dictionary<RectTransform, Vector2> rests = new Dictionary<RectTransform, Vector2>();
        Notice current;
        float elapsed;
        UiParts call;
        UiParts Call => call ? call : call = panel.GetComponent<UiParts>();
        MatchHudView view;
        public bool Busy => current != null || pending.Count > 0;
        public string ActiveTitle => current?.title ?? "";
        public float Elapsed => elapsed;
        public int PendingCount => pending.Count;
        /// <summary>The break between two games is on screen.</summary>
        public bool OnBreak => current?.pause != null;

        void Awake()
        {
            view = GetComponent<MatchHudView>();
            Clear();
        }
        void Update()
        {
            if (externallyDriven)
                return;
            if (match && (match.Paused || match.Phase == MatchPhase.Cinematic))
            {
                if (panel)
                    panel.gameObject.SetActive(false);
                return;
            }
            // Keep the text readable after a stalled frame or an Editor pause.
            Advance(Mathf.Min(Time.unscaledDeltaTime, .1f));
        }

        /// <summary>Queue a call; the body has one or two lines.</summary>
        public void Enqueue(string title, string body, AnnouncementTone tone = AnnouncementTone.Neutral, float duration = 1.25f, Action started = null, Action finished = null) =>
            Add(new Notice { title = title, body = body, tone = tone, duration = Mathf.Max(.6f, duration), started = started, finished = finished });
        /// <summary>Queue the break after a finished game.</summary>
        public void EnqueueBreak(GameBreak pause, float duration) =>
            Add(new Notice { title = pause.title, body = "", duration = Mathf.Max(.6f, duration), pause = view ? pause : null });
        void Add(Notice notice)
        {
            pending.Enqueue(notice);
            if (current == null)
                StartNext();
        }
        /// <summary>End the break early.</summary>
        public void SkipBreak()
        {
            if (OnBreak && current.pause.skippable)
                elapsed = current.duration;
        }

        void StartNext()
        {
            if (pending.Count == 0)
                return;
            current = pending.Dequeue();
            elapsed = 0;
            if (current.pause != null)
                view.ShowBreak(current.pause);
            else
            {
                for (int i = 0; i < Tapes.Length; i++)
                    Call.Show(Tapes[i] + " Tape", i == (int)current.tone);
                Call.Text(Tapes[(int)current.tone] + " Title", current.title);
                var lines = (current.body ?? "").Split(new[] { '\n' }, 2);
                Call.Show("Line 1 Tape", lines[0].Length > 0);
                Call.Text("Line 1", lines[0]);
                Call.Show("Line 2 Tape", lines.Length > 1 && lines[1].Length > 0);
                Call.Text("Line 2", lines.Length > 1 ? lines[1] : "");
                panel.gameObject.SetActive(true);
            }
            current.started?.Invoke();
            Render();
        }

        public void Advance(float dt)
        {
            if (Suspended || match && match.Paused)
                return;
            dt = Mathf.Max(0, dt);
            if (current == null)
                StartNext();
            while (current != null)
            {
                float step = Mathf.Min(dt, current.duration - elapsed);
                elapsed += step;
                dt -= step;
                Render();
                if (elapsed < current.duration)
                    break;
                var callback = current.finished;
                Hide();
                current = null;
                callback?.Invoke();
                StartNext();
                if (dt <= 0)
                    break;
            }
        }

        void Render()
        {
            if (current.pause != null)
            {
                view.Panel.Fill("Break Time", 1 - elapsed / current.duration);
                return;
            }
            panel.gameObject.SetActive(true);
            float distance = panel.rect.width * .5f + 480;
            float enter = Mathf.Min(enterSeconds, current.duration * .25f), exit = Mathf.Min(exitSeconds, current.duration * .25f);
            float leave = Mathf.Clamp01((elapsed - current.duration + exit) / exit);
            Place(Tapes[(int)current.tone] + " Tape", -distance, elapsed / enter, leave);
            Place("Line 1 Tape", distance, (elapsed - .07f) / enter, leave);
            Place("Line 2 Tape", -distance, (elapsed - .13f) / enter, leave);
        }
        void Place(string key, float from, float t, float leave)
        {
            var piece = (RectTransform)Call.Find(key);
            if (!rests.TryGetValue(piece, out var rest))
                rests[piece] = rest = piece.anchoredPosition;
            float x = leave > 0 ? Mathf.Abs(from) * leave * leave : from * (1 - UiEntrance.Progress(UiEntrance.Style.Slide, t));
            piece.anchoredPosition = rest + new Vector2(x, 0);
        }
        void Hide()
        {
            if (current?.pause != null)
                view.HideBreak();
            if (panel)
                panel.gameObject.SetActive(false);
        }
        public void Clear()
        {
            pending.Clear();
            if (current != null || panel)
                Hide();
            current = null;
            elapsed = 0;
        }
    }
}
