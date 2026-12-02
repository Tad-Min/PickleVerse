using Repositories.UnitOfWork;
using Services.Interfaces;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Entities.Models;
using PickleVerse.Progression;
using Entities.Exceptions;
using Microsoft.Extensions.Logging;
using Services.Configuration;

namespace Services.Implementations;

public sealed partial class OnlineGameService : IOnlineGameService, IGameTrainingService, IGameMatchService, IDedicatedMatchResults
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IGameCatalogService catalogs;
    private readonly TimeProvider clock;
    private readonly ServerSettings settings;
    private readonly RedisGameState matchmaking;
    private readonly LeaderboardCache leaderboard;
    private readonly IMatchReplayService replays;
    private readonly DedicatedLeaseRepository? leases;
    private readonly ILogger<OnlineGameService>? logger;

    /// <summary>Coordinates game state, training, match results, progression, and reward transactions.</summary>
    public OnlineGameService(IUnitOfWork unitOfWork, IGameCatalogService catalogs, TimeProvider clock, ServerSettings settings,
        RedisGameState matchmaking, LeaderboardCache leaderboard, IMatchReplayService replays,
        DedicatedLeaseRepository? leases = null, ILogger<OnlineGameService>? logger = null)
    {
        _unitOfWork = unitOfWork;
        this.catalogs = catalogs;
        this.clock = clock;
        this.settings = settings;
        this.matchmaking = matchmaking;
        this.leaderboard = leaderboard;
        this.replays = replays;
        this.leases = leases;
        this.logger = logger;
    }

    sealed class PlayerState
    {
        public PlayerProfile player = new();
        public TutorialState tutorial = new();
    }
    sealed class Session
    {
        public Playerprofile profile = null!;
        public PlayerState state = new();
        public OnlineInventory inventory = new();
        public GameCatalog catalog = new();
        public long revision, beforeCoins, beforeElite;
        // Membership snapshot dùng cho các rule có khóa quyền lợi trong cùng gameplay transaction.
        public bool hasMembership;
        public bool trainingChanged;
        public Dictionary<(ProgressScope,string,string),(int,bool,int)> missionRows = [];
        public HashSet<string> bonusCommands = [];
        public PlayerProfile Player => state.player;
        public ProgressionEngine Engine => new(catalog.Rules());
        /// <summary>Project the loaded gameplay session into the state returned to the client.</summary>
        public GameSnapshot Snapshot() => new() { player = Player, inventory = inventory, catalog = catalog, isMale = profile.Ismale, revision = revision,
            tutorial = state.tutorial, learningEpoch = profile.LearningEpoch, experienceChoice = profile.ExperienceChoice,
            hasMembership = hasMembership };
    }
    DateTime Now => clock.GetUtcNow().UtcDateTime;
    /// <summary>Create a bad-request error for invalid game input.</summary>
    static AppException Bad(string message) => new(message, HttpStatusCode.BadRequest);
    /// <summary>Create a conflict error for an incompatible game state.</summary>
    static AppException Conflict(string message) => new(message, HttpStatusCode.Conflict);

    /// <summary>Lock the player profile and load the inventory, progress, and catalog into a gameplay session.</summary>
    async Task<Session> Load(Guid id, GameCatalog catalog)
    {
        var profile = await _unitOfWork.Game.LockProfile(id)
            ?? throw new AppException("Không tìm thấy hồ sơ.", HttpStatusCode.NotFound);
        var s = new Session { profile=profile, catalog=catalog };
        // Nạp entitlement từ đơn Paid để các rule gameplay kiểm tra ở service, không tin client.
        s.hasMembership = await _unitOfWork.Game.HasMembership(id);
        var p = s.Player;
        p.id = id.ToString("N");
        p.playerName = profile.Playername;
        p.avatarId = profile.Avatar;
        p.elo = profile.Elo;
        p.level = profile.Level;
        p.levelXp = profile.Exp;
        p.wins = profile.Wincount;
        p.losses = profile.Losecount;
        p.activeSeconds = profile.Timeplayedseconds;
        var inventory = await _unitOfWork.Game.Inventory(id);
        p.coins = inventory.tokenpad;
        p.gems = inventory.elite;
        s.inventory=inventory;
        s.beforeCoins=p.coins;
        s.beforeElite=p.gems;
        await LoadProgress(s,id);
        return s;
    }

    /// <summary>Apply eligible milestone grants and persist the gameplay session and currency balance changes.</summary>
    async Task Persist(Session s, Guid id, string command, string reason)
    {
        await GrantMilestones(s, id);
        var p = s.Player;
        if (p.coins < 0 || p.gems < 0 || p.coins > int.MaxValue || p.gems > int.MaxValue)
            throw Bad("Số dư vượt giới hạn hỗ trợ.");
        s.profile.Level = p.level;
        s.profile.Exp = p.levelXp;
        s.profile.Elo = p.elo;
        s.profile.Wincount = checked((int)p.wins);
        s.profile.Losecount = checked((int)p.losses);
        s.profile.Winstreak = p.lifetime.streak;
        s.profile.Daystreak = p.dailyStreak?.current ?? 0;
        s.profile.Timeplayedseconds = (long)p.activeSeconds;
        foreach (var currency in new[] { (name: "TOKENPAD", amount: p.coins, before: s.beforeCoins), (name: "ELITE TOKEN", amount: p.gems, before: s.beforeElite) })
        {
            await _unitOfWork.Game.SaveBalance(id, currency.name, (int)currency.amount, currency.before, command, reason);
        }
        s.inventory.tokenpad = p.coins;
        s.inventory.elite = p.gems;
        p.shopData = GameJson.Write(s.inventory);
        foreach (var def in s.catalog.definitions.Where(d => d.scope == ProgressScope.Achievement))
            await _unitOfWork.Game.SaveAchievement(id, def.id, (int)Math.Min(int.MaxValue, s.Engine.Progress(p, def)), p.achievementClaims.Contains(def.id));
        await PersistProgress(s,id);
        await _unitOfWork.SaveChangesAsync();
    }

    /// <summary>Grant unlocked cosmetics once when their progression milestones are met.</summary>
    async Task GrantMilestones(Session s, Guid player)
    {
        foreach (var milestone in new[] { (key: "milestone:training:10", code: "paddle.thot", eligible: s.Player.training.lessons.Count(l => l.bestStars > 0) >= 10),
            (key: "milestone:level:25", code: "paddle.gemstone", eligible: s.Player.level >= 25) })
        {
            if (!milestone.eligible || !await _unitOfWork.Game.GrantOnce(player, milestone.key, GameJson.Write(new { cosmetic = milestone.code }), Now)) continue;
            if (s.inventory.owned.Contains(milestone.code)) continue;
            int cosmetic = await _unitOfWork.Game.CosmeticId(milestone.code) ?? throw Bad("Chưa có vật phẩm thưởng trong danh mục.");
            _unitOfWork.Game.AddCosmetic(player, cosmetic);
            s.inventory.owned.Add(milestone.code);
        }
    }

    // Các lệnh trận/practice đi qua đây: nạp catalog và session trong transaction,
    // nhận diện request retry bằng requestId + fingerprint, chạy nghiệp vụ rồi lưu snapshot/receipt.
    // Vì receipt và thay đổi tiến trình commit cùng nhau, gửi lại cùng request không phát thưởng lần hai.
    /// <summary>Run the player's idempotent game command under a profile lock and commit its effects and receipt together.</summary>
    async Task<GameSnapshot> Execute(Guid id, string? requestId, string kind, object? payload, Func<Session, Task> operation)
    {
        var catalog = await catalogs.Load();
        await using var transaction = await _unitOfWork.Game.BeginTransactionAsync();
        var session = await Load(id, catalog);
        string fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(GameJson.Payload(payload))));
        if (requestId != null)
        {
            if (requestId.Length < 8 || requestId.Length > 64)
                throw Bad("Mã yêu cầu không hợp lệ.");
            var previous = await _unitOfWork.Game.Command(id, requestId);
            if (previous != null)
            {
                if (previous.Kind != kind || previous.Fingerprint != fingerprint)
                    throw Conflict("Mã yêu cầu đã được dùng cho nội dung khác.");
                await transaction.CommitAsync();
                session.Player.shopData = GameJson.Write(session.inventory);
                return session.Snapshot();
            }
        }
        DailyStreakEngine.Ensure(session.Player, Now);
        session.Engine.RefreshPeriods(session.Player, Now);
        DailyStreakEngine.Refresh(session.Player, Now);
        await operation(session);
        var command = requestId ?? Guid.NewGuid().ToString("N");
        await Persist(session, id, command, kind);
        if (requestId != null)
            _unitOfWork.Game.AddCommand(id, requestId, kind, fingerprint, GameJson.Write(new { session.revision }));
        await _unitOfWork.SaveChangesAsync();
        await transaction.CommitAsync();
        return session.Snapshot();
    }

    /// <summary>Reconcile any pending online match and read a fresh gameplay snapshot.</summary>
    public async Task<GameSnapshot> Read(Guid id)
    {
        await ReconcileOnline(id);
        // Reconciliation uses its own transaction and may track several profiles. Read the
        // subsequent locked snapshot afresh, including results committed by another request.
        _unitOfWork.Game.ClearTracking();
        return await Execute(id, null, "refresh", null, _ => Task.CompletedTask);
    }
    /// <summary>Claim an eligible reward using an idempotent game command.</summary>
    public Task<GameSnapshot> Claim(Guid id, GameCommand request) => Execute(id, request.RequestId, "claim", request, s =>
    {
        if (!s.Engine.Claim(s.Player, request.Code, Now))
            throw Bad("Chưa đủ điều kiện nhận thưởng hoặc đã nhận.");
        return Task.CompletedTask;
    });
    /// <summary>Record tutorial completion, skipping, or checkpoint progress.</summary>
    public Task<GameSnapshot> Tutorial(Guid id, TutorialUpdateRequest request) => Execute(id, request.RequestId, "tutorial", request, s =>
    {
        if (request.Key == "completed")
            s.state.tutorial.completed = true;
        else if (request.Key == "skipped")
            s.state.tutorial.skipped = true;
        else if (request.Key == "checkpoint" && request.Step is >= 0 and <= 17) s.state.tutorial.checkpoint = Math.Max(s.state.tutorial.checkpoint, request.Step);
        else throw Bad("Trạng thái hướng dẫn không hợp lệ.");
        return Task.CompletedTask;
    });
    /// <summary>Validate ownership and funds, then purchase the requested cosmetic.</summary>
    public Task<GameSnapshot> Purchase(Guid id, GameCommand request) => Execute(id, request.RequestId, "purchase", request, async s =>
    {
        if (s.inventory.owned.Contains(request.Code))
            throw Bad("Bạn đã sở hữu vật phẩm này.");
        string currency = request.Currency switch { "Tokenpad" => "TOKENPAD", "EliteToken" => "ELITE TOKEN", _ => throw Bad("Loại tiền không hợp lệ.") };
        var offer = await _unitOfWork.Game.Price(request.Code, currency) ?? throw Bad("Vật phẩm không bán bằng loại tiền này.");
        if (currency == "TOKENPAD")
        {
            if (s.Player.coins < offer.price)
                throw Bad("Không đủ TOKENPAD.");
            s.Player.coins -= offer.price;
        }
        else
        {
            if (s.Player.gems < offer.price)
                throw Bad("Không đủ ELITE TOKEN.");
            s.Player.gems -= offer.price;
        }
        _unitOfWork.Game.AddCosmetic(id, offer.id);
        s.inventory.owned.Add(request.Code);
    });
    /// <summary>Equip the requested cosmetic after verifying ownership.</summary>
    public Task<GameSnapshot> Equip(Guid id, GameCommand request) => Execute(id, request.RequestId, "equip", request, async s =>
    {
        if (!s.inventory.owned.Contains(request.Code))
            throw Bad("Bạn chưa sở hữu vật phẩm này.");
        await _unitOfWork.Game.Equip(id, request.Code);
        s.inventory.equippedPaddle = request.Code;
    });
}
