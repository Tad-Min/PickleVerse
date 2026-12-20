// Mục đích tệp: chữ mô tả hiệu ứng riêng của một skin.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh.
using System.Linq;

namespace PickleVerse.Shop
{
    /// <summary>Wording of the "exclusive effect" part of the product details.</summary>
    public static class ShopEffectPanel
    {
        /// <summary>One bullet per line of the offer's description.</summary>
        public static string Bullets(string text) => string.Join("\n", (text ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0)
            .Select(l => "<color=#F3E930>•</color><indent=1.1em>" + l + "</indent>"));
    }
}
