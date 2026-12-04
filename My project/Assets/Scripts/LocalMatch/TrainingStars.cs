// Mục đích tệp: thành phần luyện tập Stars.
// Nhóm chức năng: xử lý trận đấu cục bộ, bot, luyện tập, hướng dẫn và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using PickleVerse.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.LocalMatch
{
    public sealed class TrainingStars : MonoBehaviour
    {
        [SerializeField, Range(0, 3)] int stars;
        [SerializeField] Image[] starImages = new Image[3];
        [SerializeField] Color filled = new Color(1, .81f, .35f);
        [SerializeField] Color empty = new Color(.26f, .32f, .42f);

        void OnEnable() => SetRating(stars);
        void OnValidate() => ApplyColors();

        public void SetRating(int value)
        {
            stars = Mathf.Clamp(value, 0, 3);
            Sprite starSprite = null;
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i])
                    continue;
                if (!starSprite)
                    starSprite = Resources.Load<Sprite>("UiSprites/TrainingStar");
                var image = UiImageFactory.Create("Star " + (i + 1), transform, starSprite);
                image.preserveAspect = true;
                var rect = image.rectTransform;
                rect.anchorMin = new Vector2((i + .035f) / 3, .012f);
                rect.anchorMax = new Vector2((i + .965f) / 3, .988f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                starImages[i] = image;
            }
            ApplyColors();
        }

        void ApplyColors()
        {
            for (int i = 0; i < starImages.Length; i++)
                if (starImages[i])
                    starImages[i].color = i < stars ? filled : empty;
        }
    }
}
