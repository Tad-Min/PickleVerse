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
        Quaternion cameraRotation = Quaternion.identity;
        bool dragging;
        public int Selected { get; private set; }
        /// <summary>The offer shown by the selected model.</summary>
        public PaddleOffer Offer { get; private set; }
        /// <summary>The selected preview model (an instance of the offer's preview prefab).</summary>
        public GameObject CurrentModel => Selected >= 0 && Selected < models.Length ? models[Selected] : null;
        /// <summary>True while the paddle is inspected full screen (detail view).</summary>
        public bool Presenting { get; private set; }
        /// <summary>True while a skin reveal drives the pivot and the camera; pointer input then asks to skip it.</summary>
        public bool Directed { get; set; }
        /// <summary>Raised when a paddle becomes inspected, or another paddle is selected while inspecting.</summary>
        public static event System.Action<PaddlePreview> Presented;
        /// <summary>Raised when the detail view closes.</summary>
        public static event System.Action<PaddlePreview> Withdrawn;
        /// <summary>Raised by drag, scroll or the preview buttons while <see cref="Directed"/>.</summary>
        public event System.Action SkipRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Presented = null;
            Withdrawn = null;
        }
        /// <summary>Initialize the paddle preview when Unity loads the component and update the camera start.</summary>
        void Awake()
        {
            cameraStart = previewCamera.transform.localPosition;
            cameraRotation = previewCamera.transform.localRotation;
            Apply();
        }
        /// <summary>Use the camera.</summary>
        public void UseCamera(Camera camera)
        {
            previewCamera = camera;
            cameraStart = camera.transform.localPosition;
            cameraRotation = camera.transform.localRotation;
            Apply();
        }
        /// <summary>Mark the paddle as inspected and notify listeners (skin reveals).</summary>
        public void Present()
        {
            Presenting = true;
            Presented?.Invoke(this);
        }
        /// <summary>Mark the detail view as closed and notify listeners.</summary>
        public void Withdraw()
        {
            if (!Presenting)
                return;
            Presenting = false;
            Withdrawn?.Invoke(this);
        }
        /// <summary>Give the pivot and the camera back to the player after a reveal, continuing from the given angles.</summary>
        public void Release(float releaseYaw, float releasePitch)
        {
            Directed = false;
            dragging = false;
            yaw = Mathf.Repeat(releaseYaw, 360);
            pitch = releasePitch;
            zoom = 1;
            autoRotate = true;
            if (previewCamera && cameraStart != Vector3.zero)
                previewCamera.transform.localRotation = cameraRotation;
            Apply();
        }
        /// <summary>Update the paddle preview once per rendered frame.</summary>
        void Update()
        {
            if (Directed)
                return;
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
            Offer = offer;
            for (int i = 0; i < models.Length; i++)
                if (models[i])
                    models[i].SetActive(i == index);
            ResetView();
            if (Presenting)
                Presented?.Invoke(this);
        }
        /// <summary>Reset the view.</summary>
        public void ResetView()
        {
            if (Directed)
                return;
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
            if (Directed)
            {
                SkipRequested?.Invoke();
                return;
            }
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
            if (Directed)
            {
                SkipRequested?.Invoke();
                return;
            }
            autoRotate = !autoRotate;
        }
        /// <summary>Begin tracking the pointer drag and update the dragging.</summary>
        public void OnBeginDrag(PointerEventData e)
        {
            if (Directed)
            {
                SkipRequested?.Invoke();
                return;
            }
            dragging = true;
            autoRotate = false;
        }
        /// <summary>Process the current pointer drag position.</summary>
        public void OnDrag(PointerEventData e)
        {
            if (Directed)
                return;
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
