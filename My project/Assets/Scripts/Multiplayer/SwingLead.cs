// Mục đích tệp: bù độ trễ mạng cho cú đánh của người chơi trên máy chủ trận.
// Nhóm chức năng: kết nối phòng, đồng bộ trận đấu và xử lý luồng nhiều người chơi. Máy chủ coi cú vung đã bắt đầu sớm hơn
// bằng độ trễ người chơi thấy bóng, nên vẫn chạm được quả bóng đến sớm; quỹ đạo bóng và phía đối thủ không đổi.
using System;

namespace PickleVerse.Multiplayer
{
    /// <summary>
    /// A player releases a shot against the ball on screen, which the authority has already moved on by the round trip
    /// plus the client's interpolation (measured 141 ms on a direct connection, about 300 ms over the relay). The
    /// authority therefore starts that player's swing up to <see cref="Lead"/> seconds in, as if it had begun when the
    /// button was released, so a ball arriving sooner than a full 0.10 s swing can still be met. Only the swing's phase
    /// moves: the ball, the rules and the other players stay on the authority's present.
    /// </summary>
    public static class SwingLead
    {
        /// <summary>Client interpolation and send waits on top of the round trip (measured 105–135 ms).</summary>
        public const float ViewAllowance = .10f;
        /// <summary>Upper bound of the lead, whatever round trip a player reports.</summary>
        public const float MaximumLead = .25f;
        /// <summary>Shortest swing an authority starts from rest, as offline.</summary>
        public const float ShortestSwing = .10f;
        /// <summary>A contact needs at least this long ahead so the simulation can sweep the paddle through it.</summary>
        public const float MinimumAhead = 2f / 120;

        /// <summary>The lead for a player with the given round trip in seconds; 0 for an invalid round trip.</summary>
        public static float Lead(double roundTripSeconds) =>
            double.IsNaN(roundTripSeconds) || roundTripSeconds <= 0 ? 0 : (float)Math.Min(MaximumLead, roundTripSeconds + ViewAllowance);

        /// <summary>The soonest contact the authority may plan for a swing started <paramref name="lead"/> seconds in.</summary>
        public static float EarliestContact(float lead) => Math.Max(MinimumAhead, ShortestSwing - Math.Max(0, lead));

        /// <summary>
        /// Choose the swing for a contact <paramref name="remaining"/> seconds from now: its contact delay (between the
        /// shortest swing and <paramref name="naturalDelay"/> + 0.08 s) and how far in it starts (at most the lead), so
        /// that contactDelay − elapsed = remaining whenever the contact is in reach.
        /// </summary>
        public static (float contactDelay, float elapsed) Schedule(float remaining, float lead, float naturalDelay)
        {
            lead = Math.Max(0, lead);
            float longest = Math.Max(ShortestSwing, naturalDelay + .08f);
            float contactDelay = Math.Min(longest, Math.Max(ShortestSwing, remaining + lead));
            float elapsed = Math.Min(lead, Math.Max(0, contactDelay - remaining));
            return (contactDelay, elapsed);
        }
    }
}
