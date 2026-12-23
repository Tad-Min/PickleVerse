using Entities.Enums;

namespace Entities.DTOs;

public class ReportPlayerRequest
{
    public Guid ReportedPlayerId { get; set; }
    public Guid MatchId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int[]? CategoryIds { get; set; }
    public string[]? CategoryCodes { get; set; }
}

public sealed record ReportCategoryDto(int Id, string Code, string Name, string Description);

public sealed record AdminSanctionDto(Guid SanctionId, Guid UserId, string? PlayerName, Guid ActorId, string? ActorDisplayName,
    UserStatus Restriction, string Reason, DateTime CreatedAt, DateTime? ExpiresAt, DateTime? RevokedAt,
    Guid? RevokedBy, string? RevocationReason, Guid? ReportMatchId, Guid? ReporterId);

public sealed record AdminAppealDto(Guid AppealId, Guid SanctionId, Guid UserId, string? PlayerName,
    string Statement, AppealStatus Status, DateTime CreatedAt, DateTime UpdatedAt,
    Guid? ReviewerId, string? ReviewerDisplayName, string? DecisionReason);

public class BanUserRequest
{
    public Guid UserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime? BannedUntil { get; set; }
    public UserStatus Restriction { get; set; } = UserStatus.Banned;
}

public class AdminReportDto
{
    public IReadOnlyList<ReportCategoryDto> Categories { get; set; } = [];
    public Guid? ReviewerId { get; set; }
    public string? DecisionReason { get; set; }
    public Guid ReporterId { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public Guid ReportedPlayerId { get; set; }
    public string ReportedPlayerName { get; set; } = string.Empty;
    public Guid MatchId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public ReportStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ReplayUrl { get; set; }
}

public class ReviewReportRequest
{
    public Guid ReporterId { get; set; }
    public Guid ReportedPlayerId { get; set; }
    public Guid MatchId { get; set; }
    public ReportStatus Status { get; set; }
    public bool BanReportedPlayer { get; set; } = false;
    public string? BanReason { get; set; }
    public string DecisionReason { get; set; } = "";
    public UserStatus Restriction { get; set; } = UserStatus.Banned;
    public DateTime? BannedUntil { get; set; }
}
