namespace Services;

public static class ServiceErrors
{
    /// <summary>Identify a dependency outage for callers that handle temporary unavailability.</summary>
    public static bool IsUnavailable(Exception error) => Repositories.Data.PersistenceErrors.IsUnavailable(error);
}
