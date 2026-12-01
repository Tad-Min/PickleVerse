using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Services.Interfaces;

namespace Services.Workers;

// Worker nền gọi SocialMediaService.Cleanup theo chu kỳ; lỗi được ghi log và lần sau tự thử lại.
/// <summary>Periodically removes social media that is eligible for retention cleanup.</summary>
public sealed class SocialMediaCleanup(IServiceScopeFactory scopes, ILogger<SocialMediaCleanup> logger) : BackgroundService
{
    /// <summary>Run the periodic cleanup of expired social videos and upload files.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISocialMediaService>().Cleanup(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Social video cleanup will retry ({ErrorType})", error.GetType().Name);
            }
        }
    }
}
