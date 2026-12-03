// Mục đích tệp: thành phần giao diện Sprite Library.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;

namespace PickleVerse.Settings
{
    public enum ArenaGlyph
    {
        Home, Progress, Career, Collection, Shop, Settings, Music, Book, Arrow, Previous, Next, Play, Pause,
        Close, Star, Orbit, RecordFrame, Run,
        // Preserve the IDs of the original glyphs in the sprite library.
        Minimize = 20, Power, Display, Shield, Sync, CloudOff, Check, Lock, Position
    }

    [CreateAssetMenu(menuName = "PickleVerse/UI/Sprite Library")]
    public sealed class UiSpriteLibrary : ScriptableObject
    {
        [Serializable]
        struct GlyphSprite
        {
            public ArenaGlyph glyph;
            public Sprite sprite;
        }

        [SerializeField] GlyphSprite[] glyphs;
        public Sprite matchCircle, matchRing, matchHalo, matchCheck, resultGlow, presenceDot;
        public Sprite trainingStar, swipeArc, swipeArcFocused, swipeArcEcho, interactionSweep;
        public Sprite etching, etchingCompact, etchingRule;
        public Sprite windowBorder, windowTitle, windowAccent;

        static UiSpriteLibrary current;
        public static UiSpriteLibrary Current => current ? current : (current = Resources.Load<UiSpriteLibrary>("UI Sprite Library"));

        public Sprite Glyph(ArenaGlyph glyph)
        {
            foreach (var entry in glyphs)
                if (entry.glyph == glyph)
                    return entry.sprite;
            return null;
        }

        public static void SetGlyph(UnityEngine.UI.Image image, ArenaGlyph glyph)
        {
            image.sprite = Current.Glyph(glyph);
            image.preserveAspect = true;
        }

        public static UnityEngine.UI.Image CreateGlyph(string name, Transform parent, ArenaGlyph glyph, Color tint)
        {
            var image = CreateImage(name, parent, Current.Glyph(glyph));
            image.color = tint;
            image.preserveAspect = true;
            return image;
        }

        public static UnityEngine.UI.Image CreateImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}
