// Mục đích tệp: vòng sáng dưới chân người chơi trong bài luyện tập.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển.
namespace PickleVerse.LocalMatch
{
    /// <remarks>The player's <see cref="PlayerMarker"/> in training: the ring during practice, where up to four characters share the court.</remarks>
    public sealed partial class TrainingDirector
    {
        PlayerMarker marker;
        bool markerCreated;

        /// <summary>Keep the ring under the player while a practice attempt runs.</summary>
        void LateUpdate()
        {
            if (!markerCreated)
            {
                markerCreated = true;
                marker = PlayerMarker.Create(gameObject.scene);
                if (marker)
                    marker.Follow(player, true);
            }
            if (marker)
                marker.SetShown(Phase == TrainingPhase.Practice);
        }
    }
}
