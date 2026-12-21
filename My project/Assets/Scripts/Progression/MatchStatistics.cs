// Mục đích tệp: gom số liệu HLV của một người trong một ván thành từng loại cú đánh để vẽ thành thẻ số và thanh tỉ lệ.
// Nhóm chức năng: quản lý cấp độ, phần thưởng, danh mục và tiến trình luyện tập. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PickleVerse.Progression
{
    /// <summary>One kind of shot in a game: how many were played, how many went wrong, and in which ways.</summary>
    public sealed class ShotStatistics
    {
        public string technique = "", title = "";
        public int shots, errors;
        /// <summary>Each way the shot went wrong with its count, most frequent first; ways that never happened are left out.</summary>
        public readonly List<KeyValuePair<string, int>> faults = new List<KeyValuePair<string, int>>();
        /// <summary>Shots with no fault; never below zero when one shot broke several rules.</summary>
        public int Clean => System.Math.Max(0, shots - errors);
        /// <summary>Share of clean shots, from 0 to 1.</summary>
        public float CleanShare => shots == 0 ? 0 : (float)Clean / shots;
    }

    /// <summary>One player in one game: every kind of shot and the totals over them.</summary>
    public sealed class PlayerGameStatistics
    {
        public readonly List<ShotStatistics> shots = new List<ShotStatistics>();
        public int Shots => shots.Sum(s => s.shots);
        public int Errors => shots.Sum(s => s.errors);
        public int Clean => shots.Sum(s => s.Clean);
        public float CleanShare => Shots == 0 ? 0 : (float)Clean / Shots;
        public bool Empty => shots.Count == 0;
    }

    public static class MatchStatistics
    {
        /// <summary>
        /// Group the coach's metrics by kind of shot. Every rule of a kind is measured on the same shots, so the shots are the
        /// largest count of opportunities; the errors are added up over the rules. Kinds with the most errors come first, then
        /// the most played.
        /// </summary>
        public static PlayerGameStatistics Summarize(IEnumerable<TechniqueMetric> metrics)
        {
            var result = new PlayerGameStatistics();
            if (metrics == null)
                return result;
            foreach (var kind in metrics.Where(m => m != null && m.opportunities > 0).GroupBy(m => m.technique ?? ""))
            {
                var shot = new ShotStatistics { technique = kind.Key, title = Title(kind.Key), shots = kind.Max(m => m.opportunities), errors = kind.Sum(m => System.Math.Max(0, m.errors)) };
                foreach (var fault in kind.Where(m => m.errors > 0).GroupBy(m => m.code ?? "").Select(g => new KeyValuePair<string, int>(g.Key, g.Sum(m => m.errors)))
                             .OrderByDescending(f => f.Value).ThenBy(f => f.Key))
                    shot.faults.Add(fault);
                result.shots.Add(shot);
            }
            result.shots.Sort((a, b) => a.errors != b.errors ? b.errors.CompareTo(a.errors) : a.shots != b.shots ? b.shots.CompareTo(a.shots) : string.CompareOrdinal(a.title, b.title));
            return result;
        }

        /// <summary>The name of a kind of shot as the shot buttons in a match call it.</summary>
        public static string Title(string technique)
        {
            switch (technique)
            {
                case "Serve": return "Giao bóng";
                case "Return": return "Trả giao bóng";
                case "Drive": return "Đánh bạt";
                case "Dink": return "Bóng ngắn";
                case "Volley": return "Vô lê";
                case "Drop": return "Bỏ nhỏ";
                case "Smash": return "Đập bóng";
                case "Reset": return "Hãm bóng";
                case "Lob": return "Lốp bóng";
                default: return string.IsNullOrWhiteSpace(technique) ? "Cú khác" : technique.Trim();
            }
        }

        /// <summary>The ways a kind of shot went wrong on one line: "Đánh hụt 3 · Bóng chạm lưới 1".</summary>
        public static string Faults(ShotStatistics shot) => shot.faults.Count == 0 ? "Không có lỗi"
            : string.Join(" · ", shot.faults.Select(f => CoachingAnalysisText.Name(f.Key) + " " + f.Value));

        /// <summary>A whole percentage, never 100 % while a shot went wrong and never 0 % while one was clean.</summary>
        public static string Percent(float share, bool anyError, bool anyClean)
        {
            int value = UnityEngine.Mathf.RoundToInt(UnityEngine.Mathf.Clamp01(share) * 100);
            if (anyError && value == 100) value = 99;
            if (anyClean && value == 0) value = 1;
            return value + "%";
        }

        static readonly Regex Counted = new Regex(@"^\s*(?<what>.+?)\s*:\s*(?<errors>\d+)\s*/\s*(?<total>\d+)\s+lần quan sát(?:\s+trong\s+(?<period>.+?))?\s*\.?\s*$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Split the reason of a suggested drill, "Đánh hụt khi vô lê: 5/13 lần quan sát trong trận này", into what went wrong
        /// ("Đánh hụt khi vô lê"), the count ("5/13") and when ("trận này"). A reason in any other form is kept whole.
        /// </summary>
        public static bool SplitReason(string reason, out string what, out int errors, out int total, out string period)
        {
            var match = Counted.Match(reason ?? "");
            if (!match.Success)
            {
                what = (reason ?? "").Trim(); errors = total = 0; period = "";
                return false;
            }
            what = match.Groups["what"].Value;
            errors = int.Parse(match.Groups["errors"].Value);
            total = int.Parse(match.Groups["total"].Value);
            period = match.Groups["period"].Success ? match.Groups["period"].Value : "";
            return true;
        }
    }
}
