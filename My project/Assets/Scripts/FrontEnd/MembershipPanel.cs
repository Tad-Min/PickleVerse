// Mục đích tệp: thành phần Membership Panel.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
#if !UNITY_SERVER
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using PickleVerse.Progression;
using PickleVerse.Services.Api;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PickleVerse.FrontEnd
{
    public sealed class MembershipPanel : MonoBehaviour
    {
        static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_ANDROID
        const bool Supported = true;
#else
        const bool Supported = false;
#endif
        static MembershipPanel current;
        CancellationTokenSource lifetime;
        ProgressionRuntime runtime;
        GameObject cover;
        UiParts sheet;
        GameObject previousFocus;
        bool busy, activated, locked;
        string error;

        /// <summary>Open the offer of the current scene. "locked" explains that the chosen mode needs a membership.</summary>
        public static void Show(bool locked = false)
        {
            if (!current || current.cover.activeSelf || FrontEndModalInput.IsOpen || SceneLoading.IsBlocking || SettingsOverlay.IsOpen) return;
            if (FrontEndModalInput.TryAcquire(current)) current.Open(locked);
        }
        void Awake()
        {
            cover = transform.Find("Cover").gameObject;
            sheet = cover.transform.Find("SafeArea/Window").GetComponent<UiParts>();
            sheet.Click("Later", Close);
            sheet.Click("Buy", () => _ = Buy());
        }
        void OnEnable() => current = this;
        void OnDisable()
        {
            Close();
            if (current == this) current = null;
        }
        void Open(bool needed)
        {
            locked = needed;
            runtime = ProgressionRuntime.Instance;
            previousFocus = EventSystem.current?.currentSelectedGameObject;
            lifetime = new CancellationTokenSource();
            busy = activated = false;
            error = null;
            cover.SetActive(true);
            ProgressionRuntime.MembershipChanged += Render;
            ProgressionRuntime.Changed += Render;
            EventSystem.current?.SetSelectedGameObject(sheet.Press("Buy").gameObject);
            Render();
            if (runtime && runtime.IsAuthenticated) _ = Read();
        }
        void Close()
        {
            if (!cover || !cover.activeSelf) return;
            ProgressionRuntime.MembershipChanged -= Render;
            ProgressionRuntime.Changed -= Render;
            lifetime.Cancel();
            lifetime.Dispose();
            cover.SetActive(false);
            FrontEndModalInput.Release(this);
            if (previousFocus && previousFocus.activeInHierarchy) EventSystem.current?.SetSelectedGameObject(previousFocus);
        }
        void Update()
        {
            if (cover.activeSelf && Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
        }

        /// <summary>Render the current state of the membership panel and update the interactable.</summary>
        void Render()
        {
            if (!this || !cover.activeSelf) return;
            var offer = runtime ? runtime.CurrentMembership : null;
            bool signedIn = runtime && runtime.IsAuthenticated;
            bool member = runtime && runtime.HasMembership;
            if (offer != null)
            {
                sheet.Text("Price", offer.priceVnd.ToString("N0", Vietnamese) + " đ");
                sheet.Text("Benefit 3", "Nhận " + offer.eliteTokenBonus.ToString("N0", Vietnamese) + " Elite Token khi kích hoạt");
            }
            else
            {
                sheet.Text("Price", signedIn && error == null ? "…" : "—");
                sheet.Text("Benefit 3", "Nhận Elite Token khi kích hoạt");
            }
            bool pending = offer?.pendingCheckout?.IsOpen == true;
            sheet.Text("Caption", locked && !member ? "Chế độ này cần gói thành viên" : "Thanh toán một lần, dùng vĩnh viễn");
            var action = sheet.Press("Buy");
            action.GetComponentInChildren<TMP_Text>(true).text = member ? "ĐÃ KÍCH HOẠT" : busy ? "ĐANG XỬ LÝ" : offer == null && error != null ? "TẢI LẠI" :
                pending ? "THANH TOÁN" : "MUA NGAY";
            action.interactable = signedIn && Supported && !busy && !member && (offer?.checkoutEnabled == true || offer == null && error != null);
            sheet.Text("Status", member ? (activated ? "Thanh toán thành công. Gói thành viên đã được kích hoạt." : "Gói thành viên đang hoạt động.") :
                error ?? (!signedIn ? "Đăng nhập để mua gói thành viên." :
                !Supported ? "Thanh toán trên Windows hoặc bản Android cài APK trực tiếp." :
                offer?.active == true ? "Đang cập nhật quyền thành viên và ví…" :
                offer == null ? "Đang lấy thông tin gói thành viên…" :
                !offer.checkoutEnabled ? "Thanh toán PayOS hiện chưa khả dụng." :
                pending ? "Hoàn tất tại PayOS rồi quay lại game để cập nhật." : "Thanh toán qua PayOS rồi quay lại game để cập nhật."),
                error != null ? ScreenUiTheme.Coral : ScreenUiTheme.Faded);
        }

        /// <summary>Read the membership panel.</summary>
        async Task Read()
        {
            busy = true;
            error = null;
            Render();
            try { await runtime.ReadMembershipAsync(lifetime.Token); }
            catch (OperationCanceledException) { }
            catch (Exception failure) { error = failure.Message; }
            finally { busy = false; Render(); }
        }

        /// <summary>Buy the membership panel.</summary>
        async Task Buy()
        {
            if (busy || !Supported || !runtime || !runtime.IsAuthenticated || runtime.HasMembership) return;
            if (runtime.CurrentMembership == null) { await Read(); return; }
            busy = true;
            error = null;
            Render();
            try
            {
                var offer = await runtime.CheckoutMembershipAsync(lifetime.Token);
                if (!this) return;
                if (offer.active) return;
                var checkout = offer.pendingCheckout;
                if (checkout == null || !checkout.IsOpen || !checkout.HasSafeUrl)
                    throw new InvalidOperationException("Liên kết thanh toán PayOS chưa sẵn sàng. Hãy thử lại.");
                activated = true;
                Application.OpenURL(checkout.checkoutUrl);
            }
            catch (OperationCanceledException) { }
            catch (Exception failure) { error = failure.Message; }
            finally { busy = false; Render(); }
        }
    }
}
#endif
