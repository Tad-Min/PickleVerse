using Entities.Game;

namespace Services.Interfaces;

public interface IAppActivityService
{
    /// <summary>Record a retry-safe activity opening before sign-in.</summary>
    Task<AppActivityReceipt> OpenActivity(AppActivityRequest request);
    /// <summary>Persist only newly credited session time, reconciling retries between Redis and PostgreSQL.</summary>
    Task<AppActivityReceipt> Activity(Guid id, AppActivityRequest request);
}
