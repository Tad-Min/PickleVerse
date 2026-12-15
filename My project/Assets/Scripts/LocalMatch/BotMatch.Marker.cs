// Mục đích tệp: vòng sáng dưới chân người chơi và chữ "You" trên đầu khi bắt đầu trận đấu với máy.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển.
using PickleVerse.Settings;

namespace PickleVerse.LocalMatch
{
    /// <remarks>The player's <see cref="PlayerMarker"/> in the bot match: on court from the first serve to the last point, "You" once a match.</remarks>
    public sealed partial class BotMatch
    {
        PlayerMarker marker;
        bool markerCreated, introducePlayer;

        /// <summary>True while the characters are on court in play, outside the opening and the result.</summary>
        static bool OnCourt(MatchPhase phase) => phase == MatchPhase.PreServe || phase == MatchPhase.Rally || phase == MatchPhase.Settling ||
            phase == MatchPhase.BetweenPoints || phase == MatchPhase.BetweenGames;

        /// <summary>Keep the marker on the player and show "You" when a match starts; runs after the frame's match update.</summary>
        void UpdateMarker()
        {
            if (!markerCreated)
            {
                markerCreated = true;
                marker = PlayerMarker.Create(gameObject.scene);
            }
            if (!marker)
                return;
            if (marker.Actor != human)
                marker.Follow(human, true);
            bool play = OnCourt(Phase) && !SceneLoading.IsBlocking;
            marker.SetShown(play);
            if (play && introducePlayer)
            {
                introducePlayer = false;
                marker.ShowName(PlayerMarker.You, PlayerMarker.YouColor);
            }
        }
    }
}
