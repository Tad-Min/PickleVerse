// Mục đích tệp: thành phần giao diện Style Sheet.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using UnityEngine;

namespace PickleVerse.Settings
{
    public enum UiColorRole
    {
        Ink, Text, Muted, Mint, Gold, Background, Surface, Card, Error, Warning, Dim,
        WhiteText, Champagne, WarmGold, SoftMint
    }

    public enum UiMaterialRole { Panel, Quiet, Action, Background }
    public enum UiFontRole { Menu, Mode, Match, Multiplayer, Default, Italic, BoldItalic }
    public enum UiButtonRole { Standard, Lobby, Glass, Profile, Login, Music, Home, Default }
    public enum UiTextRole { Title, Heading, Body, Caption, Hint }

    [Serializable]
    public sealed class UiPalette
    {
        public Color ink = new Color32(20, 30, 47, 255);
        public Color text = new Color32(241, 245, 255, 255);
        public Color muted = new Color32(164, 181, 207, 255);
        public Color mint = new Color32(143, 233, 216, 255);
        public Color gold = new Color32(232, 205, 158, 255);
        public Color background = new Color32(10, 17, 32, 255);
        public Color surface = new Color32(22, 35, 56, 255);
        public Color card = new Color32(26, 41, 64, 255);
        public Color error = new Color32(255, 150, 140, 255);
        public Color warning = new Color32(255, 200, 120, 255);
        public Color dim = new Color(.01f, .02f, .05f, .78f);
        public Color whiteText = Color.white;
        public Color champagne = new Color(1, .91f, .77f);
        public Color warmGold = new Color32(231, 205, 160, 255);
        public Color softMint = new Color32(131, 213, 190, 255);

        public Color Get(UiColorRole role) => role switch
        {
            UiColorRole.Ink => ink,
            UiColorRole.Text => text,
            UiColorRole.Muted => muted,
            UiColorRole.Mint => mint,
            UiColorRole.Gold => gold,
            UiColorRole.Background => background,
            UiColorRole.Surface => surface,
            UiColorRole.Card => card,
            UiColorRole.Error => error,
            UiColorRole.Warning => warning,
            UiColorRole.Dim => dim,
            UiColorRole.WhiteText => whiteText,
            UiColorRole.Champagne => champagne,
            UiColorRole.WarmGold => warmGold,
            UiColorRole.SoftMint => softMint,
            _ => Color.white
        };
    }

    [Serializable]
    public sealed class UiTypeScale
    {
        [Min(1)] public float title = 34;
        [Min(1)] public float heading = 24;
        [Min(1)] public float body = 22;
        [Min(1)] public float caption = 18;
        [Min(1)] public float hint = 16;

        public float Get(UiTextRole role) => role switch
        {
            UiTextRole.Title => title,
            UiTextRole.Heading => heading,
            UiTextRole.Caption => caption,
            UiTextRole.Hint => hint,
            _ => body
        };
    }
}
