// Mục đích tệp: thành phần cửa hàng Launcher.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.Shop
{
    public sealed class ShopLauncher : MonoBehaviour
    {
        /// <summary>Open the shop.</summary>
        public void OpenShop()
        {
            LobbyNavigation.OpenShop();
        }
        /// <summary>Open the collection.</summary>
        public void OpenCollection()
        {
            LobbyNavigation.OpenCollection();
        }
    }
}
