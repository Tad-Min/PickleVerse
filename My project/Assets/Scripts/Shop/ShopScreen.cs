// Mục đích tệp: điều khiển cửa hàng và bộ sưu tập.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh. Giao diện dựng sẵn trong Prefabs/UI/Shop Panel.prefab và Collection Panel.prefab; mã ở đây đổ dữ liệu và nhận thao tác.
using System;
using System.Linq;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PickleVerse.Shop
{
    public sealed class ShopScreen : MonoBehaviour
    {
        [Tooltip("The SafeArea object of the shop or collection prefab.")]
        public RectTransform safeArea;
        public bool collectionMode;
        public PaddlePreview preview;
        public ShopDetailPresentation detailPresentation;

        enum Page { Featured, All, Detail }
        UiParts ui;
        UiRows products;
        GameObject court;
        PlayerEconomyState wallet;
        IPlayerEconomy economy;
        ShopCurrency pendingCurrency;
        string requestId;
        bool busy;
        Page page, browsing;

        public int Selected { get; private set; }
        public PaddleOffer[] Items => collectionMode ? PlayerEconomy.Catalog.CollectionItems : PlayerEconomy.Catalog.paddles;
        public PaddleOffer Offer => Items[Selected];
        /// <summary>"Tap to skip" line shown over a skin reveal.</summary>
        public TMP_Text SkipHint => safeArea.parent.Find("Skip Hint").GetComponent<TMP_Text>();
        bool Confirming => !collectionMode && ui.Find("Confirm").gameObject.activeSelf;

        async void Awake()
        {
            ui = safeArea.GetComponent<UiParts>();
            court = safeArea.parent.Find("Court").gameObject;
            economy = PlayerEconomy.Service;
            economy.Changed += Refresh;
            products = new UiRows(ui.Part(collectionMode ? "Slot" : "Product"));
            Bind();
            browsing = collectionMode ? Page.All : Page.Featured;
            Open(browsing);
            Rebuild();
            if (Items.Length > 0)
                Choose(0);
            wallet = await economy.ReadAsync();
            if (!this)
                return;
            if (collectionMode)
                Choose(Mathf.Max(0, Array.FindIndex(Items, item => item.id == wallet.equippedPaddle)));
            Refresh(wallet);
        }
        void Bind()
        {
            ui.Click("Back", Back);
            ui.Get<TMP_InputField>("Search").onValueChanged.AddListener(_ => Rebuild());
            ui.Click("Zoom In", preview.ZoomIn);
            ui.Click("Zoom Out", preview.ZoomOut);
            ui.Click("Reset View", preview.ResetView);
            ui.Click("Auto Rotate", preview.ToggleRotation);
            if (collectionMode)
            {
                ui.Click("Equip", Equip);
                ui.Click("Equip Detail", Equip);
                ui.Click("View", () => OpenProduct(Selected));
                return;
            }
            ui.Click("Featured Tab", () => Open(Page.Featured));
            ui.Click("All Tab", () => Open(Page.All));
            ui.Click("Buy", () => RequestPurchase(ShopBuyButtons.Only(Offer)));
            ui.Click("Buy Token", () => RequestPurchase(ShopCurrency.Tokenpad));
            ui.Click("Buy Elite", () => RequestPurchase(ShopCurrency.Elite));
            ui.Click("Confirm Buy", ConfirmPurchase);
            ui.Click("Cancel Buy", CancelPurchase);
            RenderFeatured();
        }
        void Start()
        {
            foreach (string name in collectionMode ? new[] { "Back", "Equip", "View", "Equip Detail" } : new[] { "Back", "Featured Tab", "All Tab", "Hero", "Hero Open", "Buy", "Buy Token", "Buy Elite", "Confirm Buy", "Cancel Buy" })
                UiInteractionVfx.BindNavigation(this, ui.Press(name));
            Focus();
        }
        void Update()
        {
            // The studio is drawn only while a paddle is being inspected.
            bool inspecting = page == Page.Detail;
            if (detailPresentation.uiCamera.enabled != inspecting)
                detailPresentation.uiCamera.enabled = inspecting;
            if (preview.enabled != inspecting)
                preview.enabled = inspecting;
            if (!FrontEndModalInput.IsOpen && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Back();
        }
        void OnDestroy()
        {
            if (economy != null)
                economy.Changed -= Refresh;
        }

        /// <summary>Show one page and leave the studio when the player goes back to the shelves.</summary>
        void Open(Page next)
        {
            if (Confirming)
                return;
            bool leaving = page == Page.Detail && next != Page.Detail;
            page = next;
            if (next != Page.Detail)
                browsing = next;
            bool detail = next == Page.Detail;
            court.SetActive(!detail);
            ui.Show("Browse", !detail);
            ui.Show("Detail Page", detail);
            if (!collectionMode)
            {
                ui.Show("Featured Page", browsing == Page.Featured);
                ui.Show("All Page", browsing == Page.All);
                ScreenUiTheme.Selection(ui.Press("Featured Tab"), browsing == Page.Featured);
                ScreenUiTheme.Selection(ui.Press("All Tab"), browsing == Page.All);
            }
            BackLabel(!detail ? "Về sảnh" : collectionMode ? "Bộ sưu tập" : browsing == Page.Featured ? "Nổi bật" : "Tất cả sản phẩm");
            if (detail)
                detailPresentation.Show();
            else if (leaving || !detailPresentation.Showing)
                detailPresentation.Hide();
            Focus();
        }
        /// <summary>The tape behind the back paddle is as long as its words.</summary>
        void BackLabel(string text)
        {
            var label = ui.Label("Back Label");
            label.text = text;
            ((RectTransform)ui.Find("Back Tape")).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, label.GetPreferredValues(text).x + 46);
        }
        void Focus()
        {
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(ui.Press("Back").gameObject);
        }

        /// <summary>The newest skin in the large frame, the four before it below, and the paddle in use on the clipboard.</summary>
        void RenderFeatured()
        {
            var order = PlayerEconomy.Catalog.NewestFirst();
            ui.Show("Hero", order.Length > 0);
            for (int i = 0; i < 4; i++)
                ui.Show("Recent " + (i + 1), i + 1 < order.Length);
            if (order.Length == 0)
                return;
            var offers = PlayerEconomy.Catalog.paddles;
            var newest = offers[order[0]];
            ui.Text("Hero Title", newest.title);
            ui.Text("Hero Collection", newest.collection);
            ui.Text("Hero Description", newest.description);
            ui.Picture("Hero Image").sprite = newest.thumbnail;
            ShopPrice.Write(ui, newest, "Hero Price");
            ui.Click("Hero", () => OpenProduct(order[0]));
            ui.Click("Hero Open", () => OpenProduct(order[0]));
            for (int i = 1; i < 5 && i < order.Length; i++)
            {
                int index = order[i];
                var offer = offers[index];
                var card = ui.Part("Recent " + i);
                bool owned = wallet != null && wallet.Owns(offer.id);
                card.Text("Title", offer.title);
                card.Text("Collection", ShortCollection(offer.collection));
                card.Picture("Image").sprite = offer.thumbnail;
                card.Show("Price Token", offer.tokenpadPrice > 0);
                card.Show("Price Elite", offer.elitePrice > 0);
                card.Text("Price Token Text", offer.tokenpadPrice.ToString("N0"));
                card.Text("Price Elite Text", offer.elitePrice.ToString("N0"));
                card.Text("Owned", owned ? "Đã sở hữu" : offer.ForSale ? "" : "Ngừng bán");
                var press = card.GetComponent<Button>();
                press.onClick.RemoveAllListeners();
                press.onClick.AddListener(() => OpenProduct(index));
            }
            var used = wallet == null ? PlayerEconomy.Catalog.defaultPaddle : PlayerEconomy.Catalog.Find(wallet.equippedPaddle) ?? PlayerEconomy.Catalog.defaultPaddle;
            ui.Text("In Use Title", used.title);
            ui.Text("In Use Note", used.description);
            ui.Picture("In Use Image").sprite = used.thumbnail;
        }
        static string ShortCollection(string name) => (name ?? "").Replace("BỘ SƯU TẬP ", "").Replace(" COLLECTION", "");

        /// <summary>Draw the shelf again: every item that matches the search box.</summary>
        void Rebuild()
        {
            string term = ui.Get<TMP_InputField>("Search").text.Trim();
            var items = Items;
            var order = collectionMode ? Enumerable.Range(0, items.Length).ToArray() : PlayerEconomy.Catalog.NewestFirst();
            products.Clear();
            foreach (int index in order.Where(i => Matches(items[i], term)))
                if (collectionMode) AddSlot(index);
                else AddProduct(index);
            ui.Show("Empty", products.Count == 0);
            ui.Text("Count", collectionMode ? $"{items.Count(item => wallet != null && wallet.Owns(item.id))} / {items.Length} vợt" : $"{products.Count} sản phẩm");
        }
        static bool Matches(PaddleOffer offer, string term) => string.IsNullOrEmpty(term) || (offer.title ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 || (offer.collection ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        void AddProduct(int index)
        {
            var offer = Items[index];
            var card = products.Add("Product " + offer.id);
            card.Text("Title", offer.title);
            card.Text("Collection", offer.collection);
            card.Picture("Image").sprite = offer.thumbnail;
            card.Show("Owned Tape", wallet != null && wallet.Owns(offer.id));
            ShopPrice.Write(card, offer);
            card.Click("Open", () => OpenProduct(index));
            var press = card.GetComponent<Button>();
            press.onClick.RemoveAllListeners();
            press.onClick.AddListener(() => OpenProduct(index));
        }
        void AddSlot(int index)
        {
            var offer = Items[index];
            var slot = products.Add("Slot " + offer.id);
            bool owned = wallet != null && wallet.Owns(offer.id), chosen = index == Selected;
            slot.Text("Name", offer.title);
            slot.Picture("Image").sprite = offer.thumbnail;
            // A paddle still to be bought stays in the dark, also on the yellow plate of the chosen one.
            slot.Picture("Image").color = owned ? Color.white : new Color(.36f, .4f, .42f);
            slot.Show("Plate", !chosen);
            slot.Picture("Plate").color = owned ? ScreenUiTheme.CarbonLight : ScreenUiTheme.Carbon;
            slot.Show("Plate Chosen", chosen);
            slot.Show("Lock", !owned);
            slot.Show("In Use Tape", wallet != null && wallet.equippedPaddle == offer.id);
            var press = slot.GetComponent<Button>();
            press.onClick.RemoveAllListeners();
            press.onClick.AddListener(() =>
            {
                if (busy) return;
                Choose(index);
                Rebuild();
            });
        }

        /// <summary>Make a skin the current one without leaving the page.</summary>
        void Choose(int index)
        {
            if (busy || index < 0 || index >= Items.Length)
                return;
            Selected = index;
            ui.Text("Title", Offer.title);
            ui.Text("Collection", Offer.collection);
            ui.Text("Description", Offer.description);
            ui.Show("Effect", Offer.HasEffect);
            // Without an effect to describe the board is shorter; the price stays at its foot.
            ((RectTransform)ui.Find("Detail Card")).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Offer.HasEffect ? 537 : 357);
            ui.Text("Effect Title", Offer.effectTitle);
            ui.Text("Effect Details", ShopEffectPanel.Bullets(Offer.effectDetails));
            if (collectionMode)
            {
                ui.Text("Chosen Title", Offer.title);
                ui.Show("Chosen Effect Tape", Offer.HasEffect);
                ui.Text("Chosen Effect", Offer.effectTitle);
                ui.Text("Chosen Effect Info", Offer.HasEffect ? Offer.effectDetails.Split('\n')[0] : Offer.description);
            }
            if (wallet != null)
                RenderOffer();
        }
        /// <summary>Open the 3D view of a skin.</summary>
        public void OpenProduct(int index)
        {
            if (busy || Confirming || index < 0 || index >= Items.Length)
                return;
            Choose(index);
            preview.SelectOffer(Offer, index, Items.Length);
            Open(Page.Detail);
        }
        void Refresh(PlayerEconomyState state)
        {
            wallet = state;
            if (Items.Length == 0)
                return;
            if (!collectionMode)
                RenderFeatured();
            Rebuild();
            RenderOffer();
        }
        /// <summary>Price, balance and buttons of the current skin.</summary>
        void RenderOffer()
        {
            bool owned = wallet.Owns(Offer.id);
            if (collectionMode)
            {
                bool used = wallet.equippedPaddle == Offer.id;
                string state = used ? "Đang dùng ở đại sảnh và khi thi đấu" : owned ? "Đã sở hữu, sẵn sàng thi đấu" : "Chưa sở hữu. Xem ở cửa hàng để mua.";
                ui.Text("Chosen State", state);
                ui.Text("State", state);
                foreach (string name in new[] { "Equip", "Equip Detail" })
                {
                    var equip = ui.Press(name);
                    equip.GetComponentInChildren<TMP_Text>(true).text = used ? "ĐANG DÙNG" : "SỬ DỤNG";
                    equip.interactable = !busy && owned && !used;
                }
                return;
            }
            var buttons = new ShopBuyButtons(Offer, owned);
            ShopPrice.Write(ui, Offer, "Price", owned);
            ui.Show("Buy", buttons.single);
            ui.Show("Buy Token", buttons.tokenpad);
            ui.Show("Buy Elite", buttons.elite);
            ui.Press("Buy").GetComponentInChildren<TMP_Text>(true).text = buttons.label;
            ui.Press("Buy").interactable = !busy && ShopBuyButtons.CanBuy(Offer, wallet, ShopBuyButtons.Only(Offer));
            ui.Press("Buy Token").interactable = !busy && ShopBuyButtons.CanBuy(Offer, wallet, ShopCurrency.Tokenpad);
            ui.Press("Buy Elite").interactable = !busy && ShopBuyButtons.CanBuy(Offer, wallet, ShopCurrency.Elite);
            var only = ShopBuyButtons.Only(Offer);
            string problem = ShopBuyButtons.Problem(Offer, wallet);
            ui.Text("After", problem ?? (owned ? "Xem trong bộ sưu tập để sử dụng" : buttons.single ? $"Số dư sau khi mua: {wallet.Balance(only) - Offer.Price(only):N0}" : ""),
                problem != null ? ScreenUiTheme.SoftCoral : ScreenUiTheme.Muted);
        }

        /// <summary>Equip the selected.</summary>
        async void Equip()
        {
            if (!collectionMode || busy || wallet == null || !wallet.Owns(Offer.id))
                return;
            busy = true;
            RenderOffer();
            string failure = null;
            try
            {
                if (await economy.EquipPaddleAsync(Offer.id) != EquipStatus.Success)
                    failure = "Chưa dùng được skin này.";
                if (this)
                    wallet = await economy.ReadAsync();
            }
            catch (Exception error)
            {
                failure = "Chưa lưu lựa chọn: " + error.Message;
            }
            busy = false;
            if (!this)
                return;
            Refresh(wallet);
            if (failure == null)
                return;
            ui.Text("Chosen State", failure);
            ui.Text("State", failure);
        }

        /// <summary>Request the purchase.</summary>
        void RequestPurchase(ShopCurrency currency)
        {
            if (collectionMode || busy || Confirming || wallet == null || wallet.Owns(Offer.id) || Offer.Price(currency) <= 0)
                return;
            pendingCurrency = currency;
            requestId = Guid.NewGuid().ToString("N");
            long balance = wallet.Balance(currency), cost = Offer.Price(currency);
            ui.Text("Confirm Title", Offer.title);
            ui.Text("Confirm Collection", Offer.collection);
            ui.Picture("Confirm Image").sprite = Offer.thumbnail;
            ui.Text("Balance Now", balance.ToString("N0"));
            ui.Text("Cost", cost.ToString("N0"));
            ui.Text("Balance After", (balance - cost).ToString("N0"));
            foreach (string line in new[] { "Balance Now", "Cost", "Balance After" })
            {
                ui.Show(line + " Token", currency == ShopCurrency.Tokenpad);
                ui.Show(line + " Elite", currency == ShopCurrency.Elite);
            }
            ui.Text("Confirm Note", "Skin được lưu vào bộ sưu tập của bạn.");
            ui.Press("Confirm Buy").interactable = balance >= cost;
            ui.Show("Confirm", true);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(ui.Press("Cancel Buy").gameObject);
        }
        /// <summary>Confirm the purchase.</summary>
        async void ConfirmPurchase()
        {
            if (busy || !Confirming)
                return;
            busy = true;
            ui.Press("Confirm Buy").interactable = ui.Press("Cancel Buy").interactable = false;
            ui.Text("Confirm Note", "Đang xác nhận giao dịch…");
            string message;
            try
            {
                var result = await economy.PurchaseAsync(Offer.id, pendingCurrency, requestId);
                if (!this)
                    return;
                wallet = result.wallet;
                message = result.Success ? "Đã mua. Đổi vợt trong bộ sưu tập" : result.status == PurchaseStatus.InsufficientFunds ? "Chưa đủ số dư" : result.status == PurchaseStatus.AlreadyOwned ? "Đã sở hữu" : "Chưa mua được";
            }
            catch (Exception error)
            {
                if (!this)
                    return;
                // Keep the sheet open: nothing was taken, and the player can read why.
                busy = false;
                ui.Text("Confirm Note", "Chưa hoàn tất: " + error.Message);
                ui.Press("Confirm Buy").interactable = ui.Press("Cancel Buy").interactable = true;
                return;
            }
            busy = false;
            ui.Press("Cancel Buy").interactable = true;
            ui.Show("Confirm", false);
            Refresh(wallet);
            ui.Text("After", message);
            Focus();
        }
        void CancelPurchase()
        {
            if (busy)
                return;
            ui.Show("Confirm", false);
            Focus();
        }
        /// <summary>One step back: the purchase sheet, the 3D view, then the lobby.</summary>
        public void Back()
        {
            if (busy)
                return;
            if (Confirming)
                CancelPurchase();
            else if (page == Page.Detail)
                Open(browsing);
            else
                LobbyNavigation.ReturnToLobby();
        }
    }
}
