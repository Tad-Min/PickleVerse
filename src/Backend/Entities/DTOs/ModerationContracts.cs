using Entities.Enums;

namespace Entities.DTOs;

public class ReportPlayerRequest
{
    public Guid ReportedPlayerId { get; set; }
    public Guid MatchId { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class BanUserRequest
{
    public Guid UserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime? BannedUntil { get; set; }
    public UserStatus Restriction { get; set; } = UserStatus.Banned;
}

public class AdminReportDto
{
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
