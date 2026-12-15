// Mục đích tệp: vòng sáng dưới chân người chơi, chữ "You" và tên đồng đội trên đầu khi bắt đầu trận trực tuyến.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Chỉ là phần hiển thị trên máy người chơi.
using PickleVerse.LocalMatch;
using PickleVerse.Settings;
using UnityEngine;

namespace PickleVerse.Multiplayer
{
    /// <remarks>
    /// Presentation only, on each player's own machine: the ring under their character while the match is in play, "You" above it when the
    /// match starts and, in doubles, the teammate's name above the teammate. Opponents carry nothing.
    /// </remarks>
    public sealed partial class NetworkMatch
    {
        PlayerMarker ownMarker, teammateMarker;
        bool markersCreated, playersIntroduced;

        /// <summary>Keep the markers on the local player and the teammate; runs after the frame's pose update.</summary>
        void UpdateMarkers()
        {
#if !UNITY_SERVER
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return;
            var ui = MultiplayerCourtUI.Instance;
            bool play = Started && !Finished && !SceneLoading.IsBlocking && !(ui && ui.cinematic && ui.cinematic.OwnsPose);
            if (play && !markersCreated)
            {
                markersCreated = true;
                ownMarker = PlayerMarker.Create(gameObject.scene);
                teammateMarker = PlayerMarker.Create(gameObject.scene);
            }
            if (!ownMarker || !teammateMarker)
                return;
            NetworkPlayer local = null, teammate = null;
            if (play)
            {
                foreach (var player in NetworkPlayer.All)
                    if (player && player.Runner == Runner && player.IsLocalHuman)
                        local = player;
                if (local)
                    foreach (var player in NetworkPlayer.All)
                        if (player && player != local && player.Runner == Runner && player.Team == local.Team)
                            teammate = player;
            }
            Place(ownMarker, local, true);
            Place(teammateMarker, teammate, false);
            if (!playersIntroduced && local && local.Actor)
            {
                playersIntroduced = true;
                ownMarker.ShowName(PlayerMarker.You, PlayerMarker.YouColor);
                string name = teammate ? Roster?.Find(teammate.Identity)?.name : null;
                if (!string.IsNullOrWhiteSpace(name))
                    teammateMarker.ShowName(name, PlayerMarker.TeammateColor);
            }
#endif
        }

        /// <summary>Put a marker on a player's character, or hide it when there is none.</summary>
        static void Place(PlayerMarker marker, NetworkPlayer player, bool highlight)
        {
            var actor = player ? player.Actor : null;
            if (actor && marker.Actor != actor)
                marker.Follow(actor, highlight);
            marker.SetShown(actor);
        }

        /// <summary>Remove the markers with the match.</summary>
        void RemoveMarkers()
        {
            if (ownMarker)
                Destroy(ownMarker.gameObject);
            if (teammateMarker)
                Destroy(teammateMarker.gameObject);
        }
    }
}
