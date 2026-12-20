// Mục đích tệp: ghi giá của một skin lên các mảnh giá dựng sẵn.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh.
using PickleVerse.Settings;

namespace PickleVerse.Shop
{
    /// <summary>
    /// A price is drawn with the ball of its currency. The prefab has four versions side by side: Tokenpad only,
    /// Elite only, both, and "no longer sold"; exactly one of them is shown.
    /// </summary>
    public static class ShopPrice
    {
        public enum Kind { None, Token, Elite, Both }
        public static Kind Of(PaddleOffer offer) => offer.tokenpadPrice > 0 ? offer.elitePrice > 0 ? Kind.Both : Kind.Token : offer.elitePrice > 0 ? Kind.Elite : Kind.None;

        public static void Write(UiParts place, PaddleOffer offer, string key = "Price", bool hidden = false)
        {
            var kind = Of(offer);
            foreach (var each in new[] { Kind.None, Kind.Token, Kind.Elite, Kind.Both })
                place.Show($"{key} {each}", each == kind && !hidden);
            if (kind == Kind.Token) place.Text($"{key} Token Text", offer.tokenpadPrice.ToString("N0"));
            if (kind == Kind.Elite) place.Text($"{key} Elite Text", offer.elitePrice.ToString("N0"));
            if (kind != Kind.Both) return;
            place.Text($"{key} Both Token", offer.tokenpadPrice.ToString("N0"));
            place.Text($"{key} Both Elite", offer.elitePrice.ToString("N0"));
        }
    }
}
