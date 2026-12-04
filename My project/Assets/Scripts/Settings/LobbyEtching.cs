using UnityEngine;

namespace PickleVerse.Settings
{
    public static class LobbyEtching
    {
        public static void AddTo(RectTransform surface, bool small = false)
        {
            if (surface.Find("Inlaid Courtwork"))
                return;
            var etching = Resources.Load<Sprite>(small ? "UiSprites/EtchingCompact" : "UiSprites/Etching");
            var image = UiImageFactory.Create("Inlaid Courtwork", surface, etching);
            var rect = image.rectTransform;
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var rule = UiImageFactory.Create("Gold Rule", rect, Resources.Load<Sprite>("UiSprites/EtchingRule")).rectTransform;
            rule.anchorMin = new Vector2(0, 1);
            rule.anchorMax = new Vector2(.28f, 1);
            rule.offsetMin = new Vector2(22, -1.5f);
            rule.offsetMax = new Vector2(0, -.5f);
        }
    }
}
