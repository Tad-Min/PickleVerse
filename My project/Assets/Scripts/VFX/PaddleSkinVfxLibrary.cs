// Mục đích tệp: thành phần vợt ngoại trang VFX Library.
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;

namespace PickleVerse.VFX
{
    /// <summary>All paddle-skin effects, loaded from Resources/VFX/PaddleSkinVfxLibrary.</summary>
    [CreateAssetMenu(menuName = "PickleVerse/VFX/Paddle skin VFX library")]
    public sealed class PaddleSkinVfxLibrary : ScriptableObject
    {
        public const string ResourcePath = "VFX/PaddleSkinVfxLibrary";
        public PaddleSkinVfxProfile[] profiles = Array.Empty<PaddleSkinVfxProfile>();

        /// <summary>Find the paddle skin VFX profile.</summary>
        public PaddleSkinVfxProfile Find(string skinId)
        {
            if (string.IsNullOrEmpty(skinId))
                return null;
            foreach (var p in profiles)
                if (p && p.skinId == skinId)
                    return p;
            return null;
        }
    }
}
