// Mục đích tệp: vòng đích theo tọa độ sân cho điều khiển đánh bóng bằng chuột.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Chuột di chuyển vòng đích theo mét trên sân đối phương.
using UnityEngine;
using PickleVerse.Rules;

namespace PickleVerse.LocalMatch
{
    /// <summary>
    /// A landing target held in court coordinates on the opponent's half. Mouse movement moves it in metres, so the
    /// aim does not drift when the follow camera tracks the player sideways, and depth keeps the same sensitivity
    /// although the far court is foreshortened on screen.
    /// </summary>
    public sealed class AimReticle
    {
        public const float Margin = .30f, MinDepth = .30f, ServeSlack = .15f, DefaultDepth = 4.6f;
        public float sensitivityX = .0065f, sensitivityDepth = .0085f;
        /// <summary>World x of the target.</summary>
        public float X { get; private set; }
        /// <summary>Distance of the target from the net, into the opponent's half.</summary>
        public float Depth { get; private set; } = DefaultDepth;

        /// <summary>World landing point for a player whose court end is <paramref name="end"/>.</summary>
        public Vector3 World(int end) => new Vector3(X, Court.BallRadius, -end * Depth);

        /// <summary>Centre the target: in the receiving court when serving, else in the middle of the far half.</summary>
        public void Reset(bool serving, float serverLane)
        {
            X = serving ? -Mathf.Sign(serverLane) * 1.5f : 0;
            Depth = DefaultDepth;
            Clamp(serving, serverLane);
        }

        /// <summary>Move by a mouse delta in pixels. Screen right and up are court right and deeper for the player.</summary>
        public void Move(Vector2 pixels, int end, bool serving, float serverLane)
        {
            X += pixels.x * sensitivityX * -end;
            Depth += pixels.y * sensitivityDepth;
            Clamp(serving, serverLane);
        }

        /// <summary>Keep the target in the aim area: the far half plus a margin, or the diagonal service court.</summary>
        public void Clamp(bool serving, float serverLane)
        {
            if (serving)
            {
                float side = -Mathf.Sign(serverLane);
                X = Mathf.Clamp(X * side, -ServeSlack, Court.HalfWidth + Margin) * side;
                Depth = Mathf.Clamp(Depth, Court.Kitchen - ServeSlack, Court.HalfLength + Margin);
                return;
            }
            X = Mathf.Clamp(X, -(Court.HalfWidth + Margin), Court.HalfWidth + Margin);
            Depth = Mathf.Clamp(Depth, MinDepth, Court.HalfLength + Margin);
        }

        /// <summary>
        /// The nearest point of the aim area to a requested world target. The online authority applies it to the
        /// target a client sends, so no aim can leave the area the reticle itself allows.
        /// </summary>
        public static Vector3 Contain(Vector3 target, int end, bool serving, float serverLane)
        {
            var area = new AimReticle { X = target.x, Depth = -end * target.z };
            area.Clamp(serving, serverLane);
            return area.World(end);
        }
    }
}
