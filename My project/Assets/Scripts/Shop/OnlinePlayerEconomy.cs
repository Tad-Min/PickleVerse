// Mục đích tệp: thành phần trực tuyến người chơi kinh tế.
// Nhóm chức năng: quản lý cửa hàng, vật phẩm, tiền tệ và lựa chọn ở sảnh. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PickleVerse.Progression;

namespace PickleVerse.Shop
{
    public sealed class OnlinePlayerEconomy : IPlayerEconomy, IDisposable
    {
        public event Action<PlayerEconomyState> Changed;
        ProgressionRuntime Runtime => ProgressionRuntime.Instance;
        /// <summary>Create the online player economy with its initial state.</summary>
        public OnlinePlayerEconomy()
        {
            ProgressionRuntime.Changed += Refresh;
            if (Runtime && Runtime.Ready)
                ApplyCatalog();
        }
        /// <summary>Return the current for online player economy.</summary>
        PlayerEconomyState Current()
        {
            if (!Runtime.Ready)
                throw new InvalidOperationException("Dữ liệu cửa hàng chưa được tải từ máy chủ.");
            var inventory = Runtime.Snapshot.inventory;
            return new PlayerEconomyState
            {
                tokenpad = inventory.tokenpad,
                elite = inventory.elite,
                owned = inventory.owned.ToList(),
                equippedPaddle = inventory.equippedPaddle
            };
        }
        /// <summary>Refresh the online player economy state and apply the catalog.</summary>
        void Refresh()
        {
            if (!Runtime)
                return;
            if (!Runtime.Ready)
            {
                Changed?.Invoke(new PlayerEconomyState());
                return;
            }
            ApplyCatalog();
            Changed?.Invoke(Current());
        }
        /// <summary>Apply the catalog.</summary>
        void ApplyCatalog() => Merge(PlayerEconomy.Catalog, Runtime.Snapshot.catalog.cosmetics);

        /// <summary>
        /// Takes titles, descriptions and prices from the server. An item that this build has no model for (added in
        /// the CMS, or sold only in a newer build) is skipped: an exception here would leave through
        /// ProgressionRuntime.Changed and stop every profile load and command of the player.
        /// </summary>
        public static void Merge(ShopCatalog catalog, IReadOnlyCollection<OnlineCosmeticOffer> offers)
        {
            var modelled = catalog.Modelled;   // the full list, kept across merges: a skin published later comes back
            foreach (var remote in offers)
            {
                var item = string.IsNullOrEmpty(remote.id) ? null
                    : remote.id == ShopCatalog.DefaultPaddleId ? catalog.defaultPaddle : Array.Find(modelled, p => p.id == remote.id);
                if (item == null)
                    continue;
                item.title = remote.title;
                item.description = remote.description;
                item.collection = remote.collection;
                item.tokenpadPrice = remote.tokenpadPrice;
                item.elitePrice = remote.elitePrice;
                item.gemstone = remote.gemstone;
                item.releaseOrder = remote.releaseOrder;
            }
            catalog.paddles = modelled.Where(p => offers.Any(c => c.id == p.id)).ToArray();
        }
        /// <summary>Read the player economy state.</summary>
        public async Task<PlayerEconomyState> ReadAsync()
        {
            await Runtime.EnsureReadyAsync();
            ApplyCatalog();
            return Current();
        }
        /// <summary>Obtain the purchase result through command.</summary>
        public async Task<PurchaseResult> PurchaseAsync(string itemId, ShopCurrency currency, string requestId)
        {
            await Runtime.CommandAsync("purchase", new { RequestId = requestId, Code = itemId, Currency = currency == ShopCurrency.Tokenpad ? "Tokenpad" : "EliteToken" });
            return new PurchaseResult { status = PurchaseStatus.Success, wallet = Current() };
        }
        /// <summary>Equip the paddle.</summary>
        public async Task<EquipStatus> EquipPaddleAsync(string itemId)
        {
            await Runtime.CommandAsync("equip", new { RequestId = Guid.NewGuid().ToString("N"), Code = itemId });
            return EquipStatus.Success;
        }
        // Match finalization awards the server wallet atomically; the UI cannot grant extra money.
        /// <summary>Grant the match reward.</summary>
        public Task<bool> GrantMatchRewardAsync(string matchId, bool online, bool won) => Task.FromResult(false);
        /// <summary>Release the resources owned by the online player economy.</summary>
        public void Dispose()
        {
            ProgressionRuntime.Changed -= Refresh;
        }
    }
}
