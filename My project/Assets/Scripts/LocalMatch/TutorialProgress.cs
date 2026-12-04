// Mục đích tệp: thành phần hướng dẫn Progress.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using System;
using System.Threading.Tasks;
using PickleVerse.Progression;

namespace PickleVerse.LocalMatch
{
    public interface ITutorialProgressStore { /* Read the key. */ int Read(string key); /* Write the key. */ void Write(string key, int value); }
    public sealed class LocalTutorialProgressStore : ITutorialProgressStore
    {
        /// <summary>Read the key.</summary>
        public int Read(string key) => PlayerPrefs.GetInt(key, 0); /* Write the key. */ public void Write(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }
    public static class TutorialProgress
    {
        public const string CompletedKey = "PKV.Tutorial.Basic.Completed.v1", SkippedKey = "PKV.Tutorial.Basic.Skipped.v1";
        static ITutorialProgressStore storage;
        /// <summary>Read the completed.</summary>
        static bool Read(bool completed)
        {
            if (storage != null)
                return storage.Read(completed ? CompletedKey : SkippedKey) != 0;
            var runtime = ProgressionRuntime.Instance;
            if (!runtime || !runtime.Ready)
                throw new InvalidOperationException("Vui lòng tải hồ sơ trực tuyến trước.");
            return completed ? runtime.Snapshot.tutorial.completed : runtime.Snapshot.tutorial.skipped;
        }
        public static bool NeedsIntroduction => !Read(true) && !Read(false);
        public static bool Completed => Read(true);
        /// <summary>Write the completed.</summary>
        static Task WriteAsync(bool completed)
        {
            if (storage != null)
            {
                storage.Write(completed ? CompletedKey : SkippedKey, 1);
                return Task.CompletedTask;
            }
            return ProgressionRuntime.Instance.SetTutorialAsync(completed ? "completed" : "skipped", Guid.NewGuid().ToString("N"));
        }
        /// <summary>Complete the tutorial progress.</summary>
        public static Task CompleteAsync() => WriteAsync(true);
        /// <summary>Skip the tutorial progress.</summary>
        public static Task SkipAsync() => WriteAsync(false);
        // Kept for explicitly configured test adapters; runtime callers await the online command.
        /// <summary>Complete the tutorial progress.</summary>
        public static void Complete()
        {
            if (storage == null)
                throw new InvalidOperationException("Use CompleteAsync for online progress.");
            storage.Write(CompletedKey, 1);
        }
        /// <summary>Skip the tutorial progress.</summary>
        public static void Skip()
        {
            if (storage == null)
                throw new InvalidOperationException("Use SkipAsync for online progress.");
            storage.Write(SkippedKey, 1);
        }
        /// <summary>Configure the adapter.</summary>
        public static void Configure(ITutorialProgressStore adapter)
        {
            storage = adapter;
        }
        /// <summary>Reset the tutorial progress state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            storage = null;
        }
    }
}
