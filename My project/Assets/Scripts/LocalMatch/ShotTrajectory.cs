// Mục đích tệp: thành phần cú đánh Trajectory.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using PickleVerse.Rules;

namespace PickleVerse.LocalMatch
{
    /// <summary>Shared shot targeting and net clearance for BotMatch and online matches.</summary>
    public static class ShotTrajectory
    {
        /// <summary>Return the target for shot trajectory.</summary>
        public static Vector3 Target(MatchActor actor, ShotIntent shot, Vector3 ball, float serverX)
        {
            bool soft = shot.kind == ShotKind.Dink || shot.kind == ShotKind.Drop || shot.kind == ShotKind.Reset;
            float x = Mathf.Clamp(ball.x, -2.25f, 2.25f);
            if (Mathf.Abs(x) < .25f)
                x = .3f;
            if (shot.cross)
                x = -Mathf.Sign(x) * 1.9f;
            float depth = soft ? 1.45f : shot.kind == ShotKind.Smash ? 4.1f : 5.05f;
            if (shot.kind == ShotKind.Serve)
            {
                x = -Mathf.Sign(serverX) * (shot.cross ? 2.05f : 1.35f);
                depth = shot.power ? 5.8f : 4.75f;
            }
            return new Vector3(x, Court.BallRadius, -actor.end * depth);
        }
        /// <summary>Launch the shot.</summary>
        public static Vector3 Launch(ShotIntent shot, Vector3 ball, Vector3 target)
        {
            bool soft = shot.kind == ShotKind.Dink || shot.kind == ShotKind.Drop || shot.kind == ShotKind.Reset;
            float apex = soft ? Mathf.Max(1.5f, ball.y + .18f) : shot.kind == ShotKind.Smash ? ball.y + .10f :
                shot.power ? Mathf.Max(1.65f, ball.y + .13f) : Mathf.Max(2.25f, ball.y + .3f);
            var velocity = BallFlight.Launch(ball, target, apex);
            float margin = shot.power ? .045f : soft ? .10f : .14f;
            for (int attempt = 0; attempt < 28; attempt++)
            {
                float time = -ball.z / velocity.z, x = ball.x + velocity.x * time;
                float y = ball.y + velocity.y * time - .5f * BallFlight.Gravity * time * time;
                if (time <= 0 || Mathf.Abs(x) > Court.NetHalfSpan || y >= Court.NetHeight(x) + Court.BallRadius + margin)
                    break;
                apex += .15f;
                velocity = BallFlight.Launch(ball, target, apex);
            }
            return velocity;
        }

        // ---- Mouse aiming. Tunable design values from Doc/Proccess/PickleVerse_Mouse_Controls_Research.md, not calibrated against play data. ----

        /// <summary>Highest arc an aimed shot may take; a soft shot to a deep target becomes a lob capped here.</summary>
        public const float MaxApex = 5.5f;
        const float MinimumFlight = .25f;

        /// <summary>Requested horizontal pace in m/s for an aimed shot, from its family, kind and charge.</summary>
        public static float Pace(ShotIntent shot)
        {
            float c = Mathf.Clamp01(shot.charge);
            if (shot.kind == ShotKind.Serve)
                return shot.family == ShotFamily.Soft ? Mathf.Lerp(5f, 9f, c) : Mathf.Lerp(9f, 15f, c);
            if (shot.kind == ShotKind.Smash)
                return Mathf.Lerp(14f, 24f, c);
            return shot.family == ShotFamily.Soft ? Mathf.Lerp(3.5f, 9f, c) : Mathf.Lerp(9f, 20f, c);
        }

        /// <summary>Net clearance margin: soft shots keep a safe margin, hard shots trade margin for pace.</summary>
        public static float NetMargin(ShotIntent shot, HitGrade grade)
        {
            if (shot.family != ShotFamily.Hard)
                return .10f;
            float c = Mathf.Clamp01(shot.charge);
            float margin = Mathf.Lerp(.14f, .045f, c);
            // A Good (not Perfect) hard contact may skim the tape: the only way an aimed shot finds the net.
            return grade == HitGrade.Perfect ? margin : margin - .06f * c;
        }

        /// <summary>
        /// Velocity that lands on <paramref name="target"/> at the shot's pace. The flight time is lengthened, which
        /// raises the arc, when the ball would not clear the net; <paramref name="limited"/> reports that, or the apex cap.
        /// </summary>
        public static Vector3 Solve(ShotIntent shot, Vector3 ball, Vector3 target, float margin, out bool limited)
        {
            var flat = target - ball;
            flat.y = 0;
            float maxFlight = FlightTimeForApex(ball.y, target.y, MaxApex);
            float time = Mathf.Max(MinimumFlight, flat.magnitude / Mathf.Max(.5f, Pace(shot)));
            limited = time > maxFlight;
            time = Mathf.Min(time, maxFlight);
            var velocity = Velocity(ball, target, time);
            for (int attempt = 0; attempt < 48 && !ClearsNet(ball, velocity, margin) && time < maxFlight; attempt++)
            {
                limited = true;
                time = Mathf.Min(maxFlight, time * 1.05f);
                velocity = Velocity(ball, target, time);
            }
            return velocity;
        }

        /// <summary>Initial velocity that reaches <paramref name="to"/> from <paramref name="from"/> in <paramref name="time"/> seconds.</summary>
        public static Vector3 Velocity(Vector3 from, Vector3 to, float time) =>
            new Vector3((to.x - from.x) / time, (to.y - from.y + .5f * BallFlight.Gravity * time * time) / time, (to.z - from.z) / time);

        /// <summary>Flight time of the arc from height y0 to height y1 that peaks at <paramref name="apex"/>.</summary>
        public static float FlightTimeForApex(float y0, float y1, float apex)
        {
            apex = Mathf.Max(apex, Mathf.Max(y0, y1) + .08f);
            return Mathf.Sqrt(2f * (apex - y0) / BallFlight.Gravity) + Mathf.Sqrt(2f * (apex - y1) / BallFlight.Gravity);
        }

        /// <summary>True when the ball passes over the net with the margin, or does not cross between the posts.</summary>
        public static bool ClearsNet(Vector3 ball, Vector3 velocity, float margin)
        {
            if (Mathf.Abs(velocity.z) < .0001f || ball.z * velocity.z >= 0)
                return true;
            float time = -ball.z / velocity.z, x = ball.x + velocity.x * time;
            if (Mathf.Abs(x) > Court.NetHalfSpan)
                return true;
            float y = ball.y + velocity.y * time - .5f * BallFlight.Gravity * time * time;
            return y >= Court.NetHeight(x) + Court.BallRadius + margin;
        }

        /// <summary>Radius of the landing error around the target: grows with charge, a non-Perfect contact and overhold.</summary>
        public static float ScatterRadius(ShotFamily family, float charge, float overhold, HitGrade grade, bool volley)
        {
            bool perfect = grade == HitGrade.Perfect;
            float c2 = Mathf.Clamp01(charge) * Mathf.Clamp01(charge);
            float radius = family == ShotFamily.Soft
                ? (perfect ? .08f : .20f) + (perfect ? .20f : .45f) * c2
                : (perfect ? .10f : .25f) + (perfect ? .35f : .90f) * c2;
            if (volley)
                radius += .05f;
            return radius * (1 + Mathf.Clamp01(overhold));
        }

        /// <summary>
        /// Launch an aimed shot from <paramref name="ball"/>: scatter its target by charge, overhold and the contact
        /// grade, then solve the flight. <paramref name="limited"/> reports that the net or the apex cap slowed it.
        /// </summary>
        public static Vector3 LaunchAimed(ShotIntent shot, Vector3 ball, HitGrade grade, int seed, out bool limited)
        {
            float radius = ScatterRadius(shot.family, shot.charge, shot.overhold, grade, shot.BeforeBounce);
            var landing = Scatter(shot.target, radius, seed);
            return Solve(shot, ball, landing, NetMargin(shot, grade), out limited);
        }

        /// <summary>Deterministic landing point inside <paramref name="radius"/> of the target, uniform over the disc.</summary>
        public static Vector3 Scatter(Vector3 target, float radius, int seed)
        {
            var random = new System.Random(seed);
            double angle = random.NextDouble() * 2 * System.Math.PI, distance = radius * System.Math.Sqrt(random.NextDouble());
            return new Vector3(target.x + (float)(System.Math.Cos(angle) * distance), target.y, target.z + (float)(System.Math.Sin(angle) * distance));
        }
    }
}
