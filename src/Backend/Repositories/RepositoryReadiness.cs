using Microsoft.Extensions.Logging;
using Repositories.Game;
using StackExchange.Redis;

namespace Repositories;

/// <summary>Probes the PostgreSQL schema and Redis connectivity for the readiness endpoint.</summary>
public sealed class RepositoryReadiness(GameRepository data, IConnectionMultiplexer redis, ILogger<RepositoryReadiness> logger)
{
    /// <summary>Check SQL schema readiness and Redis connectivity, logging dependency failures and propagating cancellation.</summary>
    public async Task<bool> Check(CancellationToken cancellationToken)
    {
        try
        {
            await data.CheckSchema(cancellationToken);
            await redis.GetDatabase().PingAsync().WaitAsync(cancellationToken);
            return true;
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogWarning(error, "A required backend dependency is unavailable.");
            return false;
        }
    }
}
