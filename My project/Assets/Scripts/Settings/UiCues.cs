// Mục đích tệp: báo cho phần âm thanh biết một mảnh giao diện vừa hiện ra.
// Nhóm chức năng: chuyển động giao diện. Màn hình chỉ báo; tiếng lật thẻ và số tiếng phát cùng lúc do UiSounds quyết định.
using System;
using UnityEngine;

namespace PickleVerse.Settings
{
    /// <summary>What the screens tell the sound. Nothing here plays or loads anything.</summary>
    public static class UiCues
    {
        public static event Action Appeared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Appeared = null;

        /// <summary>
        /// A card, a row or a page comes into view. A panel may wait in the scene with its canvas switched off; what happens
        /// in it then is not heard.
        /// </summary>
        public static void Appear(Component piece)
        {
            if (Appeared == null || !piece.gameObject.activeInHierarchy)
                return;
            var canvas = piece.GetComponentInParent<Canvas>();
            if (canvas && canvas.enabled && canvas.rootCanvas.enabled)
                Appeared();
        }
    }
}
