using UnityEngine;

namespace PickleVerse.Settings
{
    public static class LobbyEtching
    {
        public static void AddTo(RectTransform surface, bool small = false)
        {
            if (surface.Find("Inlaid Courtwork"))
                return;
            var library = UiSpriteLibrary.Current;
            var image = UiSpriteLibrary.CreateImage("Inlaid Courtwork", surface, small ? library.etchingCompact : library.etching);
            var rect = image.rectTransform;
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var rule = UiSpriteLibrary.CreateImage("Gold Rule", rect, library.etchingRule).rectTransform;
            rule.anchorMin = new Vector2(0, 1);
            rule.anchorMax = new Vector2(.28f, 1);
            rule.offsetMin = new Vector2(22, -1.5f);
            rule.offsetMax = new Vector2(0, -.5f);
        }
    }
}
