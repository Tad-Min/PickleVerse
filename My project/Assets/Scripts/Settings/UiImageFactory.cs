using UnityEngine;

namespace PickleVerse.Settings
{
    public static class UiImageFactory
    {
        public static UnityEngine.UI.Image CreateIcon(string name, Transform parent, Sprite sprite, Color tint)
        {
            var image = Create(name, parent, sprite);
            image.color = tint;
            image.preserveAspect = true;
            return image;
        }

        public static UnityEngine.UI.Image Create(string name, Transform parent, Sprite sprite)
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
