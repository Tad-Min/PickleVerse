using Microsoft.EntityFrameworkCore;
using Npgsql;
using StackExchange.Redis;

namespace Repositories.Data;

public static class PersistenceErrors
{
    /// <summary>Classify a Redis exception as a cache failure that callers can handle.</summary>
    public static bool IsCacheUnavailable(Exception error) => error is RedisException;
    /// <summary>Detect Redis failures and transient Npgsql errors, including errors wrapped by another exception.</summary>
    public static bool IsUnavailable(Exception error) => error is RedisException or NpgsqlException { IsTransient: true }
        || error.InnerException != null && IsUnavailable(error.InnerException);
    /// <summary>Recognize an EF Core update that violated the specified PostgreSQL unique constraint.</summary>
    public static bool IsUniqueViolation(Exception error, string constraint) => error is DbUpdateException
        { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres } && postgres.ConstraintName == constraint;
    /// <summary>Return the exception type and, for PostgreSQL errors, the SQL state and constraint name.</summary>
    public static string Diagnostic(Exception error) => error is PostgresException postgres
        ? $"PostgresException:{postgres.SqlState}:{postgres.ConstraintName}" : error.GetType().Name;
}
