// Mục đích tệp: các mảnh của thanh ngoại tuyến, bảng làm quen và tờ đồng bộ, dựng sẵn trong Prefabs/UI/Training Access.prefab.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi.
#if !UNITY_SERVER
using PickleVerse.Settings;
using UnityEngine;

namespace PickleVerse.FrontEnd
{
    /// <summary>Scene side of the training access flow. TrainingAccessOverlay finds it in the Menu, Training and Tutorial scenes.</summary>
    public sealed class TrainingAccessView : MonoBehaviour
    {
        UiParts banner, dialog;
        public RectTransform Cover => (RectTransform)transform.Find("Cover");
        public UiParts Banner => banner ? banner : banner = transform.Find("SafeArea/Banner").GetComponent<UiParts>();
        public UiParts Dialog => dialog ? dialog : dialog = transform.Find("Cover/SafeArea 2/Window").GetComponent<UiParts>();
    }
}
#endif
