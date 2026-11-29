namespace Services.Interfaces;

public interface IReadinessService
{
    /// <summary>Probe the backend dependencies and report whether they are ready to serve requests.</summary>
    Task<bool> Check(CancellationToken cancellationToken);
}
