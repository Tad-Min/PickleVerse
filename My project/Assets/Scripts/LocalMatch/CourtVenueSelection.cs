// Mục đích tệp: thành phần sân Venue Selection.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    // Only the active venue is instantiated. Court physics always use the shared rules plane.
    [DefaultExecutionOrder(-400)]
    public sealed class CourtVenueSelection : MonoBehaviour
    {
        public StadiumEnvironment current;
        public CourtVenue selected;
        public bool useBotPreference;
        public bool includeAudience;
        public CourtVenue Selected => selected;
        /// <summary>Normalize the venue.</summary>
        public static CourtVenue Normalize(CourtVenue venue) => venue == CourtVenue.LowPoly ? venue : CourtVenue.Professional;
        /// <summary>Display the name.</summary>
        public static string DisplayName(CourtVenue venue) => Normalize(venue) == CourtVenue.LowPoly ? "Sân ngoài trời" : "Sân chuyên nghiệp";
        /// <summary>Calculate the resource path from the supplied state.</summary>
        public static string ResourcePath(CourtVenue venue) => "Courts/" + (Normalize(venue) == CourtVenue.LowPoly ? "LowPoly" : "Professional");

        /// <summary>Initialize the court venue selection when Unity loads the component.</summary>
        void Awake()
        {
            Select(useBotPreference ? BotMatchLaunchSettings.Venue : selected);
        }

        /// <summary>Select the venue.</summary>
        public bool Select(CourtVenue venue)
        {
            venue = Normalize(venue);
            if (!current || selected != venue)
            {
                var prefab = Resources.Load<GameObject>(ResourcePath(venue));
                if (!prefab)
                {
                    Debug.LogError("Missing court: " + ResourcePath(venue), this);
                    return false;
                }
                var replacement = Instantiate(prefab).GetComponent<StadiumEnvironment>();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(replacement.gameObject, gameObject.scene);
                var previous = current;
                current = replacement;
                selected = venue;
                if (previous)
                {
                    previous.gameObject.SetActive(false);
                    Destroy(previous.gameObject);
                }
            }
            Bind();
            return true;
        }

        /// <summary>Bind the court venue selection and resolve its Unity component references.</summary>
        void Bind()
        {
            if (includeAudience)
                StadiumAudience.Ensure(current, selected);
            var lighting = GetComponent<MatchEnvironmentLighting>();
            if (lighting)
            {
                lighting.stadium = current;
                lighting.Apply(lighting.selectedNight);
            }
            var roots = gameObject.scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                foreach (var intro in root.GetComponentsInChildren<BotMatchIntro>(true))
                {
                    intro.playerEntrance = current.nearEntrance;
                    intro.opponentEntrance = current.farEntrance;
                }
                foreach (var result in root.GetComponentsInChildren<BotMatchVictory>(true))
                {
                    result.nearPresentation = current.nearResult;
                    result.farPresentation = current.farResult;
                }
            }
        }
    }
}
