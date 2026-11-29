using Repositories;
using Services.Interfaces;

namespace Services.Implementations;

/// <summary>Exposes the repository dependency probe through the backend readiness service contract.</summary>
public sealed class ReadinessService(RepositoryReadiness readiness) : IReadinessService
{
    /// <summary>Probe the backend dependencies and report whether they are ready to serve requests.</summary>
    public Task<bool> Check(CancellationToken cancellationToken) => readiness.Check(cancellationToken);
}
