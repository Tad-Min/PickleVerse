// Mục đích tệp: thành phần vợt Preview.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.EventSystems;

namespace PickleVerse.Shop
{
    public sealed class PaddlePreview : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler, IScrollHandler
    {
        public Transform pivot; public Camera previewCamera;
        public GameObject[] models;
        public string[] modelIds = System.Array.Empty<string>();
        public bool autoRotate = true;
        public float yaw = -18, pitch = -8, zoom = 1;
        Vector3 cameraStart;
        bool dragging;
        public int Selected { get; private set; }
        /// <summary>Initialize the paddle preview when Unity loads the component and update the camera start.</summary>
        void Awake()
        {
            cameraStart = previewCamera.transform.localPosition;
            Apply();
        }
        /// <summary>Use the camera.</summary>
        public void UseCamera(Camera camera)
        {
            previewCamera = camera;
            cameraStart = camera.transform.localPosition;
            Apply();
        }
        /// <summary>Update the paddle preview once per rendered frame.</summary>
        void Update()
        {
            if (autoRotate && !dragging)
            {
                yaw += Time.unscaledDeltaTime * 16;
                Apply();
            }
        }
        /// <summary>Select the paddle preview and update object visibility.</summary>
        public void Select(int index)
        {
            Selected = index;
            for (int i = 0; i < models.Length; i++)
                models[i].SetActive(i == index);
            ResetView();
        }
        /// <summary>Select the offer.</summary>
        public void SelectOffer(PaddleOffer offer, int index, int count)
        {
            if (models.Length > count)
                for (int i = count; i < models.Length; i++)
                    if (models[i])
                        Destroy(models[i]);
            if (models.Length != count)
                System.Array.Resize(ref models, count);
            if (modelIds.Length != count)
                System.Array.Resize(ref modelIds, count);
            if (models[index] && modelIds[index] != offer.id)
            {
                models[index].SetActive(false);
                Destroy(models[index]);
                models[index] = null;
            }
            if (!models[index])
            {
                models[index] = Instantiate(offer.previewPrefab, pivot);
                foreach (var t in models[index].GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = 30;
            }
            modelIds[index] = offer.id;
            Selected = index;
            for (int i = 0; i < models.Length; i++)
                if (models[i])
                    models[i].SetActive(i == index);
            ResetView();
        }
        /// <summary>Reset the view.</summary>
        public void ResetView()
        {
            yaw = -18;
            pitch = -8;
            zoom = 1;
            autoRotate = true;
            Apply();
        }
        /// <summary>Rotate the horizontal.</summary>
        public void Rotate(float horizontal, float vertical)
        {
            yaw = Mathf.Repeat(yaw + horizontal, 360);
            pitch = Mathf.Clamp(pitch + vertical, -65, 65);
            Apply();
        }
        /// <summary>Adjust the preview zoom by the requested step and clamp it to the supported range.</summary>
        public void ZoomBy(float amount)
        {
            zoom = Mathf.Clamp(zoom + amount, .42f, 1.65f);
            Apply();
        }
        /// <summary>Move the preview a step closer to the paddle.</summary>
        public void ZoomIn()
        {
            ZoomBy(-.12f);
        }
        /// <summary>Move the preview a step farther from the paddle.</summary>
        public void ZoomOut()
        {
            ZoomBy(.12f);
        }
        /// <summary>Apply the paddle preview.</summary>
        void Apply()
        {
            pivot.localRotation = Quaternion.Euler(pitch, yaw, 0);
            if (cameraStart != Vector3.zero)
                previewCamera.transform.localPosition = cameraStart * zoom;
        }
        /// <summary>Toggle the rotation.</summary>
        public void ToggleRotation()
        {
            autoRotate = !autoRotate;
        }
        /// <summary>Begin tracking the pointer drag and update the dragging.</summary>
        public void OnBeginDrag(PointerEventData e)
        {
            dragging = true;
            autoRotate = false;
        }
        /// <summary>Process the current pointer drag position.</summary>
        public void OnDrag(PointerEventData e)
        {
            Rotate(-e.delta.x * .42f, e.delta.y * .28f);
        }
        /// <summary>Finish tracking the pointer drag and update the dragging.</summary>
        public void OnEndDrag(PointerEventData e)
        {
            dragging = false;
        }
        /// <summary>Handle the scroll callback for paddle preview.</summary>
        public void OnScroll(PointerEventData e)
        {
            ZoomBy(-e.scrollDelta.y * .07f);
        }
    }
}
