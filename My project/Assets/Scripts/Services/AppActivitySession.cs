// Mục đích tệp: thành phần App Activity Session.
// Nhóm chức năng: giao tiếp API, tài khoản và các dịch vụ hỗ trợ game. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using System.Threading.Tasks;
using PickleVerse.Services.Api;

namespace PickleVerse.Services
{
    // Run on the caller's main thread, including continuations after the API calls.
    public sealed class AppActivitySession : IDisposable
    {
        [Serializable]
        sealed class Receipt { public long totalSeconds, elapsedSeconds; }

        readonly AccountService account;
        readonly ApiClient api;
        readonly Func<double> now;
        Guid sessionId = Guid.NewGuid();
        Guid? owner;
        double began, next;
        int ownerVersion;
        bool opened, closing, disposed;
        Receipt receipt;
        Task pending = Task.CompletedTask;

        /// <summary>Create the app activity session from the supplied account, API, now.</summary>
        public AppActivitySession(AccountService account, ApiClient api, Func<double> now)
        {
            this.account = account;
            this.api = api;
            this.now = now;
            owner = account.Profile?.UserId;
            account.Changed += AccountChanged;
        }

        public string Error { get; private set; }
        public double Seconds => receipt == null ? 0 : receipt.totalSeconds + Math.Max(0, Elapsed - receipt.elapsedSeconds);
        double Elapsed => Math.Max(0, now() - began);

        /// <summary>Handle the account changed event and update the receipt.</summary>
        void AccountChanged()
        {
            var currentOwner = account.Profile?.UserId;
            if (owner.HasValue && owner != currentOwner)
            {
                ownerVersion++;
                RenewSession();
                receipt = null;
                closing = false;
                Error = null;
            }
            owner = currentOwner;
            next = 0;
        }

        /// <summary>Renew the session.</summary>
        void RenewSession()
        {
            sessionId = Guid.NewGuid();
            began = now();
            opened = false;
        }

        /// <summary>Advance the app activity session state.</summary>
        public void Tick()
        {
            if (disposed || closing || !pending.IsCompleted || now() < next)
                return;
            next = now() + 15;
            pending = SendAsync(false);
        }

        /// <summary>Send the close.</summary>
        async Task SendAsync(bool close, bool renewExpired = true)
        {
            var key = sessionId;
            // Check whether the app activity session matches the current condition.
            bool IsCurrent() => !disposed && key == sessionId;
            // Request the final.
            object Request(bool final) => new { SessionId = key, ElapsedSeconds = (long)Elapsed, Close = final };
            try
            {
                if (!opened)
                {
                    await api.SendAsync<Receipt>("POST", "api/Game/activity/open", Request(false));
                    if (!IsCurrent()) return;
                    opened = true;
                }
                if (account.IsSignedIn)
                {
                    var saved = await account.SendAuthorizedAsync<Receipt>("POST", "api/Game/activity/checkpoint", Request(close));
                    if (!IsCurrent()) return;
                    receipt = saved;
                }
                Error = null;
            }
            catch (ApiException error) when (error.StatusCode == 410 && renewExpired && IsCurrent())
            {
                // Preserve the confirmed total when Redis requires a fresh session.
                RenewSession();
                if (receipt != null)
                    receipt.elapsedSeconds = 0;
                await SendAsync(close, false);
            }
            catch (Exception error)
            {
                if (IsCurrent())
                    Error = error.Message;
            }
        }

        /// <summary>Flush the close.</summary>
        public Task FlushAsync(bool close = false)
        {
            if (disposed) return Task.CompletedTask;
            if (close) closing = true;
            pending = FlushAfterAsync(pending, ownerVersion, close);
            return pending;
        }

        /// <summary>Flush the after.</summary>
        async Task FlushAfterAsync(Task previous, int version, bool close)
        {
            await previous;
            if (!disposed && version == ownerVersion)
                await SendAsync(close);
        }

        /// <summary>Release the resources owned by the app activity session.</summary>
        public void Dispose()
        {
            disposed = true;
            account.Changed -= AccountChanged;
        }
    }
}
