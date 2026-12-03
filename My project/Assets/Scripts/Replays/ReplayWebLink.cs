// Mục đích tệp: thành phần phát lại Web Link.
// Nhóm chức năng: ghi, lưu và phát lại diễn biến trận đấu. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#nullable disable
using System;
using System.Linq;

namespace PickleVerse.Replays
{
    public sealed class ReplayWebLink
    {
        public string MatchId { get; }
        public string Code { get; }
        /// <summary>Create the replay web link from the supplied match, code.</summary>
        ReplayWebLink(string match, string code) { MatchId = match; Code = code; }
        /// <summary>Check whether the replay web link matches the token condition.</summary>
        public static bool IsToken(string value) => value != null && value.Length == 64 &&
            value.All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'f');
        /// <summary>Attempt to parse the link and report whether it succeeds.</summary>
        public static bool TryParse(string value, out ReplayWebLink link)
        {
            link = null;
            if (string.IsNullOrEmpty(value) || value.Length > 512 || value != value.Trim() || value.Any(char.IsControl) ||
                !Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != "pickleverse" || uri.Host != "replay" ||
                !string.IsNullOrEmpty(uri.UserInfo) || uri.Port != -1 || !string.IsNullOrEmpty(uri.Fragment) ||
                uri.AbsolutePath.Length != 33 || !Guid.TryParseExact(uri.AbsolutePath.Substring(1), "N", out var match) ||
                !uri.Query.StartsWith("?code=", StringComparison.Ordinal) || !IsToken(uri.Query.Substring(6)))
                return false;
            string id = match.ToString("N"), code = uri.Query.Substring(6);
            if (value != "pickleverse://replay/" + id + "?code=" + code) return false;
            link = new ReplayWebLink(id, code);
            return true;
        }
    }
}
