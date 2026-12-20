// Mục đích tệp: thành phần cửa hàng chi tiết Presentation.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;

namespace PickleVerse.Shop
{
    /// <summary>Use the main camera for a full-viewport studio (the white grid room) while keeping the HUD on that camera.</summary>
    public sealed class ShopDetailPresentation : MonoBehaviour
    {
        public ShopScreen screen;
        public Camera uiCamera, studioCamera;
        public GameObject fullScreenInput;
        public float detailFov = 34;
        Transform originalParent;
        Vector3 originalPosition;
        Quaternion originalRotation;
        float originalFov;
        int originalMask;
        Color originalBackground;
        bool initialized, showing;
        public bool Showing => showing;
        /// <summary>Initialize the shop detail presentation.</summary>
        void Initialize()
        {
            if (initialized)
                return;
            initialized = true;
            originalParent = uiCamera.transform.parent;
            originalPosition = uiCamera.transform.localPosition;
            originalRotation = uiCamera.transform.localRotation;
            originalFov = uiCamera.fieldOfView;
            originalMask = uiCamera.cullingMask;
            originalBackground = uiCamera.backgroundColor;
        }
        /// <summary>Show the shop detail presentation and update object visibility.</summary>
        public void Show()
        {
            Initialize();
            fullScreenInput.SetActive(true);
            studioCamera.enabled = false;
            var studio = studioCamera.transform.parent;
            PaddlePreviewRoom.Ensure(studio).ResetLighting();
            // 3/4 view into the white grid room, at the studio camera's distance
            PaddlePreviewRoom.CameraPose(studioCamera.transform.localPosition.magnitude, out var position, out var rotation);
            uiCamera.transform.SetParent(studio, false);
            uiCamera.transform.localPosition = position;
            uiCamera.transform.localRotation = rotation;
            uiCamera.fieldOfView = detailFov;
            uiCamera.cullingMask = (1 << 30) | (1 << 5);
            uiCamera.backgroundColor = new Color(.018f, .032f, .055f);
            uiCamera.enabled = true;
            screen.preview.UseCamera(uiCamera);
            screen.preview.ResetView();
            showing = true;
            screen.preview.Present();
        }
        /// <summary>Hide the shop detail presentation and update object visibility.</summary>
        public void Hide()
        {
            Initialize();
            screen.preview.Withdraw();
            fullScreenInput.SetActive(false);
            screen.preview.ResetView();
            screen.preview.UseCamera(studioCamera);
            studioCamera.enabled = false;
            uiCamera.transform.SetParent(originalParent, false);
            uiCamera.transform.localPosition = originalPosition;
            uiCamera.transform.localRotation = originalRotation;
            uiCamera.fieldOfView = originalFov;
            uiCamera.cullingMask = originalMask;
            uiCamera.backgroundColor = originalBackground;
            uiCamera.enabled = false;
            showing = false;
        }
    }
}
