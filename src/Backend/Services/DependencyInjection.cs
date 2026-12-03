using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Repositories;
using Services.Configuration;
using Services.Implementations;
using Services.Interfaces;
using Services.Workers;

namespace Services;

public static class DependencyInjection
{
    /// <summary>Register the repositories, common runtime dependencies, and backend service groups.</summary>
    public static IServiceCollection AddPickleVerseServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPickleVerseRepositories(configuration);
        services.AddSingleton(new ServerSettings(configuration));
        services.AddSingleton(TimeProvider.System);
        AddAccountsAndAdministration(services);
        AddGameServices(services);
        AddSocialAndReplayServices(services);
        AddMembershipServices(services, configuration);
        AddCoachingAndDedicatedServices(services);
        return services;
    }

    /// <summary>Register account, mail, storage, catalog administration, and moderation services.</summary>
    static void AddAccountsAndAdministration(IServiceCollection services)
    {
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<PasswordRecoveryMailQueue>();
        services.AddHostedService(sp => sp.GetRequiredService<PasswordRecoveryMailQueue>());
        services.AddSingleton<StorageService>();
        services.AddSingleton<IStorageService>(sp => sp.GetRequiredService<StorageService>());
        services.AddSingleton<ISocialObjectStorage>(sp => sp.GetRequiredService<StorageService>());
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ITrainingService, TrainingService>();
        services.AddScoped<IAiCoachingService, AiCoachingService>();
        services.AddScoped<IMatchService, MatchService>();
        services.AddScoped<IFriendService, FriendService>();
        services.AddScoped<IEconomyService, EconomyService>();
        services.AddScoped<IMissionService, MissionService>();
        services.AddScoped<IAchievementService, AchievementService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IContentService, ContentService>();
        services.AddScoped<IShopItemService, ShopItemService>();
        services.AddScoped<IProgressResetService, ProgressResetService>();
        services.AddScoped<IModerationService, ModerationService>();
        services.AddHostedService<ModerationExpiryWorker>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<IExpertReviewService, ExpertReviewService>();
        services.AddHostedService<AnalyticsProjectionWorker>();
        services.AddScoped<IReadinessService, ReadinessService>();
    }

    /// <summary>Register catalog, player progression, training, match, and activity services.</summary>
    static void AddGameServices(IServiceCollection services)
    {
        services.AddScoped<GameCatalogService>();
        services.AddScoped<IGameCatalogService>(sp => sp.GetRequiredService<GameCatalogService>());
        services.AddScoped<OnlineGameService>();
        services.AddScoped<IOnlineGameService>(sp => sp.GetRequiredService<OnlineGameService>());
        services.AddScoped<IGameTrainingService>(sp => sp.GetRequiredService<OnlineGameService>());
        services.AddScoped<IGameMatchService>(sp => sp.GetRequiredService<OnlineGameService>());
        services.AddScoped<IDedicatedMatchResults>(sp => sp.GetRequiredService<OnlineGameService>());
        services.AddScoped<IAppActivityService, AppActivityService>();
    }

    /// <summary>Register social content, messaging, invitations, media storage, and replay services.</summary>
    static void AddSocialAndReplayServices(IServiceCollection services)
    {
        services.AddScoped<OnlineSocialService>();
        services.AddScoped<IOnlineSocialService>(sp => sp.GetRequiredService<OnlineSocialService>());
        services.AddScoped<ISocialContentService, SocialContentService>();
        services.AddScoped<ISocialDirectService, SocialDirectService>();
        services.AddSingleton<ISocialSessionService, SocialSessionService>();
        services.AddScoped<ISocialMediaService, SocialMediaService>();
        services.AddHostedService<SocialMediaCleanup>();
        services.AddScoped<RoomInvitationService>();
        services.AddScoped<IRoomInvitationService>(sp => sp.GetRequiredService<RoomInvitationService>());
        services.AddScoped<MatchReplayService>();
        services.AddScoped<IMatchReplayService>(sp => sp.GetRequiredService<MatchReplayService>());
        services.AddScoped<IReplayLaunchService, ReplayLaunchService>();
    }

    /// <summary>Register membership settings, checkout services, and the PayOS HTTP client.</summary>
    static void AddMembershipServices(IServiceCollection services, IConfiguration configuration)
    {
        // Composition root: bind/validate PayOsSettings, đăng ký nghiệp vụ/gateway và HTTP client có timeout riêng.
        var payos = configuration.GetSection("PayOs").Get<PayOsSettings>() ?? new();
        payos.Validate();
        services.AddSingleton(payos);
        services.AddScoped<IMembershipService, MembershipService>();
        services.AddScoped<IMembershipStatisticsService, MembershipStatisticsService>();
        services.AddScoped<IPayOsGateway, PayOsGateway>();
        services.AddHttpClient(PayOsGateway.ClientName, client =>
        {
            client.BaseAddress = new Uri("https://api-merchant.payos.vn/");
            client.Timeout = TimeSpan.FromSeconds(10);
            client.MaxResponseContentBufferSize = 128 * 1024;
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
    }

    /// <summary>Register AI coaching, analysis workers, and Dedicated server orchestration.</summary>
    static void AddCoachingAndDedicatedServices(IServiceCollection services)
    {
        services.AddScoped<HybridCoachingService>();
        services.AddScoped<IHybridCoachingService>(sp => sp.GetRequiredService<HybridCoachingService>());
        services.AddSingleton(sp => sp.GetRequiredService<ServerSettings>().HybridAi);
        services.AddHttpClient("hybrid-ai", client => client.Timeout = TimeSpan.FromSeconds(15));
        services.AddHostedService<HybridAiWorker>();
        services.AddScoped<IDedicatedServerService, DedicatedServerService>();
        services.AddHostedService<DedicatedLeaseMonitor>();
    }
}
