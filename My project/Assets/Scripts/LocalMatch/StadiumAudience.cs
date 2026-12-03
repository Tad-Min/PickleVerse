// Mục đích tệp: thành phần Stadium Audience.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.LocalMatch
{
    /// <summary>Local presentation of authoritative rally events; never affects match simulation.</summary>
    public sealed class StadiumAudience : MonoBehaviour
    {
        static readonly List<StadiumAudience> active = new List<StadiumAudience>();
        AudienceSpectator[] spectators;
        float elapsed;
        public int SpectatorCount => spectators == null ? GetComponentsInChildren<AudienceSpectator>(true).Length : spectators.Length;
        /// <summary>Reset the stadium audience static state at the start of a new play session.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        /// <summary>Resolve the stadium audience and initialize it when needed.</summary>
        public static void Ensure(StadiumEnvironment stadium, CourtVenue venue)
        {
            if (!stadium || stadium.GetComponentInChildren<StadiumAudience>(true)) return;
            var prefab = Resources.Load<GameObject>("Audience/" + (venue == CourtVenue.LowPoly ? "LowPoly" : "Professional"));
            if (prefab) Instantiate(prefab, stadium.transform, false);
        }
        /// <summary>Activate the stadium audience when Unity enables the component.</summary>
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            active.Add(this); Initialize();
        }
        /// <summary>Initialize the stadium audience and update object visibility.</summary>
        public void Initialize()
        {
            spectators = GetComponentsInChildren<AudienceSpectator>(true);
            foreach (var spectator in spectators)
            {
                bool enabled = !Application.isMobilePlatform || spectator.showOnMobile;
                spectator.gameObject.SetActive(enabled);
                if (enabled) spectator.Initialize();
            }
        }
        /// <summary>Update the stadium audience once per rendered frame and update the elapsed.</summary>
        void Update()
        {
            elapsed += Time.deltaTime;
            float interval = Application.isMobilePlatform ? 1f / 20 : 1f / 30;
            if (elapsed < interval || spectators == null) return;
            Advance(elapsed); elapsed = 0;
        }
        /// <summary>Advance the stadium audience state.</summary>
        public void Advance(float dt, bool forceEvaluate = false)
        {
            if (spectators == null) return;
            foreach (var spectator in spectators)
                if (spectator.isActiveAndEnabled) spectator.Step(dt, forceEvaluate || spectator.Visible);
        }
        /// <summary>Notify the stadium spectators of the rally or match outcome.</summary>
        public void React(int winningTeam, bool pointAwarded, bool matchFinished)
        {
            if (spectators == null) Initialize();
            foreach (var spectator in spectators) if (spectator.isActiveAndEnabled)
                spectator.React(winningTeam, pointAwarded, matchFinished);
        }
        /// <summary>Forward the rally result to audience components in the active court scene.</summary>
        public static void Rally(Scene scene, int winningTeam, bool pointAwarded, bool matchFinished)
        {
            foreach (var audience in active) if (audience && audience.gameObject.scene == scene)
                audience.React(winningTeam, pointAwarded, matchFinished);
        }
        /// <summary>Restart the scene.</summary>
        public static void Restart(Scene scene)
        {
            foreach (var audience in active) if (audience && audience.gameObject.scene == scene) audience.Initialize();
        }
        /// <summary>Deactivate the stadium audience when Unity disables the component and unregister the stored entry.</summary>
        void OnDisable()
        {
            active.Remove(this);
            if (spectators != null) foreach (var spectator in spectators) if (spectator) spectator.DisposeGraph();
        }
    }
}
