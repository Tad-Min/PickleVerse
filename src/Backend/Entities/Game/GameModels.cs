using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using PickleVerse.Progression;

namespace Entities.Game;

public static class GameJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        IgnoreReadOnlyProperties = true,
        Converters = { new Entities.Enums.GameplayEnumConverter() }
    };
    /// <summary>Serialize game state using the shared client-compatible JSON options.</summary>
    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);
    // Anonymous request fingerprints expose get-only properties. Snapshot options omit those
    // computed properties, so fingerprints need their own complete serialization contract.
    static readonly JsonSerializerOptions PayloadOptions = new(Options) { IgnoreReadOnlyProperties = false };
    /// <summary>Serialize command payloads for fingerprinting with read-only properties included.</summary>
    public static string Payload<T>(T value) => JsonSerializer.Serialize(value, PayloadOptions);
    /// <summary>Deserialize stored game data and reject a result that resolves to null.</summary>
    public static T Read<T>(string value) => JsonSerializer.Deserialize<T>(value, Options)
        ?? throw new InvalidOperationException("Invalid stored game data.");
}
public sealed class CosmeticOffer
{
    public string id = "", title = "", description = "", collection = "";
    public int tokenpadPrice, elitePrice, releaseOrder;
    public bool gemstone;
}
public sealed class GameCatalog
{
    public int contentSchemaVersion = 2;
    public BotPolicy botPolicy = new();
    public bool hybridTelemetryEnabled, hybridCoachingEnabled;
    public bool dedicatedServerEnabled;
    public string version = "";
    public int winXp = PlayerProfile.LevelXpStep;
    public int lossXp;
    public RewardBundle dailyBonus, weeklyBonus;
    public MatchRewards matchRewards = new();
    public RuntimeMatchmakingSettings matchmaking = new();
    public RuntimeOnlineMatchSettings onlineMatch = new();
    public List<ProgressDefinition> definitions = [];
    public TrainingDrill[] lessons = [];
    public CosmeticOffer[] cosmetics = [];
    /// <summary>Build progression rules from the catalog's loss XP, periodic bonuses, and reward definitions.</summary>
    public ProgressionConfig Rules() => new() { lossXp = lossXp, dailyBonus = dailyBonus, weeklyBonus = weeklyBonus, definitions = definitions };
}
public sealed class MatchRewards
{
    public int botWinReward, botLossReward, onlineWinReward, onlineLossReward;
}
public sealed class OnlineInventory
{
    public long tokenpad, elite;
    public List<string> owned = [];
    public string equippedPaddle = "paddle.default";
}
public sealed class GameSnapshot
{
    public long revision;
    // Server-derived entitlement flag; client hiển thị quyền lợi, service vẫn tự kiểm tra khi thực thi.
    public bool hasMembership;
    public long learningEpoch;
    public string? experienceChoice;
    public bool isMale;
    public PlayerProfile player = new();
    public OnlineInventory inventory = new();
    public GameCatalog catalog = new();
    public TutorialState tutorial = new();
}
public sealed class GameCommand
{
    [Required]
    [StringLength(64, MinimumLength = 8)]
    public string RequestId { get; set; } = "";
    [Required]
    [StringLength(50)]
    public string Code { get; set; } = "";
    public string Currency { get; set; } = "Tokenpad";
}
public sealed class StartTrainingRequest
{
    [Required]
    [StringLength(64, MinimumLength = 8)]
    public string RequestId { get; set; } = "";
    [Required]
    [StringLength(50)]
    public string LessonCode { get; set; } = "";
    public bool Retry { get; set; }
}
public sealed class TrainingUpdateRequest
{
    [Required]
    [StringLength(64, MinimumLength = 8)]
    public string RequestId { get; set; } = "";
    [Required]
    public TrainingAttempt Attempt { get; set; } = new();
}
public sealed class MatchStartRequest
{
    [Required]
    [StringLength(64, MinimumLength = 8)]
    public string RequestId { get; set; } = "";
    public MatchKind Kind { get; set; } = MatchKind.BotPractice;
    [Range(0, 3)]
    public int Difficulty { get; set; } = 1;
}
public sealed class MatchFinishRequest
{
    [Required]
    [StringLength(64, MinimumLength = 8)]
    public string RequestId { get; set; } = "";
    [Required]
    public MatchResult Result { get; set; } = new();
}
public sealed class TutorialUpdateRequest
{
    [Range(0,17)] public int Step { get; set; }
    [Required]
    [StringLength(64, MinimumLength = 8)]
    public string RequestId { get; set; } = "";
    [Required]
    public string Key { get; set; } = "";
}
public sealed class TutorialState { public bool completed, skipped; public int checkpoint; }

public sealed class OnlineMatchRequest
{
    public string SearchId { get; set; } = "";
    [Required]
    public PickleVerse.Multiplayer.MatchRoster Roster { get; set; } = new();
    [Required]
    [StringLength(100)]
    public string Session { get; set; } = "";
    [Required]
    public string HostPlayerId { get; set; } = "";
}
public sealed class AppActivityRequest
{
    public Guid SessionId { get; set; }
    [Range(0, 604800)]
    public long ElapsedSeconds { get; set; }
    public bool Close { get; set; }
}
public sealed class AppActivityReceipt
{
    public long totalSeconds, elapsedSeconds;
}
public sealed class RankedSearchRequest
{
    public const int RankedDoublesProtocol = 20;
    public Guid SearchId { get; set; }
    public PickleVerse.Multiplayer.PlayMode Mode { get; set; } = PickleVerse.Multiplayer.PlayMode.Singles;
    public string Region { get; set; } = "asia";
    public int Protocol { get; set; }
    public string Group { get; set; } = "";
    public Guid[] Members { get; set; } = [];
}
public sealed class RankedSearchTicket
{
    public double remainingSeconds;
    public bool roomReady;
    public Entities.Enums.MatchmakingSearchStatus state = Entities.Enums.MatchmakingSearchStatus.Searching;
    public string matchId = "", session = "", hostPlayerId = "", region = "";
    public PickleVerse.Multiplayer.MatchRoster? roster;
}
public sealed class RankedBotRequest
{
    public Guid SearchId { get; set; }
    public Guid MatchId { get; set; }
    [Required]
    [StringLength(100)]
    public string Session { get; set; } = "";
}
public sealed class OnlineMatchTicket
{
    public string authorityMode = "shared";
    public PickleVerse.Multiplayer.MatchRoster roster = new();
    public bool allAccepted;
    public bool accepted;
    public bool partyAccepted;
    public string phase = "PREPARING";
    public double readyRemainingSeconds;
}
public sealed class OnlineMatchCommand
{
    [Required]
    public string MatchId { get; set; } = "";
    [Required]
    [StringLength(64, MinimumLength = 8)]
    public string RequestId { get; set; } = "";
}
