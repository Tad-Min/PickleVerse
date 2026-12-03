// Mục đích tệp: thành phần Equipped vợt.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;

namespace PickleVerse.Shop
{
    /// <summary>Local player/menu binding. Network replicas use the replicated skin id instead.</summary>
    public sealed class EquippedPaddle : MonoBehaviour
    {
        public PaddleAppearance appearance;
        IPlayerEconomy economy; int generation;
        /// <summary>Activate the equipped paddle when Unity enables the component and refresh the now.</summary>
        void OnEnable()
        {
            economy = PlayerEconomy.Service;
            economy.Changed += Refresh;
            RefreshNow();
        }
        /// <summary>Refresh the equipped paddle state.</summary>
        void Refresh(PlayerEconomyState state)
        {
            if (appearance)
                appearance.Apply(state.equippedPaddle);
        }
        /// <summary>Deactivate the equipped paddle when Unity disables the component and update the changed.</summary>
        void OnDisable()
        {
            generation++;
            if (economy != null)
                economy.Changed -= Refresh;
            economy = null;
        }
        /// <summary>Attach the paddle.</summary>
        public static EquippedPaddle Attach(GameObject paddle)
        {
            var binding = paddle.GetComponent<EquippedPaddle>();
            if (!binding)
            {
                binding = paddle.AddComponent<EquippedPaddle>();
                binding.appearance = PaddleAppearance.Attach(paddle);
            }
            if (!binding.appearance)
                binding.appearance = PaddleAppearance.Attach(paddle);
            // AddComponent invokes OnEnable before serialized references are assigned.
            binding.RefreshNow();
            return binding;
        }
        /// <summary>Refresh the now.</summary>
        async void RefreshNow()
        {
            int run = ++generation;
            var provider = economy ?? PlayerEconomy.Service;
            // Lobby characters are enabled before login. The Changed subscription supplies
            // the real selection when the authenticated inventory has finished loading.
            if (provider is OnlinePlayerEconomy)
            {
                var runtime = PickleVerse.Progression.ProgressionRuntime.Instance;
                if (!runtime || !runtime.Ready)
                {
                    Refresh(new PlayerEconomyState());
                    return;
                }
            }
            try
            {
                var state = await provider.ReadAsync();
                if (this && isActiveAndEnabled && generation == run)
                    Refresh(state);
            }
            catch (Exception e)
            {
                if (this && isActiveAndEnabled && generation == run)
                    Debug.LogWarning("Paddle selection unavailable: " + e.Message);
            }
        }
    }
}
