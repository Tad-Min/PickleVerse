// Mục đích tệp: thành phần luyện tập bộ điều phối Persistence.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Threading.Tasks;
using PickleVerse.Progression;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    public sealed partial class TrainingDirector
    {
        float lastSave;
        Task saves = Task.CompletedTask;
        string completionRequest;

        /// <summary>Queue the final training result and show the server-confirmed summary or save error.</summary>
        async void Finish()
        {
            if (completing || Session == null || Session.completed)
                return;
            completing = true;
            Phase = TrainingPhase.Finished;
            ResetFlight();
            SetTouch(false);
            Feedback = "Đang xác nhận kết quả trên máy chủ…";
            try
            {
                var state = await QueueSave(Clone(Session), true);
                if (!this)
                    return;
                Session = Clone(state.player.training.active);
                CoachingRuntime.Instance?.Close(coachingSession);
                Feedback = Session.passed ? (Session.review ? "Ôn lại hoàn thành • tiến bộ đã được lưu, không có phần thưởng." : "Hoàn thành • " + Session.rewardTokenpad + " Tokenpad và " + Session.rewardXp + " XP đã vào ví.") : "Chưa đạt • cần " + Lesson.required + " cú thành công. Xem lỗi và luyện lại.";
            }
            catch (Exception error)
            {
                if (this)
                    Feedback = "Chưa lưu được kết quả: " + error.Message + " Bấm làm lại để gửi lại kết quả.";
            }
            finally
            {
                completing = false;
                if (this)
                    hud.ShowResults();
            }
        }
        /// <summary>Checkpoint the active training attempt when forced or when its save interval elapses.</summary>
        public async void SaveActive(bool force = true)
        {
            if (!force && elapsed - lastSave < 30) return;
            lastSave = elapsed;
            telemetry?.Checkpoint();
            try
            {
                await SaveActiveAsync();
            }
            catch (Exception error)
            {
                if (this)
                    Feedback = "Chưa đồng bộ tiến trình: " + error.Message;
            }
        }
        /// <summary>Queue a checkpoint when the current training attempt is still eligible to save.</summary>
        Task SaveActiveAsync()
        {
            if (Session == null || Session.completed || Phase == TrainingPhase.Finished || !ProgressionRuntime.Exists)
                return saves;
            return QueueSave(Clone(Session), false);
        }
        /// <summary>Serialize training saves and retain the same request ID for retries of a completion.</summary>
        Task<OnlineGameSnapshot> QueueSave(TrainingAttempt copy, bool complete)
        {
            string request = complete ? (completionRequest ?? (completionRequest = Guid.NewGuid().ToString("N"))) : Guid.NewGuid().ToString("N");
            var pending = SaveAfter(saves, copy, complete, request);
            saves = pending;
            return pending;
        }
        /// <summary>Wait for the prior save, then submit the current snapshot even if the prior save failed.</summary>
        async Task<OnlineGameSnapshot> SaveAfter(Task previous, TrainingAttempt copy, bool complete, string request)
        {
            try
            {
                await previous;
            }
            catch { /* A later cumulative checkpoint can retry the failed write. */ }
            return await ProgressionRuntime.Instance.SaveTrainingAsync(copy, complete, request);
        }

        /// <summary>Copy a training attempt so queued saves are independent of subsequent in-memory changes.</summary>
        static TrainingAttempt Clone(TrainingAttempt a) => JsonUtility.FromJson<TrainingAttempt>(JsonUtility.ToJson(a));
    }
}
