// Mục đích tệp: vòng sáng dưới chân người chơi trong bài hướng dẫn.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển.
namespace PickleVerse.LocalMatch
{
    /// <remarks>The learner's <see cref="PlayerMarker"/> in the tutorial: the ring in the lessons about the player, not in the two court tours.</remarks>
    public sealed partial class TutorialDirector
    {
        PlayerMarker marker;
        bool markerCreated;

        /// <summary>Keep the ring under the learner outside the lessons that show the court itself.</summary>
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
                marker.SetShown(Lesson.kind != TutorialKind.Court && Lesson.kind != TutorialKind.Kitchen && Lesson.kind != TutorialKind.Complete);
        }
    }
}
