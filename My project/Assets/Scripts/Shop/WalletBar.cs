// Mục đích tệp: thành phần Wallet Bar.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using TMPro;
using UnityEngine;

namespace PickleVerse.Shop
{
    public sealed class WalletBar : MonoBehaviour
    {
        public TMP_Text tokenpad, elite;
        IPlayerEconomy economy;
        /// <summary>Activate the wallet bar when Unity enables the component and refresh the displayed state.</summary>
        async void OnEnable()
        {
            economy = PlayerEconomy.Service;
            economy.Changed += Refresh;
            try
            {
                var state = await economy.ReadAsync();
                if (this && isActiveAndEnabled)
                    Refresh(state);
            }
            catch (System.Exception error)
            {
                if (this && isActiveAndEnabled)
                    Debug.LogWarning("Không tải được ví: " + error.Message);
            }
        }
        /// <summary>Refresh the wallet bar state.</summary>
        void Refresh(PlayerEconomyState wallet)
        {
            tokenpad.text = wallet.tokenpad.ToString("N0");
            elite.text = wallet.elite.ToString("N0");
        }
        /// <summary>Deactivate the wallet bar when Unity disables the component and update the changed.</summary>
        void OnDisable()
        {
            if (economy != null)
                economy.Changed -= Refresh;
        }
    }
}
