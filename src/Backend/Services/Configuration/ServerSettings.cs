using Microsoft.Extensions.Configuration;
using PickleVerse.Progression;
using Services.Implementations;

namespace Services.Configuration;

/// <summary>Validated startup configuration. Only public gameplay settings enter the Unity catalog.</summary>
public sealed class ServerSettings
{
    /// <summary>Contains mail transport configuration and sender identity.</summary>
    public sealed record SmtpSettings(string Host, int Port, string FromName, string FromEmail, string Username, string Password);
    /// <summary>Contains the one-time code lifetime, resend cooldown, and verification attempt limit.</summary>
    public sealed record OtpSettings(int LifetimeMinutes, int ResendCooldownSeconds, int MaxAttempts);
    /// <summary>Contains the access token and refresh token lifetimes.</summary>
    public sealed record AuthenticationSettings(int AccessTokenHours, int RefreshTokenDays);
    /// <param name="ReadyIntroSeconds">Grace before the confirmation the players see: the client plays the match-found
    /// intro first and only then shows Accept/Cancel and the countdown.</param>
    /// <summary>Contains the ranked bot fallback, confirmation window, and match intro timings.</summary>
    public sealed record MatchmakingSettings(int BotFallbackSeconds, int ReadyConfirmationSeconds, int ReadyIntroSeconds = 0)
    {
        /// <summary>The server-side ready deadline: intro grace plus the visible confirmation window.</summary>
        public int ReadyWindowSeconds => ReadyConfirmationSeconds + ReadyIntroSeconds;
    }
    /// <summary>Contains heartbeat and disconnect timeout settings for online matches.</summary>
    public sealed record OnlineMatchSettings(int DisconnectTimeoutSeconds, int HeartbeatSeconds);
    /// <summary>Contains the three balances granted by a configured reward.</summary>
    public sealed record RewardSettings(int Coins, int Gems, int Xp)
    {
        /// <summary>Convert the configured coin, gem, and XP amounts into a reward bundle.</summary>
        public RewardBundle Bundle() => new(Coins, Gems, Xp);
    }
    /// <summary>Contains the configured match rewards and periodic progression bonuses.</summary>
    public sealed record ProgressionSettings(int LossXp, RewardSettings DailyBonus, RewardSettings WeeklyBonus,
        int BotWinReward, int BotLossReward, int OnlineWinReward, int OnlineLossReward);

    public SmtpSettings Smtp { get; }
    public OtpSettings Otp { get; }
    public AuthenticationSettings Authentication { get; }
    public MatchmakingSettings Matchmaking { get; }
    public OnlineMatchSettings OnlineMatch { get; }
    public ProgressionSettings Progression { get; }
    public HybridAiSettings HybridAi { get; }
    public Entities.Configuration.DedicatedServerSettings Dedicated { get; }

    /// <summary>Reads and validates configuration shared by backend gameplay, progression, authentication, and workers.</summary>
    public ServerSettings(IConfiguration configuration)
    {
        HybridAi = new(configuration);
        Dedicated = configuration.GetSection("DedicatedServer").Get<Entities.Configuration.DedicatedServerSettings>() ?? new();
        if (Dedicated.Enabled && (Dedicated.ServiceKey.Length < 32 || Dedicated.LeaseSeconds < 30 || Dedicated.LeaseSeconds > 120))
            throw new InvalidOperationException("DedicatedServer requires a service key of at least 32 characters and a 30–120 second lease.");
        if (Dedicated.MaxConcurrentMatches is < 1 or > Entities.Configuration.DedicatedServerSettings.MaximumConcurrentMatches)
            throw new InvalidOperationException("DedicatedServer:MaxConcurrentMatches must be between 1 and 500.");
        // Read a required integer setting and enforce its allowed range.
        int Number(string key, int minimum, int maximum)
        {
            if (!int.TryParse(configuration[key], out int value) || value < minimum || value > maximum)
                throw new InvalidOperationException($"Configuration '{key}' must be an integer between {minimum} and {maximum}.");
            return value;
        }
        // Read a required configuration value and reject blank input.
        string Text(string key)
        {
            var value = configuration[key];
            return string.IsNullOrWhiteSpace(value) ? throw new InvalidOperationException($"Configuration '{key}' is required.") : value;
        }
        // Read the nonnegative coin, gem, and XP amounts for a configured reward.
        RewardSettings Reward(string key) => new(Number(key + ":coins", 0, int.MaxValue), Number(key + ":gems", 0, int.MaxValue), Number(key + ":xp", 0, int.MaxValue));
        Smtp = new(Text("Smtp:Host"), Number("Smtp:Port", 1, 65535), Text("Smtp:FromName"),
            configuration["Smtp:FromEmail"] ?? "", configuration["Smtp:Username"] ?? "", configuration["Smtp:Password"] ?? "");
        Otp = new(Number("Otp:LifetimeMinutes", 1, 1440), Number("Otp:ResendCooldownSeconds", 1, 86400), Number("Otp:MaxAttempts", 1, 100));
        Authentication = new(Number("Authentication:AccessTokenHours", 1, 8760), Number("Authentication:RefreshTokenDays", 1, 3650));
        Matchmaking = new(Number("Matchmaking:BotFallbackSeconds", 1, 86400), Number("Matchmaking:ReadyConfirmationSeconds", 1, 3600),
            string.IsNullOrWhiteSpace(configuration["Matchmaking:ReadyIntroSeconds"]) ? 4 : Number("Matchmaking:ReadyIntroSeconds", 0, 30));
        OnlineMatch = new(Number("OnlineMatch:DisconnectTimeoutSeconds", 2, 3600), Number("OnlineMatch:HeartbeatSeconds", 1, 3599));
        if (OnlineMatch.HeartbeatSeconds >= OnlineMatch.DisconnectTimeoutSeconds)
            throw new InvalidOperationException("OnlineMatch:HeartbeatSeconds must be less than OnlineMatch:DisconnectTimeoutSeconds.");
        Progression = new(Number("Progression:lossXp", 0, int.MaxValue),
            Reward("Progression:dailyBonus"), Reward("Progression:weeklyBonus"),
            Number("Progression:matchRewards:botWinReward", 0, int.MaxValue), Number("Progression:matchRewards:botLossReward", 0, int.MaxValue),
            Number("Progression:matchRewards:onlineWinReward", 0, int.MaxValue), Number("Progression:matchRewards:onlineLossReward", 0, int.MaxValue));
    }

    /// <summary>Build the public gameplay settings sent to Unity, including matchmaking, bot policy, and rewards.</summary>
    public GameCatalog CreateCatalog() => new()
    {
        botPolicy = HybridAi.BotPolicy,
        hybridTelemetryEnabled = HybridAi.IngestEnabled,
        hybridCoachingEnabled = HybridAi.CoachingEnabled,
        dedicatedServerEnabled = Dedicated.Enabled,
        lossXp = Progression.LossXp,
        dailyBonus = Progression.DailyBonus.Bundle(),
        weeklyBonus = Progression.WeeklyBonus.Bundle(),
        matchRewards = new MatchRewards
        {
            botWinReward = Progression.BotWinReward,
            botLossReward = Progression.BotLossReward,
            onlineWinReward = Progression.OnlineWinReward,
            onlineLossReward = Progression.OnlineLossReward
        },
        matchmaking = new RuntimeMatchmakingSettings { botFallbackSeconds = Matchmaking.BotFallbackSeconds, readyConfirmationSeconds = Matchmaking.ReadyConfirmationSeconds },
        onlineMatch = new RuntimeOnlineMatchSettings { disconnectTimeoutSeconds = OnlineMatch.DisconnectTimeoutSeconds, heartbeatSeconds = OnlineMatch.HeartbeatSeconds }
    };
}
