// Mục đích tệp: giúp người chơi nhận ra nhân vật của mình: vòng sáng dưới chân và tên hiện trên đầu lúc bắt đầu trận.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PickleVerse.LocalMatch
{
    /// <summary>
    /// The marker of one character on the court: a highlight ring under the feet of the player's own character, and a name above the head
    /// that shows for a moment when the match starts ("You" for the player, the player's name for a teammate). Authored as the prefab
    /// Resources/Match/PlayerMarker and shared by the bot match, online matches, training and the tutorial. It follows the actor after the
    /// actor and the camera have moved and allocates nothing per frame.
    /// </summary>
    [DefaultExecutionOrder(600)]
    public sealed class PlayerMarker : MonoBehaviour
    {
        public const string ResourcePath = "Match/PlayerMarker", You = "You";
        /// <summary>Seconds the name stays, its fades included.</summary>
        public const float NameSeconds = 1.5f, FadeIn = .15f, FadeOut = .35f;
        /// <summary>The ring just above the court lines, the name just above the head (m).</summary>
        public const float RingHeight = .024f, NameHeight = 1.78f;
        /// <summary>Longest name shown; longer ones end in an ellipsis.</summary>
        public const int MaxName = 18;
        public static readonly Color YouColor = new Color(.34f, 1f, .40f), TeammateColor = new Color(.95f, .98f, 1f);

        [Tooltip("The flat ring under the player's own character.")]
        public Renderer ring;
        [Tooltip("The name above the head; kept at one size on the screen.")]
        public TextMeshPro label;
        [Tooltip("Height of the name's line as a share of the screen height.")]
        [Range(.01f, .1f)] public float labelSize = .041f;

        MatchActor actor;
        bool highlighted, shown = true;
        float nameAge = NameSeconds;
        Camera view;

        /// <summary>The character this marker follows.</summary>
        public MatchActor Actor => actor;
        public bool RingVisible => ring && ring.gameObject.activeSelf;
        public bool NameVisible => label && label.gameObject.activeSelf;
        public string Caption => label ? label.text : "";

        /// <summary>A marker from the prefab in the scene of its match, following nobody yet; null where nothing is drawn (match servers).</summary>
        public static PlayerMarker Create(Scene scene)
        {
#if UNITY_SERVER
            return null;
#else
            var prefab = Resources.Load<PlayerMarker>(ResourcePath);
            if (!prefab)
                return null;
            var marker = Instantiate(prefab);
            marker.name = prefab.name;
            if (scene.IsValid() && scene.isLoaded && marker.gameObject.scene != scene)
                SceneManager.MoveGameObjectToScene(marker.gameObject, scene);
            marker.Refresh();
            return marker;
#endif
        }

        /// <summary>Follow a character; <paramref name="highlight"/> puts the ring under it (the player's own character only).</summary>
        public void Follow(MatchActor target, bool highlight)
        {
            actor = target;
            highlighted = highlight;
            Refresh();
        }

        /// <summary>Hide everything outside play: cinematics, the end of the match, briefings.</summary>
        public void SetShown(bool value)
        {
            if (shown == value)
                return;
            shown = value;
            Refresh();
        }

        /// <summary>Show a name above the head for <see cref="NameSeconds"/>.</summary>
        public void ShowName(string text, Color color)
        {
            if (!label)
                return;
            label.richText = false;         // a player's name is text, never markup
            label.text = Trim(text);
            label.color = color;
            nameAge = 0;
            Refresh();
        }

        /// <summary>A name on one line, at most <see cref="MaxName"/> characters.</summary>
        public static string Trim(string name)
        {
            name = (name ?? "").Replace('\n', ' ').Replace('\r', ' ').Trim();
            return name.Length <= MaxName ? name : name.Substring(0, MaxName - 1).TrimEnd() + "…";
        }

        /// <summary>The name's opacity at an age: a quick fade in, a hold, a fade out; 0 from <see cref="NameSeconds"/> on.</summary>
        public static float NameAlpha(float age) =>
            age < 0 || age >= NameSeconds ? 0 : Mathf.Clamp01(age / FadeIn) * Mathf.Clamp01((NameSeconds - age) / FadeOut);

        void LateUpdate() => Step(Mathf.Min(Time.deltaTime, .05f));

        /// <summary>One frame after dt seconds; tests call it directly.</summary>
        public void Step(float dt)
        {
            if (nameAge < NameSeconds && shown)
                nameAge += dt;
            Refresh();
            if (!actor)
                return;
            var feet = actor.transform.position;
            if (RingVisible)
                ring.transform.position = new Vector3(feet.x, RingHeight, feet.z);
            if (!NameVisible)
                return;
            if (!view || !view.isActiveAndEnabled)
                view = Camera.main;
            label.alpha = NameAlpha(nameAge);
            var head = feet + Vector3.up * NameHeight;
            if (view)
            {
                // faces the camera and keeps one size on the screen, near or far
                float depth = Mathf.Max(.5f, Vector3.Dot(head - view.transform.position, view.transform.forward));
                float height = 2 * depth * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad) * labelSize;
                label.transform.SetPositionAndRotation(head + view.transform.up * (height * .5f), view.transform.rotation);
                label.transform.localScale = Vector3.one * height;
            }
            else
                label.transform.position = head;
        }

        /// <summary>Switch the ring and the name on only while they belong on the court.</summary>
        void Refresh()
        {
            bool present = shown && actor && actor.gameObject.activeInHierarchy;
            if (ring && ring.gameObject.activeSelf != (present && highlighted))
                ring.gameObject.SetActive(present && highlighted);
            bool name = present && nameAge < NameSeconds;
            if (label && label.gameObject.activeSelf != name)
                label.gameObject.SetActive(name);
        }
    }
}
