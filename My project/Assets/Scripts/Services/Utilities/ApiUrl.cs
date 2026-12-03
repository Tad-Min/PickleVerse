// Mục đích tệp: thành phần Api Url.
// Nhóm chức năng: giao tiếp API, tài khoản và các dịch vụ hỗ trợ game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;

namespace PickleVerse.Services.Utilities
{
    public static class ApiUrl
    {
        /// <summary>Build the base URL.</summary>
        public static string Build(string baseUrl, string path, bool development, bool allowRemoteHttpInDevelopment = false)
        {
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var root) ||
                root.Scheme != Uri.UriSchemeHttps && root.Scheme != Uri.UriSchemeHttp ||
                root.UserInfo.Length > 0 || root.Query.Length > 0 || root.Fragment.Length > 0)
                throw new ArgumentException("Địa chỉ API không hợp lệ.");
            if (root.Scheme == Uri.UriSchemeHttp && (!development || !root.IsLoopback && !allowRemoteHttpInDevelopment))
                throw new ArgumentException("API cần HTTPS. HTTP chỉ được dùng với localhost hoặc máy chủ development đã cho phép.");
            if (string.IsNullOrEmpty(path) || !path.StartsWith("api/", StringComparison.Ordinal) || path.Contains("..") || path.Contains(":") || path.Contains("\\"))
                throw new ArgumentException("Đường dẫn API không hợp lệ.");
            return root.AbsoluteUri.TrimEnd('/') + "/" + path;
        }
    }
}
