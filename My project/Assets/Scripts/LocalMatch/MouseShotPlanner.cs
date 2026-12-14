// Mục đích tệp: suy ra kỹ thuật và thời điểm chạm cho cú đánh bằng chuột.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Người chơi chọn họ cú, lực và đích; game suy ra kỹ thuật từ ngữ cảnh.
using System;
using UnityEngine;
using PickleVerse.Rules;

namespace PickleVerse.LocalMatch
{
    /// <summary>What the game knows about a mouse shot when it plans the swing.</summary>
    public struct ShotContext
    {
        public ShotFamily family;
        public float charge;
        public bool serving, volley;
        public float contactHeight, playerDepth, targetDepth;
    }

    /// <summary>Maps the family, the target and the predicted contact to one of the existing shot kinds.</summary>
    public static class ShotClassifier
    {
        public const float NearNet = 3.0f, DeepTarget = 4.5f, SmashHeight = 1.65f, PowerCharge = .6f;

        /// <summary>Choose the shot kind for the supplied context.</summary>
        public static ShotKind Kind(in ShotContext c)
        {
            if (c.serving)
                return ShotKind.Serve;
            if (c.family == ShotFamily.Hard)
                return c.contactHeight >= SmashHeight ? ShotKind.Smash : c.volley ? ShotKind.Volley : ShotKind.Drive;
            if (c.volley)
                return ShotKind.Reset;
            if (c.targetDepth > DeepTarget)
                return ShotKind.Lob;
            return c.playerDepth <= NearNet ? ShotKind.Dink : ShotKind.Drop;
        }

        /// <summary>Build the aimed intent for the supplied context and landing target.</summary>
        public static ShotIntent Intent(in ShotContext c, Vector3 target, float overhold)
        {
            var kind = Kind(c);
            return new ShotIntent(kind, c.family == ShotFamily.Hard && (c.charge >= PowerCharge || kind == ShotKind.Smash))
            {
                aimed = true,
                target = target,
                charge = Mathf.Clamp01(c.charge),
                overhold = Mathf.Clamp01(overhold),
                family = c.family
            };
        }
    }

    /// <summary>The player's body as the planner sees it: enough to repeat the movement and reach prediction.</summary>
    public struct PlannerBody
    {
        public Vector3 position, velocity;
        public Matrix4x4 localToWorld;
        public Vector2 movement;
        public bool run, inKitchen;
        public int end;
        public float walkSpeed, runSpeed;
        public Rect? bounds;
        public Func<ShotIntent, bool, Vector3> contactOffset;

        /// <summary>Capture the planner body of a match actor.</summary>
        public static PlannerBody Of(MatchActor actor) => new PlannerBody
        {
            position = actor.transform.position,
            velocity = actor.Velocity,
            localToWorld = actor.transform.localToWorldMatrix,
            inKitchen = actor.InKitchen,
            movement = actor.MovementIntent,
            run = actor.MovementRun,
            end = actor.end,
            walkSpeed = actor.walkSpeed,
            runSpeed = actor.runSpeed,
            bounds = actor.MovementBounds,
            contactOffset = actor.ContactOffset
        };
    }

    /// <summary>A planned mouse shot: the intent and when and where the paddle should meet the ball.</summary>
    public struct MouseShotPlan
    {
        public ShotIntent intent;
        public float contactTime;
        public Vector3 contactPoint;
        /// <summary>True when the contact is inside the swing window that a swing starting now can reach.</summary>
        public bool StartNow => contactTime <= intent.ContactDelay + MouseShotPlanner.LateAllowance;
        /// <summary>True when the planned contact is before the bounce (a volley, a reset or an overhead in the air).</summary>
        public bool Volley => !afterBounce;
        public bool afterBounce;
    }

    /// <summary>
    /// Plans a released mouse shot against the incoming ball. Volley or groundstroke follows from the release timing:
    /// the candidate whose contact best matches a swing starting now wins. The first two strokes always wait for the
    /// bounce, as the drive and dink keys do today. A player standing in the kitchen also waits for the bounce when
    /// the bounced ball is reachable, since a volley there is a fault.
    /// </summary>
    public static class MouseShotPlanner
    {
        /// <summary>A release up to this long before the swing must start is held and started on time.</summary>
        public const float EarlyBuffer = .25f;
        public const float LateAllowance = .08f, Reach = .85f, MinimumContact = .10f;
        /// <summary>
        /// An overhead catches only within .16 m of the raised paddle (no front assist), so it is preferred only when the
        /// ball passes this close to the overhead contact. A looser overhead is kept as a last resort.
        /// </summary>
        public const float SmashReach = .30f;
        const float Step = 1f / 120;

        /// <summary>
        /// Plan a rally shot. Returns false when no reachable contact exists inside the window and buffer. Contacts sooner
        /// than <paramref name="minimumContact"/> are ignored (the online authority lowers it to cover network delay).
        /// </summary>
        public static bool Plan(in PlannerBody body, ShotFamily family, float charge, float overhold, Vector3 target,
            Vector3 ball, Vector3 velocity, bool bounced, bool mustBounce, out MouseShotPlan plan, float minimumContact = MinimumContact)
        {
            plan = default;
            var context = new ShotContext
            {
                family = family,
                charge = charge,
                targetDepth = Mathf.Abs(target.z),
                playerDepth = Mathf.Abs(body.position.z)
            };
            bool found = false, foundVolley = false;
            float bestWait = float.PositiveInfinity, bestError = float.PositiveInfinity;
            // Pass 0: before the bounce, pass 1: after the bounce, pass 2: overhead at either.
            for (int pass = 0; pass < 3; pass++)
            {
                if (pass == 0 && (mustBounce || bounced))
                    continue;
                if (pass == 2 && family != ShotFamily.Hard)
                    continue;
                context.volley = pass == 0;
                context.contactHeight = pass == 2 ? ShotClassifier.SmashHeight : 0;
                var intent = ShotClassifier.Intent(context, target, overhold);
                int phase = pass == 0 ? -1 : pass == 1 ? 1 : 0;
                if (!Search(body, intent, ball, velocity, bounced, phase, pass == 2 ? ShotClassifier.SmashHeight : 0,
                    pass == 2 && mustBounce, out float time, out var point, out float error, out bool afterBounce, minimumContact))
                    continue;
                float wait = Mathf.Max(0, time - (intent.ContactDelay + LateAllowance));
                bool better;
                if (!found)
                    better = true;
                else if (pass == 2)
                    // A close overhead is preferred to a volley or drive of the same high ball when it is not clearly later.
                    better = error <= SmashReach && wait <= bestWait + .10f && !(body.inKitchen && !afterBounce);
                else if (pass == 1 && foundVolley && body.inKitchen)
                    better = true;
                else
                    better = wait < bestWait - .0001f || Mathf.Abs(wait - bestWait) <= .0001f && error < bestError;
                if (!better)
                    continue;
                found = true;
                foundVolley = pass == 0;
                bestWait = wait;
                bestError = error;
                plan = new MouseShotPlan { intent = intent, contactTime = time, contactPoint = point, afterBounce = afterBounce };
            }
            return found;
        }

        /// <summary>
        /// Find the moment the ball comes closest to the paddle contact of <paramref name="intent"/>. Phase -1 accepts
        /// only samples before the bounce, 1 only after, 0 either. Mirrors <see cref="PaddleContact.Anticipation"/>.
        /// </summary>
        public static bool Search(in PlannerBody body, ShotIntent intent, Vector3 ball, Vector3 velocity, bool bounced,
            int phase, float minHeight, bool requireBounce, out float time, out Vector3 point, out float error, out bool afterBounce,
            float minimumContact = MinimumContact)
        {
            Vector3 p = ball, v = velocity, position = body.position, bodyVelocity = body.velocity, start = position;
            Vector3 forehand = body.localToWorld.MultiplyPoint3x4(body.contactOffset(intent, false));
            Vector3 backhand = body.localToWorld.MultiplyPoint3x4(body.contactOffset(intent, true));
            float limit = intent.ContactDelay + LateAllowance + EarlyBuffer;
            time = 0;
            point = ball;
            error = float.PositiveInfinity;
            afterBounce = bounced;
            for (float t = Step; t <= limit + .00001f; t += Step)
            {
                BallFlight.Integrate(ref p, ref v, Step);
                if (p.y <= Court.BallRadius && v.y < 0)
                {
                    // A second bounce on this side ends the point.
                    if (bounced)
                        break;
                    bounced = true;
                    BallFlight.Rebound(ref p, ref v);
                }
                MatchMovement.Step(ref position, ref bodyVelocity, body.movement, body.run, true, body.end, Step, body.walkSpeed, body.runSpeed, body.bounds);
                if (t < minimumContact - .00001f || p.z * body.end <= .05f || phase < 0 && bounced || phase > 0 && !bounced ||
                    requireBounce && !bounced || p.y < minHeight)
                    continue;
                Vector3 movement = position - start;
                float e = Mathf.Min((p - forehand - movement).sqrMagnitude, (p - backhand - movement).sqrMagnitude);
                if (e < error)
                {
                    error = e;
                    time = t;
                    point = p;
                    afterBounce = bounced;
                }
            }
            if (error > Reach * Reach)
                return false;
            error = Mathf.Sqrt(error);
            return true;
        }
    }
}
