// Mục đích tệp: hình và màu của từng kiểu bài trong học viện, chọn trong Editor.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển.
using System;
using PickleVerse.Progression;
using PickleVerse.Settings;
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>The picture and the colour of every kind of drill.</summary>
    public sealed class DrillArt : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public TrainingSkill skill;
            public Sprite icon, accent;
            public Color field;
        }
        public Entry[] entries;

        public Entry For(TrainingSkill skill)
        {
            foreach (var entry in entries)
                if (entry.skill == skill)
                    return entry;
            return entries[0];
        }
        /// <summary>Put the drill's picture on the pieces "Icon" and "Accent"; their colours stay as authored.</summary>
        public Entry Draw(UiParts parts, TrainingSkill skill)
        {
            var entry = For(skill);
            parts.Picture("Icon").sprite = entry.icon;
            parts.Picture("Accent").sprite = entry.accent;
            parts.Show("Accent", entry.accent);
            return entry;
        }
    }
}
