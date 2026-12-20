// Mục đích tệp: thành phần di chuyển Foley.
// Nhóm chức năng: phát nhạc, hiệu ứng âm thanh và điều khiển âm lượng. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.Audio
{
    /// <summary>Distance-based steps: no footsteps while blocked, idle, paused or teleported.</summary>
    public sealed class MovementFoley
    {
        // A stride at full speed lasts 0.28 s. Two steps closer than this are one step heard twice.
        const float ShortestStep = .2f;
        Vector3 previous;
        bool initialized, moving, wasRunning;
        float distance, sinceStep = ShortestStep;
        /// <summary>
        /// Reset the movement foley state. The time since the last step is kept: online a new point moves the actor a
        /// few frames after the player may walk again, and the step already heard must not sound twice.
        /// </summary>
        public void Reset()
        {
            initialized = moving = wasRunning = false;
            distance = 0;
        }
        /// <summary>
        /// Advance the footsteps to <paramref name="position"/>. Without a <paramref name="speed"/> the distance covered
        /// in <paramref name="dt"/> tells whether the actor moves, which needs a new position on every call. Online the
        /// position changes on a network tick and this runs on every frame: pass the simulated speed, or each frame
        /// between two ticks counts as a stop and the first step sounds again on the next tick.
        /// </summary>
        public void Step(Vector3 position, bool running, float dt, bool canMove = true, float speed = -1)
        {
            sinceStep += Mathf.Max(0, dt);
            if (!initialized)
            {
                previous = position;
                initialized = true;
                return;
            }
            float travelled = Vector3.Distance(position, previous);
            previous = position;
            if (!canMove || dt <= 0 || travelled > 1 || (speed >= 0 ? speed : travelled / dt) < .2f)
            {
                distance = 0;
                moving = wasRunning = false;
                return;
            }
            // Walking off and breaking into a run each count as a step: the next one is a whole stride away.
            bool starts = running ? !wasRunning : !moving;
            float stride = running ? 1.65f : 1.4f;
            moving = true;
            wasRunning = running;
            distance = starts ? travelled : distance + travelled;
            if (!starts && distance < stride)
                return;
            distance %= stride;
            if (sinceStep < ShortestStep)
                return;
            sinceStep = 0;
            SfxPlayer.Play(running ? GameSfx.ShoeSkid : GameSfx.Footstep, position);
        }
    }

    public sealed class ServeCountdownCue
    {
        int last = -1;
        /// <summary>Reset the serve countdown cue state and stop the active operation.</summary>
        public void Reset()
        {
            last = -1;
            SfxPlayer.Stop(GameSfx.Countdown);
        }
        /// <summary>Advance the serve countdown cue state.</summary>
        public void Step(float elapsed)
        {
            int second = Mathf.FloorToInt(elapsed + .0001f);
            if (second < 0 || second >= 10 || second == last)
                return;
            last = second;
            SfxPlayer.Play(GameSfx.Countdown);
        }
    }
}
